using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models.Entities;

namespace VeterinerKlinik.Mcp
{
    public class McpApiKeyAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        public const string SchemeName = "McpApiKey";

        private readonly ApplicationDbContext _dbContext;
        private readonly UserManager<ApplicationUser> _userManager;

        public McpApiKeyAuthenticationHandler(
            IOptionsMonitor<AuthenticationSchemeOptions> options,
            ILoggerFactory logger,
            UrlEncoder encoder,
            ApplicationDbContext dbContext,
            UserManager<ApplicationUser> userManager)
            : base(options, logger, encoder)
        {
            _dbContext = dbContext;
            _userManager = userManager;
        }

        protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            string? apiKey = ExtractApiKey();
            if (string.IsNullOrWhiteSpace(apiKey))
            {
                return AuthenticateResult.Fail("MCP erişimi için Authorization: Bearer <McpApiKey> başlığı zorunludur.");
            }

            var user = await _dbContext.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.McpApiKey == apiKey);

            if (user == null)
            {
                return AuthenticateResult.Fail("Geçersiz MCP API anahtarı.");
            }

            var roles = await _userManager.GetRolesAsync(user);

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.Id),
                new(ClaimTypes.Name, user.UserName ?? user.Email ?? user.Id),
                new(ClaimTypes.Email, user.Email ?? string.Empty),
                new("FullName", user.FullName)
            };

            foreach (var role in roles)
            {
                claims.Add(new Claim(ClaimTypes.Role, role));
            }

            var identity = new ClaimsIdentity(claims, SchemeName);
            var principal = new ClaimsPrincipal(identity);
            var ticket = new AuthenticationTicket(principal, SchemeName);

            return AuthenticateResult.Success(ticket);
        }

        protected override async Task HandleChallengeAsync(AuthenticationProperties properties)
        {
            Response.StatusCode = StatusCodes.Status401Unauthorized;
            Response.Headers.WWWAuthenticate = "Bearer realm=\"VeterinerKlinik MCP\"";
            Response.ContentType = "application/json; charset=utf-8";

            var payload = JsonSerializer.Serialize(new
            {
                error = "Unauthorized",
                message = "Bu MCP sunucusuna erişmek için geçerli bir 'Authorization: Bearer <McpApiKey>' başlığı göndermelisiniz. Anahtarınızı web uygulamasındaki Profilim (/Account/Profile) sayfasından kopyalayabilirsiniz."
            }, new JsonSerializerOptions
            {
                Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
            });

            await Response.WriteAsync(payload);
        }

        private string? ExtractApiKey()
        {
            if (Request.Headers.TryGetValue("Authorization", out var authHeaderValues))
            {
                var authHeader = authHeaderValues.ToString().Trim();
                if (authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                {
                    return authHeader["Bearer ".Length..].Trim();
                }
            }

            if (Request.Headers.TryGetValue("X-API-Key", out var apiKeyHeaderValues))
            {
                return apiKeyHeaderValues.ToString().Trim();
            }

            return null;
        }
    }
}