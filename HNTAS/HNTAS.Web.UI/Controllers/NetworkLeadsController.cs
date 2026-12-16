using HNTAS.Api.Client.Model;
using HNTAS.Web.UI.Helpers;
using HNTAS.Web.UI.Models.Components;
using HNTAS.Web.UI.Models.NetworkLeads;
using HNTAS.Web.UI.Models.Users;
using HNTAS.Web.UI.Services;
using HNTAS.Web.UI.Services.Core;
using Microsoft.AspNetCore.Mvc;

namespace HNTAS.Web.UI.Controllers
{
    public class NetworkLeadsController : Controller
    {
        private readonly ILogger<NetworkLeadsController> _logger;
        private readonly ISessionHelper _sessionHelper;
        private readonly IInvitationService _invitationService;
        private readonly IUserService _userService;
        private readonly IInvitationTokenService _iInvitationTokenService;

        public NetworkLeadsController(ILogger<NetworkLeadsController> logger, ISessionHelper sessionHelper, IInvitationService invitationService, IUserService userService, IInvitationTokenService invitationTokenService)
        {
            _logger = logger;
            _sessionHelper = sessionHelper;
            _invitationService = invitationService;
            _userService = userService;
            _iInvitationTokenService = invitationTokenService;
        }

        [HttpGet]
        public async Task<IActionResult> ManageLeads([FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 20, [FromQuery] string sortBy = "name", [FromQuery] string sortDirection = "asc")
        {
            ViewBag.OrganisationName = _sessionHelper.GetFromSession<string>(HttpContext, SessionKeys.OrganisationName);
            var orgId = _sessionHelper.GetFromSession<string>(HttpContext, SessionKeys.OrganisationId);

            var usersList = new List<UserItemDto>();
            int totalCount = 0;

            if (!string.IsNullOrEmpty(orgId))
            {
                // Call your service method to retrieve paginated contributors
                var pagedResult = await _invitationService.GetOrganisationGroupedUsersAsync(
                    orgId,
                    [UserRole.NetworkManager.ToString()],
                    pageNumber,
                    pageSize,
                    sortBy,
                    sortDirection);

                if (pagedResult != null)
                {
                    totalCount = pagedResult.TotalCount ?? 0;

                    if (pagedResult.Items != null && pagedResult.Items.Any())
                    {
                        // Map ContributorResult domain/API items to ContributorItemDto for the view
                        usersList = pagedResult.Items.Select(c => new UserItemDto
                        {
                            Id = c.UserId,
                            Name = c.Name,
                            Email = c.Email,
                            OrganisationName = c.WorkingOrgName
                        }).ToList();
                    }
                }
            }

            var viewModel = new GroupedUsersViewModel
            {
                Contributors = usersList,
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalCount = totalCount,
                SortBy = sortBy,
                SortDirection = sortDirection
            };

            return View(viewModel);
        }


        [HttpGet]
        public async Task<IActionResult> ViewLead([FromQuery] string id, [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] string sortBy = "firstName",
            [FromQuery] string sortDirection = "asc")
        {
            try
            {
                // Validate and sanitize inputs
                if (pageNumber < 1) pageNumber = 1;

                // Validate sort order
                sortDirection = sortDirection?.ToLower() == "desc" ? "desc" : "asc";

                var orgId = _sessionHelper.GetFromSession<string>(HttpContext, SessionKeys.OrganisationId);

                ViewBag.OrganisationName = _sessionHelper.GetFromSession<string>(HttpContext, SessionKeys.OrganisationName);

                var roles = new List<string> { UserRole.NetworkManager.ToString() };

                var managedUsers = await _userService.GetInvitedUsersPaginated(id, orgId, roles, pageNumber: pageNumber, pageSize: pageSize, sortBy: sortBy, sortDirection: sortDirection);

                List<InvitedUserListModel> listOfUsers = new List<InvitedUserListModel>();

                var userRoles = await _userService.GetUserRolesAsync();

                foreach (var user in managedUsers.Items!)
                {
                    var primaryRoleName = user.Roles?.FirstOrDefault();

                    var roleDescription = userRoles
                        .FirstOrDefault(ur => ur.Name == primaryRoleName)?.Description;

                    if (user.HeatNetworks?.Any() == true)
                    {
                        foreach (var heatNetwork in user.HeatNetworks)
                        {
                            listOfUsers.Add(new InvitedUserListModel
                            {
                                Name = user.Name,
                                HeatNetworkId = heatNetwork.HnId,
                                HeatNetworkName = heatNetwork.Name,
                                Role = roleDescription,
                                Status = new InvitationStatusTag(user.Status)
                            });
                        }
                    }
                    else
                    {
                        listOfUsers.Add(new InvitedUserListModel
                        {
                            Name = user.Name,
                            HeatNetworkId = null,
                            HeatNetworkName = null,
                            Role = roleDescription,
                            Status = new InvitationStatusTag(user.Status)
                        });
                    }
                }

                // Pass sorting and pagination info to view
                ViewBag.CurrentSort = sortBy;
                ViewBag.CurrentOrder = sortDirection;
                ViewBag.CurrentPage = pageNumber;
                ViewBag.PageSize = pageSize;
                ViewBag.TotalPages = managedUsers.TotalPages ?? 1;
                ViewBag.TotalItems = managedUsers.TotalCount ?? 0;
                ViewBag.UserId = id;
                return View(listOfUsers);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving heat network managers");
                TempData["ErrorMessage"] = "An error occurred while retrieving the heat network managers";

                // Return empty result
                var emptyResult = new List<InvitedUserListModel>();

                ViewBag.CurrentSort = sortBy;
                ViewBag.CurrentOrder = sortDirection ?? "asc";
                ViewBag.CurrentPage = pageNumber;
                ViewBag.PageSize = pageSize;
                ViewBag.TotalPages = 0;
                ViewBag.TotalItems = 0;
                ViewBag.NextOrder = "desc";

                return View(emptyResult);
            }
        }

        public ActionResult Start()
        {
            //clear session data for new lead invitation
            _sessionHelper.ClearFromSession(HttpContext, SessionKeys.NewLeadInviteEmailViewModelSessionKey);
            _sessionHelper.ClearFromSession(HttpContext, SessionKeys.NewLeadDetailsViewModelSessionKey);
            _sessionHelper.ClearFromSession(HttpContext, SessionKeys.SameOrganisationViewModelSessionKey);

            return RedirectToAction(nameof(InviteLeadByEmail));
        }


        [HttpGet]
        public IActionResult InviteLeadByEmail()
        {
            ViewBag.OrganisationName = _sessionHelper.GetFromSession<string>(HttpContext, SessionKeys.OrganisationName);

            var model = _sessionHelper.GetFromSession<InviteLeadViewModel>(HttpContext, SessionKeys.NewLeadInviteEmailViewModelSessionKey)
                        ?? new InviteLeadViewModel();

            this.ShowBackButton(nameof(ManageLeads));

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveLeadEmail(InviteLeadViewModel model)
        {
            this.ShowBackButton(nameof(ManageLeads));

            if (!ModelState.IsValid)
            {
                
                return View(nameof(InviteLeadByEmail), model);
            }

            //Check if the email address is already active in the system
            var existingUser = await _userService.GetUserByEmailIdAsync(model.EmailAddress);
            var orgId = _sessionHelper.GetFromSession<string>(HttpContext, SessionKeys.OrganisationId);

            //check if the user is rp
            if (existingUser != null && existingUser.Roles.Contains(UserRole.ResponsibleParty))
            {
                ModelState.AddModelError("EmailAddress", "This user cannot be added as a Heat network manager");
                return View(nameof(InviteLeadByEmail), model);
            }
            else if (existingUser != null && existingUser.ContributingOrganisations?.Contains(orgId!) == true)
            {
                ModelState.AddModelError(
                    "EmailAddress","This user cannot be added as a Heat network manager");

                return View(nameof(InviteLeadByEmail), model);
            }
            else if (existingUser != null)
            {
                _sessionHelper.SaveToSession(HttpContext, SessionKeys.NewLeadInviteEmailViewModelSessionKey, model);
                //redirect to profile found page
                return RedirectToAction("NewLeadAlreadyExists");
            }

            // Save the invited email to session or proceed to next flow
            _sessionHelper.SaveToSession(HttpContext, SessionKeys.NewLeadInviteEmailViewModelSessionKey, model);

            return RedirectToAction(nameof(NewLeadDetails));
        }

        [HttpGet]
        public async Task<IActionResult> NewLeadAlreadyExists()
        {
            // Retrieve existing profile match details from session/database lookup
            var emailModel = _sessionHelper.GetFromSession<InviteLeadViewModel>(HttpContext, SessionKeys.NewLeadInviteEmailViewModelSessionKey);
            var organisationName = _sessionHelper.GetFromSession<string>(HttpContext, SessionKeys.OrganisationName);

            if (emailModel == null)
            {
                TempData["ErrorMessage"] = "There was an error retrieving the existing user details. Please try again later.";
                return RedirectToAction(nameof(ManageLeads));
            }
            ;

            var existingUser = await _userService.GetUserByEmailIdAsync(emailModel?.EmailAddress);

            var viewModel = new NewLeadAlreadyExistsViewModel
            {
                OrganisationName = organisationName,
                FirstName = existingUser?.FirstName,
                LastName = existingUser?.LastName,
                EmailAddress = existingUser?.EmailId,
                JobTitle = existingUser?.JobTitle,
                WorkingOrgName = existingUser.WorkingOrgName
            };

            this.ShowBackButton(nameof(InviteLeadByEmail));

            return View("NewLeadAlreadyExists", viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveNewLeadAlreadyExists(NewLeadAlreadyExistsViewModel model)
        {
            // Repopulate metadata for redisplay if validation fails
            model.OrganisationName = _sessionHelper.GetFromSession<string>(HttpContext, SessionKeys.OrganisationName);
            var emailModel = _sessionHelper.GetFromSession<InviteLeadViewModel>(HttpContext, SessionKeys.NewLeadInviteEmailViewModelSessionKey);

            if (!ModelState.IsValid)
            {
                var existingUser = await _userService.GetUserByEmailIdAsync(emailModel?.EmailAddress);

                model.FirstName = existingUser?.FirstName;
                model.LastName = existingUser?.LastName;
                model.EmailAddress = existingUser?.EmailId;
                model.JobTitle = existingUser?.JobTitle;
                model.WorkingOrgName = existingUser.WorkingOrgName;

                this.ShowBackButton(nameof(InviteLeadByEmail));
                return View(nameof(NewLeadAlreadyExists), model);
            }

            if (model.IsCorrectPerson == true)
            {
                //fill new lead details view model with existing user details and save to session
                // check for same organisation and redirect accordingly
                var existingUser = await _userService.GetUserByEmailIdAsync(emailModel?.EmailAddress);

                var newLeadDetailsModel = new NewLeadDetailsViewModel
                {
                    FirstName = existingUser?.FirstName,
                    LastName = existingUser?.LastName,
                    JobTitle = existingUser?.JobTitle,
                    WorkingOrgName = existingUser?.WorkingOrgName,
                    InviteForFirstTime = false
                };

                _sessionHelper.SaveToSession(HttpContext, SessionKeys.NewLeadDetailsViewModelSessionKey, newLeadDetailsModel);

                return RedirectToAction(nameof(CheckYourAnswers));
            }
            else
            {
                // Redirect back to enter a different email address
                return RedirectToAction(nameof(InviteLeadByEmail));
            }
        }



        [HttpGet]
        public IActionResult NewLeadDetails()
        {
            this.ShowBackButton(nameof(InviteLeadByEmail));
            ViewBag.OrganisationName = _sessionHelper.GetFromSession<string>(HttpContext, SessionKeys.OrganisationName);
            ViewBag.InvitedEmail = _sessionHelper.GetFromSession<InviteLeadViewModel>(HttpContext, SessionKeys.NewLeadInviteEmailViewModelSessionKey)?.EmailAddress;
            var model = _sessionHelper.GetFromSession<NewLeadDetailsViewModel>(HttpContext, SessionKeys.NewLeadDetailsViewModelSessionKey) ?? new NewLeadDetailsViewModel();
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> NewLeadDetails(NewLeadDetailsViewModel model)
        {
            this.ShowBackButton(nameof(InviteLeadByEmail));

            if (!ModelState.IsValid)
            {
                ViewBag.OrganisationName = _sessionHelper.GetFromSession<string>(HttpContext, SessionKeys.OrganisationName);
                ViewBag.InvitedEmail = _sessionHelper.GetFromSession<InviteLeadViewModel>(HttpContext, SessionKeys.NewLeadInviteEmailViewModelSessionKey)?.EmailAddress;
                return View(model);
            }

            var userId = _sessionHelper.GetFromSession<string>(HttpContext, SessionKeys.UserModel_Id_SessionKey);
            var emailModel = _sessionHelper.GetFromSession<InviteLeadViewModel>(HttpContext, SessionKeys.NewLeadInviteEmailViewModelSessionKey);

            if (emailModel == null)
            {
                TempData["ErrorMessage"] = "There was an error submitting your details. Please try again later";
                return RedirectToAction(nameof(ManageLeads));
            }

            model.InviteForFirstTime = true;

            _sessionHelper.SaveToSession(HttpContext, SessionKeys.NewLeadDetailsViewModelSessionKey, model);

            return RedirectToAction(nameof(SameOrganisation));
        }

        [HttpGet]
        public IActionResult SameOrganisation()
        {
            var viewModel = _sessionHelper.GetFromSession<SameOrganisationViewModel>(
                HttpContext,
                SessionKeys.SameOrganisationViewModelSessionKey) ?? new SameOrganisationViewModel();

            var newleadDetails = _sessionHelper.GetFromSession<NewLeadDetailsViewModel>(HttpContext, SessionKeys.NewLeadDetailsViewModelSessionKey);

            var backAction = newleadDetails.InviteForFirstTime ? nameof(NewLeadDetails) : nameof(NewLeadAlreadyExists);

            this.ShowBackButton(backAction);

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveSameOrganisation(SameOrganisationViewModel model)
        {

            if (model.WorksForSameOrganisation == null)
            {
                ModelState.AddModelError(
                   nameof(model.WorksForSameOrganisation),
                   $"Select whether you and the heat network manager work for the same organisation");
            }

            if (model.WorksForSameOrganisation == false && string.IsNullOrWhiteSpace(model.OrganisationName))
            {
                ModelState.AddModelError(
                    nameof(model.OrganisationName),
                    "Enter the organisation name");
            }

            if (!ModelState.IsValid)
            {
                var newleadDetails = _sessionHelper.GetFromSession<NewLeadDetailsViewModel>(HttpContext, SessionKeys.NewLeadDetailsViewModelSessionKey);

                var backAction = newleadDetails?.InviteForFirstTime == true ? nameof(NewLeadDetails) : nameof(NewLeadAlreadyExists);

                this.ShowBackButton(backAction);

                return View(nameof(SameOrganisation), model);
            }

            if (model.WorksForSameOrganisation == true)
            {
                model.OrganisationName = null;
            }

            _sessionHelper.SaveToSession(HttpContext, SessionKeys.SameOrganisationViewModelSessionKey, model);

           return RedirectToAction(nameof(CheckYourAnswers));
        }

        [HttpGet]
        public IActionResult CheckYourAnswers()
        {
            var leadDetails = _sessionHelper.GetFromSession<NewLeadDetailsViewModel>(
                  HttpContext,
                  SessionKeys.NewLeadDetailsViewModelSessionKey);

            //if (leadDetails?.InviteForFirstTime == true)
            //{
            //    this.ShowBackButton(nameof(SameOrganisation));
            //}
            //else
            //{
            //    this.ShowBackButton("NewLeadAlreadyExists");
            //}

            return View(CreateCYAModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CheckYourAnswers(CheckYourAnswersViewModel model)
        {
            model = CreateCYAModel();

            if (!ModelState.IsValid)
            {
                var leadDetails = _sessionHelper.GetFromSession<NewLeadDetailsViewModel>(
                HttpContext,
                SessionKeys.NewLeadDetailsViewModelSessionKey);

                //this.ShowBackButton(leadDetails?.InviteForFirstTime == true 
                //    ? nameof(SameOrganisation) : "NewLeadAlreadyExists");

                return View(model);
            }

            try
            {
                var userId = _sessionHelper.GetFromSession<string>(
                    HttpContext,
                    SessionKeys.UserModel_Id_SessionKey);

                var emailModel = _sessionHelper.GetFromSession<InviteLeadViewModel>(
                    HttpContext,
                    SessionKeys.NewLeadInviteEmailViewModelSessionKey);

                var leadDetails = _sessionHelper.GetFromSession<NewLeadDetailsViewModel>(
                    HttpContext,
                    SessionKeys.NewLeadDetailsViewModelSessionKey);

                var orgId = _sessionHelper.GetFromSession<string>(
                    HttpContext,
                    SessionKeys.OrganisationId);

                var invitee = await _userService.GetUserByEmailIdAsync(emailModel?.EmailAddress);


                var invitationId = await _invitationService.AddInvitedUserAsync(
                    userId,
                        new AddInvitationRequest(
                            emailAddress: emailModel?.EmailAddress,
                            firstName: leadDetails.FirstName,
                            lastName: leadDetails.LastName,
                            orgId: orgId,
                            contributorRoles: new List<ContributorRole> { ContributorRole.NetworkManager },
                            status: InvitationStatus.Invited,
                            jobTitle: leadDetails.JobTitle,
                            invitedOrgName: leadDetails.InviteForFirstTime ? model.WorkingOrganisationName : leadDetails.WorkingOrgName
                        )
                    ); ;

                if (string.IsNullOrWhiteSpace(invitationId))
                {
                    TempData["ErrorMessage"] = "There was an error submitting your details. Please try again later";

                    return RedirectToAction(nameof(ManageLeads));
                }

                _logger.LogInformation("Successfully submitted new organisation user details.");

                var token = _iInvitationTokenService.GenerateToken(invitationId, emailModel?.EmailAddress);

                await _invitationService.SendInvitationEmailAsync(invitationId, new SendInvitationEmailRequest(token));

                return RedirectToAction(nameof(NewLeadConfirmation));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while processing the heat network manager invitation.");

                return View(nameof(CheckYourAnswers), model);
            }
        }


        [HttpGet]
        public IActionResult NewLeadConfirmation()
        {
            //clear session data for new lead invitation
            _sessionHelper.ClearFromSession(HttpContext, SessionKeys.NewLeadInviteEmailViewModelSessionKey);
            _sessionHelper.ClearFromSession(HttpContext, SessionKeys.NewLeadDetailsViewModelSessionKey);
            _sessionHelper.ClearFromSession(HttpContext, SessionKeys.SameOrganisationViewModelSessionKey);

            return View();
        }

        private CheckYourAnswersViewModel CreateCYAModel()
        {
            var leadDetails = _sessionHelper.GetFromSession<NewLeadDetailsViewModel>(
                HttpContext,
                SessionKeys.NewLeadDetailsViewModelSessionKey);
            var sameOrgDetails = _sessionHelper.GetFromSession<SameOrganisationViewModel>(
                HttpContext,
                SessionKeys.SameOrganisationViewModelSessionKey);
            var emailModel = _sessionHelper.GetFromSession<InviteLeadViewModel>(
                HttpContext,
                SessionKeys.NewLeadInviteEmailViewModelSessionKey);

            return new CheckYourAnswersViewModel
            {
                FirstName = leadDetails?.FirstName,
                LastName = leadDetails?.LastName,
                EmailAddress = emailModel?.EmailAddress,
                JobTitle = leadDetails?.JobTitle,
                WorkForSameOrganisation = sameOrgDetails?.WorksForSameOrganisation,
                WorkingOrganisationName = sameOrgDetails?.OrganisationName,
                InviteForFirstTime = leadDetails?.InviteForFirstTime ?? false,
                InvitedRole = "Heat network manager"
            };
        }
    }
}
