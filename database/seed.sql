-- Optional SQL Server sample-content seed. Run after the EF Core migration.
-- The API creates the initial Identity roles and Super Admin from environment variables.
SET NOCOUNT ON;

IF NOT EXISTS (SELECT 1 FROM dbo.Companies)
BEGIN
    DECLARE @Now datetime2 = SYSUTCDATETIME();
    DECLARE @Pesticides uniqueidentifier = NEWID();
    DECLARE @Micronutrients uniqueidentifier = NEWID();

    INSERT dbo.Companies
        (Id, Name, Tagline, LogoUrl, Address, Phone, WhatsAppNumber, Email, SocialLinks, BusinessHours, MapUrl, Story, CreatedAt, UpdatedAt)
    VALUES
        (NEWID(), N'Sorghum', N'Thoughtful crop care, from soil to harvest', N'', N'Add your business address in the admin dashboard', N'', N'', N'', N'', N'Monday to Saturday', N'', N'Add your company story in the admin dashboard.', @Now, @Now);

    INSERT dbo.Visions (Id, Text, CreatedAt, UpdatedAt)
    VALUES (NEWID(), N'To support productive, resilient farming through responsible crop care.', @Now, @Now);
    INSERT dbo.Missions (Id, Text, CreatedAt, UpdatedAt)
    VALUES (NEWID(), N'To make dependable crop-care solutions and practical guidance accessible to growers.', @Now, @Now);
    INSERT dbo.HeroSections (Id, Headline, Subheadline, ImageUrl, CallToAction, CreatedAt, UpdatedAt)
    VALUES (NEWID(), N'Better care for every crop', N'Crop-care products and micronutrients for the people who grow our future.', N'', N'Explore our products', @Now, @Now);

    INSERT dbo.ProductCategories (Id, Name, Slug, SortOrder, CreatedAt, UpdatedAt)
    VALUES (@Pesticides, N'Pesticides', N'pesticides', 0, @Now, @Now),
           (@Micronutrients, N'Micronutrients', N'micronutrients', 1, @Now, @Now);

    INSERT dbo.Products
        (Id, Name, Slug, Summary, Description, CategoryId, CropSuitability, TargetIssues, ApplicationMethod, Dosage,
         SafetyPrecautions, SeoTitle, SeoDescription, IsFeatured, IsPublished, SortOrder, IsDeleted, CreatedAt, UpdatedAt)
    VALUES
        (NEWID(), N'Crop Guard', N'crop-guard', N'Crop protection solution',
         N'Sample content only. Replace with the approved product label before publishing.',
         @Pesticides, N'', N'', N'', N'', N'Follow the approved product label and local regulations.', N'', N'', 0, 0, 0, 0, @Now, @Now),
        (NEWID(), N'Micro Plus', N'micro-plus', N'Micronutrient blend',
         N'Sample content only. Replace with the approved product label before publishing.',
         @Micronutrients, N'', N'', N'', N'', N'Follow the approved product label and local regulations.', N'', N'', 0, 0, 1, 0, @Now, @Now);

    INSERT dbo.KeyStats (Id, Label, Value, SortOrder, CreatedAt, UpdatedAt)
    VALUES (NEWID(), N'Years of experience', N'0', 0, @Now, @Now),
           (NEWID(), N'Products', N'0', 1, @Now, @Now),
           (NEWID(), N'States served', N'0', 2, @Now, @Now);
END;
