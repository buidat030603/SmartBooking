using FluentValidation;
using SmartBooking.Application.Common;
using SmartBooking.Application.DTOs.Courts;

namespace SmartBooking.Application.Validators.Courts;

public sealed class UpdateCourtRequestValidator : AbstractValidator<UpdateCourtRequest>
{
    public UpdateCourtRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Tên sân không được để trống.")
            .MaximumLength(100).WithMessage("Tên sân tối đa 100 ký tự.");

        RuleFor(x => x.SportType)
            .NotEmpty().WithMessage("Loại môn thể thao không được để trống.")
            .MaximumLength(50).WithMessage("Loại môn thể thao tối đa 50 ký tự.")
            .Must(SportTypes.IsValid)
            .WithMessage($"Loại môn thể thao chỉ hỗ trợ: {string.Join(", ", SportTypes.All)}.");

        // Khớp CHECK constraint CK_Courts_Price ([BasePricePerHour] > 0).
        RuleFor(x => x.BasePricePerHour)
            .GreaterThan(0).WithMessage("Giá thuê cơ bản phải lớn hơn 0.");

        // Khớp CHECK constraint CK_Courts_Status.
        RuleFor(x => x.Status)
            .IsInEnum().WithMessage("Trạng thái sân không hợp lệ.");

        // SQL Server ROWVERSION luôn có đúng 8 byte; yêu cầu client gửi lại dạng Base64 để chống Lost Update.
        RuleFor(x => x.RowVersion)
            .NotEmpty().WithMessage("RowVersion không được để trống (dùng để chống ghi đè đồng thời).")
            .Must(IsValidRowVersion)
            .WithMessage("RowVersion không hợp lệ (phải là chuỗi Base64 của 8 byte).");
    }

    private static bool IsValidRowVersion(string? rowVersion)
    {
        if (string.IsNullOrWhiteSpace(rowVersion))
        {
            return false;
        }

        Span<byte> buffer = stackalloc byte[8];
        return Convert.TryFromBase64String(rowVersion.Trim(), buffer, out var bytesWritten) && bytesWritten == 8;
    }
}
