using EventManagement.Domain.Entities;
using EventManagement.Domain.Enums;
using EventManagement.Infrastructure.Services;

namespace EventManagement.UnitTests;

public class BookingServiceTests
{
    private static async Task<(User organiser, User p1, User p2, User p3, Event ev)> SeedScenarioAsync(
        TestDbContextScope scope,
        int capacity = 2,
        EventStatus status = EventStatus.Published)
    {
        var organiser = new User
        {
            Id = Guid.NewGuid(),
            Name = "Organiser One",
            Email = "org@xyzevents.com",
            PasswordHash = "hash",
            Role = UserRole.Organiser
        };
        var p1 = new User { Id = Guid.NewGuid(), Name = "P1", Email = "p1@xyzevents.com", PasswordHash = "hash", Role = UserRole.Participant };
        var p2 = new User { Id = Guid.NewGuid(), Name = "P2", Email = "p2@xyzevents.com", PasswordHash = "hash", Role = UserRole.Participant };
        var p3 = new User { Id = Guid.NewGuid(), Name = "P3", Email = "p3@xyzevents.com", PasswordHash = "hash", Role = UserRole.Participant };

        var ev = new Event
        {
            Id = Guid.NewGuid(),
            Title = "DotNet Summit",
            Description = "Annual technical conference",
            Category = "Conference",
            Date = DateTime.UtcNow.AddDays(10),
            Venue = "Bengaluru Hall A",
            Capacity = capacity,
            SeatsBooked = 0,
            Status = status,
            OrganiserId = organiser.Id
        };

        scope.Db.Users.AddRange(organiser, p1, p2, p3);
        scope.Db.Events.Add(ev);
        await scope.Db.SaveChangesAsync();

        return (organiser, p1, p2, p3, ev);
    }

    [Fact]
    public async Task BookSeat_LastSeatBooked_NextBookingRefusedWithEventFull()
    {
        await using var scope = await TestDbContextScope.CreateAsync();
        var (_, p1, p2, p3, ev) = await SeedScenarioAsync(scope, capacity: 2);
        var sut = new BookingService(scope.Db);

        var r1 = await sut.BookSeatAsync(ev.Id, p1.Id);
        var r2 = await sut.BookSeatAsync(ev.Id, p2.Id);
        var r3 = await sut.BookSeatAsync(ev.Id, p3.Id);

        Assert.True(r1.IsSuccess);
        Assert.True(r2.IsSuccess);
        Assert.False(r3.IsSuccess);
        Assert.Equal(409, r3.StatusCode);
        Assert.Equal("event full", r3.ErrorMessage);

        var updatedEvent = await scope.Db.Events.FindAsync(ev.Id);
        Assert.NotNull(updatedEvent);
        Assert.Equal(2, updatedEvent.SeatsBooked);
    }

    [Fact]
    public async Task BookSeat_SameParticipantTwice_RefusedWithAlreadyBooked()
    {
        await using var scope = await TestDbContextScope.CreateAsync();
        var (_, p1, _, _, ev) = await SeedScenarioAsync(scope, capacity: 5);
        var sut = new BookingService(scope.Db);

        var first = await sut.BookSeatAsync(ev.Id, p1.Id);
        var duplicate = await sut.BookSeatAsync(ev.Id, p1.Id);

        Assert.True(first.IsSuccess);
        Assert.False(duplicate.IsSuccess);
        Assert.Equal(409, duplicate.StatusCode);
        Assert.Equal("already booked", duplicate.ErrorMessage);

        var updatedEvent = await scope.Db.Events.FindAsync(ev.Id);
        Assert.Equal(1, updatedEvent!.SeatsBooked);
    }

    [Theory]
    [InlineData(EventStatus.Draft)]
    [InlineData(EventStatus.Cancelled)]
    public async Task BookSeat_NonPublishedEvent_Refused(EventStatus status)
    {
        await using var scope = await TestDbContextScope.CreateAsync();
        var (_, p1, _, _, ev) = await SeedScenarioAsync(scope, capacity: 5, status: status);
        var sut = new BookingService(scope.Db);

        var result = await sut.BookSeatAsync(ev.Id, p1.Id);

        Assert.False(result.IsSuccess);
        Assert.Equal(400, result.StatusCode);
    }

    [Fact]
    public async Task CancelBooking_FreesSeatAndAllowsRebookingWhileKeepingHistory()
    {
        await using var scope = await TestDbContextScope.CreateAsync();
        var (_, p1, p2, _, ev) = await SeedScenarioAsync(scope, capacity: 1);
        var sut = new BookingService(scope.Db);

        var b1 = await sut.BookSeatAsync(ev.Id, p1.Id);
        Assert.True(b1.IsSuccess);

        var fullAttempt = await sut.BookSeatAsync(ev.Id, p2.Id);
        Assert.False(fullAttempt.IsSuccess);
        Assert.Equal("event full", fullAttempt.ErrorMessage);

        var cancel = await sut.CancelBookingAsync(b1.Data!.Id, p1.Id, nameof(UserRole.Participant));
        Assert.True(cancel.IsSuccess);
        Assert.Equal("Cancelled", cancel.Data!.Status);
        Assert.NotNull(cancel.Data.CancelledAt);

        var rebook = await sut.BookSeatAsync(ev.Id, p1.Id);
        Assert.True(rebook.IsSuccess);

        var history = await sut.GetMyBookingsAsync(p1.Id);
        Assert.Equal(2, history.Count);
        Assert.Contains(history, b => b.Status == "Cancelled");
        Assert.Contains(history, b => b.Status == "Active");
    }

    [Fact]
    public async Task CancelBooking_ByOtherParticipant_ReturnsForbidden()
    {
        await using var scope = await TestDbContextScope.CreateAsync();
        var (_, p1, p2, _, ev) = await SeedScenarioAsync(scope, capacity: 2);
        var sut = new BookingService(scope.Db);

        var booking = await sut.BookSeatAsync(ev.Id, p1.Id);
        var cancelAttempt = await sut.CancelBookingAsync(booking.Data!.Id, p2.Id, nameof(UserRole.Participant));

        Assert.False(cancelAttempt.IsSuccess);
        Assert.Equal(403, cancelAttempt.StatusCode);
    }

    [Fact]
    public async Task CancelBooking_ByEventOrganiser_Succeeds()
    {
        await using var scope = await TestDbContextScope.CreateAsync();
        var (organiser, p1, _, _, ev) = await SeedScenarioAsync(scope, capacity: 2);
        var sut = new BookingService(scope.Db);

        var booking = await sut.BookSeatAsync(ev.Id, p1.Id);
        var cancelByOrg = await sut.CancelBookingAsync(booking.Data!.Id, organiser.Id, nameof(UserRole.Organiser));

        Assert.True(cancelByOrg.IsSuccess);
        Assert.Equal("Cancelled", cancelByOrg.Data!.Status);
        var updated = await scope.Db.Events.FindAsync(ev.Id);
        Assert.Equal(0, updated!.SeatsBooked);
    }

    [Fact]
    public async Task BookSeat_ByOrganiserRole_ReturnsForbidden()
    {
        await using var scope = await TestDbContextScope.CreateAsync();
        var (organiser, _, _, _, ev) = await SeedScenarioAsync(scope, capacity: 2);
        var sut = new BookingService(scope.Db);

        var attempt = await sut.BookSeatAsync(ev.Id, organiser.Id);

        Assert.False(attempt.IsSuccess);
        Assert.Equal(403, attempt.StatusCode);
    }
}
