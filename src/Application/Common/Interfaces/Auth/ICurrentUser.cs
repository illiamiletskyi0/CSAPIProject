namespace Application.Common.Interfaces.Auth;

public interface ICurrentUser
{
    string? UserId { get; }
    string? Email { get; }
    string? Role { get; }
    bool IsStaff { get; }
    bool IsManagementStaff { get; }
    bool IsVeterinarian { get; }
}
