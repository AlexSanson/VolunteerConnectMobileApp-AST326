// Run 'dotnet test VolunteerConnect.Tests\VolunteerConnect.Tests.csproj' in console to start tests
// Testing has been made with the help of AI
using System.Runtime.CompilerServices;

#if VOLUNTEERCONNECT_TESTS

using System.Xml.Linq;
using NUnit.Framework;
using OpenQA.Selenium;
using OpenQA.Selenium.Appium;
using OpenQA.Selenium.Appium.Android;
using OpenQA.Selenium.Appium.Windows;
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
public sealed class OpportunityValidationTests
{
    private static string? Validate(
        string? title = "Community garden",
        string? category = "Environment",
        string? location = "Town centre",
        string? description = "Help maintain the garden.",
        string? requirements = "Closed shoes",
        string? places = "5",
        string? imageName = "garden.png")
    {
        return OpportunityFormPage.ValidateOpportunity(
            title,
            category,
            location,
            description,
            requirements,
            places,
            imageName);
    }

    [Test]
    public void RequiresTitle()
    {
        Assert.That(Validate(title: " "), Is.EqualTo("Enter a title."));
    }

    [Test]
    public void RequiresCategory()
    {
        Assert.That(Validate(category: null), Is.EqualTo("Enter a category."));
    }

    [Test]
    public void RequiresLocation()
    {
        Assert.That(Validate(location: ""), Is.EqualTo("Enter a location."));
    }

    [Test]
    public void RequiresDescription()
    {
        Assert.That(Validate(description: " "), Is.EqualTo("Enter a description."));
    }

    [Test]
    public void RequiresRequirements()
    {
        Assert.That(
            Validate(requirements: null),
            Is.EqualTo("Enter the volunteer requirements."));
    }

    [TestCase("")]
    [TestCase("not a number")]
    [TestCase("-1")]
    public void RejectsInvalidPlaces(string places)
    {
        Assert.That(
            Validate(places: places),
            Is.EqualTo("Available places must be zero or more."));
    }

    [Test]
    public void RejectsInvalidImageUrl()
    {
        Assert.That(
            Validate(imageName: "http not-valid"),
            Is.EqualTo("Enter a valid HTTP or HTTPS image address."));
    }

    [TestCase("")]
    [TestCase("garden.png")]
    [TestCase("https://example.com/garden.png")]
    public void AcceptsValidImage(string imageName)
    {
        Assert.That(Validate(imageName: imageName), Is.Null);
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
    public async Task OpportunityCrud()
    {
        var service = _database.CreateService();
        var later = CreateOpportunity("Later event", availablePlaces: 3);
        later.Date = new DateTime(2030, 6, 20);
        var earlier = CreateOpportunity("Earlier event", availablePlaces: 2);
        earlier.Date = new DateTime(2030, 6, 10);

        Assert.That(await service.SaveOpportunityAsync(later), Is.EqualTo(1));
        Assert.That(await service.SaveOpportunityAsync(earlier), Is.EqualTo(1));
        Assert.That(later.Id, Is.GreaterThan(0));
        Assert.That(earlier.Id, Is.GreaterThan(0));

        var ordered = await service.GetOpportunitiesAsync();
        Assert.That(
            ordered.Select(opportunity => opportunity.Title),
            Is.EqualTo(new[] { "Earlier event", "Later event" }));

        earlier.Location = "Updated location";
        Assert.That(await service.SaveOpportunityAsync(earlier), Is.EqualTo(1));
        Assert.That(
            (await service.GetOpportunityAsync(earlier.Id))?.Location,
            Is.EqualTo("Updated location"));

        await service.DeleteOpportunityAsync(later.Id);
        Assert.That(await service.GetOpportunityAsync(later.Id), Is.Null);
    }

    [Test]
    public async Task UpdatesRegistrationCapacity()
    {
        var service = _database.CreateService();
        var firstOpportunity = CreateOpportunity("First", availablePlaces: 2);
        var secondOpportunity = CreateOpportunity("Second", availablePlaces: 4);
        await service.SaveOpportunityAsync(firstOpportunity);
        await service.SaveOpportunityAsync(secondOpportunity);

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
            Is.EqualTo(1));

        registration.OpportunityId = secondOpportunity.Id;
        registration.Availability = "Sunday";
        Assert.That(await service.SaveRegistrationAsync(registration), Is.EqualTo(1));
        var restoredFirstOpportunity = await service.GetOpportunityAsync(firstOpportunity.Id);
        var reducedSecondOpportunity = await service.GetOpportunityAsync(secondOpportunity.Id);
        Assert.Multiple(() =>
        {
            Assert.That(restoredFirstOpportunity?.AvailablePlaces, Is.EqualTo(2));
            Assert.That(reducedSecondOpportunity?.AvailablePlaces, Is.EqualTo(3));
        });

        Assert.That(await service.DeleteRegistrationAsync(registration.Id), Is.EqualTo(1));
        var deletedRegistration = await service.GetRegistrationAsync(registration.Id);
        var restoredSecondOpportunity = await service.GetOpportunityAsync(secondOpportunity.Id);
        Assert.Multiple(() =>
        {
            Assert.That(deletedRegistration, Is.Null);
            Assert.That(restoredSecondOpportunity?.AvailablePlaces, Is.EqualTo(4));
        });
    }

    [Test]
    public async Task RejectsFullOpportunity()
    {
        var service = _database.CreateService();
        var opportunity = CreateOpportunity("Full event", availablePlaces: 0);
        await service.SaveOpportunityAsync(opportunity);

        var exception = Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await service.SaveRegistrationAsync(
                CreateRegistration(opportunity.Id, "John Doe")));

