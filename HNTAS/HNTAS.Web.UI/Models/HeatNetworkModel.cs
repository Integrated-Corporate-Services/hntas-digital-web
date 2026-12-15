using HNTAS.Web.UI.Models.Address;
using HNTAS.Web.UI.Models.Common;
using HNTAS.Web.UI.Models.HeatNetworkRegistration;
using System.ComponentModel.DataAnnotations;

namespace HNTAS.Web.UI.Models
{
    public class HeatNetworkOrganisationModel
    {
        public List<SelectItemOption> OrganisationList { get; set; } = new List<SelectItemOption>();
        [Required(ErrorMessage = "Select an organisation to add the network")]
        public string SelectedOrganisation { get; set; }
    }

    public class HeatNetworkNameModel
    {
        private string _heatNetworkName;

        [Required(ErrorMessage = "Enter the heat network name")]
        [StringLength(100, ErrorMessage = "The heat network name cannot exceed 100 characters")]
        [RegularExpression(@"^[A-Za-z0-9 :;\-]+$", ErrorMessage = "The heat network name contains invalid characters")]
        [Display(Name = "HeatNetwork Name")]
        public string HeatNetworkName
        {
            get => _heatNetworkName;
            set => _heatNetworkName = value?.Trim();
        }

        [RegularExpression(@"^[^<>]*$", ErrorMessage = "Enter an additional description that does not include < or >")]
        public string? AdditionalDescription
        {
            get => _additionalDescription;
            set => _additionalDescription = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        private string? _additionalDescription;
    }

    public class HeatNetworkLocationModel
    {   
        public AddressByStreetOrTownModel? HNAddressByStreet { get; set; }               
    }

    public class ECDetailsModel
    {
        public string? LatitudeLongitude { get; set; }
        public AddressByLatLongModel ECAddressByLatLong { get; set; } = new AddressByLatLongModel();
    }

    public class HeatNetworkPhaseModel
    {
        [Required(ErrorMessage = "Select the phase the majority of your network currently in")]
        public string HeatNetworkPhase { get; set; }
    }   

    public class PathwayModel
    {
        public string Pathway { get; set; }
    }

    public class CheckYourAnswersHeatNetworkModel
    {
        public string? HeatNetworkChange { get; set; }
        public string? DoesHnHaveMoreThan6Dwellings { get; set; }
        public string? OrgId { get; set; }
        public string? HeatNetworkType { get; set; }
        public string? HasOwnEnergyCenter { get; set; }
        public string? ECSuppliesOneCommunalBuilding { get; set; }
        public string CurrentState { get; set; } = null!;
        public string EnergyCentreOptionText { get; set; } = null!;
        public string EnergyCentreOptionValue { get; set; } = null!;
        public string MainEnergyCentreName { get; set; } = null!;
        public string MainEnergyCentreStatusOptionText { get; set; } = null!;
        public string MainEnergyCentreStatusOptionValue { get; set; } = null!;
        public int NewCommunalBuildingResponsibility { get; set; }
        public int NewDistrictBuildingResponsibility { get; set; }
        public HeatNetworkConnectionsViewModel? HeatNetworkConnectionsModel { get; set; }
        public NetworkStatusModel? NetworkStatusModel { get; set; }
        public NetworkConnectionsViewModel? NetworkConnectionsModel { get; set; }
        public ECDetailsModel ECDetailsModel { get; set; }
        public HeatNetworkNameModel HeatNetworkNameModel { get; set; }
        public AddressByStreetOrTownModel? HeatNetworkAddressModel { get; set; }        
        public HeatNetworkPhaseModel HeatNetworkPhaseModel { get; set; }     
        public PathwayModel PathwayModel { get; set; }

        // The ConfirmedDeclaration property, now part of this specific ViewModel
        [Display(Name = "I confirm that")]
        [Range(typeof(bool), "true", "true", ErrorMessage = "Confirm that the summary is correct")]
        public bool ConfirmedDeclaration { get; set; }
    }

    public class HeatNetworkSuccessRedirection
    {
        [Required(ErrorMessage = "Select what you want to do next")]
        public string? NextAction { get; set; }
    }

}
