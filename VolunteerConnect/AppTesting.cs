// Run 'dotnet test VolunteerConnect.Tests\VolunteerConnect.Tests.csproj' in console to start tests
// Testing has been made with the help of AI (Mostly the database testing)
using System.Runtime.CompilerServices;

#if VOLUNTEERCONNECT_TESTS

using System.Xml.Linq;
using NUnit.Framework;
using OpenQA.Selenium;
using OpenQA.Selenium.Appium;
using OpenQA.Selenium.Appium.Android;
using OpenQA.Selenium.Appium.Windows;
using SQLite;
using VolunteerConnect.Models;
using VolunteerConnect.Services;
using VolunteerConnect.Views;

#endif

[assembly: InternalsVisibleTo("VolunteerConnect.Tests")]

#if VOLUNTEERCONNECT_TESTS

namespace VolunteerConnect.Tests;

[TestFixture]
public sealed class RegistrationValidationTests
{
    private static readonly VolunteerOpportunities Opportunity = new()
    {
        Id = 1,
        Title = "Community garden",
        IsAvailable = true,
        AvailablePlaces = 3
    };

    [Test]
    public void RequiresOpportunity()
    {
        var error = RegistrationPage.ValidateRegistration(
            null,
            "John Doe",
            "john@example.com",
            "Saturday",
            true);

        Assert.That(error, Is.EqualTo("Select an opportunity first."));
    }

    [Test]
    public void RequiresName()
    {
        var error = RegistrationPage.ValidateRegistration(
            Opportunity,
            "  ",
            "john@example.com",
            "Saturday",
            true);

        Assert.That(error, Is.EqualTo("Enter your preferred name."));
    }

    [TestCase("")]
    [TestCase("not a contact")]
    [TestCase("123456")]
    public void RejectsInvalidContact(string contact)
    {
        var error = RegistrationPage.ValidateRegistration(
            Opportunity,
            "John Doe",
            contact,
            "Saturday",
            true);

        Assert.That(error, Is.EqualTo("Enter a valid email address or phone number."));
    }

    [TestCase("john@example.com")]
    [TestCase("021 123 4567")]
    public void AcceptsEmailOrPhone(string contact)
    {
        var error = RegistrationPage.ValidateRegistration(
            Opportunity,
            "John Doe",
            contact,
            "Saturday",
            true);

        Assert.That(error, Is.Null);
    }

    [Test]
    public void RequiresAvailability()
    {
        var error = RegistrationPage.ValidateRegistration(
            Opportunity,
            "John Doe",
            "john@example.com",
            " ",
            true);

        Assert.That(error, Is.EqualTo("Enter your availability."));
    }

    [Test]
    public void RequiresConsent()
    {
        var error = RegistrationPage.ValidateRegistration(
            Opportunity,
            "John Doe",
            "john@example.com",
            "Saturday",
            false);

        Assert.That(error, Is.EqualTo("Privacy consent is required."));
    }
}

[TestFixture]
public sealed class OpportunitySeedDataTests
{
    [Test]
    public void ContainsCompleteUniqueOpportunities()
    {
        var opportunities = VolunteerOpportunities.SeedData;

        Assert.Multiple(() =>
        {
            Assert.That(opportunities, Is.Not.Empty);
            Assert.That(
                opportunities.Select(opportunity => opportunity.SeedKey),
                Is.Unique.And.All.Not.Empty);
            Assert.That(opportunities.Select(opportunity => opportunity.Title), Is.All.Not.Empty);
            Assert.That(opportunities.Select(opportunity => opportunity.Category), Is.All.Not.Empty);
            Assert.That(opportunities.Select(opportunity => opportunity.Location), Is.All.Not.Empty);
            Assert.That(opportunities.Select(opportunity => opportunity.Description), Is.All.Not.Empty);
            Assert.That(opportunities.Select(opportunity => opportunity.Requirements), Is.All.Not.Empty);
            Assert.That(opportunities.Select(opportunity => opportunity.AvailablePlaces), Is.All.GreaterThanOrEqualTo(0));
        });
    }

