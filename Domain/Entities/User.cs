namespace Shopio.Domain.Entities
{
    public class User
    {
        public Guid UserId { get; set; }
        public Guid? TenantId { get; set; }
        public short RoleId { get; set; }
        public string RoleCode { get; set; } = default!;
        public string FullName { get; set; } = default!;
        public string? Email { get; set; }
        public string? Mobile { get; set; }
        public string PasswordHash { get; set; } = default!;
        public bool IsActive { get; set; }
        public string? TenantStatus { get; set; }

    }
}
