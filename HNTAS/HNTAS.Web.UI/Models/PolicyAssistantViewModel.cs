using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace HNTAS.Web.UI.Models;

public sealed class PolicyAssistantViewModel
{
    [Required(ErrorMessage = "Enter your question.")]
    [StringLength(600, ErrorMessage = "Your question must be 600 characters or fewer.")]
    public string? Question { get; set; }

    [BindNever]
    public PolicyAssistantReply? Reply { get; set; }

    [BindNever]
    public string? ServiceError { get; set; }
}

public sealed record PolicyAssistantReply(string Status, string? Answer, PolicyAssistantSource[] Sources);

public sealed record PolicyAssistantSource(string Title, string Section, string Version, string Url);
