using HNTAS.Web.UI.Authorization;
using HNTAS.Web.UI.Helpers;
using Microsoft.AspNetCore.Authentication;
using System.IdentityModel.Tokens.Jwt;

namespace HNTAS.Web.UI.Authentication
{
    public class ApiTokenProvider : IApiTokenProvider
    {
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IJwtTokenService _jwtTokenService;

        public ApiTokenProvider(IHttpContextAccessor httpContextAccessor, IJwtTokenService jwtTokenService)
        {
            _httpContextAccessor = httpContextAccessor;
            _jwtTokenService = jwtTokenService;
        }

        public async Task<string?> GetTokenAsync()
        {
            var token = _httpContextAccessor.HttpContext?.Session.GetString(SessionKeys.HntasJwt);

            var oneLoginId = _httpContextAccessor.HttpContext?.User.FindFirst(SecurityConstants.Claims.OneLoginId)?.Value;
            if (string.IsNullOrWhiteSpace(oneLoginId))
            {
                return null;
            }

            var sessionUserId = _httpContextAccessor.HttpContext?.Session
                .GetString(SessionKeys.UserModel_Id_SessionKey)?
                .Trim('"');

            var tokenUserId = GetUserIdFromToken(token);

            var needsNewToken =
                string.IsNullOrWhiteSpace(token) ||
                IsExpired(token) ||
                (string.IsNullOrWhiteSpace(tokenUserId) && !string.IsNullOrWhiteSpace(sessionUserId));

            if (needsNewToken)
            {
                var userId = sessionUserId;

                if (string.IsNullOrWhiteSpace(userId) && _httpContextAccessor.HttpContext is not null)
                {
                    using var scope = _httpContextAccessor.HttpContext.RequestServices.CreateScope();
                    var userService = scope.ServiceProvider.GetRequiredService<IUserCacheService>();
                    userId = await userService.GetUserIdAsync(oneLoginId);
                }

                token = _jwtTokenService.GenerateToken(oneLoginId, userId);
                _httpContextAccessor.HttpContext?.Session.SetString(SessionKeys.HntasJwt, token);
            }

            return token;
        }

        private static string? GetUserIdFromToken(string? token)
        {
            if (string.IsNullOrWhiteSpace(token))
            {
                return null;
            }

            var handler = new JwtSecurityTokenHandler();
            if (!handler.CanReadToken(token))
            {
                return null;
            }

            var jwt = handler.ReadJwtToken(token);
            return jwt.Claims.FirstOrDefault(c => c.Type == SecurityConstants.Claims.UserId)?.Value;
        }

        private static bool IsExpired(string jwt)
        {
            var handler = new JwtSecurityTokenHandler();

            var token = handler.ReadJwtToken(jwt);

            return token.ValidTo <= DateTime.UtcNow;
        }
    }
}
