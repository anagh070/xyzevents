using EventManagement.Domain.Enums;

namespace EventManagement.Domain.Entities;

public class Event
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Category { get; set; }
    public DateTime Date { get; set; }
    public string Venue { get; set; } = string.Empty;
    public int Capacity { get; set; }
    public int SeatsBooked { get; set; }
    public EventStatus Status { get; set; } = EventStatus.Draft;

    public Guid OrganiserId { get; set; }
    public User? Organiser { get; set; }

    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
}
