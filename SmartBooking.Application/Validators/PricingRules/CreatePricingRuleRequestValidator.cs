using FluentValidation;
using SmartBooking.Application.DTOs.PricingRules;

namespace SmartBooking.Application.Validators.PricingRules;

public sealed class CreatePricingRuleRequestValidator : AbstractValidator<CreatePricingRuleRequest>
{
    public CreatePricingRuleRequestValidator()
    {
        // Khớp CHECK constraint CK_PricingRules_DayOfWeek (0 = Chủ nhật .. 6 = Thứ bảy, null = tất cả các ngày).
        RuleFor(x => x.DayOfWeek)
            .InclusiveBetween(0, 6)
            .WithMessage("DayOfWeek phải nằm trong khoảng 0 (Chủ nhật) đến 6 (Thứ bảy).")
            .When(x => x.DayOfWeek.HasValue);

        // Khớp CHECK constraint CK_PricingRules_Time ([EndTime] > [StartTime]).
        RuleFor(x => x.EndTime)
            .GreaterThan(x => x.StartTime)
            .WithMessage("Giờ kết thúc phải lớn hơn giờ bắt đầu.");

        // Khớp CHECK constraint CK_PricingRules_Price ([PricePerHour] > 0).
        RuleFor(x => x.PricePerHour)
            .GreaterThan(0).WithMessage("Giá theo giờ phải lớn hơn 0.");

        RuleFor(x => x.Label)
            .MaximumLength(100).WithMessage("Nhãn khung giá tối đa 100 ký tự.")
            .When(x => x.Label is not null);
    }
}
