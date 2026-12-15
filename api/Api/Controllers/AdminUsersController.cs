using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sorghum.Infrastructure;

namespace Sorghum.Api.Controllers;

[ApiController]
[Route("api/admin/users")]
[Authorize(Roles = "SuperAdmin")]
public sealed class AdminUsersController(UserManager<AppUser> users, SorghumDbContext db) : ControllerBase
{
    private static readonly string[] AvailableRoles = ["SuperAdmin", "ContentEditor", "Sales"];
    public sealed record UserInput(string Email, string DisplayName, string[] Roles, string? TemporaryPassword = null);

    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct)
    {
        var result = new List<object>();
        foreach (var user in await users.Users.AsNoTracking().OrderBy(x => x.Email).ToListAsync(ct))
            result.Add(new { user.Id, user.Email, user.DisplayName, Roles = await users.GetRolesAsync(user), user.LockoutEnd });
        return Ok(new { availableRoles = AvailableRoles, users = result });
    }

    [HttpPost]
    public async Task<IActionResult> Create(UserInput request)
    {
        if (request.Roles.Length == 0 || request.Roles.Except(AvailableRoles).Any())
            return BadRequest(new { message = "Choose one or more valid roles." });
        var user = new AppUser { UserName = request.Email.Trim(), Email = request.Email.Trim(), DisplayName = request.DisplayName.Trim(), EmailConfirmed = true, MustChangePassword = true };
        var result = await users.CreateAsync(user, request.TemporaryPassword ?? "");
        if (!result.Succeeded) return BadRequest(new { errors = result.Errors.Select(x => x.Description) });
        var roleResult = await users.AddToRolesAsync(user, request.Roles);
        if (!roleResult.Succeeded) return BadRequest(new { errors = roleResult.Errors.Select(x => x.Description) });
        db.AuditLogs.Add(new Sorghum.Domain.AuditLog { UserName = User.Identity?.Name ?? "Admin", Action = "Created", EntityName = "User", EntityId = user.Id, Details = user.Email ?? "" });
        await db.SaveChangesAsync();
        return Created($"/api/admin/users/{user.Id}", new { user.Id, user.Email, user.DisplayName, request.Roles, user.MustChangePassword });
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(string id, UserInput request)
    {
        if (request.Roles.Length == 0 || request.Roles.Except(AvailableRoles).Any())
            return BadRequest(new { message = "Choose one or more valid roles." });
        var user = await users.FindByIdAsync(id);
        if (user is null) return NotFound();
        if (user.Id == users.GetUserId(User) && !request.Roles.Contains("SuperAdmin"))
            return BadRequest(new { message = "You cannot remove your own Super Admin role." });
        var currentRoles = await users.GetRolesAsync(user);
        if (currentRoles.Contains("SuperAdmin") && !request.Roles.Contains("SuperAdmin") &&
            await users.GetUsersInRoleAsync("SuperAdmin") is { Count: <= 1 })
            return BadRequest(new { message = "At least one Super Admin account must remain." });
        user.Email = request.Email.Trim(); user.UserName = request.Email.Trim(); user.DisplayName = request.DisplayName.Trim();
        var updated = await users.UpdateAsync(user);
        if (!updated.Succeeded) return BadRequest(new { errors = updated.Errors.Select(x => x.Description) });
        var removed = await users.RemoveFromRolesAsync(user, currentRoles);
        if (!removed.Succeeded) return BadRequest(new { errors = removed.Errors.Select(x => x.Description) });
        var added = await users.AddToRolesAsync(user, request.Roles);
        if (!added.Succeeded) return BadRequest(new { errors = added.Errors.Select(x => x.Description) });
        db.AuditLogs.Add(new Sorghum.Domain.AuditLog { UserName = User.Identity?.Name ?? "Admin", Action = "Updated", EntityName = "User", EntityId = user.Id, Details = user.Email ?? "" });
        await db.SaveChangesAsync();
        return Ok(new { message = "User account updated." });
    }
}
