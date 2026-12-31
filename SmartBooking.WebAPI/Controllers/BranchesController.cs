using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartBooking.Application.DTOs.Branches;
using SmartBooking.Application.Interfaces;
using SmartBooking.WebAPI.Extensions;

namespace SmartBooking.WebAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class BranchesController : ControllerBase
{
    private readonly IBranchService _branchService;

    public BranchesController(IBranchService branchService)
    {
        _branchService = branchService;
    }

    /// <summary>
    /// Xem danh sách chi nhánh (hỗ trợ lọc theo quận/huyện).
    /// </summary>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(IReadOnlyList<BranchResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? district,
        [FromQuery] bool includeInactive = false,
        CancellationToken cancellationToken = default)
    {
        // Admin xem tất cả chi nhánh tắt; Manager chỉ xem thêm chi nhánh tắt của mình; khách chỉ xem Active.
        var access = User.GetReadAccessContext();
        var canViewInactive = includeInactive && (access.IsAdmin || access.ManagerId.HasValue);
        var result = await _branchService.GetAllAsync(district, canViewInactive, access, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Xem chi tiết một chi nhánh theo mã.
    /// </summary>
    [HttpGet("{id:int}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(BranchResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
    {
        var access = User.GetReadAccessContext();
        var result = await _branchService.GetByIdAsync(id, access, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Tạo chi nhánh mới (chỉ Admin).
    /// </summary>
    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(BranchResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Create(
        [FromBody] CreateBranchRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _branchService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    /// <summary>
    /// Cập nhật chi nhánh (Admin sửa mọi chi nhánh; Manager chỉ sửa chi nhánh do mình quản lý).
    /// </summary>
    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin,Manager")]
    [ProducesResponseType(typeof(BranchResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(
        int id,
        [FromBody] UpdateBranchRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _branchService.UpdateAsync(
            id,
            request,
            User.GetUserId(),
            User.GetUserRole(),
            cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Ngừng hoạt động chi nhánh (Soft Delete, chỉ Admin).
    /// </summary>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await _branchService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}