    [TestCase(true, 1, true)]
    [TestCase(true, 0, false)]
    [TestCase(true, -1, false)]
    [TestCase(false, 1, false)]
    public void ReportsWhetherRegistrationsAreOpen(
        bool isAvailable,
        int availablePlaces,
        bool expected)
    {
        var opportunity = new VolunteerOpportunities
        {
            IsAvailable = isAvailable,
            AvailablePlaces = availablePlaces
        };

        Assert.That(opportunity.IsOpenForRegistrations, Is.EqualTo(expected));
    }
}

[TestFixture]
[NonParallelizable]
public sealed class VolunteerDataServiceTests
{
    private TemporaryDatabase _database = null!;

    [SetUp]
    public void CreateDatabase()
    {
        _database = new TemporaryDatabase();
    }

    [TearDown]
    public async Task DeleteDatabase()
    {
        await _database.DisposeAsync();
    }

    [Test]
    public async Task LoadsSeededOpportunities()
    {
        var service = _database.CreateService();
        var ordered = await service.GetOpportunitiesAsync();
        var expected = VolunteerOpportunities.SeedData
            .OrderBy(opportunity => opportunity.Date)
            .ToList();

        Assert.That(
            ordered.Select(opportunity => opportunity.Title),
            Is.EqualTo(expected.Select(opportunity => opportunity.Title)));
        var firstOpportunity = ordered.Single(
            opportunity => opportunity.SeedKey == expected[0].SeedKey);
        Assert.That(
            await service.GetOpportunityAsync(firstOpportunity.Id),
            Has.Property(nameof(VolunteerOpportunities.Title)).EqualTo(expected[0].Title));
    }

    [Test]
    public async Task SynchronizesSeedsWhenOpportunityTableAlreadyHasData()
    {
        var seed = VolunteerOpportunities.SeedData[0];
        seed.SeedKey = string.Empty;
        seed.ImageName = string.Empty;

        using (var connection = new SQLiteConnection(_database.DatabasePath))
        {
            connection.Execute(
                """
                CREATE TABLE VolunteerOpportunities (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT NOT NULL,
                    Title VARCHAR,
                    Category VARCHAR,
                    Date BIGINT,
                    Time BIGINT,
                    Location VARCHAR,
                    Description VARCHAR,
                    Requirements VARCHAR,
                    AvailablePlaces INTEGER,
                    ImageName VARCHAR,
                    IsAvailable INTEGER)
                """);
            connection.Execute(
                """
                INSERT INTO VolunteerOpportunities
                    (Title, Category, Date, Time, Location, Description,
                     Requirements, AvailablePlaces, ImageName, IsAvailable)
                VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?)
                """,
                "Existing local opportunity",
                "Community",
                new DateTime(2029, 1, 1).Ticks,
                new TimeSpan(9, 0, 0).Ticks,
                "Town centre",
                "An opportunity saved before catalog seeding.",
                "None",
                2,
                string.Empty,
                true);
            connection.Execute(
                """
                INSERT INTO VolunteerOpportunities
                    (Title, Category, Date, Time, Location, Description,
                     Requirements, AvailablePlaces, ImageName, IsAvailable)
                VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?)
                """,
                seed.Title,
                seed.Category,
                seed.Date.Ticks,
                seed.Time.Ticks,
                seed.Location,
                seed.Description,
                seed.Requirements,
                seed.AvailablePlaces,
                seed.ImageName,
                seed.IsAvailable);
        }

        var service = _database.CreateService();
        var opportunities = await service.GetOpportunitiesAsync();
        var synchronizedSeed = opportunities.Single(
            opportunity => opportunity.Title == seed.Title);

        Assert.Multiple(() =>
        {
            Assert.That(
                opportunities.Select(opportunity => opportunity.SeedKey),
                Does.Contain(VolunteerOpportunities.SeedData[0].SeedKey));
            Assert.That(
                opportunities.Select(opportunity => opportunity.Title),
                Does.Contain("Existing local opportunity"));
            Assert.That(
                synchronizedSeed.ImageName,
                Is.EqualTo(VolunteerOpportunities.SeedData[0].ImageName));
        });
    }

