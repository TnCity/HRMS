using System.Security.Claims;
using HRMS.BLL.MCP;
using Microsoft.Extensions.Options;

namespace HRMS.web.MCP
{
    public sealed class HttpMcpExecutionContext : IMcpExecutionContext
    {
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly McpSettings _settings;

        public HttpMcpExecutionContext(
            IHttpContextAccessor httpContextAccessor,
            IOptions<McpSettings> settings)
        {
            _httpContextAccessor = httpContextAccessor;
            _settings = settings.Value;
        }

        private HttpContext? HttpContext => _httpContextAccessor.HttpContext;

        public bool IsAuthenticated
        {
            get
            {
                var ctx = HttpContext;
                if (ctx == null)
                {
                    return false;
                }

                if (ctx.User.Identity?.IsAuthenticated == true)
                {
                    return true;
                }

                if (HasValidApiKey(ctx))
                {
                    return true;
                }

                return ctx.Session.GetString("Admin") != null ||
                       ctx.Session.GetInt32("EmployeeId") != null;
            }
        }

        public bool IsAdmin
        {
            get
            {
                var ctx = HttpContext;
                if (ctx == null)
                {
                    return false;
                }

                if (ctx.Session.GetString("Admin") != null)
                {
                    return true;
                }

                if (ctx.User.Identity?.IsAuthenticated == true && ctx.User.IsInRole("Admin"))
                {
                    return true;
                }

                return HasValidApiKey(ctx);
            }
        }

        public int? EmployeeId
        {
            get
            {
                var ctx = HttpContext;
                if (ctx == null)
                {
                    return null;
                }

                var sessionEmployeeId = ctx.Session.GetInt32("EmployeeId");
                if (sessionEmployeeId.HasValue)
                {
                    return sessionEmployeeId;
                }

                var claimVal = ctx.User.FindFirst("EmployeeId")?.Value;
                return int.TryParse(claimVal, out var parsed) ? parsed : null;
            }
        }

        public string? UserRole
        {
            get
            {
                var ctx = HttpContext;
                if (ctx == null)
                {
                    return null;
                }

                return ctx.Session.GetString("Role")
                    ?? ctx.Session.GetString("EmployeeRole")
                    ?? ctx.User.FindFirst(ClaimTypes.Role)?.Value
                    ?? (HasValidApiKey(ctx) ? "Admin" : null);
            }
        }

        public string? UserEmail
        {
            get
            {
                var ctx = HttpContext;
                if (ctx == null)
                {
                    return null;
                }

                return ctx.Session.GetString("Admin")
                    ?? ctx.User.FindFirst(ClaimTypes.Email)?.Value
                    ?? ctx.User.FindFirst(ClaimTypes.Name)?.Value;
            }
        }

        public bool HasValidApiKey(HttpContext ctx)
        {
            if (string.IsNullOrWhiteSpace(_settings.ApiKey))
            {
                return false;
            }

            return ctx.Request.Headers.TryGetValue("X-MCP-Api-Key", out var provided)
                && string.Equals(provided.ToString(), _settings.ApiKey, StringComparison.Ordinal);
        }
    }
}

