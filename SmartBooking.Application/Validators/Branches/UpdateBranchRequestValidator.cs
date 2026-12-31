using FluentValidation;
using SmartBooking.Application.DTOs.Branches;

namespace SmartBooking.Application.Validators.Branches;

public sealed class UpdateBranchRequestValidator : AbstractValidator<UpdateBranchRequest>
{
    public UpdateBranchRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Tên chi nhánh không được để trống.")
            .MaximumLength(150).WithMessage("Tên chi nhánh tối đa 150 ký tự.");

        RuleFor(x => x.Address)
            .NotEmpty().WithMessage("Địa chỉ không được để trống.")
            .MaximumLength(255).WithMessage("Địa chỉ tối đa 255 ký tự.");

        RuleFor(x => x.District)
            .NotEmpty().WithMessage("Quận/Huyện không được để trống.")
            .MaximumLength(100).WithMessage("Quận/Huyện tối đa 100 ký tự.");

        RuleFor(x => x.Phone)
            .MaximumLength(20).WithMessage("Số điện thoại tối đa 20 ký tự.")
            .Matches(@"^(0|\+84)[0-9]{8,10}$")
            .WithMessage("Số điện thoại không đúng định dạng Việt Nam.")
            .When(x => !string.IsNullOrWhiteSpace(x.Phone));

        RuleFor(x => x.CloseTime)
            .GreaterThan(x => x.OpenTime)
            .WithMessage("Giờ đóng cửa phải lớn hơn giờ mở cửa.");
    }
}
