using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using SmartBooking.Application.Common.Models;
using SmartBooking.Domain.Exceptions;

namespace SmartBooking.WebAPI.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static Guid GetUserId(this ClaimsPrincipal user)
    {
        return user.TryGetUserId()
            ?? throw new UnauthorizedException("Token không chứa thông tin định danh người dùng hợp lệ.");
    }

    public static Guid? TryGetUserId(this ClaimsPrincipal user)
    {
        var rawId = user.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? user.FindFirstValue(JwtRegisteredClaimNames.Sub);

        return Guid.TryParse(rawId, out var userId) ? userId : null;
    }

    public static string GetUserRole(this ClaimsPrincipal user)
    {
        return user.FindFirstValue(ClaimTypes.Role)
            ?? throw new UnauthorizedException("Token không chứa thông tin quyền truy cập.");
    }

    /// <summary>
    /// Xây dựng ngữ cảnh phân quyền đọc cho các endpoint [AllowAnonymous] có hỗ trợ phân quyền theo role.
    /// </summary>
    public static ReadAccessContext GetReadAccessContext(this ClaimsPrincipal user)
    {
        if (user.Identity?.IsAuthenticated != true)
        {
            return ReadAccessContext.Public;
        }

        if (user.IsInRole("Admin"))
        {
            return ReadAccessContext.Admin;
        }

        if (user.IsInRole("Manager"))
        {
            return new ReadAccessContext(IsAdmin: false, ManagerId: user.TryGetUserId());
        }

        return ReadAccessContext.Public;
    }
}
