using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Text.Json;
using HNTAS.Web.UI.Controllers;
using HNTAS.Web.UI.Models;
using HNTAS.Web.UI.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace HNTAS.Web.UI.Tests.Controllers;

public class PolicyAssistantControllerTests
{
    private readonly Mock<IPolicyAssistantService> _service = new();
    private readonly PolicyAssistantController _controller;
    private readonly IConfiguration _configuration = new ConfigurationBuilder().AddInMemoryCollection(
        new Dictionary<string, string?> { ["PolicyAssistant:Enabled"] = "true" }).Build();

    public PolicyAssistantControllerTests()
    {
        _controller = new PolicyAssistantController(
            _service.Object, NullLogger<PolicyAssistantController>.Instance, _configuration)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };
    }

    [Theory]
    [InlineData("false")]
    [InlineData(null)]
    public async Task Index_WhenDisabledOrUnset_ReturnsNotFoundForGetAndPost(string? enabled)
    {
        _configuration["PolicyAssistant:Enabled"] = enabled;

        Assert.IsType<NotFoundResult>(_controller.Index());
        Assert.IsType<NotFoundResult>(await _controller.Index(
            new PolicyAssistantViewModel { Question = "What is HNTAS?" }, CancellationToken.None));

        _service.VerifyNoOtherCalls();
    }

    [Fact]
    public void Index_ReturnsEmptyFormWithoutCallingService()
    {
        var view = Assert.IsType<ViewResult>(_controller.Index());
        var model = Assert.IsType<PolicyAssistantViewModel>(view.Model);

        Assert.Null(model.Question);
        Assert.Null(model.Reply);
        _service.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("answered")]
    [InlineData("not_found")]
    [InlineData("needs_clarification")]
    [InlineData("outside_capability")]
    [InlineData("blocked")]
    [InlineData("greeting")]
    public async Task Index_ReturnsServiceReplyAndTrimsQuestion(string status)
    {
        var reply = new PolicyAssistantReply(status, "Service message", []);
        _service.Setup(s => s.AskAsync("What is HNTAS?", It.IsAny<CancellationToken>())).ReturnsAsync(reply);

        var view = Assert.IsType<ViewResult>(await _controller.Index(
            new PolicyAssistantViewModel { Question = "  What is HNTAS?  " }, CancellationToken.None));
        var model = Assert.IsType<PolicyAssistantViewModel>(view.Model);

        Assert.Same(reply, model.Reply);
        Assert.Null(model.ServiceError);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(601)]
    public async Task Index_RejectsInvalidQuestionsWithoutCallingService(object? input)
    {
        var model = new PolicyAssistantViewModel
        {
            Question = input is int length ? new string('a', length) : (string?)input
        };
        var errors = new List<ValidationResult>();
        Assert.False(Validator.TryValidateObject(model, new ValidationContext(model), errors, true));
        foreach (var error in errors)
            _controller.ModelState.AddModelError(nameof(model.Question), error.ErrorMessage!);

        var view = Assert.IsType<ViewResult>(await _controller.Index(model, CancellationToken.None));

        Assert.Same(model, view.Model);
        Assert.Equal(400, _controller.Response.StatusCode);
        _service.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Index_AcceptsQuestionAtCharacterLimit()
    {
        var model = new PolicyAssistantViewModel { Question = new string('a', 600) };
        Assert.True(Validator.TryValidateObject(model, new ValidationContext(model), [], true));
        _service.Setup(s => s.AskAsync(model.Question, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PolicyAssistantReply("not_found", null, []));

        await _controller.Index(model, CancellationToken.None);

        _service.Verify(s => s.AskAsync(model.Question, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(429, 429)]
    [InlineData(503, 503)]
    [InlineData(504, 504)]
    [InlineData(500, 503)]
    public async Task Index_ShowsExplicitServiceFailure(int upstreamStatus, int pageStatus)
    {
        _service.Setup(s => s.AskAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("Service failure", null, (HttpStatusCode)upstreamStatus));

        var model = new PolicyAssistantViewModel { Question = "What is HNTAS?" };
        await _controller.Index(model, CancellationToken.None);

        Assert.Equal(pageStatus, _controller.Response.StatusCode);
        Assert.Equal(upstreamStatus == 429
            ? "The assistant is busy. Please try again later." : "The agent is offline", model.ServiceError);
        Assert.Null(model.Reply);
    }

    [Theory]
    [InlineData("timeout", 504)]
    [InlineData("json", 503)]
    [InlineData("configuration", 503)]
    public async Task Index_HandlesTimeoutInvalidResponseAndMissingConfiguration(string failure, int status)
    {
        Exception exception = failure switch
        {
            "timeout" => new TaskCanceledException(),
            "json" => new JsonException(),
            _ => new InvalidOperationException()
        };
        _service.Setup(s => s.AskAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(exception);
        var model = new PolicyAssistantViewModel { Question = "What is HNTAS?" };

        await _controller.Index(model, CancellationToken.None);

        Assert.Equal(status, _controller.Response.StatusCode);
        Assert.Equal("The agent is offline", model.ServiceError);
    }

    [Fact]
    public async Task Index_DoesNotTreatDisconnectedRequestAsServiceTimeout()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        _service.Setup(s => s.AskAsync(It.IsAny<string>(), cancellation.Token))
            .ThrowsAsync(new OperationCanceledException(cancellation.Token));

        await Assert.ThrowsAsync<OperationCanceledException>(() => _controller.Index(
            new PolicyAssistantViewModel { Question = "What is HNTAS?" }, cancellation.Token));
    }
}
