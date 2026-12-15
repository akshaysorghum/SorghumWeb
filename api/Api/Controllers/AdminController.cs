using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sorghum.Domain;
using Sorghum.Infrastructure;

namespace Sorghum.Api.Controllers;

[ApiController]
[Route("api/admin")]
[Authorize]
public sealed class AdminController(SorghumDbContext db) : ControllerBase
{
    private bool NeedsPasswordChange => User.HasClaim("must_change_password", "true");

    [HttpGet("dashboard")]
    [Authorize(Roles = "SuperAdmin,ContentEditor,Sales")]
    public async Task<IActionResult> Dashboard(CancellationToken ct)
    {
        if (NeedsPasswordChange) return Forbid();
        var week = DateTime.UtcNow.Date.AddDays(-6);
        return Ok(new
        {
            newEnquiries = await db.Enquiries.CountAsync(x => x.Status == "New", ct),
            thisWeek = await db.Enquiries.CountAsync(x => x.CreatedAt >= week, ct),
            products = await db.Products.CountAsync(ct),
            latest = await db.Enquiries.AsNoTracking().OrderByDescending(x => x.CreatedAt).Take(5)
                .Select(x => new { x.Id, x.Name, x.CompanyOrFarm, x.Phone, x.Status, x.CreatedAt }).ToListAsync(ct)
        });
    }

