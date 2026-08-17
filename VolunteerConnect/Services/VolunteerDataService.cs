using SQLite;
using VolunteerConnect.Models;

namespace VolunteerConnect.Services;

public sealed class VolunteerDataService : IAsyncDisposable
{
    private const string DatabaseFilename = "VolunteerConnect.db3";
    private const string ResetRegistrationSequenceSql =
        """
        UPDATE sqlite_sequence
        SET seq = 0
        WHERE name = 'VolunteerRegistrations'
          AND NOT EXISTS (SELECT 1 FROM VolunteerRegistrations)
        """;

    private readonly SQLiteAsyncConnection _database;
    private readonly SemaphoreSlim _initializationLock = new(1, 1);
    private bool _isInitialized;

    public VolunteerDataService()
        : this(Path.Combine(FileSystem.AppDataDirectory, DatabaseFilename))
    {
    }

    public VolunteerDataService(string databasePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(databasePath);
        _database = new SQLiteAsyncConnection(
            databasePath,
            SQLiteOpenFlags.ReadWrite |
            SQLiteOpenFlags.Create |
            SQLiteOpenFlags.SharedCache);
    }

    public async Task InitializeAsync()
    {
        if (_isInitialized)
        {
            return;
        }

        await _initializationLock.WaitAsync();
        try
        {
            if (_isInitialized)
            {
                return;
            }

            await SwitchLegacyTablesAsync();
            await _database.CreateTableAsync<VolunteerOpportunities>();
            await _database.CreateTableAsync<VolunteerRegistration>();
            await _database.ExecuteAsync(ResetRegistrationSequenceSql);
            await SeedOpportunitiesAsync();
            _isInitialized = true;
        }
        finally
        {
            _initializationLock.Release();
        }
    }

    public async Task<List<VolunteerOpportunities>> GetOpportunitiesAsync()
    {
        await InitializeAsync();
        return await _database.Table<VolunteerOpportunities>()
            .OrderBy(opportunity => opportunity.Date)
            .ToListAsync();
    }

    public async Task<VolunteerOpportunities?> GetOpportunityAsync(int id)
    {
        await InitializeAsync();
        return await _database.Table<VolunteerOpportunities>()
            .Where(opportunity => opportunity.Id == id)
            .FirstOrDefaultAsync();
    }

    public async Task<List<VolunteerRegistration>> GetRegistrationsAsync()
    {
        await InitializeAsync();
        return await _database.Table<VolunteerRegistration>()
            .OrderByDescending(registration => registration.RegistrationDate)
            .ToListAsync();
    }

    public async Task<VolunteerRegistration?> GetRegistrationAsync(int id)
    {
        await InitializeAsync();
        return await _database.Table<VolunteerRegistration>()
            .Where(registration => registration.Id == id)
            .FirstOrDefaultAsync();
    }

    public async Task<int> SaveRegistrationAsync(VolunteerRegistration registration)
    {
        await InitializeAsync();

        if (!registration.ConsentGiven)
        {
            throw new InvalidOperationException(
                "Privacy consent is required before a registration can be saved.");
        }

        var rowsAffected = 0;
        await _database.RunInTransactionAsync(connection =>
        {
            if (registration.Id == 0)
            {
                var opportunity = connection.Find<VolunteerOpportunities>(
                    registration.OpportunityId);
                EnsureOpportunityHasCapacity(opportunity);

                registration.RegistrationDate = DateTime.UtcNow;
                rowsAffected = connection.Insert(registration);
                opportunity!.AvailablePlaces--;
                connection.Update(opportunity);
                return;
            }

            var existingRegistration = connection.Find<VolunteerRegistration>(registration.Id);
            if (existingRegistration is null)
            {
                return;
            }

            if (existingRegistration.OpportunityId != registration.OpportunityId)
            {
                var newOpportunity = connection.Find<VolunteerOpportunities>(
                    registration.OpportunityId);
                EnsureOpportunityHasCapacity(newOpportunity);

                var previousOpportunity = connection.Find<VolunteerOpportunities>(
                    existingRegistration.OpportunityId);
                if (previousOpportunity is not null)
                {
                    previousOpportunity.AvailablePlaces++;
                    connection.Update(previousOpportunity);
                }

                newOpportunity!.AvailablePlaces--;
                connection.Update(newOpportunity);
            }

            rowsAffected = connection.Update(registration);
        });

        return rowsAffected;
    }

