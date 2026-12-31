using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SmartBooking.Application.Interfaces;
using SmartBooking.Infrastructure.Persistence;
using SmartBooking.Infrastructure.Repositories;
using SmartBooking.Infrastructure.Security;

namespace SmartBooking.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' was not found.");

        // AddDbContext mặc định đăng ký lifetime là Scoped (1 instance cho mỗi HTTP request).
        // Không dùng Singleton vì DbContext không thread-safe và sẽ gây lỗi/memory leak khi nhiều request chạy song song.
        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlServer(connectionString));

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IBranchRepository, BranchRepository>();
        services.AddScoped<ICourtRepository, CourtRepository>();

        // PasswordHasher không giữ state nên đăng ký Singleton để tái sử dụng, giảm overhead cấp phát object.
        services.AddSingleton<IPasswordHasher, PasswordHasher>();

        // Bind cấu hình JwtOptions trực tiếp từ IConfiguration (không cần thêm package ConfigurationExtensions).
        services.Configure<JwtOptions>(options =>
        {
            var section = configuration.GetSection(JwtOptions.SectionName);
            options.SecretKey = section[nameof(JwtOptions.SecretKey)] ?? string.Empty;
            options.Issuer = section[nameof(JwtOptions.Issuer)] ?? string.Empty;
            options.Audience = section[nameof(JwtOptions.Audience)] ?? string.Empty;
            if (int.TryParse(section[nameof(JwtOptions.AccessTokenMinutes)], out var accessMinutes))
            {
                options.AccessTokenMinutes = accessMinutes;
            }
            if (int.TryParse(section[nameof(JwtOptions.RefreshTokenDays)], out var refreshDays))
            {
                options.RefreshTokenDays = refreshDays;
            }
        });
        services.AddSingleton<IJwtTokenGenerator, JwtTokenGenerator>();

        return services;
    }
}
