namespace TmsApi.Application.Interfaces;

public interface ICurrentUserService
{
    string? UserId { get; }
    string? UserEmail { get; }
    bool IsAdmin { get; }
    bool IsInstructor { get; }
}