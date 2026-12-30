using HNTAS.Api.Client.Model;

namespace HNTAS.Web.UI.Authorization
{
    public interface IUserCacheService
    {
        Task<string?> GetUserIdAsync(string oneLoginId);
        Task<List<UserRole>> GetRolesAsync(string oneloginId);
        Task ClearUserCacheAsync(string oneloginId); // This is the "Kill Switch"
    }
}
