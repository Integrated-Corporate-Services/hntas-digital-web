using System.ComponentModel.DataAnnotations;

namespace HNTAS.Web.UI.Models.HeatNetworkRegistration
{
    public class HeatNetworkChangeModel
    {
        [Required(ErrorMessage = "Select if you have made any change in your network since authenticated")]
        public string? HeatNetworkChange { get; set; }
    }
}