    [Test]
    public async Task UpdatesRegistrationCapacity()
    {
        var service = _database.CreateService();
        var firstOpportunity = await GetSeededOpportunityAsync(service, 0);
        var secondOpportunity = await GetSeededOpportunityAsync(service, 1);

        var beforeSave = DateTime.UtcNow;
        var registration = CreateRegistration(firstOpportunity.Id, "John Doe");
        Assert.That(await service.SaveRegistrationAsync(registration), Is.EqualTo(1));
        var afterSave = DateTime.UtcNow;

        Assert.Multiple(() =>
        {
            Assert.That(registration.Id, Is.GreaterThan(0));
            Assert.That(registration.RegistrationDate, Is.InRange(beforeSave, afterSave));
        });
        Assert.That(
            (await service.GetOpportunityAsync(firstOpportunity.Id))?.AvailablePlaces,
            Is.EqualTo(firstOpportunity.AvailablePlaces - 1));

        registration.OpportunityId = secondOpportunity.Id;
        registration.Availability = "Sunday";
        Assert.That(await service.SaveRegistrationAsync(registration), Is.EqualTo(1));
        var restoredFirstOpportunity = await service.GetOpportunityAsync(firstOpportunity.Id);
        var reducedSecondOpportunity = await service.GetOpportunityAsync(secondOpportunity.Id);
        Assert.Multiple(() =>
        {
            Assert.That(
                restoredFirstOpportunity?.AvailablePlaces,
                Is.EqualTo(firstOpportunity.AvailablePlaces));
            Assert.That(
                reducedSecondOpportunity?.AvailablePlaces,
                Is.EqualTo(secondOpportunity.AvailablePlaces - 1));
        });

        Assert.That(await service.DeleteRegistrationAsync(registration.Id), Is.EqualTo(1));
        var deletedRegistration = await service.GetRegistrationAsync(registration.Id);
        var restoredSecondOpportunity = await service.GetOpportunityAsync(secondOpportunity.Id);
        Assert.Multiple(() =>
        {
            Assert.That(deletedRegistration, Is.Null);
            Assert.That(
                restoredSecondOpportunity?.AvailablePlaces,
                Is.EqualTo(secondOpportunity.AvailablePlaces));
        });
    }

    [Test]
    public async Task ResetsRegistrationIdAfterLastRegistrationIsDeleted()
    {
        var service = _database.CreateService();
        var opportunity = await GetSeededOpportunityAsync(service, 0);
        var firstRegistration = CreateRegistration(opportunity.Id, "John Doe");
        await service.SaveRegistrationAsync(firstRegistration);

        Assert.That(firstRegistration.Id, Is.EqualTo(1));
        Assert.That(
            await service.DeleteRegistrationAsync(firstRegistration.Id),
            Is.EqualTo(1));
        Assert.That(await service.GetRegistrationsAsync(), Is.Empty);

        var nextRegistration = CreateRegistration(opportunity.Id, "Jane Doe");
        await service.SaveRegistrationAsync(nextRegistration);

        Assert.That(nextRegistration.Id, Is.EqualTo(1));
    }

    [Test]
    public async Task RejectsFullOpportunity()
    {
        var service = _database.CreateService();
        var opportunity = await GetSeededOpportunityAsync(service, 3);
        await service.SaveRegistrationAsync(CreateRegistration(opportunity.Id, "First volunteer"));

        var exception = Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await service.SaveRegistrationAsync(
                CreateRegistration(opportunity.Id, "John Doe")));

