using System.Text.Json;
using HNTAS.Web.UI.Models;

namespace HNTAS.Web.UI.Services;

public sealed class PolicyAssistantService(HttpClient httpClient, string? baseUrl) : IPolicyAssistantService
{
    public async Task<PolicyAssistantReply> AskAsync(string question, CancellationToken cancellationToken)
    {
        if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var baseAddress) ||
            (baseAddress.Scheme != Uri.UriSchemeHttps && baseAddress.Scheme != Uri.UriSchemeHttp) ||
            baseAddress.UserInfo.Length != 0 || baseAddress.Query.Length != 0 || baseAddress.Fragment.Length != 0)
        {
            throw new InvalidOperationException("Set POLICY_ASSISTANT_BASE_URL to the hntas-ai-services base URL.");
        }

        var endpoint = new Uri(new Uri(baseAddress.AbsoluteUri.TrimEnd('/') + "/"), "v1/answers");
        using var response = await httpClient.PostAsJsonAsync(endpoint, new { question }, cancellationToken);
        response.EnsureSuccessStatusCode();

        var reply = await response.Content.ReadFromJsonAsync<PolicyAssistantReply>(cancellationToken);
        if (reply is null || reply.Sources is null ||
            (reply.Status is not ("answered" or "not_found" or "needs_clarification" or "outside_capability" or "blocked" or "greeting")) ||
            (reply.Status == "answered" && (string.IsNullOrWhiteSpace(reply.Answer) || reply.Sources.Length == 0)) ||
            (reply.Status != "answered" && (reply.Sources.Length != 0 ||
                (string.IsNullOrWhiteSpace(reply.Answer) && !(reply.Status == "not_found" && reply.Answer is null)))) ||
            reply.Sources.Any(source => source is null ||
                string.IsNullOrWhiteSpace(source.Title) || string.IsNullOrWhiteSpace(source.Section) ||
                string.IsNullOrWhiteSpace(source.Version) ||
                !Uri.TryCreate(source.Url, UriKind.Absolute, out var url) ||
                url.Scheme != Uri.UriSchemeHttps || url.UserInfo.Length != 0))
        {
            throw new JsonException("The policy assistant returned an invalid answer.");
        }

        return reply;
    }
}
