using EventManagement.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventManagement.Api.Controllers;

[Route("api")]
public class BookingsController : ApiControllerBase
{
    private readonly IBookingService _bookingService;

    public BookingsController(IBookingService bookingService)
    {
        _bookingService = bookingService;
    }

    [HttpPost("events/{id:guid}/bookings")]
    [Authorize(Roles = "Participant")]
    public async Task<IActionResult> BookSeat(Guid id, CancellationToken ct)
    {
        if (CurrentUserId is null)
        {
            return Unauthorized();
        }

        var result = await _bookingService.BookSeatAsync(id, CurrentUserId.Value, ct);
        return FromResult(result);
    }

    [HttpDelete("bookings/{id:guid}")]
    [Authorize]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken ct)
    {
        if (CurrentUserId is null || CurrentUserRole is null)
        {
            return Unauthorized();
        }

        var result = await _bookingService.CancelBookingAsync(id, CurrentUserId.Value, CurrentUserRole, ct);
        return FromResult(result);
    }

    [HttpGet("me/bookings")]
    [Authorize(Roles = "Participant")]
    public async Task<IActionResult> GetMyBookings(CancellationToken ct)
    {
        if (CurrentUserId is null)
        {
            return Unauthorized();
        }

        var bookings = await _bookingService.GetMyBookingsAsync(CurrentUserId.Value, ct);
        return Ok(bookings);
    }

    [HttpGet("events/{id:guid}/bookings")]
    [Authorize(Roles = "SuperAdmin,Organiser")]
    public async Task<IActionResult> GetEventBookings(Guid id, CancellationToken ct)
    {
        if (CurrentUserId is null || CurrentUserRole is null)
        {
            return Unauthorized();
        }

        var result = await _bookingService.GetEventBookingsAsync(id, CurrentUserId.Value, CurrentUserRole, ct);
        return FromResult(result);
    }
}
