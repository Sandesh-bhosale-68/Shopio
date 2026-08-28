namespace Shopio.Domain.Entities
{
    public class Tenant
    {
        public Guid TenantId { get; set; }
        public string BusinessName { get; set; } = default!;
        public string BusinessTypeCode { get; set; } = default!;
        public string CurrencyCode { get; set; } = "INR";
        public string? AddressLine { get; set; }
        public string? Gstin { get; set; }
        public string Status { get; set; } = "TRIAL";
        public DateTimeOffset CreatedAt { get; set; }

    }
}
