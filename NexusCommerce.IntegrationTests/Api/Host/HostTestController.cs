using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using NexusCommerce.Api.Binding;
using NexusCommerce.Api.Controllers;
using NexusCommerce.Application.Abstractions.Identity;
using NexusCommerce.Application.Abstractions.Paging;
using NexusCommerce.Application.Abstractions.Procedures;

namespace NexusCommerce.IntegrationTests.Api.Host;

/// <summary>Test-only endpoints. Loaded into the test host as an application part; never part of the production assembly.</summary>
[Route("test-api")]
public sealed class HostTestController : ApiControllerBase
{
    [HttpGet("open"), AllowAnonymous]
    public IActionResult Open() => Ok(new { ok = true });

    [HttpGet("secure"), Authorize]
    public IActionResult Secure() => Ok(new { ok = true });

    [HttpGet("admin"), Authorize(Policy = PolicyNames.Admin)]
    public IActionResult Admin() => Ok(new { ok = true });

    [HttpPost("body"), AllowAnonymous]
    public IActionResult Body([FromBody] TestBody body) => Ok(new { body.Name, body.Quantity });

    [HttpPost("idempotent"), AllowAnonymous]
    public IActionResult Idempotent([IdempotencyKey(MaxLength = 56)] IdempotencyKey key) => Ok(new { key = key.Value });

    [HttpGet("paged"), AllowAnonymous]
    public IActionResult Paged([PagedQuery("price", "name")] PagedRequest paging) =>
        Ok(new { paging.Page, paging.PageSize, sort = paging.SortSpecs.Select(s => $"{s.Field}:{(s.Descending ? "desc" : "asc")}") });

    [HttpGet("limited"), AllowAnonymous, EnableRateLimiting("anonymous")]
    public IActionResult Limited() => Ok(new { ok = true });

    [HttpGet("limited-user"), Authorize, EnableRateLimiting("authenticated")]
    public IActionResult LimitedUser() => Ok(new { ok = true });

    [HttpGet("boom"), AllowAnonymous]
    public IActionResult Boom() => throw new InvalidOperationException("secret failure details dbo.Order");

    [HttpGet("slow"), AllowAnonymous]
    public async Task<IActionResult> Slow([FromServices] SlowProbe probe, CancellationToken cancellationToken)
    {
        probe.Started.TrySetResult(true);
        try
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            probe.Observed.TrySetResult(true);
            throw;
        }

        return Ok();
    }

    [HttpGet("me"), Authorize]
    public IActionResult Me([FromServices] ICurrentUser user) =>
        Ok(new { isAuthenticated = user.IsAuthenticated, userId = user.UserId, roles = user.Roles });

    [HttpGet("json"), AllowAnonymous]
    public IActionResult Json() =>
        Ok(new JsonSample(SampleKind.PartialRefund, 12.5m, new DateTime(2026, 12, 8, 7, 0, 0, 345, DateTimeKind.Utc), null));
}
