using System.Security.Claims;
using EventManagement.Application.Common;
using Microsoft.AspNetCore.Mvc;

namespace EventManagement.Api.Controllers;

[ApiController]
public abstract class ApiControllerBase : ControllerBase
{
    protected Guid? CurrentUserId
    {
        get
        {
            var raw = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return Guid.TryParse(raw, out var id) ? id : null;
        }
    }

    protected string? CurrentUserRole => User.FindFirstValue(ClaimTypes.Role);

    protected IActionResult FromResult<T>(ServiceResult<T> result)
    {
        if (result.IsSuccess)
        {
            return result.StatusCode == 201
                ? StatusCode(201, result.Data)
                : Ok(result.Data);
        }

        return StatusCode(result.StatusCode, new { error = result.ErrorMessage });
    }
}
