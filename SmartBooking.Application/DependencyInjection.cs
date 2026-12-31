using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using SmartBooking.Application.Interfaces;
using SmartBooking.Application.Services;

namespace SmartBooking.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Tự động đăng ký toàn bộ validator FluentValidation trong assembly Application.
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);

        // Đăng ký Scoped vì AuthService/UserService phụ thuộc IUserRepository (dùng AppDbContext Scoped).
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IBranchService, BranchService>();
        services.AddScoped<ICourtService, CourtService>();
        services.AddScoped<IPricingRuleService, PricingRuleService>();

        return services;
    }
}
