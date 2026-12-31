using FluentValidation;
using SmartBooking.Application.DTOs.Courts;

namespace SmartBooking.Application.Validators.Courts;

public sealed class CourtQueryParametersValidator : AbstractValidator<CourtQueryParameters>
{
    private static readonly string[] AllowedSortValues =
    [
        "name_asc", "name_desc", "price_asc", "price_desc", "newest"
    ];

    public CourtQueryParametersValidator()
    {
        RuleFor(x => x.Page)
            .GreaterThanOrEqualTo(1).WithMessage("Trang (page) phải lớn hơn hoặc bằng 1.");

        // Giới hạn MaxPageSize = 50 để tránh client gửi pageSize=100000 gây quá tải RAM/SQL Server (DoS).
        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, CourtQueryParameters.MaxPageSize)
            .WithMessage($"Số bản ghi mỗi trang (pageSize) phải từ 1 đến {CourtQueryParameters.MaxPageSize}.");

        RuleFor(x => x.BranchId)
            .GreaterThan(0).WithMessage("BranchId phải lớn hơn 0.")
            .When(x => x.BranchId.HasValue);

        RuleFor(x => x.MinPrice)
            .GreaterThanOrEqualTo(0).WithMessage("Giá tối thiểu không được âm.")
            .When(x => x.MinPrice.HasValue);

        RuleFor(x => x.MaxPrice)
            .GreaterThanOrEqualTo(0).WithMessage("Giá tối đa không được âm.")
            .When(x => x.MaxPrice.HasValue);

        RuleFor(x => x.MaxPrice)
            .GreaterThanOrEqualTo(x => x.MinPrice!.Value)
            .WithMessage("Giá tối đa phải lớn hơn hoặc bằng giá tối thiểu.")
            .When(x => x.MinPrice.HasValue && x.MaxPrice.HasValue);

        RuleFor(x => x.Status)
            .IsInEnum().WithMessage("Trạng thái sân không hợp lệ.")
            .When(x => x.Status.HasValue);

        RuleFor(x => x.District)
            .MaximumLength(100).WithMessage("Quận/Huyện tìm kiếm tối đa 100 ký tự.")
            .When(x => x.District is not null);

        RuleFor(x => x.SportType)
            .MaximumLength(50).WithMessage("Loại môn thể thao tối đa 50 ký tự.")
            .When(x => x.SportType is not null);

        RuleFor(x => x.Search)
            .MaximumLength(100).WithMessage("Từ khóa tìm kiếm tối đa 100 ký tự.")
            .When(x => x.Search is not null);

        // Whitelist sortBy để tránh input lạ hoặc lỗi sắp xếp động không mong muốn.
        RuleFor(x => x.SortBy)
            .Must(s => AllowedSortValues.Contains(s!.Trim().ToLowerInvariant()))
            .WithMessage($"Giá trị sortBy không hợp lệ. Chỉ hỗ trợ: {string.Join(", ", AllowedSortValues)}.")
            .When(x => !string.IsNullOrWhiteSpace(x.SortBy));
    }
}
