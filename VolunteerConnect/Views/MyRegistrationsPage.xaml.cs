namespace VolunteerConnect.Views;

public partial class MyRegistrationsPage : ContentPage
{
    public MyRegistrationsPage()
    {
        InitializeComponent();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        RegistrationsCollection.ItemsSource = null;
        RegistrationsCollection.ItemsSource = SampleContent.Registrations;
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

        var registration = SampleContent.GetRegistration(registrationId);
        if (registration is not null &&
            await DisplayAlert("Remove registration?", "This removes it from memory.", "Remove", "Cancel"))
        {
            SampleContent.DeleteRegistration(registration);
        }
    }
}
