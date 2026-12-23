using SmartBooking.Infrastructure;
using SmartBooking.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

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

app.UseAuthorization();

app.MapControllers();

app.Run();