        Assert.That(exception!.Message, Does.Contain("no places available"));
        Assert.That(await service.GetRegistrationsAsync(), Has.Count.EqualTo(1));
        Assert.That(
            await service.GetOpportunityAsync(opportunity.Id),
            Has.Property(nameof(VolunteerOpportunities.AvailablePlaces)).Zero
                .And.Property(nameof(VolunteerOpportunities.IsOpenForRegistrations)).False);
    }

    [Test]
    public async Task RejectsMissingOpportunity()
    {
        var service = _database.CreateService();

        var exception = Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await service.SaveRegistrationAsync(CreateRegistration(99999, "John Doe")));

        Assert.That(exception!.Message, Does.Contain("no longer exists"));
        Assert.That(await service.GetRegistrationsAsync(), Is.Empty);
    }

    [Test]
    public async Task EnforcesConsent()
    {
        var service = _database.CreateService();
        var opportunity = await GetSeededOpportunityAsync(service, 0);
        var registration = CreateRegistration(opportunity.Id, "John Doe");
        registration.ConsentGiven = false;

        var exception = Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await service.SaveRegistrationAsync(registration));

        Assert.That(exception!.Message, Does.Contain("Privacy consent is required"));
        Assert.That(await service.GetRegistrationsAsync(), Is.Empty);
        Assert.That(
            (await service.GetOpportunityAsync(opportunity.Id))?.AvailablePlaces,
            Is.EqualTo(opportunity.AvailablePlaces));
    }

    [Test]
    public async Task PersistsAfterReopen()
    {
        var firstService = _database.CreateService();
        var opportunity = await GetSeededOpportunityAsync(firstService, 0);
        var registration = CreateRegistration(opportunity.Id, "John Doe");
        await firstService.SaveRegistrationAsync(registration);
        await _database.CloseAsync(firstService);

        var reopenedService = _database.CreateService();
        var reloadedOpportunity = await reopenedService.GetOpportunityAsync(opportunity.Id);
        var reloadedRegistration = await reopenedService.GetRegistrationAsync(registration.Id);

        Assert.Multiple(() =>
        {
            Assert.That(reloadedOpportunity?.Title, Is.EqualTo(opportunity.Title));
            Assert.That(
                reloadedOpportunity?.AvailablePlaces,
                Is.EqualTo(opportunity.AvailablePlaces - 1));
            Assert.That(reloadedRegistration?.PreferredName, Is.EqualTo("John Doe"));
            Assert.That(reloadedRegistration?.ContactDetail, Is.EqualTo("john@example.com"));
            Assert.That(reloadedRegistration?.ConsentGiven, Is.True);
        });
    }

    [Test]
    public async Task PreventsOverbooking()
    {
        var service = _database.CreateService();
        var opportunity = await GetSeededOpportunityAsync(service, 3);

        var attempts = new[]
        {
            TrySaveAsync(service, CreateRegistration(opportunity.Id, "John Doe")),
            TrySaveAsync(service, CreateRegistration(opportunity.Id, "Jane Doe"))
        };
        var results = await Task.WhenAll(attempts);
        var registrations = await service.GetRegistrationsAsync();
        var updatedOpportunity = await service.GetOpportunityAsync(opportunity.Id);

        Assert.Multiple(() =>
        {
            Assert.That(results.Count(result => result), Is.EqualTo(1));
            Assert.That(registrations, Has.Count.EqualTo(1));
            Assert.That(updatedOpportunity?.AvailablePlaces, Is.Zero);
        });
    }

    private static async Task<bool> TrySaveAsync(
        VolunteerDataService service,
        VolunteerRegistration registration)
    {
        try
        {
            await service.SaveRegistrationAsync(registration);
            return true;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
    }

    private static async Task<VolunteerOpportunities> GetSeededOpportunityAsync(
        VolunteerDataService service,
        int seedIndex)
    {
        var seedKey = VolunteerOpportunities.SeedData[seedIndex].SeedKey;
        return (await service.GetOpportunitiesAsync()).Single(
            opportunity => opportunity.SeedKey == seedKey);
    }

    private static VolunteerRegistration CreateRegistration(
        int opportunityId,
        string preferredName)
    {
        return new VolunteerRegistration
        {
            OpportunityId = opportunityId,
            PreferredName = preferredName,
            ContactDetail = "john@example.com",
            Availability = "Saturday morning",
            Notes = "Test registration",
            ConsentGiven = true
        };
    }
}

