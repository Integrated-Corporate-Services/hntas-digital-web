using HNTAS.Api.Client.Model;
using HNTAS.Web.UI.Models.Cache;
using HNTAS.Web.UI.Services.Core;
using Microsoft.Extensions.Caching.Distributed;
using System.Text.Json;

namespace HNTAS.Web.UI.Authorization
{
    public class UserCacheService : IUserCacheService
    {
        private readonly IDistributedCache _cache;
        private readonly IUserService _userService;
        private readonly IConfiguration _configuration;

        public UserCacheService(
            IDistributedCache cache,
            IUserService userService,
            IConfiguration configuration)
        {
            _cache = cache;
            _userService = userService;
            _configuration = configuration;
        }

        public async Task<List<UserRole>> GetRolesAsync(string oneLoginId)
        {
            var user = await GetUserCacheAsync(oneLoginId);

            return user == null ? [] : GetRoles(user);
        }

        public async Task<string?> GetUserIdAsync(string oneLoginId)
        {
            var user = await GetUserCacheAsync(oneLoginId);

            return user?.UserId;
        }

        private async Task<UserCacheModel?> GetUserCacheAsync(string oneLoginId)
        {
            if (string.IsNullOrWhiteSpace(oneLoginId))
            {
                return null;
            }

            var cacheKey = $"user:{oneLoginId}";

            // 1. Check Redis cache
            var cachedUser = await _cache.GetStringAsync(cacheKey);

            if (!string.IsNullOrWhiteSpace(cachedUser))
            {
                var cachedUserModel =
                    JsonSerializer.Deserialize<UserCacheModel>(cachedUser);

                if (cachedUserModel != null)
                {
                    return cachedUserModel;
                }
            }

            // 2. Fetch user from Core API
            var response = await _userService.GetUserByOneLoginId(oneLoginId);

            if (response == null)
            {
                return null;
            }

            // 3. Map API response to cache model
            var userCache = new UserCacheModel
            {
                UserId = response.Id,
                OneLoginId = oneLoginId,
                Roles = response.Roles ?? [],
                RoleMappings = response.RoleMappings?
                    .Where(r => r.Role.HasValue)
                    .Select(r => new RoleMappingCacheModel
                    {
                        OrgId = r.OrgId,
                        HnId = r.HnId,
                        Role = r.Role!.Value
                    })
                    .ToList() ?? []
            };

            // 4. Configure cache expiration
            var durationMinutes = _configuration.GetValue<int>(
                "CacheSettings:RoleCacheDurationMinutes",
                30);

            var options = new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow =
                    TimeSpan.FromMinutes(durationMinutes)
            };

            // 5. Store user details in Redis
            await _cache.SetStringAsync(
                cacheKey,
                JsonSerializer.Serialize(userCache),
                options);

            return userCache;
        }

        private static List<UserRole> GetRoles(UserCacheModel user)
        {
            if (user.RoleMappings?.Any() == true)
            {
                return user.RoleMappings
                    .Select(r => r.Role)
                    .Distinct()
                    .ToList();
            }

            return user.Roles ?? [];
        }

        public async Task ClearUserCacheAsync(string oneLoginId)
        {
            if (string.IsNullOrWhiteSpace(oneLoginId))
            {
                return;
            }

            await _cache.RemoveAsync($"user:{oneLoginId}");
        }
    }
}