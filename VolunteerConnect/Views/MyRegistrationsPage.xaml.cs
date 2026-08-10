namespace VolunteerConnect.Views;

public partial class MyRegistrationsPage : ContentPage
{
    public MyRegistrationsPage()
    {
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadRegistrationsAsync();
    }

    private async Task LoadRegistrationsAsync()
    {
        try
        {
            RegistrationsCollection.ItemsSource = await App.DataService.GetRegistrationsAsync();
        }
        catch (Exception exception)
        {
            await DisplayAlert("Unable to load", exception.Message, "OK");
        }
    }

    private async void OnBrowseClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("//OpportunitiesPage");
    }

    private async void OnOpportunityClicked(object sender, EventArgs e)
    {
        if (sender is Button { CommandParameter: int opportunityId })
        {
            await Shell.Current.GoToAsync(
                $"{nameof(OpportunityDetailPage)}?opportunityId={opportunityId}");
        }
    }

    private async void OnUpdateClicked(object sender, EventArgs e)
    {
        if (sender is Button { CommandParameter: int registrationId })
        {
            await Shell.Current.GoToAsync(
                $"{nameof(RegistrationPage)}?registrationId={registrationId}");
        }
    }

    private async void OnRemoveClicked(object sender, EventArgs e)
    {
        if (sender is not Button { CommandParameter: int registrationId })
        {
            return;
        }

        if (!await DisplayAlert(
                "Remove registration?",
                "This permanently removes the registration from this device.",
                "Remove",
                "Cancel"))
        {
            return;
        }

        try
        {
            await App.DataService.DeleteRegistrationAsync(registrationId);
            await LoadRegistrationsAsync();
        }
        catch (Exception exception)
        {
            await DisplayAlert("Unable to remove", exception.Message, "OK");
        }
    }
}
