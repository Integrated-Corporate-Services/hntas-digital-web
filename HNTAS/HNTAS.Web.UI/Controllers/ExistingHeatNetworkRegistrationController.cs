using HNTAS.Api.Client.Model;
using HNTAS.Web.UI.Authorization;
using HNTAS.Web.UI.Helpers;
using HNTAS.Web.UI.Models;
using HNTAS.Web.UI.Models.Address;
using HNTAS.Web.UI.Models.HeatNetworkRegistration;
using HNTAS.Web.UI.Services;
using HNTAS.Web.UI.Services.Core;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Globalization;

namespace HNTAS.Web.UI.Controllers
{
    [Authorize(Policy = SecurityConstants.Policies.CanAddHeatNetwork)]
    public class ExistingHeatNetworkRegistrationController : Controller
    {
        private readonly ISessionHelper _sessionHelper;
        private readonly IHeatNetworkService _heatNetworkService;
        private readonly IOrganisationService _organisationService;
        private readonly IAddressLookupService _addressLookUpService;
        private readonly IUserService _userService;
        private readonly ILogger<ExistingHeatNetworkRegistrationController> _logger;

        public ExistingHeatNetworkRegistrationController(ISessionHelper sessionHelper, IHeatNetworkService heatNetworkService, IOrganisationService organisationService, IAddressLookupService addressLookUpService, IUserService userService, ILogger<ExistingHeatNetworkRegistrationController> logger)
        {
            _sessionHelper = sessionHelper;
            _heatNetworkService = heatNetworkService;
            _organisationService = organisationService;
            _addressLookUpService = addressLookUpService;
            _userService = userService;
            _logger = logger;
        }                

