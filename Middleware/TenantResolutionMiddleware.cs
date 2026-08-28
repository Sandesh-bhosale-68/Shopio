using Shopio.Domain.Common;
using System.Net;
using System.Text.Json;

namespace Shopio.Middleware
{
    public class TenantResolutionMiddleware
    {
        private readonly RequestDelegate _next;

        public TenantResolutionMiddleware(RequestDelegate next) => _next = next;

        public async Task InvokeAsync(HttpContext context)
        {
            if (context.User.Identity?.IsAuthenticated == true)
            {
                var hasTenantClaim = context.User.HasClaim(c => c.Type == "tenant_id");
                var isPlatformAdmin = context.User.HasClaim(c => c.Type == "role" && c.Value == "PLATFORM_ADMIN");

                if (!hasTenantClaim && !isPlatformAdmin)
                {
                    await WriteErrorAsync(context, HttpStatusCode.Forbidden, "NO_TENANT_CONTEXT", "No tenant associated with this account.");
                    return;
                }
            }

            await _next(context);
        }

        private static async Task WriteErrorAsync(HttpContext context, HttpStatusCode statusCode, string errorCode, string message)
        {
            context.Response.StatusCode = (int)statusCode;
            context.Response.ContentType = "application/json";
            var payload = ApiResponse<object>.Fail(errorCode, message);
            await context.Response.WriteAsync(JsonSerializer.Serialize(payload));
        }

    }
}
