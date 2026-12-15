using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Sorghum.Domain;
using Sorghum.Infrastructure;

namespace Sorghum.Api.Tests;

public sealed class EnquiryWorkflowTests
{
    [Fact]
    public async Task ValidEnquiryIsStoredAndStartsAsNew()
    {
        using var factory = new TestApiFactory();
        await factory.InitializeAsync();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

        var response = await client.PostAsJsonAsync("/api/public/enquiries", new
        {
            name = "Asha Patel", companyOrFarm = "Green Acres", phone = "+91 98765 43210",
            email = "asha@example.test", city = "Pune", state = "Maharashtra",
            productId = (Guid?)null, quantityRequired = "10 packs", message = "Please share product details.",
            website = ""
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SorghumDbContext>();
        var saved = await db.Enquiries.SingleAsync();
        Assert.Equal("New", saved.Status);
        Assert.Equal("Asha Patel", saved.Name);
        Assert.NotEqual(default, saved.CreatedAt);
    }

    [Fact]
    public async Task EnquiryRejectsInvalidPhoneAndDoesNotSaveIt()
    {
        using var factory = new TestApiFactory();
        await factory.InitializeAsync();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

        var response = await client.PostAsJsonAsync("/api/public/enquiries", new
        {
            name = "Asha Patel", companyOrFarm = "Green Acres", phone = "not-a-phone",
            email = "", city = "Pune", state = "Maharashtra",
            quantityRequired = "10 packs", message = "Please call me.", website = ""
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var scope = factory.Services.CreateScope();
        Assert.Empty(await scope.ServiceProvider.GetRequiredService<SorghumDbContext>().Enquiries.ToListAsync());
    }

    [Fact]
    public async Task HoneypotSubmissionIsAcceptedWithoutCreatingAnEnquiry()
    {
        using var factory = new TestApiFactory();
        await factory.InitializeAsync();
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/public/enquiries", new
        {
            name = "Bot", companyOrFarm = "Bot farm", phone = "+1 555 555 0123",
            email = "", city = "Test City", state = "Test State",
            quantityRequired = "1", message = "Automated submission.", website = "filled-in"
        });

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        using var scope = factory.Services.CreateScope();
        Assert.Empty(await scope.ServiceProvider.GetRequiredService<SorghumDbContext>().Enquiries.ToListAsync());
    }

    [Fact]
    public async Task SalesUserCanChangeEnquiryStatusAndCreatesHistory()
    {
        using var factory = new TestApiFactory();
        var enquiryId = await factory.InitializeAsync(seedSalesEnquiry: true);
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

        var login = await client.PostAsJsonAsync("/api/admin/auth/login", new { email = "sales@example.test", password = TestApiFactory.Password });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var setCookie = login.Headers.GetValues("Set-Cookie").Single().Split(';', 2)[0];
        client.DefaultRequestHeaders.Add("Cookie", setCookie);
        var update = await client.PutAsJsonAsync($"/api/admin/enquiries/{enquiryId}/status", new { status = "Contacted" });

        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SorghumDbContext>();
        Assert.Equal("Contacted", (await db.Enquiries.SingleAsync(x => x.Id == enquiryId)).Status);
        var history = await db.EnquiryStatusHistories.SingleAsync(x => x.EnquiryId == enquiryId);
        Assert.Equal("New", history.OldStatus);
        Assert.Equal("Contacted", history.NewStatus);
    }
}

public sealed class TestApiFactory : WebApplicationFactory<Program>
{
    public const string Password = "Valid_password_123!";
    private readonly string _databaseName = $"SorghumTest-{Guid.NewGuid():N}";

    public TestApiFactory()
    {
        Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", "Testing");
        Environment.SetEnvironmentVariable("Jwt__Secret", Convert.ToBase64String(RandomNumberGenerator.GetBytes(64)));
        Environment.SetEnvironmentVariable("Jwt__Issuer", "Sorghum.Tests");
        Environment.SetEnvironmentVariable("Jwt__Audience", "Sorghum.Tests");
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<SorghumDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<SorghumDbContext>>();
            services.RemoveAll<SorghumDbContext>();
            services.AddDbContext<SorghumDbContext>(options => options.UseInMemoryDatabase(_databaseName));
        });
    }

    public async Task<Guid> InitializeAsync(bool seedSalesEnquiry = false)
    {
        using var scope = Services.CreateScope();
        var services = scope.ServiceProvider;
        var db = services.GetRequiredService<SorghumDbContext>();
        await db.Database.EnsureCreatedAsync();
        if (!seedSalesEnquiry) return Guid.Empty;
        foreach (var roleName in new[] { "SuperAdmin", "ContentEditor", "Sales" })
        {
            if (!await db.Roles.AnyAsync(x => x.Name == roleName))
                await services.GetRequiredService<Microsoft.AspNetCore.Identity.RoleManager<Microsoft.AspNetCore.Identity.IdentityRole>>()
                    .CreateAsync(new Microsoft.AspNetCore.Identity.IdentityRole(roleName));
        }
        var manager = services.GetRequiredService<Microsoft.AspNetCore.Identity.UserManager<AppUser>>();
        var user = new AppUser { UserName = "sales@example.test", Email = "sales@example.test", EmailConfirmed = true, DisplayName = "Sales User", MustChangePassword = false };
        var created = await manager.CreateAsync(user, Password);
        if (!created.Succeeded) throw new InvalidOperationException(string.Join(", ", created.Errors.Select(x => x.Description)));
        await manager.AddToRoleAsync(user, "Sales");
        var enquiry = new Enquiry { Name = "Test Customer", CompanyOrFarm = "Test Farm", Phone = "+1 555 555 0100", City = "Test City", State = "Test State", QuantityRequired = "5 packs", Message = "Need details." };
        db.Enquiries.Add(enquiry);
        await db.SaveChangesAsync();
        return enquiry.Id;
    }
}
