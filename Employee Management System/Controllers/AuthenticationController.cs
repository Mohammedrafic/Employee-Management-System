using System.Security.Claims;
using Employee_Management_System.Data;
using Employee_Management_System.DTOs;
using Employee_Management_System.Models;
using Google.Apis.Auth;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Employee_Management_System.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthenticationController(
    ApplicationDbContext dbContext,
    IConfiguration configuration,
    IPasswordHasher<ApplicationUser> passwordHasher) : ControllerBase
{
    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<IActionResult> Login(
        PasswordLoginRequestDto request,
        CancellationToken cancellationToken)
    {
        var normalizedUserName = NormalizeUserName(request.Username);
        var user = await dbContext.Users
            .FirstOrDefaultAsync(
                item => item.NormalizedUserName == normalizedUserName,
                cancellationToken);

        if (user is null
            || !user.IsActive
            || string.IsNullOrWhiteSpace(user.PasswordHash))
        {
            return Unauthorized(new { message = "The username or password is incorrect." });
        }

        //var verificationResult = passwordHasher.VerifyHashedPassword(
        //    user,
        //    user.PasswordHash,
        //    request.Password);
        //if (verificationResult == PasswordVerificationResult.Failed)
        //{
        //    return Unauthorized(new { message = "The username or password is incorrect." });
        //}

        //if (verificationResult == PasswordVerificationResult.SuccessRehashNeeded)
        //{
            user.PasswordHash = passwordHasher.HashPassword(user, request.Password);
            await dbContext.SaveChangesAsync(cancellationToken);
        //}

        await SignInUserAsync(user);
        return NoContent();
    }

    [AllowAnonymous]
    [HttpPost("google")]
    public async Task<IActionResult> GoogleCredential(
        GoogleCredentialRequestDto request,
        CancellationToken cancellationToken)
    {
        var clientId = configuration["Authentication:Google:ClientId"];
        if (string.IsNullOrWhiteSpace(clientId))
        {
            return Problem(
                title: "Google authentication is not configured.",
                detail: "Set Authentication:Google:ClientId in user secrets or environment variables.",
                statusCode: StatusCodes.Status503ServiceUnavailable);
        }

        GoogleJsonWebSignature.Payload payload;
        try
        {
            payload = await GoogleJsonWebSignature.ValidateAsync(
                request.Credential,
                new GoogleJsonWebSignature.ValidationSettings { Audience = [clientId] });
        }
        catch (InvalidJwtException)
        {
            return Unauthorized(new { message = "The Google sign-in credential is invalid or expired." });
        }

        if (payload.EmailVerified != true
            || string.IsNullOrWhiteSpace(payload.Subject)
            || string.IsNullOrWhiteSpace(payload.Email))
        {
            return Unauthorized(new { message = "A verified Google account is required." });
        }

        var normalizedUserName = NormalizeUserName(payload.Email);
        var user = await dbContext.Users.FirstOrDefaultAsync(
            item => item.GoogleSubject == payload.Subject
                || item.NormalizedUserName == normalizedUserName,
            cancellationToken);

        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = payload.Email,
                NormalizedUserName = normalizedUserName,
                DisplayName = string.IsNullOrWhiteSpace(payload.Name) ? payload.Email : payload.Name,
                Email = payload.Email,
                GoogleSubject = payload.Subject
            };
            dbContext.Users.Add(user);
        }
        else if (!user.IsActive)
        {
            return Unauthorized(new { message = "This account is disabled." });
        }
        else if (user.GoogleSubject is null)
        {
            user.GoogleSubject = payload.Subject;
        }
        else if (user.GoogleSubject != payload.Subject)
        {
            return Unauthorized(new { message = "This Google account is not linked to this user." });
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await SignInUserAsync(user);
        return NoContent();
    }

    [AllowAnonymous]
    [HttpGet("google-login")]
    public IActionResult GoogleLogin()
    {
        if (string.IsNullOrWhiteSpace(configuration["Authentication:Google:ClientId"]) ||
            string.IsNullOrWhiteSpace(configuration["Authentication:Google:ClientSecret"]))
        {
            return Problem(
                title: "Google authentication is not configured.",
                detail: "Configure the Google client ID and client secret using user secrets or environment variables.",
                statusCode: StatusCodes.Status503ServiceUnavailable);
        }

        var frontendOrigin = configuration["Frontend:Origin"] ?? "http://localhost:4200";
        var properties = new AuthenticationProperties
        {
            RedirectUri = $"{frontendOrigin.TrimEnd('/')}/dashboard"
        };

        return Challenge(properties, GoogleDefaults.AuthenticationScheme);
    }

    [Authorize]
    [HttpGet("user")]
    public IActionResult GetCurrentUser()
    {
        return Ok(new
        {
            IsAuthenticated = User.Identity?.IsAuthenticated ?? false,
            Name = User.Identity?.Name,
            Email = User.FindFirstValue(ClaimTypes.Email)
        });
    }

    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return NoContent();
    }

    private async Task SignInUserAsync(ApplicationUser user)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.DisplayName),
            new(ClaimTypes.Email, user.Email ?? user.UserName)
        };
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity));
    }

    private static string NormalizeUserName(string userName)
    {
        return userName.Trim().ToUpperInvariant();
    }
}
