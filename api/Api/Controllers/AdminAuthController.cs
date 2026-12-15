using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Mail;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;
using Sorghum.Infrastructure;

namespace Sorghum.Api.Controllers;

[ApiController]
[Route("api/admin/auth")]
public sealed class AdminAuthController(
    SignInManager<AppUser> signInManager,
    UserManager<AppUser> users,
    IConfiguration configuration) : ControllerBase
{
    public sealed record LoginRequest(string Email, string Password);
    public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);
    public sealed record ForgotPasswordRequest(string Email);
    public sealed record ResetPasswordRequest(string Email, string Token, string NewPassword);

    [HttpGet("me")]
    [Authorize]
    public IActionResult Me() => Ok(new
    {
        name = User.Identity?.Name,
        roles = User.FindAll(ClaimTypes.Role).Select(x => x.Value).ToArray(),
        mustChangePassword = User.HasClaim("must_change_password", "true")
    });

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        var user = await users.FindByEmailAsync(request.Email);
        var signIn = user is null ? null : await signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
        if (user is null || signIn is null || !signIn.Succeeded)
        {
            return Unauthorized(new ProblemDetails { Title = "Sign-in failed", Detail = "Check your email and password, or contact your administrator." });
        }
        await users.ResetAccessFailedCountAsync(user);
        var roles = await users.GetRolesAsync(user);
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id),
            new(JwtRegisteredClaimNames.Email, user.Email ?? ""),
            new(ClaimTypes.Name, user.DisplayName),
            new("must_change_password", user.MustChangePassword ? "true" : "false")
        };
        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(configuration["Jwt:Secret"]!));
        var token = new JwtSecurityToken(configuration["Jwt:Issuer"], configuration["Jwt:Audience"], claims,
            expires: DateTime.UtcNow.AddMinutes(30), signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
        Response.Cookies.Append("sorghum_admin", new JwtSecurityTokenHandler().WriteToken(token), new CookieOptions
        {
            HttpOnly = true, Secure = !HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>().IsDevelopment(),
            SameSite = SameSiteMode.Strict, Path = "/api", MaxAge = TimeSpan.FromMinutes(30)
        });
        return Ok(new { user.DisplayName, roles, user.MustChangePassword });
    }

    [HttpPost("logout")]
    [Authorize]
    public IActionResult Logout()
    {
        Response.Cookies.Delete("sorghum_admin", new CookieOptions { Path = "/api", HttpOnly = true, Secure = !HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>().IsDevelopment(), SameSite = SameSiteMode.Strict });
        return NoContent();
    }

    [HttpPost("change-password")]
    [Authorize]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request)
    {
        var user = await users.GetUserAsync(User);
        if (user is null) return Unauthorized();
        var result = await users.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        if (!result.Succeeded) return BadRequest(new { errors = result.Errors.Select(x => x.Description) });
        user.MustChangePassword = false;
        var updated = await users.UpdateAsync(user);
        if (!updated.Succeeded) return BadRequest(new { errors = updated.Errors.Select(x => x.Description) });
        Response.Cookies.Delete("sorghum_admin", new CookieOptions { Path = "/api", HttpOnly = true, Secure = !HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>().IsDevelopment(), SameSite = SameSiteMode.Strict });
        return Ok(new { message = "Password updated. Please sign in again." });
    }

    [HttpPost("forgot-password")]
    [AllowAnonymous]
    [EnableRateLimiting("password-reset")]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordRequest request)
    {
        var user = await users.FindByEmailAsync(request.Email);
        var host = configuration["Smtp:Host"];
        var sender = configuration["Smtp:From"];
        var smtpUser = configuration["Smtp:Username"];
        var smtpPassword = configuration["Smtp:Password"];
        if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(sender) ||
            string.IsNullOrWhiteSpace(smtpUser) || string.IsNullOrWhiteSpace(smtpPassword))
            return Problem(statusCode: StatusCodes.Status503ServiceUnavailable, title: "Password reset is unavailable",
                detail: "Password reset email is not configured. Contact your administrator.");
        if (user is not null)
        {
            var token = await users.GeneratePasswordResetTokenAsync(user);
            var webOrigin = configuration["WebOrigin"] ?? "http://localhost:3000";
            var link = $"{webOrigin}/admin/reset-password?email={WebUtility.UrlEncode(user.Email)}&token={WebUtility.UrlEncode(token)}";
            using var client = new SmtpClient(host, int.TryParse(configuration["Smtp:Port"], out var port) ? port : 587)
            {
                EnableSsl = true,
                Credentials = new NetworkCredential(smtpUser, smtpPassword)
            };
            await client.SendMailAsync(new MailMessage(sender, user.Email!, "Reset your Sorghum admin password",
                $"Use this link to reset your password: {link}"));
        }
        return Ok(new { message = "If the account exists, password reset instructions will be sent." });
    }

    [HttpPost("reset-password")]
    [AllowAnonymous]
    public async Task<IActionResult> ResetPassword(ResetPasswordRequest request)
    {
        var user = await users.FindByEmailAsync(request.Email);
        if (user is null) return BadRequest(new { message = "The reset link is invalid or expired." });
        var result = await users.ResetPasswordAsync(user, request.Token, request.NewPassword);
        if (result.Succeeded)
        {
            user.MustChangePassword = false;
            var updated = await users.UpdateAsync(user);
            if (!updated.Succeeded)
                return Problem(statusCode: StatusCodes.Status500InternalServerError, title: "Password reset is incomplete",
                    detail: "The password was changed but account settings could not be updated. Contact your administrator.");
        }
        return result.Succeeded ? Ok(new { message = "Password reset. You can now sign in." }) :
            BadRequest(new { errors = result.Errors.Select(x => x.Description) });
    }
}
