using DocumentFormat.OpenXml.Spreadsheet;
using HNTAS.Api.Client.Model;
using HNTAS.Web.UI.Helpers;
using HNTAS.Web.UI.Models;
using HNTAS.Web.UI.Models.CompaniesHouse;
using HNTAS.Web.UI.Models.Enums;
using HNTAS.Web.UI.Models.User;
using HNTAS.Web.UI.Services.Core;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace HNTAS.Web.UI.Controllers
{
    [Authorize]
    public class DashboardController : Controller
    {
        private readonly ILogger<DashboardController> _logger;
        private readonly IUserService _userService;
        private readonly IHeatNetworkService _heatNetworkService;
        private readonly IOrganisationService _organisationService;
        private readonly ISessionHelper _sessionHelper;
        private readonly IConfiguration _configuration;

        public DashboardController(ILogger<DashboardController> logger, IUserService userService, IHeatNetworkService heatNetworkService, IOrganisationService organisationService, ISessionHelper sessionHelper, IConfiguration configuration)
        {
            _logger = logger;
            _userService = userService;
            _heatNetworkService = heatNetworkService;
            _organisationService = organisationService;
            _sessionHelper = sessionHelper;
            _configuration = configuration;
        }

        public async Task<UserDetailsResponse> RetrieveUserDetails(string userId)
        {
            try
            {
                if(string.IsNullOrEmpty(userId))
                {
                    throw new ArgumentException("User ID cannot be null or empty.", nameof(userId));
                }
                
                var user = await _userService.GetUserDetails(userId);

                if (user == null)
                {
                    throw new Exception("Unable to retrieve user information. Please try again later");
                }
                if (user.Roles != null && user.Roles.Contains(UserRole.ResponsibleParty) && user.Organisation == null)
                {
                    throw new Exception("Your account is not associated with any organisation. Please contact support.");
                }
                return user; // Assuming you want to return user details here
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving user details.");
                throw; // Rethrow the exception to be handled in the calling method            
            }
        }

        [HttpGet]
        public async Task<IActionResult> UserAccount()
        {
            var isExistingNetworksFeatureEnabled = bool.TryParse( _configuration["ExistingNetworks:EnableFeature"], out var featureEnabled) && featureEnabled;

            ViewBag.IsExistingNetworksFeatureEnabled = isExistingNetworksFeatureEnabled;
            ViewBag.IsAssessorFeatureEnabled = _configuration.GetValue<bool>("AssessorFeature:Enabled");
            UserDetailsResponse user;
            int networkLeadsCount = 0;

            try
            {
                var userId = _sessionHelper.GetFromSession<string>(
                    HttpContext,
                    SessionKeys.UserModel_Id_SessionKey);

                if(string.IsNullOrEmpty(userId))
                {
                    TempData["ErrorMessage"] = "Your session has expired. Please start again";
                    return View(new DashboardModel());
                }

                user = await RetrieveUserDetails(userId);

                var isResponsibleParty =
                        user?.Roles?.Contains(UserRole.ResponsibleParty) == true ||
                        user?.RoleMappings?.Any(r => r.Role == UserRole.ResponsibleParty.ToString()) == true;

                if (isResponsibleParty)
                {
                    try
                    {
                        var networkLeads = await _userService.GetNetworkLeads(userId);
                        networkLeadsCount = networkLeads?.Count ?? 0;
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(
                            ex,
                            "Unable to retrieve network leads for the dashboard.");
                    }
                }

                user = await RetrieveUserDetails(userId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load dashboard.");
                TempData["ErrorMessage"] = "Something went wrong. Please try again later";
                return View(new DashboardModel());
            }
            
            _sessionHelper.SaveToSession<string>(
                HttpContext,
                SessionKeys.WhoDoYouWantToAddSessionKey,
                user.InvitedRoles.Contains(ContributorRole.DesignatedDutyHolder)
                    ? "Contributors"
                    : null);

            if (user.Organisation?.Name is not null)
            {
                _sessionHelper.SaveToSession(
                    HttpContext,
                    SessionKeys.OrganisationName,
                    user.Organisation.Name);

                _sessionHelper.SaveToSession(
                    HttpContext,
                    SessionKeys.OrganisationId,
                    user.Organisation.OrgId);
            }

            //var ofgemNetworks = await _heatNetworkService.GetHeatNetworkByUserIdPaginatedAsync(
            //    user.Id!,
            //    RegistrationSource2.OFGEM, 1, 1);

            //var hntasNetworks = await _heatNetworkService.GetHeatNetworkByUserIdPaginatedAsync(
            //    user.Id!,
            //    RegistrationSource2.HNTAS, 1, 1);

            var dashboardModel = new DashboardModel
            {
                OrganisationName = user.Organisation?.Name,
                UserRoles = user.Roles,
                RoleMappings = user.RoleMappings ?? new List<RoleMappingsUserResult>(),
                HasHntasNetworks = user.HeatNetworks.Any(x => x.HnId.StartsWith("HN2")),
                HasOfgemNetworks = user.HeatNetworks.Any(x => !x.HnId.StartsWith("HN2")),
                HasMultipleContributingOrganisations = user.ContributingOrganisations?.Count > 1,
                InvitedRoles = user.InvitedRoles,
                NetworkLeadsCount = networkLeadsCount
            };

            ViewBag.UserId = user.Id;

            return View(dashboardModel);
        }

        [HttpGet]
        public async Task<IActionResult> OrganisationDetails()
        {
 
            ViewBag.OrganisationName = _sessionHelper.GetFromSession<string>(HttpContext, SessionKeys.OrganisationName);
            UserDetailsResponse user;
            bool isUserAnRP;
            try
            {
                var userId = _sessionHelper.GetFromSession<string>(
                    HttpContext,
                    SessionKeys.UserModel_Id_SessionKey);
                if(string.IsNullOrEmpty(userId))
                {
                    TempData["ErrorMessage"] = "Your session has expired. Please start again";
                    return View(new OrganisationDetailsModel());
                }

                user = await RetrieveUserDetails(userId);

                isUserAnRP = await _userService.IsRpUserAsync(user.EmailId) ?? false;
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Something went wrong. Please try again later";
                return View(new OrganisationDetailsModel());
            }
            _sessionHelper.SaveToSession<string>(HttpContext, "IsUserAnRP", isUserAnRP.ToString());            

            ViewBag.IsUserAnRp = isUserAnRP;
            ViewBag.IsMultipleOrganisation = user.ContributingOrganisations?.Count > 1;

            var model = new OrganisationDetailsModel
            {
                OrganisationId = user.Organisation?.OrgId,
                OrganisationName = user.Organisation?.Name,
                OrganisationType = OrganisationHelper.GetOrganisationTypeOptions().FirstOrDefault(x => x.Value == user.Organisation?.Type.ToString())?.Text,
                RPEmail = user.EmailId,
                AddressLine1 = user.Organisation?.RegisteredAddress?.AddressLine1,
                AddressLine2 = user.Organisation?.RegisteredAddress?.AddressLine2,
                Town = user.Organisation?.RegisteredAddress?.Town,
                County = user.Organisation?.RegisteredAddress?.County,
                Postcode = user.Organisation?.RegisteredAddress?.Postcode,
                Country = user.Organisation?.RegisteredAddress?.Country,
                CompanyHouseNumber = user.Organisation?.CompaniesHouseNumber
            };

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> SwitchOrganisation()
        {
            this.ShowBackButton("OrganisationDetails");
            ViewBag.OrganisationName = _sessionHelper.GetFromSession<string>(HttpContext, SessionKeys.OrganisationName);
            var userId = _sessionHelper.GetFromSession<string>(
                    HttpContext,
                    SessionKeys.UserModel_Id_SessionKey);

            var currentOrgId = _sessionHelper.GetFromSession<string>(HttpContext, SessionKeys.OrganisationId);

            try
            {
                var orgs = await _organisationService.GetAcceptedOrganisationByUserId(userId!);
                var model = new SwitchOrganisationModel
                {
                    Organisations = orgs.Where(w => w.OrgId != currentOrgId).Select(o => new OrganisationToSelect
                    {
                        OrgId = o.OrgId!,
                        OrgName = o.Name!
                    }).ToList()
                };
                _sessionHelper.SaveToSession(HttpContext, SessionKeys.SwitchOrganisationModelSessionKey, model);
                return View(model);
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Something went wrong. Please try again later";
                return View(new SwitchOrganisationModel());
            }            
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SwitchOrganisation(SwitchOrganisationModel model)
        {
            var orgs = _sessionHelper.GetFromSession<SwitchOrganisationModel>(HttpContext, SessionKeys.SwitchOrganisationModelSessionKey);
            model.Organisations = orgs.Organisations;
            if (string.IsNullOrEmpty(model.SelectedOrganisation))
            {
                ModelState.Remove("Organisations");                
                return View(model);
            }

            try
            {
                var userId = _sessionHelper.GetFromSession<string>(
                    HttpContext,
                    SessionKeys.UserModel_Id_SessionKey);
                await _userService.UpdateUserWithExistingOrganisationId(userId!, model.SelectedOrganisation);
                var selectedOrg = orgs.Organisations.FirstOrDefault(o => o.OrgId == model.SelectedOrganisation);
                _sessionHelper.SaveToSession(HttpContext, SessionKeys.OrganisationName, selectedOrg?.OrgName);
                _sessionHelper.SaveToSession(HttpContext, SessionKeys.OrganisationId, selectedOrg?.OrgId);
                
                return RedirectToAction("OrganisationDetails", "Dashboard");
            }
            catch
            {
                TempData["ErrorMessage"] = "Something went wrong. Please try again later";
                return View(model);
            }
        }

        [HttpGet]
        public IActionResult EditOrganisationDetails()
        {
            _sessionHelper.SaveToSession<bool>(HttpContext, SessionKeys.IsEditOrganisationDetailsJourneySessionKey, true);
            return RedirectToAction("OrganisationType", "Organisation");
        }

        [HttpGet]
        public async Task<IActionResult> YourDetails()
        {
            var userId = _sessionHelper.GetFromSession<string>(HttpContext, SessionKeys.UserModel_Id_SessionKey);
            var user = await _userService.GetUserDetails(userId);

            Organisation org;
            OrganisationModel orgModel;
            if (user.Organisation != null)
            {
                org = await _organisationService.GetOrganisationById(user.Organisation.OrgId);
                orgModel = new OrganisationModel
                {
                    OrganisationTypes = new List<SelectListItem>(),
                    SelectedOrganisationType = org.Type.ToString(),
                    CompanyNumber = org.CompaniesHouseNumber,
                    CompanyDetails = new Models.CompaniesHouse.CompanyDetailsModel
                    {
                        Title = org.Name,
                        RegisteredOfficeAddress = new RegisteredOfficeAddressModel
                        {
                            AddressLine1 = org.RegisteredAddress.AddressLine1,
                            AddressLine2 = org.RegisteredAddress.AddressLine2,
                            Locality = org.RegisteredAddress.Town,
                            PostalCode = org.RegisteredAddress.Postcode,
                            Country = org.RegisteredAddress.Country
                        }
                    }

                };
            }
            else
            {
                org = new Organisation();
                orgModel = new OrganisationModel();
            }

            var model = new OrganisationContactDetailsModel
            {
                EmailAddress = user.EmailId,
                JobTitle = user.JobTitle,
                FirstName = user.FirstName,
                LastName = user.LastName,
                PreferredContactType = user.PreferredContactType == NullableOfPreferredContactType.PreferNotToSay ? PreferredContactType.PreferNotToSay : (user.PreferredContactType == NullableOfPreferredContactType.Mobile ? PreferredContactType.Mobile : PreferredContactType.Landline),
                ContactNumberExtension = user.ContactNumberExtension,
                LandlineNumber = user.LandlineNumber,
                MobileNumber = user.MobileNumber,
                WorkingOrganisationName =user.WorkingOrgName
            };
            var userModel = new UserModel
            {
                IsRegulatoryContact = user.Roles.Contains(UserRole.ResponsibleParty),
                OrganisationName = user.Organisation?.Name,
                ContactDetails = model
            };
            
            _sessionHelper.SaveToSession<OrganisationContactDetailsModel>(HttpContext, SessionKeys.OrganisationContactDetailsModelSessionKey, model);
            _sessionHelper.SaveToSession<UserModel>(HttpContext, SessionKeys.UserCreation_SessionKey, userModel);
            _sessionHelper.SaveToSession<OrganisationModel>(HttpContext, SessionKeys.OrganisationCreation_SessionKey, orgModel);
            return View(model);
        }
    }
}
