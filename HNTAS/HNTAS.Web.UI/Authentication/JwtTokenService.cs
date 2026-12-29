using HNTAS.Web.UI.Authorization;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace HNTAS.Web.UI.Authentication
{
    public class JwtTokenService : IJwtTokenService
    {
        private readonly IConfiguration _configuration;

        public JwtTokenService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public string GenerateToken(string oneLoginId, string? userId = null)
        {
            var jwtSecret = Environment.GetEnvironmentVariable("JWT_SECRET");

            if (string.IsNullOrWhiteSpace(jwtSecret))
            {
                throw new InvalidOperationException(
                    "JWT_SECRET environment variable is not configured.");
            }

            if (string.IsNullOrWhiteSpace(oneLoginId))
            {
                throw new ArgumentException(
                    "One Login ID is required.",
                    nameof(oneLoginId));
            }

            var key = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtSecret));

            var credentials = new SigningCredentials(
                key,
                SecurityAlgorithms.HmacSha256);

            var claims = new List<Claim>
            {
                new Claim(JwtRegisteredClaimNames.Sub, oneLoginId)
            };

            // Include DocumentDB UserId for registered users.
            if (!string.IsNullOrWhiteSpace(userId))
            {
                claims.Add(new Claim(SecurityConstants.Claims.UserId, userId));
            }

            var token = new JwtSecurityToken(
                issuer: _configuration["Jwt:Issuer"],
                audience: _configuration["Jwt:Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddHours(
                    _configuration.GetValue<int>("Jwt:ExpiryHours")),
                signingCredentials: credentials);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }


    }
}
