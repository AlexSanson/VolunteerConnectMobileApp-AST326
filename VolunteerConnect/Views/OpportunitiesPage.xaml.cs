using VolunteerConnect.Models;

namespace VolunteerConnect.Views;

public partial class OpportunitiesPage : ContentPage
{
    private List<VolunteerOpportunities> _opportunities = [];

    public OpportunitiesPage()
    {
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadOpportunitiesAsync();
    }

    private async Task LoadOpportunitiesAsync()
    {
        try
        {
            _opportunities = await App.DataService.GetOpportunitiesAsync();
            ApplyFilter(OpportunitySearchBar.Text);
        }
        catch (Exception exception)
        {
            await DisplayAlert("Unable to load", exception.Message, "OK");
        }
    }

    private void OnSearchChanged(object sender, TextChangedEventArgs e)
    {
        ApplyFilter(e.NewTextValue);
    }

    private void ApplyFilter(string? searchText)
    {
        var term = searchText?.Trim() ?? string.Empty;
        OpportunitiesCollection.ItemsSource = _opportunities
            .Where(opportunity =>
                opportunity.Title.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                opportunity.Category.Contains(term, StringComparison.OrdinalIgnoreCase))
            .ToList();
    }

    private async void OnAddClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync(nameof(OpportunityFormPage));
    }

    private async void OnDetailsClicked(object sender, EventArgs e)
    {
        if (sender is Button { CommandParameter: int opportunityId })
        {
            await Shell.Current.GoToAsync(
                $"{nameof(OpportunityDetailPage)}?opportunityId={opportunityId}");
        }
    }

    private async void OnEditClicked(object sender, EventArgs e)
    {
        if (sender is Button { CommandParameter: int opportunityId })
        {
            await Shell.Current.GoToAsync(
                $"{nameof(OpportunityFormPage)}?opportunityId={opportunityId}");
        }
    }

    private async void OnDeleteClicked(object sender, EventArgs e)
    {
        if (sender is not Button { CommandParameter: int opportunityId })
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
            await App.DataService.DeleteOpportunityAsync(opportunityId);
            await LoadOpportunitiesAsync();
        }
        catch (Exception exception)
        {
            await DisplayAlert("Unable to delete", exception.Message, "OK");
        }
    }
}
