using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sorghum.Application;
using Sorghum.Domain;
using Sorghum.Infrastructure;

namespace Sorghum.Api.Controllers;

[ApiController]
[Route("api/public")]
public sealed class PublicController(SorghumDbContext db, IValidator<EnquiryRequest> validator) : ControllerBase
{
    [HttpGet("company")]
    [ResponseCache(Duration = 300, Location = ResponseCacheLocation.Any)]
    public async Task<IActionResult> Company(CancellationToken ct) =>
        Ok(await db.Companies.AsNoTracking().Select(x => new { x.Name, x.Tagline, x.LogoUrl, x.Address, x.Phone, x.WhatsAppNumber, x.Email, x.SocialLinks, x.BusinessHours, x.MapUrl }).FirstOrDefaultAsync(ct));

    [HttpGet("home")]
    [ResponseCache(Duration = 300, Location = ResponseCacheLocation.Any)]
    public async Task<IActionResult> Home(CancellationToken ct)
    {
        var hero = await db.HeroSections.AsNoTracking().OrderByDescending(x => x.UpdatedAt).FirstOrDefaultAsync(ct);
        var stats = await db.KeyStats.AsNoTracking().OrderBy(x => x.SortOrder).Select(x => new { x.Label, x.Value }).ToListAsync(ct);
        var products = await db.Products.AsNoTracking().Where(x => x.IsPublished && x.IsFeatured)
            .OrderBy(x => x.SortOrder).Take(6).Include(x => x.Category).Include(x => x.Images)
            .Select(x => new { x.Id, x.Name, x.Slug, x.Summary, Category = x.Category!.Name, Image = x.Images.OrderBy(i => i.SortOrder).Select(i => i.ImageUrl).FirstOrDefault() }).ToListAsync(ct);
        var introduction = await db.Companies.AsNoTracking().Select(x => x.Story).FirstOrDefaultAsync(ct);
        var heroContent = hero is null ? null : new { hero.Headline, hero.Subheadline, hero.ImageUrl, hero.CallToAction };
        return Ok(new { hero = heroContent, stats, featuredProducts = products, introduction });
    }

    [HttpGet("products")]
    [ResponseCache(Duration = 120, Location = ResponseCacheLocation.Any)]
    public async Task<IActionResult> Products([FromQuery] string? category, [FromQuery] string? search, [FromQuery] int page = 1, [FromQuery] int pageSize = 12, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 50);
        var query = db.Products.AsNoTracking().Where(x => x.IsPublished).Include(x => x.Category).Include(x => x.Images).AsQueryable();
        if (!string.IsNullOrWhiteSpace(category)) query = query.Where(x => x.Category!.Slug == category);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x => x.Name.Contains(term) || x.Summary.Contains(term) || x.Description.Contains(term));
        }
        var total = await query.CountAsync(ct);
        var items = await query.OrderBy(x => x.SortOrder).ThenBy(x => x.Name).Skip((page - 1) * pageSize).Take(pageSize)
            .Select(x => new { x.Id, x.Name, x.Slug, x.Summary, Category = x.Category!.Name, CategorySlug = x.Category!.Slug, Image = x.Images.OrderBy(i => i.SortOrder).Select(i => i.ImageUrl).FirstOrDefault() }).ToListAsync(ct);
        var categories = await db.ProductCategories.AsNoTracking().OrderBy(x => x.SortOrder).Select(x => new { x.Name, x.Slug }).ToListAsync(ct);
        return Ok(new { items, categories, total, page, pageSize });
    }

    [HttpGet("products/{slug}")]
    [ResponseCache(Duration = 120, Location = ResponseCacheLocation.Any)]
    public async Task<IActionResult> Product(string slug, CancellationToken ct)
    {
        var product = await db.Products.AsNoTracking().Where(x => x.IsPublished && x.Slug == slug).Include(x => x.Category)
            .Include(x => x.Images).Include(x => x.PackSizes).FirstOrDefaultAsync(ct);
        return product is null ? NotFound() : Ok(new
        {
            product.Id, product.Name, product.Slug, product.Summary, product.Description,
            Category = product.Category!.Name, CategorySlug = product.Category.Slug,
            product.CropSuitability, product.TargetIssues, product.ApplicationMethod, product.Dosage,
            product.SafetyPrecautions, product.SeoTitle, product.SeoDescription,
            images = product.Images.OrderBy(x => x.SortOrder).Select(x => new { x.ImageUrl, x.Caption }),
            packSizes = product.PackSizes.Select(x => new { x.Size })
        });
    }

    [HttpGet("about")]
    [ResponseCache(Duration = 300, Location = ResponseCacheLocation.Any)]
    public async Task<IActionResult> About(CancellationToken ct) => Ok(new
    {
        story = await db.Companies.AsNoTracking().Select(x => x.Story).FirstOrDefaultAsync(ct),
        timeline = await db.TimelineEvents.AsNoTracking().OrderBy(x => x.SortOrder).Select(x => new { x.Id, x.Year, x.Event }).ToListAsync(ct),
        team = await db.TeamMembers.AsNoTracking().OrderBy(x => x.SortOrder).Select(x => new { x.Id, x.Name, x.Designation, x.Bio, x.PhotoUrl }).ToListAsync(ct),
        certifications = await db.Certifications.AsNoTracking().OrderBy(x => x.SortOrder).Select(x => new { x.Id, x.Name, x.Caption, x.ImageUrl }).ToListAsync(ct),
        gallery = await db.GalleryImages.AsNoTracking().OrderBy(x => x.SortOrder).Select(x => new { x.Id, x.Caption, x.ImageUrl }).ToListAsync(ct)
    });

    [HttpGet("vision")]
    [ResponseCache(Duration = 300, Location = ResponseCacheLocation.Any)]
    public async Task<IActionResult> Vision(CancellationToken ct) => Ok(new
    {
        vision = await db.Visions.AsNoTracking().Select(x => x.Text).FirstOrDefaultAsync(ct),
        mission = await db.Missions.AsNoTracking().Select(x => x.Text).FirstOrDefaultAsync(ct),
        values = await db.CoreValues.AsNoTracking().OrderBy(x => x.SortOrder).Select(x => new { x.Id, x.Icon, x.Title, x.Description }).ToListAsync(ct)
    });

    [HttpPost("enquiries")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateEnquiry(EnquiryRequest request, CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(request.Website))
            return Accepted(new { message = "Thank you. Your enquiry has been received." });

        var result = await validator.ValidateAsync(request, ct);
        if (!result.IsValid) return BadRequest(new ValidationProblemDetails(result.ToDictionary()));
        if (request.ProductId.HasValue && !await db.Products.AnyAsync(x => x.Id == request.ProductId && x.IsPublished, ct))
            return BadRequest(new ValidationProblemDetails(new Dictionary<string, string[]> { ["productId"] = ["Select an available product."] }));

        var enquiry = new Enquiry
        {
            Name = request.Name.Trim(), CompanyOrFarm = request.CompanyOrFarm.Trim(), Phone = request.Phone.Trim(),
            Email = request.Email?.Trim() ?? "", City = request.City.Trim(), State = request.State.Trim(),
            ProductId = request.ProductId, QuantityRequired = request.QuantityRequired.Trim(), Message = request.Message.Trim()
        };
        db.Enquiries.Add(enquiry);
        await db.SaveChangesAsync(ct);
        return StatusCode(StatusCodes.Status201Created, new { enquiry.Id, enquiry.Status, enquiry.CreatedAt });
    }
}
