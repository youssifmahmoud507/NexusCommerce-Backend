using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using NexusCommerce.Api.Errors;
using NexusCommerce.Domain.SharedKernel;

namespace NexusCommerce.IntegrationTests.Api.Unit;

[Trait("Layer", "Unit")]
[Trait("Module", "Foundation")]
public class ResultExtensionsTests
{
    private sealed class TestController : ControllerBase
    {
        public TestController()
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };
        }
    }

    private sealed record Dto(string Name, bool IsReplayed = false) : IReplayAware;

    private static int? StatusOf(ActionResult result) => (result as IStatusCodeActionResult)?.StatusCode;

    // U-20
    [Theory]
    [InlineData(ErrorType.Validation, 400)]
    [InlineData(ErrorType.Unauthorized, 401)]
    [InlineData(ErrorType.Forbidden, 403)]
    [InlineData(ErrorType.NotFound, 404)]
    [InlineData(ErrorType.Conflict, 409)]
    [InlineData(ErrorType.BusinessRule, 422)]
    [InlineData(ErrorType.Unavailable, 503)]
    [InlineData(ErrorType.Unexpected, 500)]
    public void ErrorType_MapsToStatus(ErrorType type, int expected)
    {
        var controller = new TestController();
        var result = Result.Failure<Dto>(new Error("Test.Code", "Safe message.", type)).ToActionResult(controller);

        Assert.Equal(expected, StatusOf(result.Result!));
        Assert.Equal(expected, ResultExtensions.StatusCodeFor(type));
    }

    [Fact]
    public void ProblemBody_HasCodeTraceIdAndSafeDetail()
    {
        var controller = new TestController();
        var result = Result.Failure<Dto>(Error.NotFound("Test.Missing", "Not found.")).ToActionResult(controller);

        var problem = Assert.IsType<ProblemDetails>(Assert.IsType<ObjectResult>(result.Result).Value);

        Assert.Equal("urn:nexus:error:Test.Missing", problem.Type);
        Assert.Equal("Test.Missing", problem.Extensions["code"]);
        Assert.False(string.IsNullOrEmpty(problem.Extensions["traceId"] as string));
        Assert.False(string.IsNullOrEmpty(problem.Extensions["correlationId"] as string));
        Assert.Equal("Not found.", problem.Detail);
        Assert.Equal(404, problem.Status);
        Assert.False(problem.Extensions.ContainsKey("errors"));
    }

    [Fact]
    public void ValidationError_IncludesErrorsMap_OtherTypesDoNot()
    {
        var details = new Dictionary<string, string[]> { ["name"] = new[] { "Required" } };
        var controller = new TestController();

        var validation = Result.Failure<Dto>(Error.Validation("Common.ValidationFailed", "Invalid.", details)).ToActionResult(controller);
        var conflict = Result.Failure<Dto>(new Error("X.Y", "m", ErrorType.Conflict, details)).ToActionResult(controller);

        var validationBody = (ProblemDetails)((ObjectResult)validation.Result!).Value!;
        var conflictBody = (ProblemDetails)((ObjectResult)conflict.Result!).Value!;
        Assert.Equal(details, validationBody.Extensions["errors"]);
        Assert.False(conflictBody.Extensions.ContainsKey("errors"));
    }

    [Fact]
    public void CorrelationId_ComesFromTheRequestWhenPresent()
    {
        var controller = new TestController();
        controller.HttpContext.Items[ApiContextKeys.CorrelationIdItem] = "corr-123";

        var result = Result.Failure<Dto>(Error.NotFound("Test.Missing", "m")).ToActionResult(controller);

        var problem = (ProblemDetails)((ObjectResult)result.Result!).Value!;
        Assert.Equal("corr-123", problem.Extensions["correlationId"]);
    }

    [Fact]
    public void Success_Value_Is200()
    {
        var result = Result.Success(new Dto("a")).ToActionResult(new TestController());

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal(200, ok.StatusCode);
        Assert.Equal("a", ((Dto)ok.Value!).Name);
    }

    [Fact]
    public void Success_Created_Is201WithLocation()
    {
        var controller = new TestController();

        var result = Result.Success(new Dto("a")).ToActionResult(controller, controller.CreatedAt<Dto>("/api/v1/things/1"));

        var created = Assert.IsType<CreatedResult>(result.Result);
        Assert.Equal(201, created.StatusCode);
        Assert.Equal("/api/v1/things/1", created.Location);
    }

    [Fact]
    public void Success_NoValue_Is204()
    {
        var result = Result.Success().ToActionResult(new TestController());

        Assert.Equal(204, StatusOf((ActionResult)result));
    }

    [Fact]
    public void NoValueFailure_MapsToProblem()
    {
        var result = Result.Failure(Error.Forbidden("Test.No", "No.")).ToActionResult(new TestController());

        Assert.Equal(403, StatusOf((ActionResult)result));
    }

    [Fact]
    public void ReplayedValue_SetsIdempotentReplayedHeader()
    {
        var controller = new TestController();

        Result.Success(new Dto("a", IsReplayed: true)).ToActionResult(controller);

        Assert.Equal("true", controller.Response.Headers[ApiContextKeys.IdempotentReplayedHeader].ToString());
    }

    [Fact]
    public void NonReplayedValue_HasNoReplayHeader()
    {
        var controller = new TestController();

        Result.Success(new Dto("a", IsReplayed: false)).ToActionResult(controller);

        Assert.False(controller.Response.Headers.ContainsKey(ApiContextKeys.IdempotentReplayedHeader));
    }

    [Theory]
    [InlineData("Database.DeadlockExhausted", true)]
    [InlineData("Database.DeadlockVictim", true)]
    [InlineData("Database.Timeout", false)]
    public void Deadlock503_SetsRetryAfter(string code, bool expected)
    {
        var controller = new TestController();

        Result.Failure<Dto>(new Error(code, "m", ErrorType.Unavailable)).ToActionResult(controller);

        Assert.Equal(expected, controller.Response.Headers.ContainsKey("Retry-After"));
    }

    [Fact]
    public void CancelledResult_Is499WithNoBody()
    {
        var result = Result.Failure<Dto>(Error.Unavailable("Common.Cancelled", "c")).ToActionResult(new TestController());

        Assert.IsType<StatusCodeResult>(result.Result);
        Assert.Equal(499, StatusOf(result.Result!));
    }
}



