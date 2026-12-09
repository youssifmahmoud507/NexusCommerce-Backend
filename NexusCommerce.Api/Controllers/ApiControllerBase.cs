using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NexusCommerce.Api.Errors;
using NexusCommerce.Domain.SharedKernel;

namespace NexusCommerce.Api.Controllers;

/// <summary>Base class for controllers. No business logic: it only turns a Result into an HTTP result.</summary>
[ApiController]
public abstract class ApiControllerBase : ControllerBase
{
    protected IActionResult FromResult(Result result) => result.ToActionResult(this);

    protected ActionResult<T> FromResult<T>(Result<T> result, Func<T, ActionResult>? onSuccess = null) =>
        result.ToActionResult(this, onSuccess);

    /// <summary>Success is 201 with a Location header.</summary>
    protected ActionResult<T> FromCreated<T>(Result<T> result, string location) =>
        result.ToActionResult(this, this.CreatedAt<T>(location));
}