    [HttpGet("enquiries")]
    [Authorize(Roles = "SuperAdmin,Sales")]
    public async Task<IActionResult> Enquiries([FromQuery] string? search, [FromQuery] string? status,
        [FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] string? sort = "newest",
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
    {
        if (NeedsPasswordChange) return Forbid();
        page = Math.Max(1, page); pageSize = Math.Clamp(pageSize, 1, 100);
        var query = db.Enquiries.AsNoTracking().Include(x => x.Product).AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x => x.Name.Contains(term) || x.CompanyOrFarm.Contains(term) || x.Phone.Contains(term) || x.City.Contains(term));
        }
        if (!string.IsNullOrWhiteSpace(status)) query = query.Where(x => x.Status == status);
        if (from.HasValue) query = query.Where(x => x.CreatedAt >= from.Value);
        if (to.HasValue) query = query.Where(x => x.CreatedAt < to.Value.Date.AddDays(1));
        var total = await query.CountAsync(ct);
        query = sort == "oldest" ? query.OrderBy(x => x.CreatedAt) : query.OrderByDescending(x => x.CreatedAt);
        var rows = await query.Skip((page - 1) * pageSize).Take(pageSize)
            .Select(x => new { x.Id, x.Name, x.CompanyOrFarm, x.Phone, x.Email, x.City, x.State, Product = x.Product!.Name, x.QuantityRequired, x.Status, x.CreatedAt })
            .ToListAsync(ct);
        return Ok(new { items = rows, total, page, pageSize });
    }

    [HttpGet("enquiries/{id:guid}")]
    [Authorize(Roles = "SuperAdmin,Sales")]
    public async Task<IActionResult> Enquiry(Guid id, CancellationToken ct)
    {
        if (NeedsPasswordChange) return Forbid();
        var item = await db.Enquiries.AsNoTracking().Include(x => x.Product).Include(x => x.Notes)
            .FirstOrDefaultAsync(x => x.Id == id, ct);
        if (item is null) return NotFound();
        var history = await db.EnquiryStatusHistories.AsNoTracking().Where(x => x.EnquiryId == id)
            .OrderByDescending(x => x.CreatedAt).ToListAsync(ct);
        return Ok(new { item.Id, item.Name, item.CompanyOrFarm, item.Phone, item.Email, item.City, item.State,
            Product = item.Product?.Name, item.QuantityRequired, item.Message, item.Status, item.CreatedAt,
            notes = item.Notes.OrderByDescending(x => x.CreatedAt), history });
    }

    public sealed record StatusRequest(string Status);
    [HttpPut("enquiries/{id:guid}/status")]
    [Authorize(Roles = "SuperAdmin,Sales")]
    public async Task<IActionResult> SetStatus(Guid id, StatusRequest request, CancellationToken ct)
    {
        if (NeedsPasswordChange) return Forbid();
        if (!new[] { "New", "Contacted", "Converted", "Closed" }.Contains(request.Status))
            return BadRequest(new { message = "Choose a valid enquiry status." });
        var item = await db.Enquiries.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (item is null) return NotFound();
        var previous = item.Status;
        item.Status = request.Status;
        item.UpdatedBy = User.Identity?.Name;
        db.EnquiryStatusHistories.Add(new EnquiryStatusHistory { EnquiryId = item.Id, OldStatus = previous, NewStatus = item.Status, ChangedByName = User.Identity?.Name ?? "Admin" });
        db.AuditLogs.Add(new AuditLog { UserName = User.Identity?.Name ?? "Admin", Action = "Status changed", EntityName = "Enquiry", EntityId = id.ToString(), Details = $"{previous} -> {item.Status}" });
        await db.SaveChangesAsync(ct);
        return Ok(new { item.Id, item.Status, item.UpdatedAt });
    }

    public sealed record NoteRequest(string Note);
    [HttpPost("enquiries/{id:guid}/notes")]
    [Authorize(Roles = "SuperAdmin,Sales")]
    public async Task<IActionResult> AddNote(Guid id, NoteRequest request, CancellationToken ct)
    {
        if (NeedsPasswordChange) return Forbid();
        if (string.IsNullOrWhiteSpace(request.Note) || request.Note.Length > 3000) return BadRequest(new { message = "Enter a note of 1–3000 characters." });
        if (!await db.Enquiries.AnyAsync(x => x.Id == id, ct)) return NotFound();
        db.EnquiryNotes.Add(new EnquiryNote { EnquiryId = id, Note = request.Note.Trim(), CreatedBy = User.Identity?.Name });
        db.AuditLogs.Add(new AuditLog { UserName = User.Identity?.Name ?? "Admin", Action = "Added note", EntityName = "Enquiry", EntityId = id.ToString(), Details = "Internal note added" });
        await db.SaveChangesAsync(ct);
        return Ok(new { message = "Note saved." });
    }

    [HttpGet("enquiries/export.csv")]
    [Authorize(Roles = "SuperAdmin,Sales")]
    public async Task<IActionResult> ExportEnquiries([FromQuery] string? search, [FromQuery] string? status,
        [FromQuery] DateTime? from, [FromQuery] DateTime? to, CancellationToken ct)
    {
        if (NeedsPasswordChange) return Forbid();
        var query = db.Enquiries.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x => x.Name.Contains(term) || x.CompanyOrFarm.Contains(term) || x.Phone.Contains(term) || x.City.Contains(term));
        }
        if (!string.IsNullOrWhiteSpace(status)) query = query.Where(x => x.Status == status);
        if (from.HasValue) query = query.Where(x => x.CreatedAt >= from.Value);
        if (to.HasValue) query = query.Where(x => x.CreatedAt < to.Value.Date.AddDays(1));
        var data = await query.OrderByDescending(x => x.CreatedAt).Select(x => new { x.Name, x.CompanyOrFarm, x.Phone, x.Email, x.City, x.State, x.QuantityRequired, x.Status, x.Message, x.CreatedAt }).ToListAsync(ct);
        var csv = new StringBuilder("Name,Company or farm,Phone,Email,City,State,Quantity,Status,Message,Created at\r\n");
        foreach (var row in data)
        {
            var values = new[] { row.Name, row.CompanyOrFarm, row.Phone, row.Email, row.City, row.State, row.QuantityRequired, row.Status, row.Message, row.CreatedAt.ToString("O") };
            csv.AppendLine(string.Join(",", values.Select(Csv)));
        }
        return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv.ToString())).ToArray(), "text/csv", "enquiries.csv");
    }

    [HttpGet("company")]
    [Authorize(Roles = "SuperAdmin,ContentEditor")]
    public async Task<IActionResult> GetCompany(CancellationToken ct)
    {
        var company = await db.Companies.AsNoTracking().FirstOrDefaultAsync(ct);
        if (company is null) return Ok(null);
        return Ok(new { company.Id, company.Name, company.Tagline, company.LogoUrl, company.Address, company.Phone,
            company.WhatsAppNumber, company.Email, company.SocialLinks, company.BusinessHours, company.MapUrl, company.Story,
            Vision = await db.Visions.AsNoTracking().Select(x => x.Text).FirstOrDefaultAsync(ct),
            Mission = await db.Missions.AsNoTracking().Select(x => x.Text).FirstOrDefaultAsync(ct) });
    }

    public sealed record CompanyRequest(string Name, string Tagline, string LogoUrl, string Address, string Phone,
        string WhatsAppNumber, string Email, string SocialLinks, string BusinessHours, string MapUrl, string Story,
        string Vision, string Mission);

    [HttpPut("company")]
    [Authorize(Roles = "SuperAdmin,ContentEditor")]
    public async Task<IActionResult> SaveCompany(CompanyRequest request, CancellationToken ct)
    {
        if (NeedsPasswordChange) return Forbid();
        var company = await db.Companies.FirstOrDefaultAsync(ct);
        if (company is null) { company = new Company(); db.Companies.Add(company); }
        company.Name = request.Name.Trim(); company.Tagline = request.Tagline.Trim(); company.LogoUrl = request.LogoUrl.Trim();
        company.Address = request.Address.Trim(); company.Phone = request.Phone.Trim(); company.WhatsAppNumber = request.WhatsAppNumber.Trim();
        company.Email = request.Email.Trim(); company.SocialLinks = request.SocialLinks.Trim(); company.BusinessHours = request.BusinessHours.Trim();
        company.MapUrl = request.MapUrl.Trim(); company.Story = request.Story.Trim(); company.UpdatedBy = User.Identity?.Name;
        var vision = await db.Visions.FirstOrDefaultAsync(ct);
        if (vision is null) db.Visions.Add(new Vision { Text = request.Vision.Trim() });
        else vision.Text = request.Vision.Trim();
        var mission = await db.Missions.FirstOrDefaultAsync(ct);
        if (mission is null) db.Missions.Add(new Mission { Text = request.Mission.Trim() });
        else mission.Text = request.Mission.Trim();
        db.AuditLogs.Add(new AuditLog { UserName = User.Identity?.Name ?? "Admin", Action = "Updated", EntityName = "Company", EntityId = company.Id.ToString(), Details = "Company profile changed" });
        await db.SaveChangesAsync(ct);
        return Ok(new { message = "Company profile saved." });
    }

    public sealed record ProductRequest(string Name, string Slug, string Summary, string Description, Guid CategoryId,
        string CropSuitability, string TargetIssues, string ApplicationMethod, string Dosage, string SafetyPrecautions,
        string SeoTitle, string SeoDescription, bool IsFeatured, bool IsPublished, int SortOrder,
        string[]? Images = null, string[]? PackSizes = null);

    [HttpPost("products")]
    [Authorize(Roles = "SuperAdmin,ContentEditor")]
    public async Task<IActionResult> CreateProduct(ProductRequest request, CancellationToken ct)
    {
        if (NeedsPasswordChange) return Forbid();
        var slug = Slugify(request.Slug.Length == 0 ? request.Name : request.Slug);
        if (await db.Products.IgnoreQueryFilters().AnyAsync(x => x.Slug == slug, ct)) return Conflict(new { message = "A product with this web address already exists." });
        if (!await db.ProductCategories.AnyAsync(x => x.Id == request.CategoryId, ct)) return BadRequest(new { message = "Choose an existing category." });
        var product = MapProduct(request, slug);
        product.CreatedBy = User.Identity?.Name;
        db.Products.Add(product);
        await db.SaveChangesAsync(ct);
        await Log("Created", "Product", product.Id, product.Name, ct);
        return Created($"/api/admin/products/{product.Id}", new { product.Id, product.Slug });
    }

    [HttpPut("products/{id:guid}")]
    [Authorize(Roles = "SuperAdmin,ContentEditor")]
    public async Task<IActionResult> UpdateProduct(Guid id, ProductRequest request, CancellationToken ct)
    {
        if (NeedsPasswordChange) return Forbid();
        var product = await db.Products.Include(x => x.Images).Include(x => x.PackSizes).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (product is null) return NotFound();
        if (!await db.ProductCategories.AnyAsync(x => x.Id == request.CategoryId, ct))
            return BadRequest(new { message = "Choose an existing category." });
        var slug = Slugify(request.Slug.Length == 0 ? request.Name : request.Slug);
        if (await db.Products.IgnoreQueryFilters().AnyAsync(x => x.Id != id && x.Slug == slug, ct)) return Conflict(new { message = "A product with this web address already exists." });
        CopyProduct(product, request, slug);
        product.UpdatedBy = User.Identity?.Name;
        await db.SaveChangesAsync(ct);
        await Log("Updated", "Product", id, product.Name, ct);
        return Ok(new { message = "Product saved." });
    }

    [HttpGet("products")]
    [Authorize(Roles = "SuperAdmin,ContentEditor")]
    public async Task<IActionResult> Products(CancellationToken ct) =>
        Ok(await db.Products.AsNoTracking().Include(x => x.Category).Include(x => x.Images).OrderBy(x => x.SortOrder).ToListAsync(ct));

    [HttpDelete("products/{id:guid}")]
    [Authorize(Roles = "SuperAdmin,ContentEditor")]
    public async Task<IActionResult> DeleteProduct(Guid id, CancellationToken ct)
    {
        if (NeedsPasswordChange) return Forbid();
        var product = await db.Products.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (product is null) return NotFound();
        product.IsDeleted = true; product.DeletedAt = DateTime.UtcNow; product.UpdatedBy = User.Identity?.Name;
        await db.SaveChangesAsync(ct);
        await Log("Soft deleted", "Product", id, product.Name, ct);
        return NoContent();
    }

    [HttpDelete("enquiries/{id:guid}")]
    [Authorize(Roles = "SuperAdmin")]
    public async Task<IActionResult> DeleteEnquiry(Guid id, CancellationToken ct)
    {
        var enquiry = await db.Enquiries.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (enquiry is null) return NotFound();
        enquiry.IsDeleted = true;
        enquiry.DeletedAt = DateTime.UtcNow;
        enquiry.UpdatedBy = User.Identity?.Name;
        db.AuditLogs.Add(new AuditLog { UserName = User.Identity?.Name ?? "Admin", Action = "Soft deleted", EntityName = "Enquiry", EntityId = id.ToString(), Details = "Enquiry archived" });
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpPost("categories")]
    [Authorize(Roles = "SuperAdmin,ContentEditor")]
    public async Task<IActionResult> CreateCategory(CategoryRequest request, CancellationToken ct)
    {
        if (NeedsPasswordChange) return Forbid();
        var slug = Slugify(request.Slug.Length == 0 ? request.Name : request.Slug);
        if (await db.ProductCategories.AnyAsync(x => x.Slug == slug, ct))
            return Conflict(new { message = "A category with this web address already exists." });
        var category = new ProductCategory { Name = request.Name.Trim(), Slug = slug, SortOrder = request.SortOrder };
        category.CreatedBy = User.Identity?.Name;
        db.ProductCategories.Add(category);
        await db.SaveChangesAsync(ct);
        await Log("Created", "Product category", category.Id, category.Name, ct);
        return Created($"/api/admin/categories/{category.Id}", new { category.Id, category.Name, category.Slug });
    }

    [HttpPut("categories/{id:guid}")]
    [Authorize(Roles = "SuperAdmin,ContentEditor")]
    public async Task<IActionResult> UpdateCategory(Guid id, CategoryRequest request, CancellationToken ct)
    {
        if (NeedsPasswordChange) return Forbid();
        var category = await db.ProductCategories.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (category is null) return NotFound();
        var slug = Slugify(request.Slug.Length == 0 ? request.Name : request.Slug);
        if (await db.ProductCategories.AnyAsync(x => x.Id != id && x.Slug == slug, ct))
            return Conflict(new { message = "A category with this web address already exists." });
        category.Name = request.Name.Trim(); category.Slug = slug; category.SortOrder = request.SortOrder;
        category.UpdatedBy = User.Identity?.Name;
        await db.SaveChangesAsync(ct);
        await Log("Updated", "Product category", category.Id, category.Name, ct);
        return Ok(new { message = "Category saved." });
    }

    [HttpDelete("categories/{id:guid}")]
    [Authorize(Roles = "SuperAdmin")]
    public async Task<IActionResult> DeleteCategory(Guid id, CancellationToken ct)
    {
        if (NeedsPasswordChange) return Forbid();
        var category = await db.ProductCategories.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (category is null) return NotFound();
        if (await db.Products.IgnoreQueryFilters().AnyAsync(x => x.CategoryId == id, ct))
            return Conflict(new { message = "Move products to another category before deleting this category." });
        db.ProductCategories.Remove(category);
        await db.SaveChangesAsync(ct);
        await Log("Deleted", "Product category", id, category.Name, ct);
        return NoContent();
    }

    public sealed record CategoryRequest(string Name, string Slug, int SortOrder);
    [HttpGet("categories")]
    [Authorize(Roles = "SuperAdmin,ContentEditor")]
    public async Task<IActionResult> Categories(CancellationToken ct) =>
        Ok(await db.ProductCategories.AsNoTracking().OrderBy(x => x.SortOrder).ToListAsync(ct));

    [HttpGet("activity")]
    [Authorize(Roles = "SuperAdmin")]
    public async Task<IActionResult> Activity(CancellationToken ct) =>
        Ok(await db.AuditLogs.AsNoTracking().OrderByDescending(x => x.CreatedAt).Take(200).ToListAsync(ct));

    private async Task Log(string action, string entity, Guid id, string detail, CancellationToken ct)
    {
        db.AuditLogs.Add(new AuditLog { UserName = User.Identity?.Name ?? "Admin", Action = action, EntityName = entity, EntityId = id.ToString(), Details = detail });
        await db.SaveChangesAsync(ct);
    }

    private static Product MapProduct(ProductRequest request, string slug) => new() { Name = request.Name.Trim(), Slug = slug, Summary = request.Summary.Trim(), Description = request.Description.Trim(), CategoryId = request.CategoryId, CropSuitability = request.CropSuitability.Trim(), TargetIssues = request.TargetIssues.Trim(), ApplicationMethod = request.ApplicationMethod.Trim(), Dosage = request.Dosage.Trim(), SafetyPrecautions = request.SafetyPrecautions.Trim(), SeoTitle = request.SeoTitle.Trim(), SeoDescription = request.SeoDescription.Trim(), IsFeatured = request.IsFeatured, IsPublished = request.IsPublished, SortOrder = request.SortOrder, Images = (request.Images ?? []).Select((url, index) => new ProductImage { ImageUrl = url, SortOrder = index }).ToList(), PackSizes = (request.PackSizes ?? []).Where(x => !string.IsNullOrWhiteSpace(x)).Select(size => new ProductPackSize { Size = size.Trim() }).ToList() };
    private static void CopyProduct(Product product, ProductRequest request, string slug)
    {
        var updated = MapProduct(request, slug);
        product.Name = updated.Name; product.Slug = updated.Slug; product.Summary = updated.Summary; product.Description = updated.Description;
        product.CategoryId = updated.CategoryId; product.CropSuitability = updated.CropSuitability; product.TargetIssues = updated.TargetIssues;
        product.ApplicationMethod = updated.ApplicationMethod; product.Dosage = updated.Dosage; product.SafetyPrecautions = updated.SafetyPrecautions;
        product.SeoTitle = updated.SeoTitle; product.SeoDescription = updated.SeoDescription; product.IsFeatured = updated.IsFeatured; product.IsPublished = updated.IsPublished; product.SortOrder = updated.SortOrder;
        product.Images.Clear();
        product.Images.AddRange(updated.Images);
        product.PackSizes.Clear();
        product.PackSizes.AddRange(updated.PackSizes);
    }
    private static string Slugify(string value) => string.Join("-", value.Trim().ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries));
    private static string Csv(string? value) => "\"" + (value ?? "").Replace("\"", "\"\"").Replace("\r", " ").Replace("\n", " ") + "\"";
}
