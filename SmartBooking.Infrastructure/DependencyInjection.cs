using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SmartBooking.Infrastructure.Persistence;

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

        return services;
    }
}
