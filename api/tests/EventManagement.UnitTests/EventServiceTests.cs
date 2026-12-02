using EventManagement.Application.DTOs;
using EventManagement.Domain.Entities;
using EventManagement.Domain.Enums;
using EventManagement.Infrastructure.Services;

namespace EventManagement.UnitTests;

public class EventServiceTests
{
    [Fact]
    public async Task CreateEvent_StartsAsDraftWithZeroSeatsBooked()
    {
        await using var scope = await TestDbContextScope.CreateAsync();
        var org = new User { Id = Guid.NewGuid(), Name = "Org", Email = "org@test.com", PasswordHash = "x", Role = UserRole.Organiser };
        scope.Db.Users.Add(org);
        await scope.Db.SaveChangesAsync();

        var sut = new EventService(scope.Db);
        var res = await sut.CreateAsync(
            new CreateEventRequest("Workshop", "EF Core", "Workshop", DateTime.UtcNow.AddDays(5), "Room 101", 30),
            org.Id);

        Assert.True(res.IsSuccess);
        Assert.Equal("Draft", res.Data!.Status);
        Assert.Equal(0, res.Data.SeatsBooked);
        Assert.Equal(30, res.Data.SeatsLeft);
    }

    [Fact]
    public async Task CreateEvent_InThePast_ReturnsValidationError()
    {
        await using var scope = await TestDbContextScope.CreateAsync();
        var org = new User { Id = Guid.NewGuid(), Name = "Org", Email = "org@test.com", PasswordHash = "x", Role = UserRole.Organiser };
        scope.Db.Users.Add(org);
        await scope.Db.SaveChangesAsync();

        var sut = new EventService(scope.Db);
        var res = await sut.CreateAsync(
            new CreateEventRequest("Past Event", null, null, DateTime.UtcNow.AddDays(-1), "Hall", 10),
            org.Id);

        Assert.False(res.IsSuccess);
        Assert.Equal(400, res.StatusCode);
    }

    [Fact]
    public async Task DeleteEvent_WithActiveBookings_RefusedUntilCancelled()
    {
        await using var scope = await TestDbContextScope.CreateAsync();
        var org = new User { Id = Guid.NewGuid(), Name = "Org", Email = "org@test.com", PasswordHash = "x", Role = UserRole.Organiser };
        var participant = new User { Id = Guid.NewGuid(), Name = "Part", Email = "part@test.com", PasswordHash = "x", Role = UserRole.Participant };
        scope.Db.Users.AddRange(org, participant);
        await scope.Db.SaveChangesAsync();

        var eventService = new EventService(scope.Db);
        var bookingService = new BookingService(scope.Db);

        var created = await eventService.CreateAsync(
            new CreateEventRequest("Hackathon", "24h", "Hackathon", DateTime.UtcNow.AddDays(7), "Auditorium", 10),
            org.Id);
        await eventService.PublishAsync(created.Data!.Id, org.Id, nameof(UserRole.Organiser));

        var booked = await bookingService.BookSeatAsync(created.Data.Id, participant.Id);
        Assert.True(booked.IsSuccess);

        var deleteAttempt = await eventService.DeleteAsync(created.Data.Id, org.Id, nameof(UserRole.Organiser));
        Assert.False(deleteAttempt.IsSuccess);
        Assert.Equal(409, deleteAttempt.StatusCode);

        await bookingService.CancelBookingAsync(booked.Data!.Id, participant.Id, nameof(UserRole.Participant));
        var deleteAfterCancel = await eventService.DeleteAsync(created.Data.Id, org.Id, nameof(UserRole.Organiser));
        Assert.True(deleteAfterCancel.IsSuccess);
    }

    [Fact]
    public async Task PublishEvent_ByDifferentOrganiser_ReturnsForbidden()
    {
        await using var scope = await TestDbContextScope.CreateAsync();
        var org1 = new User { Id = Guid.NewGuid(), Name = "Org1", Email = "o1@test.com", PasswordHash = "x", Role = UserRole.Organiser };
        var org2 = new User { Id = Guid.NewGuid(), Name = "Org2", Email = "o2@test.com", PasswordHash = "x", Role = UserRole.Organiser };
        scope.Db.Users.AddRange(org1, org2);
        await scope.Db.SaveChangesAsync();

        var sut = new EventService(scope.Db);
        var created = await sut.CreateAsync(
            new CreateEventRequest("Owned Event", null, null, DateTime.UtcNow.AddDays(3), "Room 2", 20),
            org1.Id);

        var publishOther = await sut.PublishAsync(created.Data!.Id, org2.Id, nameof(UserRole.Organiser));
        Assert.False(publishOther.IsSuccess);
        Assert.Equal(403, publishOther.StatusCode);

        var publishAdmin = await sut.PublishAsync(created.Data.Id, Guid.NewGuid(), nameof(UserRole.SuperAdmin));
        Assert.True(publishAdmin.IsSuccess);
        Assert.Equal("Published", publishAdmin.Data!.Status);
    }
}
