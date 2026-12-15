using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sorghum.Domain;
using Sorghum.Infrastructure;

namespace Sorghum.Api.Controllers;

[ApiController]
[Route("api/admin/content")]
[Authorize(Roles = "SuperAdmin,ContentEditor")]
public sealed class AdminContentController(SorghumDbContext db) : ControllerBase
{
    public sealed record StatInput(string Label, string Value, int SortOrder);
    public sealed record HomeInput(string Headline, string Subheadline, string ImageUrl, string CallToAction, List<StatInput> Stats);

    [HttpGet("home")]
    public async Task<IActionResult> Home(CancellationToken ct) => Ok(new
    {
        hero = await db.HeroSections.AsNoTracking().OrderByDescending(x => x.UpdatedAt).FirstOrDefaultAsync(ct),
        stats = await db.KeyStats.AsNoTracking().OrderBy(x => x.SortOrder).Select(x => new StatInput(x.Label, x.Value, x.SortOrder)).ToListAsync(ct)
    });

    [HttpPut("home")]
    public async Task<IActionResult> SaveHome(HomeInput request, CancellationToken ct)
    {
        if (request.Stats.Count > 20 || request.Stats.Any(x => string.IsNullOrWhiteSpace(x.Label) || x.Label.Length > 100 || x.Value.Length > 100))
            return BadRequest(new { message = "Use up to 20 statistics with a label and a value under 100 characters." });
        var hero = await db.HeroSections.OrderByDescending(x => x.UpdatedAt).FirstOrDefaultAsync(ct);
        if (hero is null) { hero = new HeroSection(); db.HeroSections.Add(hero); }
        hero.Headline = request.Headline.Trim(); hero.Subheadline = request.Subheadline.Trim();
        hero.ImageUrl = request.ImageUrl.Trim(); hero.CallToAction = request.CallToAction.Trim(); hero.UpdatedBy = User.Identity?.Name;
        db.KeyStats.RemoveRange(await db.KeyStats.ToListAsync(ct));
        db.KeyStats.AddRange(request.Stats.Select(x => new KeyStat { Label = x.Label.Trim(), Value = x.Value.Trim(), SortOrder = x.SortOrder, CreatedBy = User.Identity?.Name }));
        await RecordChange("Home page", ct);
        return Ok(new { message = "Home page content saved." });
    }

    public sealed record TimelineInput(string Year, string Event, int SortOrder);
    public sealed record TeamInput(string Name, string Designation, string Bio, string PhotoUrl, int SortOrder);
    public sealed record AboutInput(string Story, List<TimelineInput> Timeline, List<TeamInput> Team);

    [HttpGet("about")]
    public async Task<IActionResult> About(CancellationToken ct) => Ok(new
    {
        story = await db.Companies.AsNoTracking().Select(x => x.Story).FirstOrDefaultAsync(ct) ?? "",
        timeline = await db.TimelineEvents.AsNoTracking().OrderBy(x => x.SortOrder).Select(x => new TimelineInput(x.Year, x.Event, x.SortOrder)).ToListAsync(ct),
        team = await db.TeamMembers.AsNoTracking().OrderBy(x => x.SortOrder).Select(x => new TeamInput(x.Name, x.Designation, x.Bio, x.PhotoUrl, x.SortOrder)).ToListAsync(ct)
    });

    [HttpPut("about")]
    public async Task<IActionResult> SaveAbout(AboutInput request, CancellationToken ct)
    {
        var company = await db.Companies.FirstOrDefaultAsync(ct);
        if (company is null) { company = new Company(); db.Companies.Add(company); }
        company.Story = request.Story.Trim(); company.UpdatedBy = User.Identity?.Name;
        db.TimelineEvents.RemoveRange(await db.TimelineEvents.ToListAsync(ct));
        db.TeamMembers.RemoveRange(await db.TeamMembers.ToListAsync(ct));
        db.TimelineEvents.AddRange(request.Timeline.Select(x => new TimelineEvent { Year = x.Year.Trim(), Event = x.Event.Trim(), SortOrder = x.SortOrder, CreatedBy = User.Identity?.Name }));
        db.TeamMembers.AddRange(request.Team.Select(x => new TeamMember { Name = x.Name.Trim(), Designation = x.Designation.Trim(), Bio = x.Bio.Trim(), PhotoUrl = x.PhotoUrl.Trim(), SortOrder = x.SortOrder, CreatedBy = User.Identity?.Name }));
        await RecordChange("About and leadership", ct);
        return Ok(new { message = "About and leadership content saved." });
    }

