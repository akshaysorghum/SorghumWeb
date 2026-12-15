namespace Sorghum.Application;

public sealed class EnquiryRequest
{
    public string Name { get; set; } = "";
    public string CompanyOrFarm { get; set; } = "";
    public string Phone { get; set; } = "";
    public string? Email { get; set; }
    public string City { get; set; } = "";
    public string State { get; set; } = "";
    public Guid? ProductId { get; set; }
    public string QuantityRequired { get; set; } = "";
    public string Message { get; set; } = "";
    public string? Website { get; set; }
}
