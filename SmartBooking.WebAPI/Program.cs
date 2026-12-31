using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Serilog;
using SmartBooking.Application;
using SmartBooking.Infrastructure;
using SmartBooking.Infrastructure.Persistence;
using SmartBooking.Infrastructure.Security;
using SmartBooking.WebAPI.Middlewares;

// Bootstrap logger để bắt lỗi ngay cả khi host chưa build xong (VD: sai appsettings.json).
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    Log.Information("Đang khởi động SmartBooking WebAPI...");

    var builder = WebApplication.CreateBuilder(args);

    // Thay thế logger mặc định của .NET bằng Serilog (đọc cấu hình từ appsettings.json).
    builder.Host.UseSerilog((context, services, configuration) => configuration
        .ReadFrom.Configuration(context.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext());

    // Add services to the container.
    builder.Services.AddApplication();
    builder.Services.AddInfrastructure(builder.Configuration);

    var jwtOptions = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>()
        ?? throw new InvalidOperationException("JWT configuration section 'Jwt' was not found.");

    if (string.IsNullOrWhiteSpace(jwtOptions.SecretKey) || Encoding.UTF8.GetByteCount(jwtOptions.SecretKey) < 32)
    {
        throw new InvalidOperationException("Jwt:SecretKey must be at least 32 bytes for HS256 signing.");
    }

    if (string.IsNullOrWhiteSpace(jwtOptions.Issuer) || string.IsNullOrWhiteSpace(jwtOptions.Audience))
    {
        throw new InvalidOperationException("Jwt:Issuer and Jwt:Audience must be configured.");
    }

    if (jwtOptions.AccessTokenMinutes <= 0 || jwtOptions.RefreshTokenDays <= 0)
    {
        throw new InvalidOperationException("Jwt:AccessTokenMinutes and Jwt:RefreshTokenDays must be greater than 0.");
    }

    builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer(options =>
        {
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer = jwtOptions.Issuer,
                ValidAudience = jwtOptions.Audience,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.SecretKey)),
                // Đặt ClockSkew = Zero để Access Token hết hạn đúng giây, không kéo dài mặc định thêm 5 phút.
                ClockSkew = TimeSpan.Zero
            };

            // Đồng bộ format JSON cho 401/403 từ JWT Middleware với ExceptionHandlingMiddleware.
            options.Events = new JwtBearerEvents
            {
                OnChallenge = async context =>
                {
                    context.HandleResponse();
                    if (context.Response.HasStarted)
                    {
                        return;
                    }

                    var errorResponse = new ApiErrorResponse
                    {
                        StatusCode = StatusCodes.Status401Unauthorized,
                        Error = "UNAUTHORIZED",
                        Message = "Bạn chưa đăng nhập hoặc token không hợp lệ / đã hết hạn.",
                        TraceId = context.HttpContext.TraceIdentifier,
                        Timestamp = DateTime.UtcNow
                    };

                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    context.Response.ContentType = "application/json; charset=utf-8";
                    await context.Response.WriteAsync(
                        JsonSerializer.Serialize(errorResponse, ApiErrorResponse.SerializerOptions));
                },
                OnForbidden = async context =>
                {
                    if (context.Response.HasStarted)
                    {
                        return;
                    }

                    var errorResponse = new ApiErrorResponse
                    {
                        StatusCode = StatusCodes.Status403Forbidden,
                        Error = "FORBIDDEN",
                        Message = "Bạn không có quyền truy cập tài nguyên này.",
                        TraceId = context.HttpContext.TraceIdentifier,
                        Timestamp = DateTime.UtcNow
                    };

                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    context.Response.ContentType = "application/json; charset=utf-8";
                    await context.Response.WriteAsync(
                        JsonSerializer.Serialize(errorResponse, ApiErrorResponse.SerializerOptions));
                }
            };
        });

    builder.Services.AddAuthorization();

    builder.Services.AddControllers()
        .AddJsonOptions(options =>
        {
            // Cho phép nhận và trả Enum dạng chuỗi (VD: "Active", "Maintenance", "Inactive") đồng bộ với DB và Swagger.
            options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
        })
        .ConfigureApiBehaviorOptions(options =>
        {
            // Đồng bộ lỗi model binding / JSON deserialization (HTTP 400) về cùng format ApiErrorResponse.
            options.InvalidModelStateResponseFactory = context =>
            {
                var errors = context.ModelState
                    .Where(kvp => kvp.Value?.Errors.Count > 0)
                    .ToDictionary(
                        kvp => kvp.Key,
                        kvp => kvp.Value!.Errors
                            .Select(e => string.IsNullOrWhiteSpace(e.ErrorMessage) ? "Giá trị không hợp lệ." : e.ErrorMessage)
                            .Distinct()
                            .ToArray());

                var response = new ApiErrorResponse
                {
                    StatusCode = StatusCodes.Status400BadRequest,
                    Error = "VALIDATION_ERROR",
                    Message = "Dữ liệu không hợp lệ.",
                    Errors = errors,
                    TraceId = context.HttpContext.TraceIdentifier,
                    Timestamp = DateTime.UtcNow
                };

                return new BadRequestObjectResult(response);
            };
        });
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(options =>
    {
        options.SwaggerDoc("v1", new OpenApiInfo
        {
            Title = "SmartBooking API",
            Version = "v1",
            Description = "API đặt sân thể thao chống Race Condition"
        });

        var bearerScheme = new OpenApiSecurityScheme
        {
            Name = "Authorization",
            Description = "Nhập JWT Access Token theo dạng: Bearer {token}",
            In = ParameterLocation.Header,
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            Reference = new OpenApiReference
            {
                Type = ReferenceType.SecurityScheme,
                Id = JwtBearerDefaults.AuthenticationScheme
            }
        };

        options.AddSecurityDefinition(JwtBearerDefaults.AuthenticationScheme, bearerScheme);
        options.AddSecurityRequirement(new OpenApiSecurityRequirement
        {
            { bearerScheme, Array.Empty<string>() }
        });
    });

    var app = builder.Build();

    // Đặt SerilogRequestLogging ngoài cùng để ghi nhận đúng StatusCode cuối cùng sau khi
    // ExceptionHandlingMiddleware đã chuyển đổi exception sang 400/401/403/404/409/500.
    app.UseSerilogRequestLogging();
    app.UseMiddleware<ExceptionHandlingMiddleware>();

    // Configure the HTTP request pipeline.
    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI();

        // Phải tạo DI scope thủ công (CreateScope) vì AppDbContext có lifetime là Scoped,
        // không thể resolve trực tiếp từ root app.Services (Singleton).
        using var scope = app.Services.CreateScope();
        var services = scope.ServiceProvider;
        var logger = services.GetRequiredService<ILogger<Program>>();

        try
        {
            var dbContext = services.GetRequiredService<AppDbContext>();
            await DbInitializer.SeedAsync(dbContext);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Lỗi khi seed dữ liệu mẫu. Kiểm tra ConnectionStrings:DefaultConnection (mật khẩu sa / user-secrets) và SQL Server.");
        }
    }

    app.UseHttpsRedirection();

    // UseAuthentication phải đứng TRƯỚC UseAuthorization để giải mã JWT và gắn HttpContext.User.
    app.UseAuthentication();
    app.UseAuthorization();

    app.MapControllers();

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "SmartBooking WebAPI dừng đột ngột khi khởi động.");
}
finally
{
    Log.CloseAndFlush();
}