[TestFixture]
public sealed class NavigationContractTests
{
    [Test]
    public void ListsMainRoutes()
    {
        var shell = XDocument.Load(TestPaths.File("VolunteerConnect", "AppShell.xaml"));
        var routes = shell
            .Descendants()
            .Where(element => element.Name.LocalName == "FlyoutItem")
            .Select(element => element.Attribute("Route")?.Value)
            .Where(route => route is not null)
            .ToArray();

        Assert.That(
            routes,
            Is.EquivalentTo(new[]
            {
                "HomePage",
                "OpportunitiesPage",
                "MyRegistrationsPage",
                "PrivacyInfoPage"
            }));
    }

    [Test]
    public void RegistersDetailAndRegistrationRoutes()
    {
        var source = TestPaths.Read("VolunteerConnect", "AppShell.xaml.cs");

        Assert.Multiple(() =>
        {
            Assert.That(source, Does.Contain("nameof(Views.OpportunityDetailPage)"));
            Assert.That(source, Does.Contain("nameof(Views.RegistrationPage)"));
            Assert.That(source, Does.Not.Contain("OpportunityFormPage"));
        });
    }

    [Test]
    public void PageRoutesAreValid()
    {
        var home = TestPaths.Read("VolunteerConnect", "Views", "HomePage.xaml.cs");
        var opportunities = TestPaths.Read(
            "VolunteerConnect",
            "Views",
            "OpportunitiesPage.xaml.cs");
        var details = TestPaths.Read(
            "VolunteerConnect",
            "Views",
            "OpportunityDetailPage.xaml.cs");
        var registrations = TestPaths.Read(
            "VolunteerConnect",
            "Views",
            "MyRegistrationsPage.xaml.cs");
        var registrationForm = TestPaths.Read(
            "VolunteerConnect",
            "Views",
            "RegistrationPage.xaml.cs");

        Assert.Multiple(() =>
        {
            Assert.That(home, Does.Contain("//OpportunitiesPage"));
            Assert.That(home, Does.Contain("nameof(OpportunityDetailPage)"));
            Assert.That(opportunities, Does.Contain("nameof(OpportunityDetailPage)"));
            Assert.That(details, Does.Contain("nameof(RegistrationPage)"));
            Assert.That(registrations, Does.Contain("nameof(OpportunityDetailPage)"));
            Assert.That(registrations, Does.Contain("nameof(RegistrationPage)"));
            Assert.That(registrationForm, Does.Contain("//MyRegistrationsPage"));
        });
    }

    [Test]
    public void OpportunityCatalogHasNoCreateUpdateOrDeleteControls()
    {
        var service = TestPaths.Read(
            "VolunteerConnect",
            "Services",
            "VolunteerDataService.cs");
        var opportunitiesPage = TestPaths.Read(
            "VolunteerConnect",
            "Views",
            "OpportunitiesPage.xaml");
        var detailsPage = TestPaths.Read(
            "VolunteerConnect",
            "Views",
            "OpportunityDetailPage.xaml");

        Assert.Multiple(() =>
        {
            Assert.That(service, Does.Not.Contain("SaveOpportunityAsync"));
            Assert.That(service, Does.Not.Contain("DeleteOpportunityAsync"));
            Assert.That(opportunitiesPage, Does.Not.Contain("Add opportunity"));
            Assert.That(detailsPage, Does.Not.Contain("Edit opportunity"));
            Assert.That(detailsPage, Does.Not.Contain("Delete opportunity"));
        });
    }
}

