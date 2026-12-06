using System.Security.Claims;
using Application.Common.Interfaces.Auth;

namespace Api.Modules;

public class HttpContextCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    private ClaimsPrincipal? User => accessor.HttpContext?.User;

    public string? UserId =>
        Claim("sub") ?? Claim(ClaimTypes.NameIdentifier);

    public string? Email =>
        Claim("email") ?? Claim(ClaimTypes.Email);

    public string? Role =>
        Claim("role") ?? Claim(ClaimTypes.Role);

    public bool IsStaff =>
        Role is "Admin" or "Manager" or "Veterinarian" or "Receptionist";

    private string? Claim(string type) => User?
        .FindAll(type)
        .FirstOrDefault(claim => !string.IsNullOrWhiteSpace(claim.Value))?
        .Value;
}
