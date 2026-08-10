using SQLite;

namespace VolunteerConnect.Models;

[Table("VolunteerOpportunities")]
public class VolunteerOpportunities
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Category { get; set; } = string.Empty;

    public DateTime Date { get; set; }

    public TimeSpan Time { get; set; }

    public string Location { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string Requirements { get; set; } = string.Empty;

    public int AvailablePlaces { get; set; }

    public string ImageName { get; set; } = string.Empty;

    public bool IsAvailable { get; set; }
}
