using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartBooking.Application.Common.Models;
using SmartBooking.Application.DTOs.Courts;
using SmartBooking.Application.Interfaces;
using SmartBooking.WebAPI.Extensions;

namespace SmartBooking.WebAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CourtsController : ControllerBase
{
    private readonly ICourtService _courtService;

    public CourtsController(ICourtService courtService)
    {
        _courtService = courtService;
    }

    /// <summary>
    /// Xem, tìm kiếm, lọc và phân trang danh sách sân (dùng AsNoTracking).
    /// </summary>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(PagedResult<CourtSummaryResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetPaged(
        [FromQuery] CourtQueryParameters query,
        CancellationToken cancellationToken)
    {
        // Admin xem tất cả; Manager chỉ xem thêm sân non-active thuộc chi nhánh của mình; khách chỉ xem sân Active.
        var access = User.GetReadAccessContext();
        var result = await _courtService.GetPagedAsync(query, access, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Xem chi tiết một sân kèm bảng giá động.
    /// </summary>
    [HttpGet("{id:int}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(CourtDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
    {
        var access = User.GetReadAccessContext();
        var result = await _courtService.GetByIdAsync(id, access, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Tạo sân mới (Admin tạo cho mọi chi nhánh; Manager chỉ tạo trong chi nhánh mình quản lý).
    /// </summary>
    [HttpPost]
    [Authorize(Roles = "Admin,Manager")]
    [ProducesResponseType(typeof(CourtDetailResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(
        [FromBody] CreateCourtRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _courtService.CreateAsync(
            request,
            User.GetUserId(),
            User.GetUserRole(),
            cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    /// <summary>
    /// Cập nhật thông tin sân (Admin/Manager phụ trách chi nhánh).
    /// </summary>
    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin,Manager")]
    [ProducesResponseType(typeof(CourtDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(
        int id,
        [FromBody] UpdateCourtRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _courtService.UpdateAsync(
            id,
            request,
            User.GetUserId(),
            User.GetUserRole(),
            cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Ngừng hoạt động sân (Soft Delete -> Inactive, Admin/Manager phụ trách chi nhánh).
    /// </summary>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin,Manager")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await _courtService.DeleteAsync(id, User.GetUserId(), User.GetUserRole(), cancellationToken);
        return NoContent();
    }
}
