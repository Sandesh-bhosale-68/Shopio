using Shopio.Application.Common.Interfaces;
using System.Security.Claims;

namespace Shopio.Infrastructure.Security
{
    public class HttpTenantContext : ITenantContext
    {
        public Guid? TenantId { get; }
        public Guid? UserId { get; }
        public string? RoleCode { get; }
        public bool IsAuthenticated { get; }

        public HttpTenantContext(IHttpContextAccessor httpContextAccessor)
        {
            var user = httpContextAccessor.HttpContext?.User;
            IsAuthenticated = user?.Identity?.IsAuthenticated ?? false;

            if (!IsAuthenticated) return;

            var tenantClaim = user!.FindFirst("tenant_id")?.Value;
            var subClaim = user.FindFirst("sub")?.Value
                ?? user.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            TenantId = Guid.TryParse(tenantClaim, out var t) ? t : null;
            UserId = Guid.TryParse(subClaim, out var u) ? u : null;
            RoleCode = user.FindFirst("role")?.Value;
        }
    }

}