        Assert.That(exception!.Message, Does.Contain("no places available"));
        Assert.That(await service.GetRegistrationsAsync(), Is.Empty);
        Assert.That(
            (await service.GetOpportunityAsync(opportunity.Id))?.AvailablePlaces,
            Is.Zero);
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
        var opportunity = CreateOpportunity("Consent event", availablePlaces: 1);
        await service.SaveOpportunityAsync(opportunity);
        var registration = CreateRegistration(opportunity.Id, "John Doe");
        registration.ConsentGiven = false;

        var exception = Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await service.SaveRegistrationAsync(registration));

        Assert.That(exception!.Message, Does.Contain("Privacy consent is required"));
        Assert.That(await service.GetRegistrationsAsync(), Is.Empty);
        Assert.That(
            (await service.GetOpportunityAsync(opportunity.Id))?.AvailablePlaces,
            Is.EqualTo(1));
    }

    [Test]
    public async Task CascadesOpportunityDelete()
    {
        var service = _database.CreateService();
        var opportunity = CreateOpportunity("One-off event", availablePlaces: 2);
        await service.SaveOpportunityAsync(opportunity);
        var registration = CreateRegistration(opportunity.Id, "John Doe");
        await service.SaveRegistrationAsync(registration);

        await service.DeleteOpportunityAsync(opportunity.Id);
        var deletedOpportunity = await service.GetOpportunityAsync(opportunity.Id);
        var deletedRegistration = await service.GetRegistrationAsync(registration.Id);
        var remainingRegistrations = await service.GetRegistrationsAsync();

        Assert.Multiple(() =>
        {
            Assert.That(deletedOpportunity, Is.Null);
            Assert.That(deletedRegistration, Is.Null);
            Assert.That(remainingRegistrations, Is.Empty);
        });
    }

    [Test]
    public async Task PersistsAfterReopen()
    {
        var firstService = _database.CreateService();
        var opportunity = CreateOpportunity("Persistent event", availablePlaces: 2);
        await firstService.SaveOpportunityAsync(opportunity);
        var registration = CreateRegistration(opportunity.Id, "John Doe");
        await firstService.SaveRegistrationAsync(registration);
        await _database.CloseAsync(firstService);

        var reopenedService = _database.CreateService();
        var reloadedOpportunity = await reopenedService.GetOpportunityAsync(opportunity.Id);
        var reloadedRegistration = await reopenedService.GetRegistrationAsync(registration.Id);

        Assert.Multiple(() =>
        {
            Assert.That(reloadedOpportunity?.Title, Is.EqualTo("Persistent event"));
            Assert.That(reloadedOpportunity?.AvailablePlaces, Is.EqualTo(1));
            Assert.That(reloadedRegistration?.PreferredName, Is.EqualTo("John Doe"));
            Assert.That(reloadedRegistration?.ContactDetail, Is.EqualTo("john@example.com"));
            Assert.That(reloadedRegistration?.ConsentGiven, Is.True);
        });
    }

    [Test]
    public async Task PreventsOverbooking()
    {
        var service = _database.CreateService();
        var opportunity = CreateOpportunity("Last place", availablePlaces: 1);
        await service.SaveOpportunityAsync(opportunity);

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

    private static VolunteerOpportunities CreateOpportunity(
        string title,
        int availablePlaces)
    {
        return new VolunteerOpportunities
        {
            Title = title,
            Category = "Community",
            Date = new DateTime(2030, 6, 15),
            Time = new TimeSpan(9, 30, 0),
            Location = "Town centre",
            Description = "Help the local community.",
            Requirements = "No experience required.",
            AvailablePlaces = availablePlaces,
            ImageName = string.Empty,
            IsAvailable = true
        };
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
    public void RegistersFormRoutes()
    {
        var source = TestPaths.Read("VolunteerConnect", "AppShell.xaml.cs");

        Assert.Multiple(() =>
        {
            Assert.That(source, Does.Contain("nameof(Views.OpportunityDetailPage)"));
            Assert.That(source, Does.Contain("nameof(Views.RegistrationPage)"));
            Assert.That(source, Does.Contain("nameof(Views.OpportunityFormPage)"));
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
            Assert.That(opportunities, Does.Contain("nameof(OpportunityFormPage)"));
            Assert.That(opportunities, Does.Contain("nameof(OpportunityDetailPage)"));
            Assert.That(details, Does.Contain("nameof(RegistrationPage)"));
            Assert.That(details, Does.Contain("nameof(OpportunityFormPage)"));
            Assert.That(registrations, Does.Contain("nameof(OpportunityDetailPage)"));
            Assert.That(registrations, Does.Contain("nameof(RegistrationPage)"));
            Assert.That(registrationForm, Does.Contain("//MyRegistrationsPage"));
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
    public void NavigatesToOpportunityForm()
    {
        AssertVisibleText("VolunteerConnect");
        TapText("Browse opportunities");
        AssertVisibleText("Volunteer opportunities");

        TapText("Add opportunity");
        AssertVisibleText("Add opportunity");

        _driver.Navigate().Back();
        AssertVisibleText("Volunteer opportunities");
    }

    [Test]
    public void ShowsOpportunityValidation()
    {
        TapText("Browse opportunities");
        TapText("Add opportunity");
        TapText("Save opportunity");

        AssertVisibleText("Check the opportunity");
        AssertVisibleText("Enter a title.");
        TapText("OK");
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