[TestFixture]
public sealed class PrivacyControlTests
{
    [Test]
    public void NoticeMatchesStorage()
    {
        var privacyPage = XDocument.Load(
            TestPaths.File("VolunteerConnect", "Views", "PrivacyInfoPage.xaml"));
        var notice = string.Join(
            " ",
            privacyPage
                .Descendants()
                .Select(element => element.Attribute("Text")?.Value)
                .Where(text => !string.IsNullOrWhiteSpace(text)));

        Assert.Multiple(() =>
        {
            Assert.That(notice, Does.Contain("local SQLite database"));
            Assert.That(notice, Does.Contain("remains there when the app closes"));
            Assert.That(notice, Does.Contain("not sent to a server"));
            Assert.That(notice, Does.Not.Contain("has no database"));
            Assert.That(notice, Does.Not.Contain("cleared when the app closes"));
        });
    }

    [Test]
    public void AndroidBackupIsDisabled()
    {
        var manifest = XDocument.Load(
            TestPaths.File(
                "VolunteerConnect",
                "Platforms",
                "Android",
                "AndroidManifest.xml"));
        XNamespace android = "http://schemas.android.com/apk/res/android";
        var application = manifest
            .Descendants()
            .Single(element => element.Name.LocalName == "application");

        Assert.That(application.Attribute(android + "allowBackup")?.Value, Is.EqualTo("false"));
    }

    [Test]
    public void ServiceHasNoNetworkTransport()
    {
        var service = TestPaths.Read(
            "VolunteerConnect",
            "Services",
            "VolunteerDataService.cs");

        Assert.Multiple(() =>
        {
            Assert.That(service, Does.Not.Contain("HttpClient"));
            Assert.That(service, Does.Not.Contain("HttpRequestMessage"));
            Assert.That(service, Does.Not.Contain("WebRequest"));
        });
    }
}

[TestFixture]
[Category("UI")]
[NonParallelizable]
public sealed class AppiumUserInterfaceTests
{
    private AppiumDriver _driver = null!;

    [SetUp]
    public void StartApp()
    {
        var app = Environment.GetEnvironmentVariable("VOLUNTEERCONNECT_UI_APP");
        if (string.IsNullOrWhiteSpace(app))
        {
            Assert.Ignore(
                "Set VOLUNTEERCONNECT_UI_APP to an APK path, Android package ID, " +
                "or Windows application path to run Appium UI tests.");
        }

        var platform = Environment.GetEnvironmentVariable("VOLUNTEERCONNECT_UI_PLATFORM")
            ?? "Android";
        var serverAddress = Environment.GetEnvironmentVariable(
                "VOLUNTEERCONNECT_APPIUM_SERVER")
            ?? "http://127.0.0.1:4723";
        var deviceName = Environment.GetEnvironmentVariable(
                "VOLUNTEERCONNECT_UI_DEVICE")
            ?? (platform.Equals("Windows", StringComparison.OrdinalIgnoreCase)
                ? "WindowsPC"
                : "Android Emulator");

        var options = new AppiumOptions
        {
            PlatformName = platform,
            AutomationName = platform.Equals("Windows", StringComparison.OrdinalIgnoreCase)
                ? "Windows"
                : "UiAutomator2",
            DeviceName = deviceName
        };
        options.AddAdditionalAppiumOption("noReset", false);

        if (System.IO.File.Exists(app))
        {
            options.App = Path.GetFullPath(app);
        }
        else if (platform.Equals("Android", StringComparison.OrdinalIgnoreCase))
        {
            options.AddAdditionalAppiumOption("appPackage", app);
            options.AddAdditionalAppiumOption("appWaitActivity", "*");
        }
        else
        {
            options.App = app;
        }

        var server = new Uri(serverAddress);
        _driver = platform.Equals("Windows", StringComparison.OrdinalIgnoreCase)
            ? new WindowsDriver(server, options, TimeSpan.FromMinutes(2))
            : new AndroidDriver(server, options, TimeSpan.FromMinutes(2));
    }

    [TearDown]
    public void StopApp()
    {
        _driver?.Quit();
        _driver?.Dispose();
    }

