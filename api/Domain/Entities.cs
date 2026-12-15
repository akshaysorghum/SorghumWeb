namespace Sorghum.Domain;

public abstract class AuditedEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public string? CreatedBy { get; set; }
    public string? UpdatedBy { get; set; }
}

public class Company : AuditedEntity
{
    public string Name { get; set; } = "Sorghum";
    public string Tagline { get; set; } = "";
    public string LogoUrl { get; set; } = "";
    public string Address { get; set; } = "";
    public string Phone { get; set; } = "";
    public string WhatsAppNumber { get; set; } = "";
    public string Email { get; set; } = "";
    public string SocialLinks { get; set; } = "";
    public string BusinessHours { get; set; } = "";
    public string MapUrl { get; set; } = "";
    public string Story { get; set; } = "";
}

public class Vision : AuditedEntity { public string Text { get; set; } = ""; }
public class Mission : AuditedEntity { public string Text { get; set; } = ""; }
public class CoreValue : AuditedEntity { public string Icon { get; set; } = ""; public string Title { get; set; } = ""; public string Description { get; set; } = ""; public int SortOrder { get; set; } }
public class HeroSection : AuditedEntity { public string Headline { get; set; } = ""; public string Subheadline { get; set; } = ""; public string ImageUrl { get; set; } = ""; public string CallToAction { get; set; } = ""; }
public class KeyStat : AuditedEntity { public string Label { get; set; } = ""; public string Value { get; set; } = ""; public int SortOrder { get; set; } }
public class TimelineEvent : AuditedEntity { public string Year { get; set; } = ""; public string Event { get; set; } = ""; public int SortOrder { get; set; } }
public class TeamMember : AuditedEntity { public string Name { get; set; } = ""; public string Designation { get; set; } = ""; public string Bio { get; set; } = ""; public string PhotoUrl { get; set; } = ""; public int SortOrder { get; set; } }
public class Certification : AuditedEntity { public string Name { get; set; } = ""; public string Caption { get; set; } = ""; public string ImageUrl { get; set; } = ""; public int SortOrder { get; set; } }
public class GalleryImage : AuditedEntity { public string Caption { get; set; } = ""; public string ImageUrl { get; set; } = ""; public int SortOrder { get; set; } }
public class ProductCategory : AuditedEntity { public string Name { get; set; } = ""; public string Slug { get; set; } = ""; public int SortOrder { get; set; } }

public class Product : AuditedEntity
{
    public string Name { get; set; } = "";
    public string Slug { get; set; } = "";
    public string Summary { get; set; } = "";
    public string Description { get; set; } = "";
    public Guid CategoryId { get; set; }
    public ProductCategory? Category { get; set; }
    public string CropSuitability { get; set; } = "";
    public string TargetIssues { get; set; } = "";
    public string ApplicationMethod { get; set; } = "";
    public string Dosage { get; set; } = "";
    public string SafetyPrecautions { get; set; } = "";
    public string SeoTitle { get; set; } = "";
    public string SeoDescription { get; set; } = "";
    public bool IsFeatured { get; set; }
    public bool IsPublished { get; set; }
    public int SortOrder { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public List<ProductImage> Images { get; set; } = [];
    public List<ProductPackSize> PackSizes { get; set; } = [];
}

public class ProductImage : AuditedEntity { public Guid ProductId { get; set; } public string ImageUrl { get; set; } = ""; public string Caption { get; set; } = ""; public int SortOrder { get; set; } }
public class ProductPackSize : AuditedEntity { public Guid ProductId { get; set; } public string Size { get; set; } = ""; }

public class Enquiry : AuditedEntity
{
    public string Name { get; set; } = "";
    public string CompanyOrFarm { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Email { get; set; } = "";
    public string City { get; set; } = "";
    public string State { get; set; } = "";
    public Guid? ProductId { get; set; }
    public Product? Product { get; set; }
    public string QuantityRequired { get; set; } = "";
    public string Message { get; set; } = "";
    public string Status { get; set; } = "New";
    public string InternalNotes { get; set; } = "";
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public List<EnquiryNote> Notes { get; set; } = [];
}

public class EnquiryNote : AuditedEntity { public Guid EnquiryId { get; set; } public string Note { get; set; } = ""; }
public class EnquiryStatusHistory : AuditedEntity { public Guid EnquiryId { get; set; } public string ChangedByName { get; set; } = ""; public string OldStatus { get; set; } = ""; public string NewStatus { get; set; } = ""; }
public class AuditLog : AuditedEntity { public string UserName { get; set; } = ""; public string Action { get; set; } = ""; public string EntityName { get; set; } = ""; public string EntityId { get; set; } = ""; public string Details { get; set; } = ""; }
