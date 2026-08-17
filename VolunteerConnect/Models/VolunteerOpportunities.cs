using SQLite;

namespace VolunteerConnect.Models;

[Table("VolunteerOpportunities")]
public class VolunteerOpportunities
{
    public static IReadOnlyList<VolunteerOpportunities> SeedData =>
    [
        new()
        {
            SeedKey = "community-garden-working-bee",
            Title = "Community Garden Working Bee",
            Category = "Environment",
            Date = new DateTime(2030, 3, 9),
            Time = new TimeSpan(9, 0, 0),
            Location = "Riverside Community Garden",
            Description = "Help prepare garden beds, weed shared plots, and tidy the community garden.",
            Requirements = "Wear closed shoes and bring gardening gloves if you have them.",
            AvailablePlaces = 8,
            ImageName = "community_garden.jpg",
            IsAvailable = true
        },
        new()
        {
            SeedKey = "food-parcel-packing",
            Title = "Food Parcel Packing",
            Category = "Community support",
            Date = new DateTime(2030, 3, 16),
            Time = new TimeSpan(10, 0, 0),
            Location = "Central Community Hub",
            Description = "Sort donated groceries and pack food parcels for local families.",
            Requirements = "Able to stand for short periods; seated tasks are also available.",
            AvailablePlaces = 12,
            ImageName = "food_bags.jpg",
            IsAvailable = true
        },
        new()
        {
            SeedKey = "coastal-cleanup-morning",
            Title = "Coastal Cleanup Morning",
            Category = "Environment",
            Date = new DateTime(2030, 3, 23),
            Time = new TimeSpan(8, 30, 0),
            Location = "Harbour Beach Reserve",
            Description = "Collect litter from the beach and record the types of waste found.",
            Requirements = "Bring sun protection and a reusable water bottle. Equipment is supplied.",
            AvailablePlaces = 20,
            ImageName = "beach.jpg",
            IsAvailable = true
        },
        new()
        {
            SeedKey = "library-reading-buddy",
            Title = "Library Reading Buddy",
            Category = "Education",
            Date = new DateTime(2030, 3, 30),
            Time = new TimeSpan(13, 0, 0),
            Location = "Northside Library",
            Description = "Read with a young learner and help them build confidence with books.",
            Requirements = "Patient and encouraging manner; a volunteer orientation is provided.",
            AvailablePlaces = 1,
            ImageName = "library.jpg",
            IsAvailable = true
        }
    ];

    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed]
    public string SeedKey { get; set; } = string.Empty;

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
