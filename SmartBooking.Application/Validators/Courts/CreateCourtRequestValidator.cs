using FluentValidation;
using SmartBooking.Application.Common;
using SmartBooking.Application.DTOs.Courts;

namespace SmartBooking.Application.Validators.Courts;

public sealed class CreateCourtRequestValidator : AbstractValidator<CreateCourtRequest>
{
    public CreateCourtRequestValidator()
    {
        RuleFor(x => x.BranchId)
            .GreaterThan(0).WithMessage("BranchId phải lớn hơn 0.");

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
    }
}
