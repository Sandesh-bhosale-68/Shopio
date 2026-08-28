namespace Shopio.Domain.Entities
{
    public class RefreshToken
    {
        public Guid RefreshTokenId { get; set; }
        public Guid UserId { get; set; }
        public Guid? TenantId { get; set; }
        public string TokenHash { get; set; } = default!;
        public DateTimeOffset ExpiresAt { get; set; }

    }
}
