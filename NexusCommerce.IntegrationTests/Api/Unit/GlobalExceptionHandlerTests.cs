using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NexusCommerce.Api.Errors;

namespace NexusCommerce.IntegrationTests.Api.Unit;

[Trait("Layer", "Unit")]
[Trait("Module", "Foundation")]
public class GlobalExceptionHandlerTests
{
    private static readonly GlobalExceptionHandler Handler = new(NullLogger<GlobalExceptionHandler>.Instance);

    private static DefaultHttpContext NewContext(CancellationToken aborted = default)
    {
        var context = new DefaultHttpContext
        {
            RequestServices = new ServiceCollection().BuildServiceProvider(),
            RequestAborted = aborted
        };
        context.Response.Body = new MemoryStream();
        context.Request.Path = "/api/v1/things";
        return context;
    }

    private static string Body(HttpContext context)
    {
        context.Response.Body.Seek(0, SeekOrigin.Begin);
        return new StreamReader(context.Response.Body, Encoding.UTF8).ReadToEnd();
    }

    [Fact]
    public async Task UnhandledException_Gives500_WithNoExceptionText()
    {
        var context = NewContext();

        var handled = await Handler.TryHandleAsync(
            context, new InvalidOperationException("secret detail dbo.Order connection string"), CancellationToken.None);

        var body = Body(context);
        using var json = JsonDocument.Parse(body);
        Assert.True(handled);
        Assert.Equal(500, context.Response.StatusCode);
        Assert.Equal("Common.Unexpected", json.RootElement.GetProperty("code").GetString());
        Assert.False(string.IsNullOrEmpty(json.RootElement.GetProperty("traceId").GetString()));
        Assert.DoesNotContain("secret", body);
        Assert.DoesNotContain("dbo.Order", body);
        Assert.DoesNotContain("InvalidOperationException", body);
        Assert.DoesNotContain("StackTrace", body, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("application/problem+json", context.Response.ContentType);
    }

    [Fact]
    public async Task CanceledByAbortedRequest_Gives499_WithNoBody()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        var context = NewContext(cts.Token);

        var handled = await Handler.TryHandleAsync(context, new OperationCanceledException(), CancellationToken.None);

        Assert.True(handled);
        Assert.Equal(499, context.Response.StatusCode);
        Assert.Equal(string.Empty, Body(context));
    }

    [Fact]
    public async Task CancellationWithoutAbort_IsAnUnexpectedError()
    {
        var context = NewContext();

        await Handler.TryHandleAsync(context, new OperationCanceledException(), CancellationToken.None);

        Assert.Equal(500, context.Response.StatusCode);
    }

    [Theory]
    [InlineData(400, 400)]
    [InlineData(413, 413)]
    [InlineData(500, 400)]
    public async Task BadHttpRequest_Gives4xxProblemDetails(int exceptionStatus, int expected)
    {
        var context = NewContext();

        await Handler.TryHandleAsync(
            context, new BadHttpRequestException("bad body details", exceptionStatus), CancellationToken.None);

        var body = Body(context);
        using var json = JsonDocument.Parse(body);
        Assert.Equal(expected, context.Response.StatusCode);
        Assert.Equal("Common.ValidationFailed", json.RootElement.GetProperty("code").GetString());
        Assert.DoesNotContain("bad body details", body);
    }

    [Fact]
    public async Task ResponseAlreadyStarted_IsHandledWithoutWriting()
    {
        var context = NewContext();
        await context.Response.WriteAsync("x");
        await context.Response.Body.FlushAsync();
        await context.Response.StartAsync();

        var handled = await Handler.TryHandleAsync(context, new InvalidOperationException("x"), CancellationToken.None);

        Assert.True(handled);
    }

    [Fact]
    public async Task CorrelationIdItem_IsEchoedInTheBody()
    {
        var context = NewContext();
        context.Items[ApiContextKeys.CorrelationIdItem] = "corr-9";

        await Handler.TryHandleAsync(context, new InvalidOperationException("x"), CancellationToken.None);

        using var json = JsonDocument.Parse(Body(context));
        Assert.Equal("corr-9", json.RootElement.GetProperty("correlationId").GetString());
    }
}

