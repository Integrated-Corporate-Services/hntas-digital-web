using System.Net;
using System.Text.Json;
using HNTAS.Web.UI.Models;
using HNTAS.Web.UI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HNTAS.Web.UI.Controllers;

[AllowAnonymous]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class PolicyAssistantController(
    IPolicyAssistantService service, ILogger<PolicyAssistantController> logger,
    IConfiguration configuration) : Controller
{
    [HttpGet]
    public IActionResult Index()
    {
        if (!configuration.GetValue<bool>("PolicyAssistant:Enabled"))
            return NotFound();

        return View(new PolicyAssistantViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(PolicyAssistantViewModel model, CancellationToken cancellationToken)
    {
        if (!configuration.GetValue<bool>("PolicyAssistant:Enabled"))
            return NotFound();

        if (!ModelState.IsValid)
        {
            Response.StatusCode = StatusCodes.Status400BadRequest;
            return View(model);
        }

        try
        {
            model.Reply = await service.AskAsync(model.Question!.Trim(), cancellationToken);
        }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.TooManyRequests)
        {
            logger.LogWarning("The policy assistant request limit was reached.");
            Response.StatusCode = StatusCodes.Status429TooManyRequests;
            model.ServiceError = "The assistant is busy. Please try again later.";
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("The policy assistant request timed out.");
            Response.StatusCode = StatusCodes.Status504GatewayTimeout;
            model.ServiceError = "The agent is offline";
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or InvalidOperationException)
        {
            logger.LogError(ex, "Unable to get an answer from the policy assistant.");
            Response.StatusCode = ex is HttpRequestException { StatusCode: HttpStatusCode.GatewayTimeout }
                ? StatusCodes.Status504GatewayTimeout : StatusCodes.Status503ServiceUnavailable;
            model.ServiceError = "The agent is offline";
        }

        return View(model);
    }
}
