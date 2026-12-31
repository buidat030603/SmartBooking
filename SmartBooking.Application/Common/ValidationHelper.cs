using FluentValidation;
using SmartBooking.Domain.Exceptions;

namespace SmartBooking.Application.Common;

/// <summary>
/// Helper gom lỗi FluentValidation và ném BadRequestException thống nhất cho toàn bộ Services.
/// </summary>
public static class ValidationHelper
{
    public static async Task ValidateAndThrowAsync<T>(
        IValidator<T> validator,
        T instance,
        CancellationToken cancellationToken = default)
    {
        var result = await validator.ValidateAsync(instance, cancellationToken);
        if (result.IsValid)
        {
            return;
        }

        var errors = result.Errors
            .GroupBy(e => e.PropertyName)
            .ToDictionary(
                g => g.Key,
                g => g.Select(e => e.ErrorMessage).Distinct().ToArray());

        throw new BadRequestException("Dữ liệu không hợp lệ.", errors, "VALIDATION_ERROR");
    }
}
