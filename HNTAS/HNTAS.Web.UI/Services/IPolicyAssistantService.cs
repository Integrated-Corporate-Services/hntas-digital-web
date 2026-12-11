using HNTAS.Web.UI.Models;

namespace HNTAS.Web.UI.Services;

public interface IPolicyAssistantService
{
    Task<PolicyAssistantReply> AskAsync(string question, CancellationToken cancellationToken);
}
