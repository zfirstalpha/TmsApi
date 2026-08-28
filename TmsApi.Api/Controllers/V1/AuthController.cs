using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using TmsApi.Infrastructure.Identity;
using TmsApi.Application.DTOs;
using TmsApi.Domain.Entities;
using TmsApi.Infrastructure.Services;
using TmsApi.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
namespace TmsApi.Api.Controllers.V1;

[ApiController]
[Route("api/v{version:apiVersion}/auth")]
public class AuthController(
    UserManager<TmsUser> userManager,
    RoleManager<IdentityRole> roleManager,
    TmsDbContext context,
    TokenService tokenService) : ControllerBase
{
    
//registration
    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequestDto request)
    {
        var existingUser = await userManager.FindByEmailAsync(request.Email);
        if (existingUser != null)
        {
            // Prevent account enumeration by returning a generic success message [4]
            return Ok(new { message = "Registration request received." });
        }

        var user = new TmsUser
        {
            UserName = request.Email,
            Email = request.Email,
            FirstName = request.FirstName,
            LastName = request.LastName
        };

        var result = await userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded)
        {
            var errors = result.Errors.Select(e => e.Description);
            return BadRequest(new { errors });
        }

        // Ensure requested role exists in database [5]
        if (!await roleManager.RoleExistsAsync(request.Role))
        {
            await roleManager.CreateAsync(new IdentityRole(request.Role));
        }

        await userManager.AddToRoleAsync(user, request.Role);
        return Ok(new { message = "Registration successful." });
    }

    
//login
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequestDto request,
    [FromServices] IWebHostEnvironment env)
    {
        var user = await userManager.FindByEmailAsync(request.Email);
        if (user == null)
        {
            return Unauthorized(new { detail = "Invalid credentials." });
        }

        // Check if account is locked due to brute-force attempts [5]
        if (await userManager.IsLockedOutAsync(user))
        {
            return StatusCode(StatusCodes.Status423Locked, new 
            { 
                detail = "Account locked due to multiple failed login attempts. Try again in 15 minutes." 
            });
        }

        var validPassword = await userManager.CheckPasswordAsync(user, request.Password);
        if (!validPassword)
        {
            // Increment failed attempt counter [5]
            await userManager.AccessFailedAsync(user);
            return Unauthorized(new { detail = "Invalid credentials." });
        }

        // Reset failed attempt counter on successful login [6]
        await userManager.ResetAccessFailedCountAsync(user);

        // return Ok(new
        // {
        //     userId = user.Id,
        //     email = user.Email,
        //     firstName = user.FirstName,
        //     lastName = user.LastName
        // });

        // Generate JWT Access Token (15 minutes) [5]

        var roles = await userManager.GetRolesAsync(user);
        var accessToken = tokenService.GenerateJwt(user,roles);

        // Issue Initial Refresh Token (7 days) [5]
        var refreshToken = new RefreshToken
        {
            Token = Guid.NewGuid().ToString("N"),
            UserId = user.Id,
            ExpiresAt = DateTime.UtcNow.AddDays(7),
            IsUsed = false,
            IsRevoked = false
        };

        context.RefreshTokens.Add(refreshToken);
        await context.SaveChangesAsync();


Response.Cookies.Append("tms_auth", accessToken, new CookieOptions
    {
        HttpOnly = true,
        Secure = !env.IsDevelopment(), // false in local HTTP dev so browser accepts it
        SameSite = SameSiteMode.Strict,
        Expires = DateTimeOffset.UtcNow.AddDays(7)
    });


        return Ok(new
        {
            accessToken,
            refreshToken = refreshToken.Token
        });
    }


//refresh 
         [HttpPost("refresh")]
    public async Task<IActionResult> Refresh([FromBody] RefreshRequest request)
    {
        var storedToken = await context.RefreshTokens
            .FirstOrDefaultAsync(rt => rt.Token == request.RefreshToken);

        if (storedToken == null)
        {
            return Unauthorized(new { detail = "Invalid refresh token." });
        }

        // THEFT DETECTION: If an ALREADY-USED token is submitted, revoke ALL tokens for this user! [6]
        if (storedToken.IsUsed)
        {
            var userTokens = await context.RefreshTokens
                .Where(rt => rt.UserId == storedToken.UserId)
                .ToListAsync();

            foreach (var t in userTokens)
            {
                t.IsRevoked = true;
            }

            await context.SaveChangesAsync();
            return Unauthorized(new { detail = "Token theft detected. All user sessions revoked." });
        }

        if (storedToken.IsRevoked || storedToken.ExpiresAt < DateTime.UtcNow)
        {
            return Unauthorized(new { detail = "Refresh token expired or revoked." });
        }

        // Mark current token as used (single-use rotation rule) [6]
        storedToken.IsUsed = true;

        // Issue brand-new Refresh Token pair [6]
        var newRefreshToken = new RefreshToken
        {
            Token = Guid.NewGuid().ToString("N"),
            UserId = storedToken.UserId,
            ExpiresAt = DateTime.UtcNow.AddDays(7),
            IsUsed = false,
            IsRevoked = false
        };

        context.RefreshTokens.Add(newRefreshToken);
        await context.SaveChangesAsync();

        var user = await userManager.FindByIdAsync(storedToken.UserId);
        var roles = await userManager.GetRolesAsync(user!);
        var newAccessToken = tokenService.GenerateJwt(user!, roles);

        return Ok(new
        {
            accessToken = newAccessToken,
            refreshToken = newRefreshToken.Token
        });
    }


//me        

    // GET /api/v1/auth/me
    [HttpGet("me")]
    [Authorize] // Requires a valid JWT Bearer token in the Authorization header
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [EndpointSummary("Get current authenticated user profile")]
    public async Task<IActionResult> GetCurrentUser()
    {
        // Extract User ID safely from JWT claims
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized(new { detail = "Invalid or missing token claims." });
        }

        var user = await userManager.FindByIdAsync(userId);
        if (user == null)
        {
            return NotFound(new { detail = "User profile not found." });
        }

        var roles = await userManager.GetRolesAsync(user);
        var primaryRole = roles.FirstOrDefault() ?? "Student";
        return Ok(new
        {
            userId = user.Id,
            email = user.Email,
            firstName = user.FirstName,
            lastName = user.LastName,
            department = user.Department,
            role = primaryRole,
            roles = roles
        });
    }

    [HttpPost("logout")]
public IActionResult Logout()
{
    // Expire and remove the HttpOnly authentication and XSRF cookies
    Response.Cookies.Delete("tms_auth");
    Response.Cookies.Delete("XSRF-TOKEN");

    return Ok(new { message = "Logged out successfully." });
}
}