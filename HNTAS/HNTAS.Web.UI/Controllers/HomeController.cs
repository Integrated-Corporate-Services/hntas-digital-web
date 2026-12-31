using HNTAS.Api.Client.Model;
using HNTAS.Web.UI.Authorization;
using HNTAS.Web.UI.Extensions;
using HNTAS.Web.UI.Helpers;
using HNTAS.Web.UI.Models;
using HNTAS.Web.UI.Services.Core;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace HNTAS.Web.UI.Controllers;

public class HomeController : Controller
{
    private readonly IUserService _iUserService;
    private readonly ILogger<HomeController> _logger;
    private readonly ISessionHelper _sessionHelper;
    private readonly IInvitationService _invitationService;
    private readonly IConfiguration _configuration;
    private readonly IUserCacheService _roleService;

    public HomeController(IUserService iUserService,
        ILogger<HomeController> logger,
        ISessionHelper sessionHelper,
        IInvitationService invitationService,
        IConfiguration configuration,
        IUserCacheService roleService)
    {
        _iUserService = iUserService;
        _logger = logger;
        _sessionHelper = sessionHelper;
        _invitationService = invitationService;
        _configuration = configuration;
        _roleService = roleService;
    }

    [Authorize]
    public async Task<IActionResult> Index()
    {
        var email = User.FindFirstValue(SecurityConstants.Claims.Email);
        var oneLoginId = User.GetOneLoginId(_logger);

        var isFirstLoginInSession = string.IsNullOrEmpty(_sessionHelper.GetFromSession<string>(HttpContext, SessionKeys.UserModel_Id_SessionKey));

        if (isFirstLoginInSession)
        {
            // Clear cache for user roles to ensure we get the latest roles from the DB
            await _roleService.ClearUserCacheAsync(oneLoginId);
        }

        var isSuperUserEnabled = _configuration.GetValue<bool>("SuperUserLogin:Enabled");

        var isSuperUser = isSuperUserEnabled && await _iUserService.IsSuperUser(email);

        if (isSuperUser)
        {
            var existingUser = await _iUserService.GetUserByOneLoginId(oneLoginId);
            if (existingUser == null)
            {
                var registration = new InitialUserRegistrationRequest(oneLoginId: oneLoginId, emailId: email, status: UserStatus.Active);
                _logger.LogInformation("Submitting initial user entry for super user.");

                var newUserId = await _iUserService.CreateUser(registration);

                if (string.IsNullOrWhiteSpace(newUserId))
                {
                    _logger.LogError("API returned no valid user object.");
                    TempData["ErrorMessage"] = "Unexpected error during setup. Please try again later";
                    return BadRequest();
                }

                _sessionHelper.SaveToSession(HttpContext, SessionKeys.UserModel_Id_SessionKey, newUserId);
                _sessionHelper.SaveToSession(HttpContext, SessionKeys.IsSuperUserKey, true);

                if (isFirstLoginInSession)
                {
                    _logger.LogInformation("Super user successfully logged in. New user created. UserId: {UserId}", newUserId);
                }

                return RedirectToAction("Index", "AdminDashboard");
            }
            else
            {
                _sessionHelper.SaveToSession(HttpContext, SessionKeys.UserModel_Id_SessionKey, existingUser.Id);
                _sessionHelper.SaveToSession(HttpContext, SessionKeys.IsSuperUserKey, true);

                if (isFirstLoginInSession)
                {
                    _logger.LogInformation("Super user successfully logged in. Existing user. UserId: {UserId}", existingUser.Id);
                }

                return RedirectToAction("Index", "AdminDashboard");
            }
        }

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(oneLoginId))
        {
            _logger.LogError("Missing claims email or oneLoginId");
            TempData["ErrorMessage"] = "Unable to retrieve essential user info. Please try again later";
            return BadRequest();
        }