    [Test]
    public void BrowsesSeededOpportunities()
    {
        AssertVisibleText("VolunteerConnect");
        AssertVisibleText("Community Garden Working Bee");
        TapText("Browse opportunities");
        AssertVisibleText("Volunteer opportunities");
        AssertVisibleText("Community Garden Working Bee");
    }

    [Test]
    public void OpensSeededOpportunityDetails()
    {
        TapText("Browse opportunities");
        TapText("View details");
        AssertVisibleText("Volunteer requirements");
        AssertVisibleText("Register interest");
    }

    private void TapText(string text)
    {
        WaitForText(text).Click();
    }

    private void AssertVisibleText(string text)
    {
        Assert.That(WaitForText(text).Displayed, Is.True);
    }

    private IWebElement WaitForText(string text)
    {
        var escapedText = EscapeXPath(text);
        var by = MobileBy.XPath(
            $"//*[@text={escapedText} or @content-desc={escapedText} or " +
            $"@Name={escapedText} or @name={escapedText} or @label={escapedText}]");
        var timeoutAt = DateTime.UtcNow.AddSeconds(15);
        Exception? lastError = null;

        while (DateTime.UtcNow < timeoutAt)
        {
            try
            {
                var element = _driver.FindElements(by).FirstOrDefault(candidate => candidate.Displayed);
                if (element is not null)
                {
                    return element;
                }
            }
            catch (WebDriverException exception)
            {
                lastError = exception;
            }

            Thread.Sleep(100);
        }

        throw new WebDriverTimeoutException(
            $"Could not find visible text '{text}' within 15 seconds.",
            lastError);
    }

    private static string EscapeXPath(string value)
    {
        if (!value.Contains('\''))
        {
            return $"'{value}'";
        }

        if (!value.Contains('"'))
        {
            return $"\"{value}\"";
        }

        return "concat('" + value.Replace("'", "', \"'\", '") + "')";
    }
}

internal sealed class TemporaryDatabase : IAsyncDisposable
{
    private readonly List<VolunteerDataService> _services = [];
    private readonly string _directory;

    public TemporaryDatabase()
    {
        _directory = Path.Combine(
            Path.GetTempPath(),
            "VolunteerConnect.Tests",
            Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_directory);
        DatabasePath = Path.Combine(_directory, "VolunteerConnect.db3");
    }

    public string DatabasePath { get; }

    public VolunteerDataService CreateService()
    {
        var service = new VolunteerDataService(DatabasePath);
        _services.Add(service);
        return service;
    }

    public async Task CloseAsync(VolunteerDataService service)
    {
        if (_services.Remove(service))
        {
            await service.DisposeAsync();
        }
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var service in _services.ToArray())
        {
            await service.DisposeAsync();
        }

        _services.Clear();
        if (Directory.Exists(_directory))
        {
            var expectedRoot = Path.GetFullPath(
                Path.Combine(Path.GetTempPath(), "VolunteerConnect.Tests")) +
                Path.DirectorySeparatorChar;
            var resolvedDirectory = Path.GetFullPath(_directory);
            if (!resolvedDirectory.StartsWith(expectedRoot, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    $"Refusing to delete unexpected test directory '{resolvedDirectory}'.");
            }

            Directory.Delete(_directory, recursive: true);
        }
    }
}

internal static class TestPaths
{
    private static readonly Lazy<string> SolutionRoot = new(FindSolutionRoot);

    public static string File(params string[] parts)
    {
        return Path.Combine([SolutionRoot.Value, .. parts]);
    }

    public static string Read(params string[] parts)
    {
        return System.IO.File.ReadAllText(File(parts));
    }

    private static string FindSolutionRoot()
    {
        for (var directory = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
             directory is not null;
             directory = directory.Parent)
        {
            if (System.IO.File.Exists(
                    Path.Combine(directory.FullName, "VolunteerConnect.sln")))
            {
                return directory.FullName;
            }
        }

        throw new DirectoryNotFoundException(
            "Could not locate VolunteerConnect.sln from the test output directory.");
    }
}

#else

namespace VolunteerConnect;

internal sealed class AppTesting
{
}

#endif
