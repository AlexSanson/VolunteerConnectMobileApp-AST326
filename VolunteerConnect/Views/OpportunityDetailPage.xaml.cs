using VolunteerConnect.Models;

namespace VolunteerConnect.Views;

public partial class OpportunityDetailPage : ContentPage, IQueryAttributable
{
    private int _opportunityId;
    private VolunteerOpportunities? _opportunity;

    public OpportunityDetailPage()
    {
        InitializeComponent();
    }

    public async void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("opportunityId", out var value) &&
            int.TryParse(value?.ToString(), out var opportunityId))
        {
            _opportunityId = opportunityId;
            await LoadOpportunityAsync();
        }
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_opportunityId > 0)
        {
            await LoadOpportunityAsync();
        }
    }

    private async Task LoadOpportunityAsync()
    {
        try
        {
            _opportunity = await App.DataService.GetOpportunityAsync(_opportunityId);
            BindingContext = _opportunity;
            RegisterButton.IsEnabled = _opportunity is
            {
                IsAvailable: true,
                AvailablePlaces: > 0
            };

            if (_opportunity is null)
            {
                await DisplayAlert("Not found", "This opportunity no longer exists.", "OK");
                await Shell.Current.GoToAsync("//OpportunitiesPage");
            }
        }
        catch (Exception exception)
        {
            await DisplayAlert("Unable to load", exception.Message, "OK");
        }
    }

    private async void OnRegisterClicked(object sender, EventArgs e)
    {
        if (_opportunity is not null)
        {
            await Shell.Current.GoToAsync(
                $"{nameof(RegistrationPage)}?opportunityId={_opportunity.Id}");
        }
    }

    private async void OnEditClicked(object sender, EventArgs e)
    {
        if (_opportunity is not null)
        {
            await Shell.Current.GoToAsync(
                $"{nameof(OpportunityFormPage)}?opportunityId={_opportunity.Id}");
        }
    }

    private async void OnDeleteClicked(object sender, EventArgs e)
    {
        if (_opportunity is null)
        {
            return;
        }

        var shouldDelete = await DisplayAlert(
            "Delete opportunity?",
            "This also deletes registrations linked to this opportunity.",
            "Delete",
            "Cancel");
        if (!shouldDelete)
        {
            return;
        }

        try
        {
            await App.DataService.DeleteOpportunityAsync(_opportunity.Id);
            await Shell.Current.GoToAsync("//OpportunitiesPage");
        }
        catch (Exception exception)
        {
            await DisplayAlert("Unable to delete", exception.Message, "OK");
        }
    }
}