        // Get the invitation ID from session for authenticated users.
        var invitationId = _sessionHelper.GetFromSession<string>(HttpContext, SessionKeys.InvitationId);

        try
        {

            // If invitationId is present, we are in an invitation flow
            if (!string.IsNullOrEmpty(invitationId))
            {
                //check invitation is already accepted
                var invitation = await _invitationService.GetInvitationByIdAsync(invitationId);

                if (invitation == null)
                {
                    _logger.LogInformation("Invitation not found for invitationId : {invitationId}", invitationId);
                    return BadRequest();
                }

                // Validate invitation email against logged-in user's email
                if (string.IsNullOrWhiteSpace(email) ||
                    !string.Equals(
                        invitation.Email,
                        email,
                        StringComparison.OrdinalIgnoreCase))
                {
                    _logger.LogWarning(
                        "Invitation email does not match logged-in user email. InvitationId: {InvitationId}, OneLoginId: {OneLoginId}",
                        invitationId,
                        oneLoginId);

                    TempData["ErrorMessage"] =
                        "This invitation is associated with a different email address. Please sign in with the invited email address.";

                    // Clear the invitation ID from session after successful acceptance.
                    _sessionHelper.ClearFromSession(HttpContext, SessionKeys.InvitationId);

                    return RedirectToAction("InvitationError", "Home");
                }

                if (invitation.Status == InvitationStatus.Invited)
                {
                    _logger.LogInformation("Processing invitation acceptance. InvitationId: {InvitationId}, OneLoginId: {OneLoginId}", invitationId, oneLoginId);

                    var userId = await _invitationService.AcceptInvitationAsync(new InvitedUserRequest(
                        invitationId: invitationId,
                        oneLoginId: oneLoginId));

                    if (string.IsNullOrWhiteSpace(userId))
                    {
                        _logger.LogError("API returned no valid user object after accepting invitation.");
                        return BadRequest();
                    }

                    // Clear the invitation ID from session after successful acceptance.
                    _sessionHelper.ClearFromSession(HttpContext, SessionKeys.InvitationId);
                    // Clear cache for user roles to ensure we get the latest roles from the DB
                    await _roleService.ClearUserCacheAsync(oneLoginId);

                    _logger.LogInformation("Invitation updated successfully for the invitationId: {InvitationId}", invitationId);

                    _sessionHelper.SaveToSession(HttpContext, SessionKeys.UserModel_Id_SessionKey, userId);
                }
            }

            var existingUser = await _iUserService.GetUserByOneLoginId(oneLoginId);

            // Standard registration flow for non-invited users
            if (existingUser == null)
            {
                var registration = new InitialUserRegistrationRequest(oneLoginId: oneLoginId, emailId: email, status: UserStatus.Active);
                _logger.LogInformation("Submitting initial user entry for OneLoginId: {OneLoginId}", oneLoginId);

                var newUserId = await _iUserService.CreateUser(registration);

                if (string.IsNullOrWhiteSpace(newUserId))
                {
                    _logger.LogError("API returned no valid user object.");
                    TempData["ErrorMessage"] = "Unexpected error during setup. Please try again later";
                    return BadRequest();
                }

                _logger.LogInformation("User successfully created and logged in. UserId: {UserId}", newUserId);

                _sessionHelper.SaveToSession(HttpContext, SessionKeys.UserModel_Id_SessionKey, newUserId);

                return RedirectToAction("StartRegistration", "Organisation");
            }
            // Existing user flow
            else
            {
                _sessionHelper.SaveToSession(HttpContext, SessionKeys.UserModel_Id_SessionKey, existingUser.Id);

                if (isFirstLoginInSession)
                {
                    _logger.LogInformation("User successfully logged in. UserId: {UserId}", existingUser.Id);
                }

                bool hasRoleMappings = existingUser.RoleMappings?.Any() == true;

                bool hasRoles = hasRoleMappings
                    || existingUser.Roles?.Any() == true;

                if (existingUser.OrgId == null && !hasRoles)
                {
                    return RedirectToAction("StartRegistration", "Organisation");
                }
                //else if (existingUser.Roles?.FirstOrDefault() == UserRole.ResponsibleParty && existingUser.OrgId == null && existingUser.Roles.Count() != 0)
                //{
                //    return RedirectToAction("AddOrRegister", "ExistingOrganisation");
                //}
                else
                {
                    return RedirectToAction("UserAccount", "Dashboard");
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception during initial user registration for OneLoginId: {OneLoginId}", oneLoginId);
            TempData["ErrorMessage"] = "Error during account setup. Please contact support";
            return BadRequest();
        }
    }


    public IActionResult Error(int code)
    {
        if (code == 404)
            return View("NotFound");
        else if (code == 403)
            return View("AccessDenied");
        else if (code == 500)
            return View("Error");

        return View("Error");
    }

    public IActionResult InvitationError()
    {
        return View();
    }

    [HttpGet]
    public IActionResult StartPage()
    {
        var invitedEmail = _sessionHelper.GetFromSession<string>(HttpContext, SessionKeys.InvitedTokenEmail);

        if (!string.IsNullOrEmpty(invitedEmail))
        {
            var invitedTokenKey = _sessionHelper.GetFromSession<string?>(HttpContext, SessionKeys.InvitedTokenKey);
            if (string.IsNullOrEmpty(invitedTokenKey))
            {
                this.ShowBackButton("YouHaveBeenInvited", "Contributor");
            }                
            else
            {
                this.ShowBackButton("YouHaveBeenInvited", "Contributor", new { token = invitedTokenKey });
                _sessionHelper.ClearFromSession(HttpContext, SessionKeys.InvitedTokenKey);
            }
                
            ViewBag.NavigateUrl = Url.Action("Index", "Home");
        }
        else
        {
            ViewBag.NavigateUrl = User.Identity?.IsAuthenticated == true
            ? Url.Action("Index", "Home")
            : Url.Action("WhatDoYouWantToDo");
        }

        return View();
    }


    [HttpGet]
    public IActionResult DocumentLibrary()
    {
        return View();
    }

    [HttpGet]
    public IActionResult WhatDoYouWantToDo()
    {
        _ = bool.TryParse(_configuration?.GetSection("ExistingNetworks:EnableFeature")?.Value, out bool isExistingNetworksFeatureEnabled);
        ViewBag.IsExistingNetworksFeatureEnabled = isExistingNetworksFeatureEnabled;
        this.ShowBackButton("StartPage", "Home");
        var model = _sessionHelper.GetFromSession<WhatDoYouWantToDoViewModel>(HttpContext, SessionKeys.WhatDoYouWantToDoViewModelKey) ?? new WhatDoYouWantToDoViewModel();
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult WhatDoYouWantToDo(WhatDoYouWantToDoViewModel model)
    {
        this.ShowBackButton("StartPage", "Home");
        if (!ModelState.IsValid)
        {
            this.ShowBackButton("StartPage", "Home");
            return View(model);
        }

        switch (model.UserPathToday)
        {
            case "registerNewHN":
                _sessionHelper.SaveToSession(HttpContext, SessionKeys.WhatDoYouWantToDoViewModelKey, model);
                return RedirectToAction("AreYouTheRP", "RegistrationEligibility");
            case "updateExistingHN":
                _sessionHelper.SaveToSession(HttpContext, SessionKeys.WhatDoYouWantToDoViewModelKey, model);
                return RedirectToAction("Index", "Home");
            case "registerOperationalHN":
                _sessionHelper.SaveToSession(HttpContext, SessionKeys.WhatDoYouWantToDoViewModelKey, model);
                return RedirectToAction("Index", "Home");
            default:
                ModelState.AddModelError(nameof(model.UserPathToday), "Invalid selection. Please try again");
                return View();
        }
    }
}