        [HttpGet]
        public async Task<IActionResult> HeatNetworkChangeCheck([FromQuery] string hnid)
        {            
            var hn = await _heatNetworkService.GetAsync(hnid?.ToUpper()!);            
            _sessionHelper.SaveToSession(HttpContext, SessionKeys.HnId, hnid?.ToUpper());
            _sessionHelper.SaveToSession(HttpContext, SessionKeys.HnName, hn?.Name);
            _sessionHelper.SaveToSession(HttpContext, SessionKeys.HeatNetworkNameModelKey, new HeatNetworkNameModel { HeatNetworkName = hn?.Name! });

            // set name of the controller in the view bag
            ViewBag.ControllerName = nameof(ExistingHeatNetworkRegistrationController).Replace("Controller", string.Empty);
            this.ShowBackButton("ExistingNetworks", "UserManagement");
            ViewBag.HnId = hnid;
            ViewBag.OfgemIdCaption = GetOfgemIdCaption(hnid!);
            ViewBag.RegistrationSource = RegistrationSource.OFGEM;
            var model = _sessionHelper.GetFromSession<HeatNetworkChangeModel>(HttpContext, SessionKeys.HeatNetworkChangeViewModelSessionKey) ?? new HeatNetworkChangeModel();
            return View("HeatNetworkRegistration/HeatNetworkChangeCheck", model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult HeatNetworkChangeCheck(HeatNetworkChangeModel model)
        {
            this.ShowBackButton("ExistingNetworks", "UserManagement");
            var hnId = _sessionHelper.GetFromSession<string>(HttpContext, SessionKeys.HnId);
            ViewBag.HnId = hnId;
            ViewBag.OfgemIdCaption = GetOfgemIdCaption(hnId!);
            ViewBag.ControllerName = nameof(ExistingHeatNetworkRegistrationController).Replace("Controller", string.Empty);
            ViewBag.RegistrationSource = RegistrationSource.OFGEM;
            if (!ModelState.IsValid)
            {
                return View("HeatNetworkRegistration/HeatNetworkChangeCheck", model);
            }
            _sessionHelper.SaveToSession(HttpContext, SessionKeys.HeatNetworkChangeViewModelSessionKey, model);
            switch (model.HeatNetworkChange)
            {
                case "yes":
                    _sessionHelper.SaveToSession(HttpContext, SessionKeys.NetworkStatusModelKey, new NetworkStatusModel { BuildStatus = "NewAndExisting" });
                    return RedirectToAction("HeatNetworkEcNewAndExistingNetwork");
                case "no":                    
                default:
                    _sessionHelper.SaveToSession(HttpContext, SessionKeys.NetworkStatusModelKey, new NetworkStatusModel { BuildStatus = "Existing" });
                    return RedirectToAction("HeatNetworkEcExistingNetwork");
            }
        }

        [HttpGet]
        public IActionResult ExistingHeatNetworkOfgemSummary()
        {
            var hnId = _sessionHelper.GetFromSession<string>(HttpContext, SessionKeys.HnId);
            ViewBag.HnId = hnId;
            ViewBag.OfgemIdCaption = GetOfgemIdCaption(hnId!);
            ViewBag.ControllerName = nameof(ExistingHeatNetworkRegistrationController).Replace("Controller", string.Empty);
            ViewBag.RegistrationSource = RegistrationSource.OFGEM;
            this.ShowBackButton("HeatNetworkChangeCheck", "ExistingHeatNetworkRegistration");
            return View("HeatNetworkRegistration/ExistingHeatNetworkOfgemSummary");
        }

        public IActionResult HeatNetworkEcExistingNetwork()
        {
            var hnId = _sessionHelper.GetFromSession<string>(HttpContext, SessionKeys.HnId);
            ViewBag.HnId = hnId;
            ViewBag.OfgemIdCaption = GetOfgemIdCaption(hnId!);
            ViewBag.RegistrationSource = RegistrationSource.OFGEM;
            this.ShowBackButton("HeatNetworkChangeCheck", "ExistingHeatNetworkRegistration", new { hnid = hnId });

            var model = _sessionHelper.GetFromSession<NetworkSupplyTypeModel>(
                HttpContext,
                SessionKeys.NetworkSupplyTypeModelKey
            ) ?? new NetworkSupplyTypeModel();

            ViewBag.ControllerName = nameof(ExistingHeatNetworkRegistrationController)
                .Replace("Controller", string.Empty);

            ViewBag.PostMethod = "SaveEcExistingNetwork";

            return View("HeatNetworkRegistration/HeatNetworkEcNewOrExistingNetwork", model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult SaveEcExistingNetwork(NetworkSupplyTypeModel model)
        {
            var hnId = _sessionHelper.GetFromSession<string>(HttpContext, SessionKeys.HnId);
            ViewBag.HnId = hnId;
            ViewBag.OfgemIdCaption = GetOfgemIdCaption(hnId!);
            ViewBag.ControllerName = nameof(ExistingHeatNetworkRegistrationController)
                .Replace("Controller", string.Empty);
            ViewBag.RegistrationSource = RegistrationSource.OFGEM;
            if (!ModelState.IsValid)
            {
                this.ShowBackButton("HeatNetworkChangeCheck", "ExistingHeatNetworkRegistration");
                return View("HeatNetworkRegistration/HeatNetworkEcNewOrExistingNetwork", model);
            }
            if (model.EnergyCentreOption == "SuppliesMultipleBuildings" && string.IsNullOrWhiteSpace(model.MainEnergyCentreName))
            {
                ModelState.AddModelError(nameof(model.MainEnergyCentreName), "Provide the main energy centre name");
                this.ShowBackButton("HeatNetworkChangeCheck", "ExistingHeatNetworkRegistration");
                return View("HeatNetworkRegistration/HeatNetworkEcNewOrExistingNetwork", model);
            }
            else if (model.EnergyCentreOption != "SuppliesMultipleBuildings")
            {
                model.MainEnergyCentreName = null;
            }

            var energyCentreOption = model?.EnergyCentreOption;

            // Evaluate flags
            bool isCommunalHn = energyCentreOption == NullableOfEnergyCentreType.SuppliesOneCommunalBuildingOnly.ToString() ||
                                energyCentreOption == NullableOfEnergyCentreType.SingleCommunalBuildingSeparateDistrictNetwork.ToString();

            bool hasOwnEc = energyCentreOption == NullableOfEnergyCentreType.SuppliesMultipleBuildings.ToString() ||
                            energyCentreOption == NullableOfEnergyCentreType.SuppliesOneCommunalBuildingOnly.ToString();

            // Persist flags and model to session early
            _sessionHelper.SaveToSession(HttpContext, SessionKeys.IsCommualNetworkKey, isCommunalHn);
            _sessionHelper.SaveToSession(HttpContext, SessionKeys.HasOwnEnergyCentreKey, hasOwnEc);

            var existingNetworkSupplyTypeModel = _sessionHelper.GetFromSession<NetworkSupplyTypeModel>(
                HttpContext,
                SessionKeys.NetworkSupplyTypeModelKey
            );

            // If the selection changed, reset dependent connection/responsibility models
            if (existingNetworkSupplyTypeModel?.EnergyCentreOption != energyCentreOption)
            {
                _sessionHelper.ClearFromSession(HttpContext, SessionKeys.NetworkConnectionsModelKey);
                _sessionHelper.ClearFromSession(HttpContext, SessionKeys.CommunalBuildingResponsibilityModelKey);
                _sessionHelper.ClearFromSession(HttpContext, SessionKeys.DistrictNetworksResponsibilityModelKey);
            }

            _sessionHelper.SaveToSession(HttpContext, SessionKeys.NetworkSupplyTypeModelKey, model);

            // Check if this option matches either scenario requiring a preset connection summary flow
            bool isSingleCommunalOnly = energyCentreOption == NullableOfEnergyCentreType.SuppliesOneCommunalBuildingOnly.ToString();
            bool isSingleCommunalWithSeparateDistrict = energyCentreOption == NullableOfEnergyCentreType.SingleCommunalBuildingSeparateDistrictNetwork.ToString();

            var buildStatusModel = _sessionHelper.GetFromSession<NetworkStatusModel>(
                    HttpContext,
                    SessionKeys.NetworkStatusModelKey
                );

            if (isSingleCommunalOnly || isSingleCommunalWithSeparateDistrict)
            {
                var buildStatus = buildStatusModel?.BuildStatus;

                var connection = new NetworkConnectionsViewModel
                {
                    ExistingCommunalBuildings = 1,
                    ExistingOtherDistrictNetworks = isSingleCommunalWithSeparateDistrict ? 1 : (int?)null,
                    ShowExistingColumn = buildStatus == NullableOfNetworkBuildStatus.Existing.ToString() ||
                                         buildStatus == NullableOfNetworkBuildStatus.NewAndExisting.ToString(),
                    ShowNewColumn = buildStatus == NullableOfNetworkBuildStatus.New.ToString() ||
                                    buildStatus == NullableOfNetworkBuildStatus.NewAndExisting.ToString(),
                    ShowOtherDistrictNetworksRow = string.Equals(energyCentreOption,
                                                                 NullableOfEnergyCentreType.SuppliesMultipleBuildings.ToString(),
                                                                 StringComparison.OrdinalIgnoreCase)
                };

                _sessionHelper.SaveToSession(HttpContext, SessionKeys.NetworkConnectionsModelKey, connection);

                return RedirectToAction("HeatNetworkConnectionSummary", "ExistingHeatNetworkRegistration");
            }

            if (model!.EnergyCentreOption == "SuppliesMultipleBuildings" && buildStatusModel!.BuildStatus == NetworkBuildStatus.NewAndExisting.ToString())
            {
                return RedirectToAction("MainEcStatus", "ExistingHeatNetworkRegistration");
            }

            _sessionHelper.ClearFromSession(HttpContext, SessionKeys.MainEnergyCentreStatusModelKey);
            return RedirectToAction("HeatNetworkConnections", "ExistingHeatNetworkRegistration");
        }

        [HttpGet]
        public IActionResult MainEcStatus()
        {
            var hnId = _sessionHelper.GetFromSession<string>(HttpContext, SessionKeys.HnId);
            ViewBag.HnId = hnId;
            ViewBag.OfgemIdCaption = GetOfgemIdCaption(hnId!);
            ViewBag.RegistrationSource = RegistrationSource.OFGEM;
            var heatNetworkChangeModel = _sessionHelper.GetFromSession<HeatNetworkChangeModel>(HttpContext, SessionKeys.HeatNetworkChangeViewModelSessionKey);
            if (heatNetworkChangeModel?.HeatNetworkChange == "yes")
                this.ShowBackButton("HeatNetworkEcNewAndExistingNetwork", "ExistingHeatNetworkRegistration");
            else
                this.ShowBackButton("HeatNetworkEcExistingNetwork", "ExistingHeatNetworkRegistration");
            var sessionModel = _sessionHelper.GetFromSession<MainEnergyCentreStatusModel>(HttpContext, SessionKeys.MainEnergyCentreStatusModelKey);
            var model = sessionModel ?? new MainEnergyCentreStatusModel();
            ViewBag.ControllerName = nameof(ExistingHeatNetworkRegistrationController).Replace("Controller", string.Empty);

            return View("HeatNetworkRegistration/MainEcStatus", model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult MainEcStatus(MainEnergyCentreStatusModel model)
        {
            var hnId = _sessionHelper.GetFromSession<string>(HttpContext, SessionKeys.HnId);
            ViewBag.HnId = hnId;
            ViewBag.OfgemIdCaption = GetOfgemIdCaption(hnId!);
            ViewBag.ControllerName = nameof(ExistingHeatNetworkRegistrationController).Replace("Controller", string.Empty);
            ViewBag.RegistrationSource = RegistrationSource.OFGEM;
            if (!ModelState.IsValid)
            {
                var heatNetworkChangeModel = _sessionHelper.GetFromSession<HeatNetworkChangeModel>(HttpContext, SessionKeys.HeatNetworkChangeViewModelSessionKey);
                if (heatNetworkChangeModel?.HeatNetworkChange == "yes")
                    this.ShowBackButton("HeatNetworkEcNewAndExistingNetwork", "ExistingHeatNetworkRegistration");
                else
                    this.ShowBackButton("HeatNetworkEcExistingNetwork", "ExistingHeatNetworkRegistration");
                return View("HeatNetworkRegistration/MainEcStatus", model);
            }

            _sessionHelper.SaveToSession(HttpContext, SessionKeys.MainEnergyCentreStatusModelKey, model);

            return RedirectToAction("HeatNetworkConnections", "ExistingHeatNetworkRegistration");
        }

        public IActionResult HeatNetworkEcNewAndExistingNetwork()
        {
            var hnId = _sessionHelper.GetFromSession<string>(HttpContext, SessionKeys.HnId);
            ViewBag.HnId = hnId;
            ViewBag.OfgemIdCaption = GetOfgemIdCaption(hnId!);
            ViewBag.RegistrationSource = RegistrationSource.OFGEM;
            this.ShowBackButton("HeatNetworkChangeCheck", "ExistingHeatNetworkRegistration", new { hnid = hnId } );
            var model = _sessionHelper.GetFromSession<NetworkSupplyTypeModel>(
                HttpContext,
                SessionKeys.NetworkSupplyTypeModelKey
            ) ?? new NetworkSupplyTypeModel();
            ViewBag.ControllerName = nameof(ExistingHeatNetworkRegistrationController)
                .Replace("Controller", string.Empty);

            ViewBag.PostMethod = "SaveEcNewAndExistingNetwork";

            return View("HeatNetworkRegistration/HeatNetworkEcNewOrExistingNetwork", model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult SaveEcNewAndExistingNetwork(NetworkSupplyTypeModel model)
        {
            ViewBag.RegistrationSource = RegistrationSource.OFGEM;
            return SaveEcExistingNetwork(model);
        }

        [HttpGet]
        public IActionResult HeatNetworkConnections()
        {
            var hnId = _sessionHelper.GetFromSession<string>(HttpContext, SessionKeys.HnId);
            ViewBag.HnId = hnId;
            ViewBag.OfgemIdCaption = GetOfgemIdCaption(hnId!);
            ViewBag.ControllerName = nameof(ExistingHeatNetworkRegistrationController)
                .Replace("Controller", string.Empty);
            ViewBag.RegistrationSource = RegistrationSource.OFGEM;
            var statusModel = _sessionHelper.GetFromSession<NetworkStatusModel>(
                HttpContext,
                SessionKeys.NetworkStatusModelKey
            );
            var mainEcStatusSessionModel = _sessionHelper.GetFromSession<MainEnergyCentreStatusModel>(HttpContext, SessionKeys.MainEnergyCentreStatusModelKey);

            if (mainEcStatusSessionModel != null)
                this.ShowBackButton("MainEcStatus", "ExistingHeatNetworkRegistration");
            else if (statusModel?.BuildStatus == NullableOfNetworkBuildStatus.NewAndExisting.ToString())
                this.ShowBackButton("HeatNetworkEcNewAndExistingNetwork", "ExistingHeatNetworkRegistration");
            else
                this.ShowBackButton("HeatNetworkEcExistingNetwork", "ExistingHeatNetworkRegistration");

            var supplyTypeModel = _sessionHelper.GetFromSession<NetworkSupplyTypeModel>(
                HttpContext,
                SessionKeys.NetworkSupplyTypeModelKey
            );

            // Retrieve saved connections if user is navigating back
            var existingConnectionsModel = _sessionHelper.GetFromSession<NetworkConnectionsViewModel>(
                HttpContext,
                SessionKeys.NetworkConnectionsModelKey
            );

            var viewModel = existingConnectionsModel ?? new NetworkConnectionsViewModel();

            // Determine column visibility flags based on build status
            var buildStatus = statusModel?.BuildStatus;
            viewModel.ShowExistingColumn = buildStatus == NullableOfNetworkBuildStatus.Existing.ToString() || buildStatus == NullableOfNetworkBuildStatus.NewAndExisting.ToString();
            viewModel.ShowNewColumn = buildStatus == NullableOfNetworkBuildStatus.New.ToString() || buildStatus == NullableOfNetworkBuildStatus.NewAndExisting.ToString();

            // Determine row visibility: Show "Other district heat networks" row only when supplying multiple buildings
            var energyCentreOption = supplyTypeModel?.EnergyCentreOption;
            viewModel.ShowOtherDistrictNetworksRow = string.Equals(energyCentreOption, NullableOfEnergyCentreType.SuppliesMultipleBuildings.ToString(), StringComparison.OrdinalIgnoreCase);

            return View("HeatNetworkRegistration/TellUsAboutHeatNetworkConnections", viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult SaveHeatNetworkConnections(NetworkConnectionsViewModel model)
        {
            var hnId = _sessionHelper.GetFromSession<string>(HttpContext, SessionKeys.HnId);
            ViewBag.HnId = hnId;
            ViewBag.OfgemIdCaption = GetOfgemIdCaption(hnId!);
            ViewBag.ControllerName = nameof(ExistingHeatNetworkRegistrationController)
                .Replace("Controller", string.Empty);
            ViewBag.RegistrationSource = RegistrationSource.OFGEM;
            var buildStatusModel = _sessionHelper.GetFromSession<NetworkStatusModel>(
                    HttpContext,
                    SessionKeys.NetworkStatusModelKey
                );
            var heatNetworkChangeModel = _sessionHelper.GetFromSession<HeatNetworkChangeModel>(HttpContext, SessionKeys.HeatNetworkChangeViewModelSessionKey);
            // 1. Clear validation errors for inactive columns based on context flags
            if (!model.ShowExistingColumn)
            {
                ModelState.Remove(nameof(model.ExistingCommunalBuildings));
                ModelState.Remove(nameof(model.ExistingHousesOrMaisonettes));
                ModelState.Remove(nameof(model.ExistingNonDomesticBuildings));
                ModelState.Remove(nameof(model.ExistingMultiTenantedNonDomestic));
                ModelState.Remove(nameof(model.ExistingOtherDistrictNetworks));
            }

            if (!model.ShowNewColumn)
            {
                ModelState.Remove(nameof(model.NewCommunalBuildings));
                ModelState.Remove(nameof(model.NewHousesOrMaisonettes));
                ModelState.Remove(nameof(model.NewNonDomesticBuildings));
                ModelState.Remove(nameof(model.NewMultiTenantedNonDomestic));
                ModelState.Remove(nameof(model.NewOtherDistrictNetworks));
            }

            // 2. Clear validation errors for 'Other District Networks' row if hidden
            if (!model.ShowOtherDistrictNetworksRow)
            {
                ModelState.Remove(nameof(model.ExistingOtherDistrictNetworks));
                ModelState.Remove(nameof(model.NewOtherDistrictNetworks));
            }

            var statusModel = _sessionHelper.GetFromSession<NetworkStatusModel>(HttpContext, SessionKeys.NetworkStatusModelKey);

            var supplyTypeModel = _sessionHelper.GetFromSession<NetworkSupplyTypeModel>(HttpContext, SessionKeys.NetworkSupplyTypeModelKey);

            if (buildStatusModel?.BuildStatus == NetworkBuildStatus.NewAndExisting.ToString() && (supplyTypeModel?.EnergyCentreOption == NullableOfEnergyCentreType.SuppliesMultipleBuildings.ToString()
                || supplyTypeModel?.EnergyCentreOption == NullableOfEnergyCentreType.SeparateDistrictNetworkMultipleBuildings.ToString()))
            {
                // Calculate total sum of connections across all fields (handling potential nulls safely)
                var sumOfConnections = (model.NewCommunalBuildings ?? 0) +
                                        (model.NewHousesOrMaisonettes ?? 0) +
                                        (model.NewNonDomesticBuildings ?? 0) +
                                        (model.NewMultiTenantedNonDomestic ?? 0) +
                                        (model.NewOtherDistrictNetworks ?? 0);

                // Rule 2.a: Total connections less than 2
                // Rule 2.b: Exactly 1 communal building and all other connections are 0 (which also results in sum = 1 < 2)
                if (sumOfConnections < 2)
                {
                    ModelState.AddModelError(nameof(model.NewCommunalBuildings), "You indicated multiple buildings. Enter a minimum of 2 connections.");
                }
            }

            if (buildStatusModel?.BuildStatus == NetworkBuildStatus.Existing.ToString() && (supplyTypeModel?.EnergyCentreOption == NullableOfEnergyCentreType.SuppliesMultipleBuildings.ToString()
                || supplyTypeModel?.EnergyCentreOption == NullableOfEnergyCentreType.SeparateDistrictNetworkMultipleBuildings.ToString()))
            {
                // Calculate total sum of connections across all fields (handling potential nulls safely)
                var sumOfConnections = (model.ExistingCommunalBuildings ?? 0) +
                                        (model.ExistingHousesOrMaisonettes ?? 0) +
                                        (model.ExistingNonDomesticBuildings ?? 0) +
                                        (model.ExistingMultiTenantedNonDomestic ?? 0) +
                                        (model.ExistingOtherDistrictNetworks ?? 0);

                // Rule 2.a: Total connections less than 2
                // Rule 2.b: Exactly 1 communal building and all other connections are 0 (which also results in sum = 1 < 2)
                if (sumOfConnections < 2)
                {
                    ModelState.AddModelError(nameof(model.ExistingCommunalBuildings), "You indicated multiple buildings. Enter a minimum of 2 connections.");
                }
            }

            if (supplyTypeModel?.EnergyCentreOption == NullableOfEnergyCentreType.SeparateDistrictNetworkMultipleBuildings.ToString())
            {

                model.ExistingOtherDistrictNetworks = 1;

                if (statusModel?.BuildStatus == NullableOfNetworkBuildStatus.NewAndExisting.ToString())
                {
                    model.NewOtherDistrictNetworks = 1;
                }
            }

            // 3. Handle model validation failure
            if (!ModelState.IsValid)
            {
                TempData["ErrorSummary"] = "CustomErrorSummary";
                var mainEcStatusSessionModel = _sessionHelper.GetFromSession<MainEnergyCentreStatusModel>(HttpContext, SessionKeys.MainEnergyCentreStatusModelKey);

                if (mainEcStatusSessionModel != null)
                    this.ShowBackButton("MainEcStatus", "ExistingHeatNetworkRegistration");
                else if (statusModel?.BuildStatus == NullableOfNetworkBuildStatus.NewAndExisting.ToString())
                    this.ShowBackButton("HeatNetworkEcNewAndExistingNetwork", "ExistingHeatNetworkRegistration");
                else
                    this.ShowBackButton("HeatNetworkEcExistingNetwork", "ExistingHeatNetworkRegistration");
                return View("HeatNetworkRegistration/TellUsAboutHeatNetworkConnections", model);
            }

            // 4. Save connections data to session
            _sessionHelper.SaveToSession(HttpContext, SessionKeys.NetworkConnectionsModelKey, model);
                        
            // 5. Check new communal buildings count for conditional routing
            int newCommunalBuildings = model.NewCommunalBuildings ?? 0;
            int newOtherDistricBuildings = model.NewOtherDistrictNetworks ?? 0;

            if (newCommunalBuildings > 0)
            {
                return RedirectToAction("CommunalBuildingResponsibility", "ExistingHeatNetworkRegistration");
            }
            else if (newOtherDistricBuildings > 0)
            {
                return RedirectToAction("DistrictNetworksResponsibility", "ExistingHeatNetworkRegistration");
            }                    

            return RedirectToAction("HeatNetworkConnectionSummary", "ExistingHeatNetworkRegistration");
        }

        [HttpGet]
        public IActionResult CommunalBuildingResponsibility()
        {
            var hnId = _sessionHelper.GetFromSession<string>(HttpContext, SessionKeys.HnId);
            ViewBag.HnId = hnId;
            ViewBag.OfgemIdCaption = GetOfgemIdCaption(hnId!);
            this.ShowBackButton("HeatNetworkConnections", "ExistingHeatNetworkRegistration");
            ViewBag.RegistrationSource = RegistrationSource.OFGEM;
            ViewBag.ControllerName = nameof(ExistingHeatNetworkRegistrationController)
                .Replace("Controller", string.Empty);

            var connectionsModel = _sessionHelper.GetFromSession<NetworkConnectionsViewModel>(
                HttpContext,
                SessionKeys.NetworkConnectionsModelKey
            );

            var existingModel = _sessionHelper.GetFromSession<CommunalBuildingResponsibilityViewModel>(
                HttpContext,
                SessionKeys.CommunalBuildingResponsibilityModelKey
            );

            // If first visit, create new model (defaults ResponsibleCommunalNetworks to 1)
            var viewModel = existingModel ?? new CommunalBuildingResponsibilityViewModel();

            viewModel.MaxAllowedCommunalBuildings = connectionsModel?.NewCommunalBuildings ?? 0;

            return View("HeatNetworkRegistration/CommunalBuildingResponsibility", viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult SaveCommunalBuildingResponsibility(CommunalBuildingResponsibilityViewModel model)
        {
            var hnId = _sessionHelper.GetFromSession<string>(HttpContext, SessionKeys.HnId);
            ViewBag.HnId = hnId;
            ViewBag.OfgemIdCaption = GetOfgemIdCaption(hnId!);
            ViewBag.ControllerName = nameof(ExistingHeatNetworkRegistrationController)
                .Replace("Controller", string.Empty);
            ViewBag.RegistrationSource = RegistrationSource.OFGEM;
            var connectionsModel = _sessionHelper.GetFromSession<NetworkConnectionsViewModel>(
                HttpContext,
                SessionKeys.NetworkConnectionsModelKey
            );

            int maxAllowed = connectionsModel?.NewCommunalBuildings ?? 0;
            model.MaxAllowedCommunalBuildings = maxAllowed;

            // Validate that the value entered does not exceed total new communal buildings
            if (model.ResponsibleCommunalNetworks.HasValue && model.ResponsibleCommunalNetworks.Value > maxAllowed)
            {
                ModelState.AddModelError(
                    nameof(model.ResponsibleCommunalNetworks),
                    $"You can't exceed the number of new communal building connections you previously provided: {maxAllowed}"
                );
            }

            if (!ModelState.IsValid)
            {
                this.ShowBackButton("HeatNetworkConnections", "ExistingHeatNetworkRegistration");
                return View("HeatNetworkRegistration/CommunalBuildingResponsibility", model);
            }

            // Save to session (saves 0, 1, or whatever valid number the user posted)
            _sessionHelper.SaveToSession(HttpContext, SessionKeys.CommunalBuildingResponsibilityModelKey, model);

            var supplyTypeModel = _sessionHelper.GetFromSession<NetworkSupplyTypeModel>(HttpContext, SessionKeys.NetworkSupplyTypeModelKey);

            // Skip this step if there are no new district networks to report
            if (connectionsModel == null || (connectionsModel.NewOtherDistrictNetworks ?? 0) < 1)
            {
                return RedirectToAction("HeatNetworkConnectionSummary", "ExistingHeatNetworkRegistration");
            }

            if (supplyTypeModel?.EnergyCentreOption == NullableOfEnergyCentreType.SeparateDistrictNetworkMultipleBuildings.ToString())
            {
                return RedirectToAction("HeatNetworkConnectionSummary", "ExistingHeatNetworkRegistration");
            }

            return RedirectToAction("DistrictNetworksResponsibility", "ExistingHeatNetworkRegistration");
        }

        [HttpGet]
        public IActionResult DistrictNetworksResponsibility()
        {
            var hnId = _sessionHelper.GetFromSession<string>(HttpContext, SessionKeys.HnId);
            ViewBag.HnId = hnId;
            ViewBag.OfgemIdCaption = GetOfgemIdCaption(hnId!);
            var connectionsModel = _sessionHelper.GetFromSession<NetworkConnectionsViewModel>(
                HttpContext,
                SessionKeys.NetworkConnectionsModelKey
            );
            ViewBag.RegistrationSource = RegistrationSource.OFGEM;
            if (connectionsModel?.NewCommunalBuildings > 0)
            {
                this.ShowBackButton("CommunalBuildingResponsibility", "ExistingHeatNetworkRegistration");
            }
            else
            {
                this.ShowBackButton("HeatNetworkConnections", "ExistingHeatNetworkRegistration");
            }

            ViewBag.ControllerName = nameof(ExistingHeatNetworkRegistrationController)
                .Replace("Controller", string.Empty);

            var existingModel = _sessionHelper.GetFromSession<DistrictNetworksResponsibilityViewModel>(
                HttpContext,
                SessionKeys.DistrictNetworksResponsibilityModelKey
            );

            var viewModel = existingModel ?? new DistrictNetworksResponsibilityViewModel();

            viewModel.MaxAllowedDistrictNetworks = connectionsModel?.NewOtherDistrictNetworks ?? 0;

            return View("HeatNetworkRegistration/DistrictNetworksResponsibility", viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult DistrictNetworksResponsibility(DistrictNetworksResponsibilityViewModel model)
        {
            var hnId = _sessionHelper.GetFromSession<string>(HttpContext, SessionKeys.HnId);
            ViewBag.HnId = hnId;
            ViewBag.OfgemIdCaption = GetOfgemIdCaption(hnId!);
            ViewBag.ControllerName = nameof(ExistingHeatNetworkRegistrationController).Replace("Controller", string.Empty);
            var connectionsModel = _sessionHelper.GetFromSession<NetworkConnectionsViewModel>(
                HttpContext,
                SessionKeys.NetworkConnectionsModelKey
            );
            ViewBag.RegistrationSource = RegistrationSource.OFGEM;
            int maxAllowed = connectionsModel?.NewOtherDistrictNetworks ?? 0;
            model.MaxAllowedDistrictNetworks = maxAllowed;

            if (model.ResponsibleDistrictNetworks.HasValue && model.ResponsibleDistrictNetworks.Value > maxAllowed)
            {
                ModelState.AddModelError(
                    nameof(model.ResponsibleDistrictNetworks),
                    $"You can't exceed the number of new other district connections you previously provided: {maxAllowed}"
                );
            }

            if (!ModelState.IsValid)
            {
                if (connectionsModel?.NewCommunalBuildings > 0)
                {
                    this.ShowBackButton("CommunalBuildingResponsibility", "ExistingHeatNetworkRegistration");
                }
                else
                {
                    this.ShowBackButton("HeatNetworkConnections", "ExistingHeatNetworkRegistration");
                }
                return View("HeatNetworkRegistration/DistrictNetworksResponsibility", model);
            }

            // Save to session and navigate to next step
            _sessionHelper.SaveToSession(
                HttpContext,
                SessionKeys.DistrictNetworksResponsibilityModelKey,
                model
            );

            return RedirectToAction("HeatNetworkConnectionSummary", "ExistingHeatNetworkRegistration");
        }

        [HttpGet]
        public IActionResult HeatNetworkConnectionSummary()
        {
            var hnId = _sessionHelper.GetFromSession<string>(HttpContext, SessionKeys.HnId);
            ViewBag.HnId = hnId;
            ViewBag.OfgemIdCaption = GetOfgemIdCaption(hnId!);
            var connectionsModel = _sessionHelper.GetFromSession<NetworkConnectionsViewModel>(
                HttpContext,
                SessionKeys.NetworkConnectionsModelKey
            );

            var energyCentreModel = _sessionHelper.GetFromSession<NetworkSupplyTypeModel>(
                HttpContext,
                SessionKeys.NetworkSupplyTypeModelKey
            );

            ViewBag.ChangeAction = "HeatNetworkConnections";
            ViewBag.RegistrationSource = RegistrationSource.OFGEM;
            var energyCentreOption = energyCentreModel?.EnergyCentreOption ?? string.Empty;

            // Dynamic back button depending on whether communal building responsibility was required
            if (energyCentreOption == NullableOfEnergyCentreType.SuppliesOneCommunalBuildingOnly.ToString()
                || energyCentreOption == NullableOfEnergyCentreType.SingleCommunalBuildingSeparateDistrictNetwork.ToString())
            {
                this.ShowBackButton("HeatNetworkEcExistingNetwork", "ExistingHeatNetworkRegistration");
                ViewBag.ChangeAction = "HeatNetworkEcExistingNetwork";
            }
            else if ((connectionsModel?.NewOtherDistrictNetworks ?? 0) > 0)
            {
                this.ShowBackButton("DistrictNetworksResponsibility", "ExistingHeatNetworkRegistration");
            }
            else if ((connectionsModel?.NewCommunalBuildings ?? 0) > 0)
            {
                this.ShowBackButton("CommunalBuildingResponsibility", "ExistingHeatNetworkRegistration");
            }
            else
            {
                bool isSingleCommunalOnly = energyCentreOption == NullableOfEnergyCentreType.SuppliesOneCommunalBuildingOnly.ToString();
                bool isSingleCommunalWithSeparateDistrict = energyCentreOption == NullableOfEnergyCentreType.SingleCommunalBuildingSeparateDistrictNetwork.ToString();

                if (isSingleCommunalOnly || isSingleCommunalWithSeparateDistrict)
                {
                    this.ShowBackButton("HeatNetworkEcExistingNetwork", "ExistingHeatNetworkRegistration");
                }
                else
                {
                    this.ShowBackButton("HeatNetworkConnections", "ExistingHeatNetworkRegistration");
                }
            }


            ViewBag.ControllerName = nameof(ExistingHeatNetworkRegistrationController)
                .Replace("Controller", string.Empty);

            var responsibilityModel = _sessionHelper.GetFromSession<CommunalBuildingResponsibilityViewModel>(
                HttpContext,
                SessionKeys.CommunalBuildingResponsibilityModelKey
            );

            var statusModel = _sessionHelper.GetFromSession<NetworkStatusModel>(HttpContext, SessionKeys.NetworkStatusModelKey);

            var viewModel = new HeatNetworkConnectionSummaryViewModel
            {
                Connections = connectionsModel ?? new NetworkConnectionsViewModel(),
                EnergyCentreOption = energyCentreModel?.EnergyCentreOption ?? string.Empty,
                Responsibility = responsibilityModel,
                NetworkStatus = statusModel
            };

            return View("HeatNetworkRegistration/HeatNetworkConnectionSummary", viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult SaveHeatNetworkConnectionSummary()
        {
            var hnId = _sessionHelper.GetFromSession<string>(HttpContext, SessionKeys.HnId);
            ViewBag.HnId = hnId;
            ViewBag.OfgemIdCaption = GetOfgemIdCaption(hnId!);
            ViewBag.ControllerName = nameof(ExistingHeatNetworkRegistrationController)
                .Replace("Controller", string.Empty);
            ViewBag.RegistrationSource = RegistrationSource.OFGEM;
            // Save summary confirmation state if required and redirect to next registration step
            _sessionHelper.SaveToSession(HttpContext, "backActionFromHnName", "HeatNetworkConnectionSummary");
            return RedirectToAction("HeatNetworkName", "ExistingHeatNetworkRegistration");
        }

        [HttpGet]
        public IActionResult HeatNetworkName()
        {
            var hnId = _sessionHelper.GetFromSession<string>(HttpContext, SessionKeys.HnId);
            ViewBag.HnId = hnId;
            ViewBag.OfgemIdCaption = GetOfgemIdCaption(hnId!);
            ViewBag.RegistrationSource = RegistrationSource.OFGEM;
            var backAction = _sessionHelper.GetFromSession<string>(HttpContext, "backActionFromHnName");
            this.ShowBackButton(backAction);
            ViewBag.ControllerName = nameof(ExistingHeatNetworkRegistrationController).Replace("Controller", string.Empty);
            var heatNetworkNameModel = _sessionHelper.GetFromSession<HeatNetworkNameModel>(HttpContext, SessionKeys.HeatNetworkNameModelKey) ?? new HeatNetworkNameModel();

            return View("HeatNetworkRegistration/HeatNetworkName", heatNetworkNameModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult HeatNetworkName(HeatNetworkNameModel model)
        {
            var hnId = _sessionHelper.GetFromSession<string>(HttpContext, SessionKeys.HnId);
            ViewBag.HnId = hnId;
            ViewBag.OfgemIdCaption = GetOfgemIdCaption(hnId!);
            ViewBag.ControllerName = nameof(ExistingHeatNetworkRegistrationController).Replace("Controller", string.Empty);
            var backAction = _sessionHelper.GetFromSession<string>(HttpContext, "backActionFromHnName");
            this.ShowBackButton(backAction);
            ViewBag.RegistrationSource = RegistrationSource.OFGEM;
            if (!ModelState.IsValid)
            {
                return View("HeatNetworkRegistration/HeatNetworkName", model);
            }
            _sessionHelper.SaveToSession<HeatNetworkNameModel>(HttpContext, SessionKeys.HeatNetworkNameModelKey, model);

            return RedirectToAction("DoesHNHaveAPostcode", "ExistingHeatNetworkRegistration");
        }

        #region address input
        [HttpGet]
        public IActionResult DoesHNHaveAPostcode()
        {
            this.ShowBackButton("HeatNetworkName", "ExistingHeatNetworkRegistration");
            ViewBag.ControllerName = nameof(ExistingHeatNetworkRegistrationController).Replace("Controller", string.Empty);
            ViewBag.RegistrationSource = RegistrationSource.OFGEM;
            var hnId = _sessionHelper.GetFromSession<string>(HttpContext, SessionKeys.HnId);
            ViewBag.HnId = hnId;
            ViewBag.OfgemIdCaption = GetOfgemIdCaption(hnId!);
            NetworkSupplyTypeModel networkSupplyTypeModel = _sessionHelper.GetFromSession<NetworkSupplyTypeModel>(HttpContext, SessionKeys.NetworkSupplyTypeModelKey);

            var addressFor =
                networkSupplyTypeModel?.EnergyCentreOption == NullableOfEnergyCentreType.SuppliesMultipleBuildings.ToString() ? "main energy centre" :
                networkSupplyTypeModel?.EnergyCentreOption == NullableOfEnergyCentreType.SuppliesOneCommunalBuildingOnly.ToString() ? "energy centre" : "heat network";

            _sessionHelper.SaveToSession<string>(HttpContext, "addressFor", addressFor);
            ViewBag.addressFor = addressFor;
            var model = _sessionHelper.GetFromSession<DoesHNHaveAPostcodeViewModel>(HttpContext, SessionKeys.DoesHNHaveAPostcodeViewModelKey) ?? new DoesHNHaveAPostcodeViewModel();
            return View("HeatNetworkRegistration/DoesHNHaveAPostcode", model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DoesHNHaveAPostcode(DoesHNHaveAPostcodeViewModel model)
        {
            this.ShowBackButton("HeatNetworkName", "ExistingHeatNetworkRegistration");
            ViewBag.ControllerName = nameof(ExistingHeatNetworkRegistrationController).Replace("Controller", string.Empty);
            ViewBag.addressFor = _sessionHelper.GetFromSession<string>(HttpContext, "addressFor");
            ViewBag.RegistrationSource = RegistrationSource.OFGEM;
            var hnId = _sessionHelper.GetFromSession<string>(HttpContext, SessionKeys.HnId);
            ViewBag.HnId = hnId;
            ViewBag.OfgemIdCaption = GetOfgemIdCaption(hnId!);
            if (!ModelState.IsValid)
            {
                return View("HeatNetworkRegistration/DoesHNHaveAPostcode", model);
            }

            if (model.HasPostcode == false)
            {
                model.Postcode = null;
                _sessionHelper.SaveToSession<DoesHNHaveAPostcodeViewModel>(HttpContext, SessionKeys.DoesHNHaveAPostcodeViewModelKey, model);
                _sessionHelper.SaveToSession<AddressByStreetOrTownModel>(HttpContext, SessionKeys.AddressByStreetOrTownModelSessionKey, null);
                _sessionHelper.SaveToSession<SearchAddressByPostcodeModel>(HttpContext, SessionKeys.SearchAddressByPostcodeModelSessionKey, null);
                _sessionHelper.SaveToSession<HeatNetworkLocationModel>(HttpContext, SessionKeys.HeatNetworkLocationModelKey, null);
                return RedirectToAction("ECCoordinates", "ExistingHeatNetworkRegistration");
            }
            else
            {
                SearchAddressByPostcodeModel results = await _addressLookUpService.PostcodeLookupAsync(model.Postcode);
                model.Postcode = model.Postcode?.ToUpperInvariant().Trim();
                if (results == null || results.Addresses == null || results.Addresses.Length == 0)
                {
                    ModelState.AddModelError(string.Empty, "Unable to retrieve address data for this postcode. Please try again later");
                    return View("HeatNetworkRegistration/DoesHNHaveAPostcode", model);
                }
                results.Addresses = results.Addresses
                    .Select(address => Utility.CapitalizeCommaSeparated(address))
                    .ToArray();
                _sessionHelper.SaveToSession<DoesHNHaveAPostcodeViewModel>(HttpContext, SessionKeys.DoesHNHaveAPostcodeViewModelKey, model);
                _sessionHelper.SaveToSession<SearchAddressByPostcodeModel>(HttpContext, SessionKeys.SearchAddressByPostcodeModelSessionKey, results);

                return RedirectToAction("SearchByPostcodeResults", "ExistingHeatNetworkRegistration");
            }
        }

        [HttpGet]
        public IActionResult SearchByPostcodeResults()
        {
            this.ShowBackButton("DoesHNHaveAPostcode", "ExistingHeatNetworkRegistration");
            ViewBag.ControllerName = nameof(ExistingHeatNetworkRegistrationController).Replace("Controller", string.Empty);
            ViewBag.addressFor = _sessionHelper.GetFromSession<string>(HttpContext, "addressFor");
            ViewBag.RegistrationSource = RegistrationSource.OFGEM;
            var hnId = _sessionHelper.GetFromSession<string>(HttpContext, SessionKeys.HnId);
            ViewBag.HnId = hnId;
            ViewBag.OfgemIdCaption = GetOfgemIdCaption(hnId!);
            SearchAddressByPostcodeModel model = _sessionHelper.GetFromSession<SearchAddressByPostcodeModel>(HttpContext, SessionKeys.SearchAddressByPostcodeModelSessionKey);

            if (model == null)
            {
                _logger.LogError("SearchAddressByPostcodeModel is null.");
                return View("HeatNetworkRegistration/DoesHNHaveAPostcode");
            }
            return View("HeatNetworkRegistration/SearchByPostcodeResults", model);
        }

        [HttpGet]
        public IActionResult SelectAddress(string selectedAddress)
        {
            ViewBag.ControllerName = nameof(ExistingHeatNetworkRegistrationController).Replace("Controller", string.Empty);
            var addressmodel = _sessionHelper.GetFromSession<SearchAddressByPostcodeModel>(HttpContext, SessionKeys.SearchAddressByPostcodeModelSessionKey);
            ViewBag.RegistrationSource = RegistrationSource.OFGEM;
            var hnId = _sessionHelper.GetFromSession<string>(HttpContext, SessionKeys.HnId);
            ViewBag.HnId = hnId;
            ViewBag.OfgemIdCaption = GetOfgemIdCaption(hnId!);
            if (addressmodel == null)
            {
                _logger.LogError("SearchAddressByPostcodeModel not found in session.");
                return BadRequest("Session expired or invalid. Please try again.");
            }
            addressmodel.SelectedFullAddress = Utility.CapitalizeCommaSeparated(selectedAddress);
            var addressParts = addressmodel.SelectedFullAddress.Split(",");
            if (addressParts.Length < 3)
            {
                var sanitizedAddress = selectedAddress?
                    .Replace("\r", " ")
                    .Replace("\n", " ");
                _logger.LogError("Malformed address received: {Address}", sanitizedAddress);
                return BadRequest("Selected address is not in the expected format. It must contain at least street, town/city, and postcode.");
            }

            var model = new AddressByStreetOrTownModel
            {
                StreetAddress = string.Join(",", addressParts.Take(addressParts.Length - 2)).Trim() ?? string.Empty,
                TownOrCity = addressParts[addressParts.Length - 2].Trim() ?? string.Empty,
                Postalcode = (addressParts[addressParts.Length - 1]).ToUpper().Trim() ?? string.Empty,
                Country = "United Kingdom" ?? string.Empty,
                Fulladdress = addressmodel.SelectedFullAddress
            };
            // Save the new model to session
            _sessionHelper.SaveToSession<AddressByStreetOrTownModel>(HttpContext, SessionKeys.AddressByStreetOrTownModelSessionKey, model);
            return RedirectToAction("ConfirmAddress", "ExistingHeatNetworkRegistration");
        }

        [HttpGet]
        public IActionResult AddressManualEntry()
        {
            this.ShowBackButton("DoesHNHaveAPostcode", "ExistingHeatNetworkRegistration");
            ViewBag.ControllerName = nameof(ExistingHeatNetworkRegistrationController).Replace("Controller", string.Empty);
            ViewBag.addressFor = _sessionHelper.GetFromSession<string>(HttpContext, "addressFor");
            ViewBag.RegistrationSource = RegistrationSource.OFGEM;
            var model = _sessionHelper.GetFromSession<HeatNetworkLocationModel>(HttpContext, SessionKeys.HeatNetworkLocationModelKey)?.HNAddressByStreet ?? new AddressByStreetOrTownModel { Country = "United Kingdom" };
            return View("HeatNetworkRegistration/AddressManualEntry", model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult AddressManualEntry(AddressByStreetOrTownModel model)
        {
            this.ShowBackButton("DoesHNHaveAPostcode", "ExistingHeatNetworkRegistration");
            ViewBag.ControllerName = nameof(ExistingHeatNetworkRegistrationController).Replace("Controller", string.Empty);
            ViewBag.addressFor = _sessionHelper.GetFromSession<string>(HttpContext, "addressFor");
            ViewBag.RegistrationSource = RegistrationSource.OFGEM;
            if (string.IsNullOrEmpty(model.Postalcode))
            {
                ModelState.AddModelError(nameof(model.Postalcode), "Enter the postcode");
            }

            if (!ModelState.IsValid)
            {
                return View("HeatNetworkRegistration/AddressManualEntry", model);
            }
            var addressParts = new[] { model.StreetAddress, model.TownOrCity, model.Postalcode.ToUpper(), model.Country }
                .Where(part => !string.IsNullOrWhiteSpace(part));
            model.Fulladdress = string.Join(", ", addressParts);
            var heatNetworkLocationModel = _sessionHelper.GetFromSession<HeatNetworkLocationModel>(HttpContext, SessionKeys.HeatNetworkLocationModelKey) ?? new HeatNetworkLocationModel();
            heatNetworkLocationModel.HNAddressByStreet = model;
            _sessionHelper.SaveToSession(HttpContext, SessionKeys.HeatNetworkLocationModelKey, heatNetworkLocationModel);

            return RedirectToAction("ECCoordinates", "ExistingHeatNetworkRegistration");
        }

        [HttpGet]
        public IActionResult ConfirmAddress()
        {
            ViewBag.ControllerName = nameof(ExistingHeatNetworkRegistrationController).Replace("Controller", string.Empty);
            ViewBag.RegistrationSource = RegistrationSource.OFGEM;
            var hnId = _sessionHelper.GetFromSession<string>(HttpContext, SessionKeys.HnId);
            ViewBag.HnId = hnId;
            ViewBag.OfgemIdCaption = GetOfgemIdCaption(hnId!);
            var model = _sessionHelper.GetFromSession<AddressByStreetOrTownModel>(HttpContext, SessionKeys.AddressByStreetOrTownModelSessionKey);
            return View("HeatNetworkRegistration/ConfirmAddress", model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ConfirmAddress(AddressByStreetOrTownModel model)
        {
            ViewBag.ControllerName = nameof(ExistingHeatNetworkRegistrationController).Replace("Controller", string.Empty);
            ViewBag.RegistrationSource = RegistrationSource.OFGEM;
            var hnId = _sessionHelper.GetFromSession<string>(HttpContext, SessionKeys.HnId);
            ViewBag.HnId = hnId;
            ViewBag.OfgemIdCaption = GetOfgemIdCaption(hnId!);
            return RedirectToAction("SaveHNAddressByPostcode", "ExistingHeatNetworkRegistration");
        }
        #endregion

        [HttpGet]
        public IActionResult SaveHNAddressByPostcode()
        {
            ViewBag.ControllerName = nameof(ExistingHeatNetworkRegistrationController).Replace("Controller", string.Empty);
            ViewBag.RegistrationSource = RegistrationSource.OFGEM;
            var hnId = _sessionHelper.GetFromSession<string>(HttpContext, SessionKeys.HnId);
            ViewBag.HnId = hnId;
            ViewBag.OfgemIdCaption = GetOfgemIdCaption(hnId!);
            var model = _sessionHelper.GetFromSession<AddressByStreetOrTownModel>(HttpContext, SessionKeys.AddressByStreetOrTownModelSessionKey) ?? new AddressByStreetOrTownModel();
            var doesHnHaveAPostcodeModel = _sessionHelper.GetFromSession<DoesHNHaveAPostcodeViewModel>(HttpContext, SessionKeys.DoesHNHaveAPostcodeViewModelKey);
            HeatNetworkLocationModel heatNetworkLocationModel;
            if (doesHnHaveAPostcodeModel?.HasPostcode == true)
            {
                heatNetworkLocationModel = _sessionHelper.GetFromSession<HeatNetworkLocationModel>(HttpContext, SessionKeys.HeatNetworkLocationModelKey) ?? new HeatNetworkLocationModel { HNAddressByStreet = new AddressByStreetOrTownModel() };
                heatNetworkLocationModel.HNAddressByStreet = model;
            }
            else
            {
                heatNetworkLocationModel = null;
            }
            _sessionHelper.SaveToSession(HttpContext, SessionKeys.HeatNetworkLocationModelKey, heatNetworkLocationModel);
            return RedirectToAction("ECCoordinates", "ExistingHeatNetworkRegistration");
        }

        #region Coordinates input
        [HttpGet]
        public IActionResult ECCoordinates()
        {
            ViewBag.ControllerName = nameof(ExistingHeatNetworkRegistrationController).Replace("Controller", string.Empty);
            ViewBag.RegistrationSource = RegistrationSource.OFGEM;
            var hnId = _sessionHelper.GetFromSession<string>(HttpContext, SessionKeys.HnId);
            ViewBag.HnId = hnId;
            ViewBag.OfgemIdCaption = GetOfgemIdCaption(hnId!);
            var isCommunalHn = _sessionHelper.GetFromSession<bool>(HttpContext, SessionKeys.IsCommualNetworkKey);
            var hasOwnEc = _sessionHelper.GetFromSession<bool>(HttpContext, SessionKeys.HasOwnEnergyCentreKey);

            this.ShowBackButton("DoesHNHaveAPostcode", "ExistingHeatNetworkRegistration");
            ViewBag.addressFor = _sessionHelper.GetFromSession<string>(HttpContext, "addressFor");
            //Todo: this need fixing when we do the existing journey, for now we will just use the same question for both with and without EC
            ViewBag.QuestionForWithEC = $"What are the {ViewBag.addressFor}'s grid coordinates?";
            ViewBag.QuestionForWithoutEC = $"What are the {ViewBag.addressFor}'s grid coordinates?";
            ViewBag.WithEc = hasOwnEc;
            var model = _sessionHelper.GetFromSession<ECDetailsModel>(HttpContext, SessionKeys.ECDetailsModelSessionKey) ?? new ECDetailsModel { ECAddressByLatLong = new AddressByLatLongModel() };
            return View("HeatNetworkRegistration/ECCoordinates", model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ECCoordinates(ECDetailsModel model)
        {
            ViewBag.ControllerName = nameof(ExistingHeatNetworkRegistrationController).Replace("Controller", string.Empty);
            ViewBag.RegistrationSource = RegistrationSource.OFGEM;
            var hnId = _sessionHelper.GetFromSession<string>(HttpContext, SessionKeys.HnId);
            ViewBag.HnId = hnId;
            ViewBag.OfgemIdCaption = GetOfgemIdCaption(hnId!);
            var isCommunalHn = _sessionHelper.GetFromSession<IsHnTypeCommunalViewModel>(HttpContext, SessionKeys.IsHnTypeCommunalViewModel)?.IsHnTypeCommunal ?? false;
            bool hasOwnEc = isCommunalHn
                ? (_sessionHelper.GetFromSession<DoesCommunalHnHaveOwnEcViewModel>(HttpContext, SessionKeys.DoesCommunalHnHaveOwnEcViewModel)?.HasOwnEc == true)
                : (_sessionHelper.GetFromSession<DoesDistrictHnHaveOwnEcViewModel>(HttpContext, SessionKeys.DoesDistrictHnHaveOwnEcViewModel)?.HasOwnEc == true);
            this.ShowBackButton(!isCommunalHn && !hasOwnEc ? "HeatNetworkName" : "DoesHNHaveAPostcode", "ExistingHeatNetworkRegistration");
            ViewBag.addressFor = _sessionHelper.GetFromSession<string>(HttpContext, "addressFor");
            ViewBag.QuestionForWithEC = $"What are the {ViewBag.addressFor}'s grid coordinates?";
            ViewBag.QuestionForWithoutEC = $"What are the {ViewBag.addressFor}'s grid coordinates?";
            ViewBag.WithEc = hasOwnEc;
            if (!ModelState.IsValid)
            {
                return View("HeatNetworkRegistration/ECCoordinates", model);
            }

            // Try to split and parse the LatitudeLongitude value
            var raw = model.LatitudeLongitude;
            if (!string.IsNullOrWhiteSpace(raw))
            {
                var parts = raw.Split(',', System.StringSplitOptions.RemoveEmptyEntries | System.StringSplitOptions.TrimEntries);

                if (parts.Length != 2
                    || !decimal.TryParse(parts[0], NumberStyles.Float | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var lat)
                    || !decimal.TryParse(parts[1], NumberStyles.Float | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var lon))
                {
                    ModelState.AddModelError(nameof(model.LatitudeLongitude),
                        "Enter the latitude and longitude in the correct format");
                    return View("HeatNetworkRegistration/ECCoordinates", model);
                }

                // Populate nested AddressByLatLongModel
                model.ECAddressByLatLong.Latitude = lat;
                model.ECAddressByLatLong.Longitude = lon;
            }

            _sessionHelper.SaveToSession(HttpContext, SessionKeys.ECDetailsModelSessionKey, model);
            var heatNetworkChangeModel = _sessionHelper.GetFromSession<HeatNetworkChangeModel>(HttpContext, SessionKeys.HeatNetworkChangeViewModelSessionKey);
            if (heatNetworkChangeModel?.HeatNetworkChange == "yes")
                return RedirectToAction("HeatNetworkPhase", "ExistingHeatNetworkRegistration");
            else
                return RedirectToAction("CheckYourAnswers", "ExistingHeatNetworkRegistration");
        }
        #endregion



        [HttpGet]
        public IActionResult HeatNetworkPhase()
        {
            ViewBag.ControllerName = nameof(ExistingHeatNetworkRegistrationController).Replace("Controller", string.Empty);
            ViewBag.RegistrationSource = RegistrationSource.OFGEM;
            var hnId = _sessionHelper.GetFromSession<string>(HttpContext, SessionKeys.HnId);
            ViewBag.HnId = hnId;
            ViewBag.OfgemIdCaption = GetOfgemIdCaption(hnId!);
            this.ShowBackButton("ECCoordinates", "ExistingHeatNetworkRegistration");
            var heatNetworkPhaseModel = _sessionHelper.GetFromSession<HeatNetworkPhaseModel>(HttpContext, SessionKeys.HeatNetworkPhaseModelKey) ?? new HeatNetworkPhaseModel();
            return View("HeatNetworkRegistration/HeatNetworkPhase", heatNetworkPhaseModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult HeatNetworkPhase(HeatNetworkPhaseModel model)
        {
            ViewBag.ControllerName = nameof(ExistingHeatNetworkRegistrationController).Replace("Controller", string.Empty);
            ViewBag.RegistrationSource = RegistrationSource.OFGEM;
            var hnId = _sessionHelper.GetFromSession<string>(HttpContext, SessionKeys.HnId);
            ViewBag.HnId = hnId;
            ViewBag.OfgemIdCaption = GetOfgemIdCaption(hnId!);
            this.ShowBackButton("ECCoordinates", "ExistingHeatNetworkRegistration");
            if (!ModelState.IsValid)
            {
                return View("HeatNetworkRegistration/HeatNetworkPhase", model);
            }
            else if (string.IsNullOrWhiteSpace(model.HeatNetworkPhase))
            {
                ModelState.AddModelError(nameof(model.HeatNetworkPhase), "Please select a valid heat network phase");
                return View("HeatNetworkRegistration/HeatNetworkPhase", model);
            }
            else
            {
                _sessionHelper.SaveToSession<HeatNetworkPhaseModel>(HttpContext, SessionKeys.HeatNetworkPhaseModelKey, model);
                switch (model.HeatNetworkPhase)
                {
                    case "Feasibility":
                        _sessionHelper.SaveToSession<PathwayModel>(HttpContext, SessionKeys.PathwayModelKey, new PathwayModel() { Pathway = "1" });
                        return RedirectToAction("CheckYourAnswers", "ExistingHeatNetworkRegistration");
                    case "Design":
                        _sessionHelper.SaveToSession<PathwayModel>(HttpContext, SessionKeys.PathwayModelKey, new PathwayModel() { Pathway = "2" });
                        return RedirectToAction("CheckYourAnswers", "ExistingHeatNetworkRegistration");
                    case "Construction":
                        _sessionHelper.SaveToSession<PathwayModel>(HttpContext, SessionKeys.PathwayModelKey, new PathwayModel() { Pathway = "3" });
                        return RedirectToAction("CheckYourAnswers", "ExistingHeatNetworkRegistration");
                    case "Operation":
                        _sessionHelper.SaveToSession<PathwayModel>(HttpContext, SessionKeys.PathwayModelKey, new PathwayModel() { Pathway = "4" });
                        return RedirectToAction("CheckYourAnswers", "ExistingHeatNetworkRegistration");
                    default:
                        ModelState.AddModelError(nameof(model.HeatNetworkPhase), "Please select a valid heat network phase");
                        return View("HeatNetworkRegistration/HeatNetworkPhase", model);
                }
            }
        }

        [HttpGet]
        public async Task<IActionResult> CheckYourAnswersAsync()
        {
            var hnId = _sessionHelper.GetFromSession<string>(HttpContext, SessionKeys.HnId);
            ViewBag.HnId = hnId;            
            ViewBag.ControllerName = nameof(ExistingHeatNetworkRegistrationController).Replace("Controller", string.Empty);
            ViewBag.ShowBackButton = false;
            ViewBag.RegistrationSource = RegistrationSource.OFGEM;
            

            HeatNetworkChangeModel heatNetworkChangeModel = _sessionHelper.GetFromSession<HeatNetworkChangeModel>(HttpContext, SessionKeys.HeatNetworkChangeViewModelSessionKey);
            ViewBag.IsNetworkChangedSinceAuthenticated = heatNetworkChangeModel?.HeatNetworkChange == "yes" ? true : false;
            NetworkStatusModel networkStatusModel = _sessionHelper.GetFromSession<NetworkStatusModel>(HttpContext, SessionKeys.NetworkStatusModelKey);
            NetworkSupplyTypeModel networkSupplyTypeModel = _sessionHelper.GetFromSession<NetworkSupplyTypeModel>(HttpContext, SessionKeys.NetworkSupplyTypeModelKey);
            NetworkConnectionsViewModel networkConnectionsViewModel = _sessionHelper.GetFromSession<NetworkConnectionsViewModel>(HttpContext, SessionKeys.NetworkConnectionsModelKey);
            CommunalBuildingResponsibilityViewModel communalBuildingResponsibilityViewModel = _sessionHelper.GetFromSession<CommunalBuildingResponsibilityViewModel>(HttpContext, SessionKeys.CommunalBuildingResponsibilityModelKey);
            DistrictNetworksResponsibilityViewModel districtNetworksResponsibilityViewModel = _sessionHelper.GetFromSession<DistrictNetworksResponsibilityViewModel>(HttpContext, SessionKeys.DistrictNetworksResponsibilityModelKey);
            HeatNetworkNameModel heatNetworkNameModel = _sessionHelper.GetFromSession<HeatNetworkNameModel>(HttpContext, SessionKeys.HeatNetworkNameModelKey);
            HeatNetworkLocationModel heatNetworkLocationModel = _sessionHelper.GetFromSession<HeatNetworkLocationModel>(HttpContext, SessionKeys.HeatNetworkLocationModelKey);
            ECDetailsModel ecDetailsModel = _sessionHelper.GetFromSession<ECDetailsModel>(HttpContext, SessionKeys.ECDetailsModelSessionKey);
            HeatNetworkPhaseModel heatNetworkPhaseModel = _sessionHelper.GetFromSession<HeatNetworkPhaseModel>(HttpContext, SessionKeys.HeatNetworkPhaseModelKey) ?? new HeatNetworkPhaseModel { HeatNetworkPhase = "Operation" };
            MainEnergyCentreStatusModel mainEnergyCentreStatusModel = _sessionHelper.GetFromSession<MainEnergyCentreStatusModel>(HttpContext, SessionKeys.MainEnergyCentreStatusModelKey);

            var isCommunalHn = _sessionHelper.GetFromSession<bool>(HttpContext, SessionKeys.IsCommualNetworkKey);
            var hasOwnEc = _sessionHelper.GetFromSession<bool>(HttpContext, SessionKeys.HasOwnEnergyCentreKey);


            if (heatNetworkNameModel == null || heatNetworkPhaseModel == null || networkSupplyTypeModel == null || networkStatusModel == null || networkConnectionsViewModel == null)
            {
                return RedirectToAction("UserAccount", "Dashboard");
            }

            var model = new CheckYourAnswersHeatNetworkModel
            {
                //DoesHnHaveMoreThan6Dwellings = howManyDwellingsIncludedModel.HowManyDwellingsIncluded == "yes" ? "Yes" : "No",
                HeatNetworkChange = heatNetworkChangeModel?.HeatNetworkChange == "yes" ? "Yes" : "No",
                HeatNetworkType = isCommunalHn ? "Communal" : "District",
                NetworkStatusModel = networkStatusModel,
                NetworkConnectionsModel = networkConnectionsViewModel,
                ECDetailsModel = ecDetailsModel,
                HeatNetworkNameModel = heatNetworkNameModel,
                HeatNetworkAddressModel = heatNetworkLocationModel?.HNAddressByStreet ?? null,
                HeatNetworkPhaseModel = heatNetworkPhaseModel,
                PathwayModel = _sessionHelper.GetFromSession<PathwayModel>(HttpContext, SessionKeys.PathwayModelKey) ?? new PathwayModel() { Pathway = "1" },
                ConfirmedDeclaration = false,
                NewCommunalBuildingResponsibility = communalBuildingResponsibilityViewModel?.ResponsibleCommunalNetworks ?? 0,
                NewDistrictBuildingResponsibility = districtNetworksResponsibilityViewModel?.ResponsibleDistrictNetworks ?? 0,
                CurrentState = networkStatusModel.BuildStatus == NullableOfNetworkBuildStatus.NewAndExisting.ToString() ? "New and existing" : networkStatusModel.BuildStatus == NullableOfNetworkBuildStatus.New.ToString() ? "New build" : "Both existing and new build",
                EnergyCentreOptionText = EnergyCentreOptionsHelper.GetOptions("EnergyCentreOption").FirstOrDefault(option => option.OptValue == networkSupplyTypeModel.EnergyCentreOption)?.OptText ?? string.Empty,
                EnergyCentreOptionValue = networkSupplyTypeModel.EnergyCentreOption ?? string.Empty,
                MainEnergyCentreName = networkSupplyTypeModel.MainEnergyCentreName!,
                MainEnergyCentreStatusOptionText = mainEnergyCentreStatusModel?.MainEnergyCentreStatus ?? string.Empty,
                MainEnergyCentreStatusOptionValue = mainEnergyCentreStatusModel?.MainEnergyCentreStatus ?? string.Empty
            };           
            

            _sessionHelper.SaveToSession<CheckYourAnswersHeatNetworkModel>(HttpContext, SessionKeys.CheckYourAnswersHeatNetworkModelKey, model);

            ViewBag.AddressOf =
               networkSupplyTypeModel?.EnergyCentreOption == NullableOfEnergyCentreType.SuppliesMultipleBuildings.ToString() ? "Main energy centre" :
               networkSupplyTypeModel?.EnergyCentreOption == NullableOfEnergyCentreType.SuppliesOneCommunalBuildingOnly.ToString() ? "Energy centre" : "Heat network";

            return View("HeatNetworkRegistration/CheckYourAnswers", model);
        }

        // Check what to add in db for type and connections


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitAnswers(bool ConfirmedDeclaration)
        {
            var hnId = _sessionHelper.GetFromSession<string>(HttpContext, SessionKeys.HnId);
            ViewBag.HnId = hnId;            
            ViewBag.ControllerName = nameof(ExistingHeatNetworkRegistrationController).Replace("Controller", string.Empty);
            ViewBag.RegistrationSource = RegistrationSource.OFGEM;
            var viewModel = _sessionHelper.GetFromSession<CheckYourAnswersHeatNetworkModel>(HttpContext, SessionKeys.CheckYourAnswersHeatNetworkModelKey);

            HeatNetworkChangeModel heatNetworkChangeModel = _sessionHelper.GetFromSession<HeatNetworkChangeModel>(HttpContext, SessionKeys.HeatNetworkChangeViewModelSessionKey);
            ViewBag.DisplayPhaseChangeLink = heatNetworkChangeModel?.HeatNetworkChange == "yes" ? true : false;
            NetworkStatusModel networkStatusModel = _sessionHelper.GetFromSession<NetworkStatusModel>(HttpContext, SessionKeys.NetworkStatusModelKey);
            NetworkSupplyTypeModel networkSupplyTypeModel = _sessionHelper.GetFromSession<NetworkSupplyTypeModel>(HttpContext, SessionKeys.NetworkSupplyTypeModelKey);
            NetworkConnectionsViewModel networkConnectionsViewModel = _sessionHelper.GetFromSession<NetworkConnectionsViewModel>(HttpContext, SessionKeys.NetworkConnectionsModelKey);
            CommunalBuildingResponsibilityViewModel communalBuildingResponsibilityViewModel = _sessionHelper.GetFromSession<CommunalBuildingResponsibilityViewModel>(HttpContext, SessionKeys.CommunalBuildingResponsibilityModelKey);
            DistrictNetworksResponsibilityViewModel districtNetworksResponsibilityViewModel = _sessionHelper.GetFromSession<DistrictNetworksResponsibilityViewModel>(HttpContext, SessionKeys.DistrictNetworksResponsibilityModelKey);
            HeatNetworkNameModel heatNetworkNameModel = _sessionHelper.GetFromSession<HeatNetworkNameModel>(HttpContext, SessionKeys.HeatNetworkNameModelKey);
            HeatNetworkLocationModel heatNetworkLocationModel = _sessionHelper.GetFromSession<HeatNetworkLocationModel>(HttpContext, SessionKeys.HeatNetworkLocationModelKey);
            ECDetailsModel ecDetailsModel = _sessionHelper.GetFromSession<ECDetailsModel>(HttpContext, SessionKeys.ECDetailsModelSessionKey);
            HeatNetworkPhaseModel heatNetworkPhaseModel = _sessionHelper.GetFromSession<HeatNetworkPhaseModel>(HttpContext, SessionKeys.HeatNetworkPhaseModelKey) ?? new HeatNetworkPhaseModel { HeatNetworkPhase = "Operation" };
            DoesHNHaveAPostcodeViewModel doesHNHaveAPostcodeViewModel = _sessionHelper.GetFromSession<DoesHNHaveAPostcodeViewModel>(HttpContext, SessionKeys.DoesHNHaveAPostcodeViewModelKey);
            MainEnergyCentreStatusModel mainEnergyCentreStatusModel = _sessionHelper.GetFromSession<MainEnergyCentreStatusModel>(HttpContext, SessionKeys.MainEnergyCentreStatusModelKey);

            ModelState.Clear();

            // Validate the mandatory checkbox
            if (ConfirmedDeclaration != true)
            {
                ModelState.AddModelError(nameof(viewModel.ConfirmedDeclaration), "Confirm that the summary is correct");
            }

            if (!ModelState.IsValid)
            {
                return View("HeatNetworkRegistration/CheckYourAnswers", viewModel);
            }

            var userId = _sessionHelper.GetFromSession<string>(HttpContext, SessionKeys.UserModel_Id_SessionKey);
            var orgId = _sessionHelper.GetFromSession<string>(HttpContext, SessionKeys.OrganisationId);

            if (userId == null || orgId == null)
            {
                TempData["ErrorMessage"] = "An error occurred while submitting your heat network details. Please try again later";
                return View("HeatNetworkRegistration/CheckYourAnswers", viewModel);
            }

            var isCommunalHn = _sessionHelper.GetFromSession<bool>(HttpContext, SessionKeys.IsCommualNetworkKey);
            var hasOwnEc = _sessionHelper.GetFromSession<bool>(HttpContext, SessionKeys.HasOwnEnergyCentreKey);

            HeatNetworkType hnType = isCommunalHn switch
            {
                true => HNTAS.Api.Client.Model.HeatNetworkType.Communal,
                false => HNTAS.Api.Client.Model.HeatNetworkType.District
            };

            HeatNetworkConnections heatNetworkConnections = new HeatNetworkConnections();

            if (networkConnectionsViewModel == null)
            {
                TempData["ErrorMessage"] = "Your session has expired. Please start again";
                return RedirectToAction("HeatNetworkConnections", "ExistingHeatNetworkRegistration");
            }

            if (networkConnectionsViewModel != null && networkStatusModel?.BuildStatus == NullableOfNetworkBuildStatus.NewAndExisting.ToString())
            {
                heatNetworkConnections.NoOfExistingCommunalBuilding = networkConnectionsViewModel.ExistingCommunalBuildings;
                heatNetworkConnections.NoOfExistingHousesOrMaisonettes = networkConnectionsViewModel.ExistingHousesOrMaisonettes;
                heatNetworkConnections.NoOfExistingMultiTenantedNonDomestic = networkConnectionsViewModel.ExistingMultiTenantedNonDomestic;
                heatNetworkConnections.NoOfExistingNonDomesticBuildings = networkConnectionsViewModel.ExistingNonDomesticBuildings;
                heatNetworkConnections.NoOfExistingOtherDistrictNetworks = networkConnectionsViewModel.ExistingOtherDistrictNetworks;

                heatNetworkConnections.NoOfNewCommunalBuilding = networkConnectionsViewModel.NewCommunalBuildings;
                heatNetworkConnections.NoOfNewHousesOrMaisonettes = networkConnectionsViewModel.NewHousesOrMaisonettes;
                heatNetworkConnections.NoOfNewMultiTenantedNonDomestic = networkConnectionsViewModel.NewMultiTenantedNonDomestic;
                heatNetworkConnections.NoOfNewNonDomesticBuildings = networkConnectionsViewModel.NewNonDomesticBuildings;
                heatNetworkConnections.NoOfNewOtherDistrictNetworks = networkConnectionsViewModel.NewOtherDistrictNetworks;
            }

            if (networkConnectionsViewModel != null && networkStatusModel?.BuildStatus == NullableOfNetworkBuildStatus.Existing.ToString())
            {
                heatNetworkConnections.NoOfExistingCommunalBuilding = networkConnectionsViewModel.ExistingCommunalBuildings;
                heatNetworkConnections.NoOfExistingHousesOrMaisonettes = networkConnectionsViewModel.ExistingHousesOrMaisonettes;
                heatNetworkConnections.NoOfExistingMultiTenantedNonDomestic = networkConnectionsViewModel.ExistingMultiTenantedNonDomestic;
                heatNetworkConnections.NoOfExistingNonDomesticBuildings = networkConnectionsViewModel.ExistingNonDomesticBuildings;
                heatNetworkConnections.NoOfExistingOtherDistrictNetworks = networkConnectionsViewModel.ExistingOtherDistrictNetworks;
            };

            var hnAddress = viewModel?.HeatNetworkAddressModel;

            double? latitude = null;
            double? longitude = null;
            if (viewModel?.ECDetailsModel?.ECAddressByLatLong != null)
            {
                latitude = (double?)viewModel.ECDetailsModel.ECAddressByLatLong.Latitude;
                longitude = (double?)viewModel.ECDetailsModel.ECAddressByLatLong.Longitude;
            }

            ECDetails? ecDetails = (latitude.HasValue || longitude.HasValue)
                ? new ECDetails(latitude: latitude, longitude: longitude)
                : null;

            var address = viewModel.HeatNetworkAddressModel != null ? new RegisteredAddress(
                    addressLine1: hnAddress?.StreetAddress?.Trim(),
                    postcode: hnAddress?.Postalcode?.Trim(),
                    addressLine2: default,
                    town: hnAddress?.TownOrCity?.Trim(),
                    county: default,
                    country: hnAddress?.Country?.Trim()
                ) : null;            

            NullableOfMainEnergyCentreStatus? mainEnergyCentreStatus = null;
            if (!string.IsNullOrEmpty(viewModel?.MainEnergyCentreStatusOptionText))
            {
                mainEnergyCentreStatus = (NullableOfMainEnergyCentreStatus)Enum.Parse(typeof(NullableOfMainEnergyCentreStatus), viewModel?.MainEnergyCentreStatusOptionText);
            }
            else if (!string.IsNullOrEmpty(viewModel?.MainEnergyCentreName))
            {
                mainEnergyCentreStatus = NullableOfMainEnergyCentreStatus.New;
            }
            var heatNetworkData = await _heatNetworkService.GetAsync(hnId?.ToUpper()!);
            var model = new HeatNetwork
            {
                //OrgId = _sessionHelper.GetFromSession<string>(HttpContext, SessionKeys.OrganisationId),                
                AdditionalDescription = viewModel?.HeatNetworkNameModel?.AdditionalDescription,
                SuppliesSixOrMoreUnits = null, // cannot create heat network, unless true
                IsNetworkChangedSinceAuthenticated = heatNetworkChangeModel?.HeatNetworkChange == "yes" ? true : false,
                NetworkBuildStatus = (NullableOfNetworkBuildStatus)Enum.Parse(typeof(NullableOfNetworkBuildStatus), networkStatusModel?.BuildStatus),
                EnergyCentreType = (NullableOfEnergyCentreType)Enum.Parse(typeof(NullableOfEnergyCentreType), networkSupplyTypeModel?.EnergyCentreOption),
                HasAddressAndPostcode = doesHNHaveAPostcodeViewModel?.HasPostcode,
                Address = address,
                EcDetails = ecDetails,
                HeatNetworkType = hnType,
                EcSuppliesOneCommunalBuilding = null, // replaced by EnergyCentreType, so not needed
                HasOwnEnergyCenter = hasOwnEc,
                HeatNetworkConnections = heatNetworkConnections,
                NoOfResponsibleCommunalBuilding = communalBuildingResponsibilityViewModel?.ResponsibleCommunalNetworks,
                NoOfResponsibleDistrictNetwork = districtNetworksResponsibilityViewModel?.ResponsibleDistrictNetworks,
                Pathway = viewModel?.PathwayModel?.Pathway,
                //CreatedAt = DateTime.UtcNow,
                //CreatedBy = userId,
                RegistrationSource = RegistrationSource.OFGEM,
                Phase = viewModel?.HeatNetworkPhaseModel?.HeatNetworkPhase,
                MainEnergyCentreName = viewModel?.MainEnergyCentreName,
                MainEnergyCentreStatus = mainEnergyCentreStatus,
                Id = heatNetworkData.Id,
                HnId = heatNetworkData.HnId,
                UHnId = heatNetworkData.UHnId,
                OrgId = heatNetworkData.OrgId,
                Name = heatNetworkData.Name,
                //Address = heatNetworkData.Address,
                //EcDetails = heatNetworkData.EcDetails,                
                OfgemImportedDate = heatNetworkData.OfgemImportedDate,
                OfgemUserEmailId = heatNetworkData.OfgemUserEmailId,
                CreatedAt = heatNetworkData.CreatedAt,
                CreatedBy = heatNetworkData.CreatedBy
            };

            _logger.LogInformation("Submitting heat network registration. UserId={UserId}, OrgId={OrgId}", userId, orgId);

            try
            {
                var heatNetworkResponse = await _heatNetworkService.RegisterOfgemNetwork(model);

                if (heatNetworkResponse?.HnId == null)
                {
                    _logger.LogError(
                        "Heat network registration returned no HnId. UserId={UserId}, OrgId={OrgId}",
                        userId,
                        orgId);

                    TempData["ErrorMessage"] = "An error occurred while submitting your heat network details. Please try again later";
                    return View("HeatNetworkRegistration/CheckYourAnswers", viewModel);
                }

                _logger.LogInformation(
                    "Heat network registered successfully. HnId={HnId}, Name={Name}",
                    heatNetworkResponse.HnId,
                    heatNetworkResponse.Name);

                //await _organisationService.UpdateOrgHeatNetworkId(
                //    orgId,
                //    userId,
                //    heatNetworkResponse.HnId);

                TempData["Confirmation_HN_Id"] = heatNetworkResponse.HnId;
                TempData["HNName"] = heatNetworkResponse.Name;
                TempData["AdditionalDescription"] = heatNetworkResponse.AdditionalDescription;
                // safe to save HnId in session at this point as it maybe used for redirection to add hn details after registration
                //_sessionHelper.SaveToSession<string>(HttpContext, SessionKeys.HnId, heatNetworkResponse.HnId);
                _sessionHelper.SaveToSession<string>(HttpContext, SessionKeys.HnName, heatNetworkResponse.Name);


                _logger.LogInformation("Heat network registration completed. HnId={HnId}", heatNetworkResponse.HnId);

                _sessionHelper.ClearAllHNRegistrationFlowRelatedSessionData(HttpContext);
                _sessionHelper.SetIsCheckAnswerFlow(HttpContext, false);
                return RedirectToAction("HeatNetworkRegistrationComplete", "ExistingHeatNetworkRegistration");
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error registering heat network. UserId={UserId}, OrgId={OrgId}",
                    userId,
                    orgId);

                TempData["ErrorMessage"] = "An error occurred while submitting your heat network details. Please try again later";
                return View("HeatNetworkRegistration/CheckYourAnswers", viewModel);
            }
        }

        [HttpGet]
        public async Task<IActionResult> HeatNetworkRegistrationComplete()
        {
            ViewBag.ControllerName = nameof(ExistingHeatNetworkRegistrationController).Replace("Controller", string.Empty);
            ViewBag.HNId = TempData["Confirmation_HN_Id"] as string;
            var hnName = TempData["HNName"] as string;
            var additionalDescription = TempData["AdditionalDescription"] as string;
            ViewBag.HNNameWithDescription = hnName + (!string.IsNullOrEmpty(additionalDescription) ? ", " + additionalDescription : "");
            ViewBag.RegistrationSource = RegistrationSource.OFGEM;
            return View("HeatNetworkRegistration/HeatNetworkRegistrationComplete");
        }

        [HttpGet]
        public async Task<IActionResult> HeatNetworkSuccessRedirection()
        {
            ViewBag.ControllerName = nameof(ExistingHeatNetworkRegistrationController).Replace("Controller", string.Empty);
            ViewBag.HNId = _sessionHelper.GetFromSession<string>(HttpContext, SessionKeys.HnId);
            ViewBag.HNName = _sessionHelper.GetFromSession<string>(HttpContext, SessionKeys.HnName);
            ViewBag.RegistrationSource = RegistrationSource.OFGEM;

            HeatNetworkResponse heatnetwork = await _heatNetworkService.GetAsync(ViewBag.HNId);

            var communalResCount = heatnetwork.NoOfResponsibleCommunalBuilding ?? 0;
            var districtResCount = heatnetwork.NoOfResponsibleDistrictNetwork ?? 0;

            var notificationMessages = new List<string>();
            string? existingNetworkMessage = null;


            if (communalResCount > 0)
            {
                notificationMessages.Add(
                    $"You told us your network has {communalResCount} new communal building{(communalResCount == 1 ? string.Empty : "s")} that you are responsible for. You need to register each of these separately.");
            }

            if (districtResCount > 0)
            {

                notificationMessages.Add(
                    $"You told us you have {districtResCount} other new district network{(districtResCount == 1 ? string.Empty : "s")} that you are responsible for. You need to register each of these separately.");
            }

            if (heatnetwork.NetworkBuildStatus == NullableOfNetworkBuildStatus.NewAndExisting)
            {
                existingNetworkMessage = "You told us you have existing network connections. Those parts of the network already supplying customers must also be registered separately with <a href=\"https://www.ofgem.gov.uk/energy-regulation/low-carbon/heat-networks\" class=\"govuk-link\" target=\"_blank\">Ofgem (opens in a new tab)</a>.";
            }

            ViewBag.NotificationMessages = notificationMessages;
            ViewBag.ExistingNetworkMessage = existingNetworkMessage;
            var model = _sessionHelper.GetFromSession<HeatNetworkSuccessRedirection>(HttpContext, SessionKeys.HeatNetworkSuccessRedirectionSessionKey) ?? new HeatNetworkSuccessRedirection();
            return View("HeatNetworkRegistration/HeatNetworkSuccessRedirection", model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult HeatNetworkSuccessRedirection(HeatNetworkSuccessRedirection model)
        {
            ViewBag.ControllerName = nameof(ExistingHeatNetworkRegistrationController).Replace("Controller", string.Empty);
            ViewBag.RegistrationSource = RegistrationSource.OFGEM;
            if (!ModelState.IsValid)
            {
                return View("HeatNetworkRegistration/HeatNetworkSuccessRedirection", model);
            }
            _sessionHelper.ClearFromSession(HttpContext, SessionKeys.HeatNetworkSuccessRedirectionSessionKey);
            var hnId = _sessionHelper.GetFromSession<string>(HttpContext, SessionKeys.HnId);
            switch (model.NextAction)
            {
                case "HNDetails":
                    return RedirectToAction("AddNetworkDetails", "HeatNetwork", new { hnid = hnId });
                //case "AddHN":
                //    return RedirectToAction("HeatNetworkDwellingsCheck", "ExistingHeatNetworkRegistration");
                case "Dashboard":
                default:
                    return RedirectToAction("UserAccount", "Dashboard");
            }
        }

        private static string GetOfgemIdCaption(string ofgemId)
        {
            return $", Ofgem {ofgemId}";
        }
    }
}