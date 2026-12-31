using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartBooking.Application.DTOs.Courts;
using SmartBooking.Application.DTOs.PricingRules;
using SmartBooking.Application.Interfaces;
using SmartBooking.WebAPI.Extensions;

namespace SmartBooking.WebAPI.Controllers;

[ApiController]
[Route("api/courts/{courtId:int}/pricing-rules")]
public class PricingRulesController : ControllerBase
{
    private readonly IPricingRuleService _pricingRuleService;

    public PricingRulesController(IPricingRuleService pricingRuleService)
    {
        _pricingRuleService = pricingRuleService;
    }

    /// <summary>
    /// Xem danh sách quy tắc giá động của một sân.
    /// </summary>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(IReadOnlyList<PricingRuleResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByCourtId(int courtId, CancellationToken cancellationToken)
    {
        var access = User.GetReadAccessContext();
        var result = await _pricingRuleService.GetByCourtIdAsync(courtId, access, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Thêm khung giá mới cho sân (kiểm tra giờ mở cửa chi nhánh và chống chồng chéo khung giờ).
    /// </summary>
    [HttpPost]
    [Authorize(Roles = "Admin,Manager")]
    [ProducesResponseType(typeof(PricingRuleResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(
        int courtId,
        [FromBody] CreatePricingRuleRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _pricingRuleService.CreateAsync(
            courtId,
            request,
            User.GetUserId(),
            User.GetUserRole(),
            cancellationToken);

        return StatusCode(StatusCodes.Status201Created, result);
    }

    /// <summary>
    /// Cập nhật khung giá của sân (Admin/Manager phụ trách chi nhánh).
    /// </summary>
    [HttpPut("{ruleId:int}")]
    [Authorize(Roles = "Admin,Manager")]
    [ProducesResponseType(typeof(PricingRuleResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(
        int courtId,
        int ruleId,
        [FromBody] UpdatePricingRuleRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _pricingRuleService.UpdateAsync(
            courtId,
            ruleId,
            request,
            User.GetUserId(),
            User.GetUserRole(),
            cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Xóa khung giá của sân (Admin/Manager phụ trách chi nhánh).
    /// </summary>
    [HttpDelete("{ruleId:int}")]
    [Authorize(Roles = "Admin,Manager")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(
        int courtId,
        int ruleId,
        CancellationToken cancellationToken)
    {
        await _pricingRuleService.DeleteAsync(courtId, ruleId, User.GetUserId(), User.GetUserRole(), cancellationToken);
        return NoContent();
    }
}
