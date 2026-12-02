using EventManagement.Application.DTOs;
using EventManagement.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventManagement.Api.Controllers;

[Route("api/events")]
public class EventsController : ApiControllerBase
{
    private readonly IEventService _eventService;

    public EventsController(IEventService eventService)
    {
        _eventService = eventService;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> GetPublic([FromQuery] string? category, [FromQuery] string? search, CancellationToken ct)
    {
        var events = await _eventService.GetPublicEventsAsync(category, search, ct);
        return Ok(events);
    }

    [HttpGet("manage")]
    [Authorize(Roles = "SuperAdmin,Organiser")]
    public async Task<IActionResult> GetManaged(CancellationToken ct)
    {
        if (CurrentUserId is null || CurrentUserRole is null)
        {
            return Unauthorized();
        }

        var events = await _eventService.GetManagedEventsAsync(CurrentUserId.Value, CurrentUserRole, ct);
        return Ok(events);
    }

    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var result = await _eventService.GetByIdAsync(id, CurrentUserId, CurrentUserRole, ct);
        return FromResult(result);
    }

    [HttpPost]
    [Authorize(Roles = "SuperAdmin,Organiser")]
    public async Task<IActionResult> Create([FromBody] CreateEventRequest request, CancellationToken ct)
    {
        if (CurrentUserId is null)
        {
            return Unauthorized();
        }

        var result = await _eventService.CreateAsync(request, CurrentUserId.Value, ct);
        return FromResult(result);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "SuperAdmin,Organiser")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateEventRequest request, CancellationToken ct)
    {
        if (CurrentUserId is null || CurrentUserRole is null)
        {
            return Unauthorized();
        }

        var result = await _eventService.UpdateAsync(id, request, CurrentUserId.Value, CurrentUserRole, ct);
        return FromResult(result);
    }

    [HttpPost("{id:guid}/publish")]
    [Authorize(Roles = "SuperAdmin,Organiser")]
    public async Task<IActionResult> Publish(Guid id, CancellationToken ct)
    {
        if (CurrentUserId is null || CurrentUserRole is null)
        {
            return Unauthorized();
        }

        var result = await _eventService.PublishAsync(id, CurrentUserId.Value, CurrentUserRole, ct);
        return FromResult(result);
    }

    [HttpPost("{id:guid}/cancel")]
    [Authorize(Roles = "SuperAdmin,Organiser")]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken ct)
    {
        if (CurrentUserId is null || CurrentUserRole is null)
        {
            return Unauthorized();
        }

        var result = await _eventService.CancelAsync(id, CurrentUserId.Value, CurrentUserRole, ct);
        return FromResult(result);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "SuperAdmin,Organiser")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        if (CurrentUserId is null || CurrentUserRole is null)
        {
            return Unauthorized();
        }

        var result = await _eventService.DeleteAsync(id, CurrentUserId.Value, CurrentUserRole, ct);
        return FromResult(result);
    }
}
