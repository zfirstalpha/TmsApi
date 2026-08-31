using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using TmsApi.Application.Interfaces;
using Microsoft.AspNetCore.Http;
namespace TmsApi.Infrastructure.Services;

public class CurrentUserService(IHttpContextAccessor httpContextAccessor) : ICurrentUserService
{
    public string? UserId => 
        httpContextAccessor.HttpContext?.User?.FindFirstValue(ClaimTypes.NameIdentifier);

    public string? UserEmail => 
        httpContextAccessor.HttpContext?.User?.FindFirstValue(ClaimTypes.Email);

    public bool IsAdmin => 
        httpContextAccessor.HttpContext?.User?.IsInRole("Admin") ?? false;

    public bool IsInstructor => 
        httpContextAccessor.HttpContext?.User?.IsInRole("Instructor") ?? false;
}