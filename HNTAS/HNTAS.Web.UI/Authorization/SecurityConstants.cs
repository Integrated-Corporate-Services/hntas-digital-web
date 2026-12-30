namespace HNTAS.Web.UI.Authorization
{
    public static class SecurityConstants
    {
        public static class Claims
        {
            public const string OneLoginId = "sub";
            public const string UserId = "userId";
            public const string Email = "email";
        }

        public static class Policies
        {
            public const string CanStartRegistration = "CanStartRegistration";

            public const string CanAddContributingOrganisation = "CanAddContributingOrganisation";

            public const string CanAddHeatNetwork = "CanAddHeatNetwork";

            public const string CanAddHeatNetworkDetail = "CanAddHeatNetworkDetail";

            public const string CanAddDDHAndContributor = "CanAddDDHAndContributor";

            public const string CanUpdatePersonalDetail = "CanUpdatePersonalDetail";
            public const string CanAssignAssessor = "CanAssignAssessor";
            public const string CanAddNetworkElements = "CanAddNetworkElements";
            public const string CanAddEnergyCentrePlantData = "CanAddEnergyCentrePlantData";
        }
    }
}