    public async Task<int> DeleteRegistrationAsync(int id)
    {
        await InitializeAsync();

        var rowsAffected = 0;
        await _database.RunInTransactionAsync(connection =>
        {
            var registration = connection.Find<VolunteerRegistration>(id);
            if (registration is null)
            {
                return;
            }

            rowsAffected = connection.Delete(registration);
            if (rowsAffected == 0)
            {
                return;
            }

            var opportunity = connection.Find<VolunteerOpportunities>(
                registration.OpportunityId);
            if (opportunity is not null)
            {
                opportunity.AvailablePlaces++;
                connection.Update(opportunity);
            }

            connection.Execute(ResetRegistrationSequenceSql);
        });

        return rowsAffected;
    }

    public async ValueTask DisposeAsync()
    {
        await _database.CloseAsync();
        _initializationLock.Dispose();
    }

    private static void EnsureOpportunityHasCapacity(
        VolunteerOpportunities? opportunity)
    {
        if (opportunity is null)
        {
            throw new InvalidOperationException(
                "The selected volunteer opportunity no longer exists.");
        }

        if (!opportunity.IsAvailable || opportunity.AvailablePlaces <= 0)
        {
            throw new InvalidOperationException(
                "This volunteer opportunity has no places available.");
        }
    }

    private async Task SeedOpportunitiesAsync()
    {
        await _database.RunInTransactionAsync(connection =>
        {
            foreach (var seed in VolunteerOpportunities.SeedData)
            {
                var existingOpportunity = connection
                    .Table<VolunteerOpportunities>()
                    .FirstOrDefault(opportunity => opportunity.SeedKey == seed.SeedKey)
                    ?? connection
                        .Table<VolunteerOpportunities>()
                        .FirstOrDefault(opportunity => opportunity.Title == seed.Title);

                if (existingOpportunity is null)
                {
                    connection.Insert(seed);
                    continue;
                }

                var registrationCount = connection
                    .Table<VolunteerRegistration>()
                    .Count(registration =>
                        registration.OpportunityId == existingOpportunity.Id);
                ApplySeedValues(existingOpportunity, seed, registrationCount);
                connection.Update(existingOpportunity);
            }
        });
    }

    private static void ApplySeedValues(
        VolunteerOpportunities opportunity,
        VolunteerOpportunities seed,
        int registrationCount)
    {
        opportunity.SeedKey = seed.SeedKey;
        opportunity.Title = seed.Title;
        opportunity.Category = seed.Category;
        opportunity.Date = seed.Date;
        opportunity.Time = seed.Time;
        opportunity.Location = seed.Location;
        opportunity.Description = seed.Description;
        opportunity.Requirements = seed.Requirements;
        opportunity.AvailablePlaces = Math.Max(
            seed.AvailablePlaces - registrationCount,
            0);
        opportunity.ImageName = seed.ImageName;
        opportunity.IsAvailable = seed.IsAvailable;
    }

    private async Task SwitchLegacyTablesAsync()
    {
        await _database.RunInTransactionAsync(connection =>
        {
            var registrationColumns = connection.GetTableInfo("VolunteerRegistrations");
            var opportunityColumns = connection.GetTableInfo("VolunteerOpportunities");

            var tablesAreReversed =
                registrationColumns.Any(column => column.Name == "Title") &&
                registrationColumns.All(column => column.Name != "OpportunityId") &&
                opportunityColumns.Any(column => column.Name == "OpportunityId") &&
                opportunityColumns.All(column => column.Name != "Title");

            if (!tablesAreReversed)
            {
                return;
            }

            connection.Execute(
                "ALTER TABLE VolunteerRegistrations RENAME TO VolunteerTableSwap");
            connection.Execute(
                "ALTER TABLE VolunteerOpportunities RENAME TO VolunteerRegistrations");
            connection.Execute(
                "ALTER TABLE VolunteerTableSwap RENAME TO VolunteerOpportunities");
        });
    }
}
