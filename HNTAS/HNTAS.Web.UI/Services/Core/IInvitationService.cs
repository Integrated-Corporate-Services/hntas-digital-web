using HNTAS.Api.Client.Model;

namespace HNTAS.Web.UI.Services.Core
{
    public interface IInvitationService
    {
        Task<InvitedUserResponse?> GetInvitationByIdAsync(string id);
        Task<string?> AddInvitedUserAsync(string id, AddInvitationRequest invitationRequest);
        Task SendInvitationEmailAsync(string invitationId, SendInvitationEmailRequest request);
        Task<string?> AcceptInvitationAsync(InvitedUserRequest invitationRequest);
        Task RejectInvitationAsync(string invitationId);
        Task<List<Invitation>?> GetInvitationsByEmailAndOrg(string invitedEmail, string invitedOrgId);

        Task<PagedResultOfGroupedUserResult> GetOrganisationGroupedUsersAsync(
         string organisationId,
         List<string> userRoles,
         int pageNumber = 1,
         int pageSize = 20,
         string sortBy = "name",
         string sortDirection = "asc",
         CancellationToken cancellationToken = default);
    }
}
