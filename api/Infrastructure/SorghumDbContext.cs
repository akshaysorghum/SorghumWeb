using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Sorghum.Domain;

namespace Sorghum.Infrastructure;

public sealed class SorghumDbContext(DbContextOptions<SorghumDbContext> options) : IdentityDbContext<AppUser>(options)
{
    public DbSet<Company> Companies => Set<Company>();
    public DbSet<Vision> Visions => Set<Vision>();
    public DbSet<Mission> Missions => Set<Mission>();
    public DbSet<CoreValue> CoreValues => Set<CoreValue>();
    public DbSet<HeroSection> HeroSections => Set<HeroSection>();
    public DbSet<KeyStat> KeyStats => Set<KeyStat>();
    public DbSet<TimelineEvent> TimelineEvents => Set<TimelineEvent>();
    public DbSet<TeamMember> TeamMembers => Set<TeamMember>();
    public DbSet<Certification> Certifications => Set<Certification>();
    public DbSet<GalleryImage> GalleryImages => Set<GalleryImage>();
    public DbSet<ProductCategory> ProductCategories => Set<ProductCategory>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductImage> ProductImages => Set<ProductImage>();
    public DbSet<ProductPackSize> ProductPackSizes => Set<ProductPackSize>();
    public DbSet<Enquiry> Enquiries => Set<Enquiry>();
    public DbSet<EnquiryNote> EnquiryNotes => Set<EnquiryNote>();
    public DbSet<EnquiryStatusHistory> EnquiryStatusHistories => Set<EnquiryStatusHistory>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.Entity<Product>().HasQueryFilter(x => !x.IsDeleted);
        builder.Entity<Enquiry>().HasQueryFilter(x => !x.IsDeleted);
        builder.Entity<Product>().HasIndex(x => x.Slug).IsUnique();
        builder.Entity<ProductCategory>().HasIndex(x => x.Slug).IsUnique();
        builder.Entity<Product>().HasOne(x => x.Category).WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ProductImage>().HasOne<Product>().WithMany(x => x.Images).HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<ProductPackSize>().HasOne<Product>().WithMany(x => x.PackSizes).HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<Enquiry>().HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.SetNull);
        builder.Entity<EnquiryNote>().HasOne<Enquiry>().WithMany(x => x.Notes).HasForeignKey(x => x.EnquiryId).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<EnquiryStatusHistory>().HasOne<Enquiry>().WithMany().HasForeignKey(x => x.EnquiryId).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<Company>().HasIndex(x => x.Name);
        foreach (var entity in builder.Model.GetEntityTypes().Where(x => typeof(AuditedEntity).IsAssignableFrom(x.ClrType)))
        {
            builder.Entity(entity.ClrType).Property(nameof(AuditedEntity.CreatedBy)).HasMaxLength(256);
            builder.Entity(entity.ClrType).Property(nameof(AuditedEntity.UpdatedBy)).HasMaxLength(256);
        }
    }

    public override int SaveChanges()
    {
        SetAuditTimestamps();
        return base.SaveChanges();
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        SetAuditTimestamps();
        return base.SaveChangesAsync(cancellationToken);
    }

    private void SetAuditTimestamps()
    {
        var now = DateTime.UtcNow;
        foreach (var entry in ChangeTracker.Entries<AuditedEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedAt = now;
                entry.Entity.UpdatedAt = now;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Entity.UpdatedAt = now;
                entry.Property(x => x.CreatedAt).IsModified = false;
                entry.Property(x => x.CreatedBy).IsModified = false;
            }
        }
    }
}
