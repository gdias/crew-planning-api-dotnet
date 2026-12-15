namespace Api.Domain;

public class Duty
{
    public int Id { get; set; }
    public int CrewMemberId { get; set; }
    public CrewMember? CrewMember { get; set; }
    public required string Type { get; set; }   // Flight, Standby, Training...
    public required string Reference { get; set; } // ex: AF1234
    public DateTimeOffset StartUtc { get; set; }
    public DateTimeOffset EndUtc { get; set; }
}