    public sealed record ValueInput(string Icon, string Title, string Description, int SortOrder);
    public sealed record VisionInput(string Vision, string Mission, List<ValueInput> Values);

    [HttpGet("vision")]
    public async Task<IActionResult> Vision(CancellationToken ct) => Ok(new
    {
        vision = await db.Visions.AsNoTracking().Select(x => x.Text).FirstOrDefaultAsync(ct) ?? "",
        mission = await db.Missions.AsNoTracking().Select(x => x.Text).FirstOrDefaultAsync(ct) ?? "",
        values = await db.CoreValues.AsNoTracking().OrderBy(x => x.SortOrder).Select(x => new ValueInput(x.Icon, x.Title, x.Description, x.SortOrder)).ToListAsync(ct)
    });

    [HttpPut("vision")]
    public async Task<IActionResult> SaveVision(VisionInput request, CancellationToken ct)
    {
        var vision = await db.Visions.FirstOrDefaultAsync(ct);
        if (vision is null) db.Visions.Add(new Vision { Text = request.Vision.Trim() }); else vision.Text = request.Vision.Trim();
        var mission = await db.Missions.FirstOrDefaultAsync(ct);
        if (mission is null) db.Missions.Add(new Mission { Text = request.Mission.Trim() }); else mission.Text = request.Mission.Trim();
        db.CoreValues.RemoveRange(await db.CoreValues.ToListAsync(ct));
        db.CoreValues.AddRange(request.Values.Select(x => new CoreValue { Icon = x.Icon.Trim(), Title = x.Title.Trim(), Description = x.Description.Trim(), SortOrder = x.SortOrder, CreatedBy = User.Identity?.Name }));
        await RecordChange("Vision and mission", ct);
        return Ok(new { message = "Vision, mission and values saved." });
    }

    public sealed record MediaInput(List<MediaItem> Certifications, List<MediaItem> Gallery);
    public sealed record MediaItem(string Name, string Caption, string ImageUrl, int SortOrder);

    [HttpGet("media")]
    public async Task<IActionResult> Media(CancellationToken ct) => Ok(new
    {
        certifications = await db.Certifications.AsNoTracking().OrderBy(x => x.SortOrder).Select(x => new MediaItem(x.Name, x.Caption, x.ImageUrl, x.SortOrder)).ToListAsync(ct),
        gallery = await db.GalleryImages.AsNoTracking().OrderBy(x => x.SortOrder).Select(x => new MediaItem("", x.Caption, x.ImageUrl, x.SortOrder)).ToListAsync(ct)
    });

    [HttpPut("media")]
    public async Task<IActionResult> SaveMedia(MediaInput request, CancellationToken ct)
    {
        db.Certifications.RemoveRange(await db.Certifications.ToListAsync(ct));
        db.GalleryImages.RemoveRange(await db.GalleryImages.ToListAsync(ct));
        db.Certifications.AddRange(request.Certifications.Select(x => new Certification { Name = x.Name.Trim(), Caption = x.Caption.Trim(), ImageUrl = x.ImageUrl.Trim(), SortOrder = x.SortOrder, CreatedBy = User.Identity?.Name }));
        db.GalleryImages.AddRange(request.Gallery.Select(x => new GalleryImage { Caption = x.Caption.Trim(), ImageUrl = x.ImageUrl.Trim(), SortOrder = x.SortOrder, CreatedBy = User.Identity?.Name }));
        await RecordChange("Certifications and gallery", ct);
        return Ok(new { message = "Certifications and gallery saved." });
    }

    private async Task RecordChange(string area, CancellationToken ct)
    {
        db.AuditLogs.Add(new AuditLog { UserName = User.Identity?.Name ?? "Admin", Action = "Updated", EntityName = "Website content", Details = area });
        await db.SaveChangesAsync(ct);
    }
}
