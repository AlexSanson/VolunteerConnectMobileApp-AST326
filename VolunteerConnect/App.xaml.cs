using VolunteerConnect.Services;

namespace VolunteerConnect;

public partial class App : Application
{
    public App(VolunteerDataService dataService)
    {
        DataService = dataService;
        InitializeComponent();
    }

    public static VolunteerDataService DataService { get; private set; } = null!;

    protected override Window CreateWindow(IActivationState? activationState)
    {
        return new Window(new AppShell());
    }
}
