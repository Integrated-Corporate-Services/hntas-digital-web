using HNTAS.Api.Client.Model;

namespace HNTAS.Web.UI.Models
{
    public class DashboardModel
    {
        public string OrganisationName { get; set; } = null!;

        public List<RoleMappingsUserResult> RoleMappings { get; set; } = new();
        public List<UserRole> UserRoles { get; set; } = null!;

        public bool HasHntasNetworks { get; set; }
        public bool HasOfgemNetworks { get; set; }
        public bool HasMultipleContributingOrganisations { get; set; }
        public List<ContributorRole> InvitedRoles { get; set; } = null!;

        public int NetworkLeadsCount { get; set; }
    }
}
