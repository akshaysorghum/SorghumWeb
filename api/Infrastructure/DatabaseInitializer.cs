using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Sorghum.Domain;

namespace Sorghum.Infrastructure;

public static class DatabaseInitializer
{
    public static async Task InitializeAsync(IServiceProvider services, IConfiguration configuration)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SorghumDbContext>();
        await db.Database.MigrateAsync();

        foreach (var role in new[] { "SuperAdmin", "ContentEditor", "Sales" })
        {
            if (!await db.Roles.AnyAsync(x => x.Name == role))
            {
                var created = await scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>()
                    .CreateAsync(new IdentityRole(role));
                if (!created.Succeeded)
                    throw new InvalidOperationException($"Could not create the {role} role: {string.Join("; ", created.Errors.Select(x => x.Description))}");
            }
        }

        if (!await db.Companies.AnyAsync())
        {
            db.Companies.Add(new Company
            {
                Name = "Sorghum",
                Tagline = "Thoughtful crop care, from soil to harvest",
                Address = "Add your business address in the admin dashboard",
                Phone = "",
                WhatsAppNumber = configuration["Company:WhatsAppNumber"] ?? "",
                Email = "",
                BusinessHours = "Monday to Saturday",
                Story = "Add your company story in the admin dashboard."
            });
            db.Visions.Add(new Vision { Text = "To support productive, resilient farming through responsible crop care." });
            db.Missions.Add(new Mission { Text = "To make dependable crop-care solutions and practical guidance accessible to growers." });
            db.HeroSections.Add(new HeroSection { Headline = "Better care for every crop", Subheadline = "Crop-care products and micronutrients for the people who grow our future.", CallToAction = "Explore our products" });
            var pesticides = new ProductCategory { Name = "Pesticides", Slug = "pesticides" };
            var micronutrients = new ProductCategory { Name = "Micronutrients", Slug = "micronutrients" };
            db.ProductCategories.AddRange(pesticides, micronutrients);
            db.Products.AddRange(
                new Product { Name = "Crop Guard", Slug = "crop-guard", Summary = "Crop protection solution", Description = "Sample product content. Replace with approved label information before publication.", Category = pesticides, IsPublished = false },
                new Product { Name = "Micro Plus", Slug = "micro-plus", Summary = "Micronutrient blend", Description = "Sample product content. Replace with approved label information before publication.", Category = micronutrients, IsPublished = false });
            db.KeyStats.AddRange(new KeyStat { Label = "Years of experience", Value = "0", SortOrder = 0 }, new KeyStat { Label = "Products", Value = "0", SortOrder = 1 }, new KeyStat { Label = "States served", Value = "0", SortOrder = 2 });
            await db.SaveChangesAsync();
        }

        var email = configuration["AdminSeed:Email"];
        var password = configuration["AdminSeed:Password"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DatabaseInitializer")
                .LogWarning("Initial Super Admin not created. Set AdminSeed__Email and AdminSeed__Password before startup.");
            return;
        }

        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        if (await userManager.FindByEmailAsync(email) is null)
        {
            var user = new AppUser { UserName = email, Email = email, EmailConfirmed = true, DisplayName = "Super Admin", MustChangePassword = true };
            var result = await userManager.CreateAsync(user, password);
            if (!result.Succeeded)
                throw new InvalidOperationException("Initial admin creation failed: " + string.Join("; ", result.Errors.Select(x => x.Description)));
            var roleResult = await userManager.AddToRoleAsync(user, "SuperAdmin");
            if (!roleResult.Succeeded)
                throw new InvalidOperationException("Could not assign the Super Admin role: " + string.Join("; ", roleResult.Errors.Select(x => x.Description)));
        }
    }
}
