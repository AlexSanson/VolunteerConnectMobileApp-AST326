namespace VolunteerConnect.Views;

public partial class OpportunitiesPage : ContentPage
{
    public OpportunitiesPage()
    {
        InitializeComponent();
        OpportunitiesCollection.ItemsSource = SampleContent.Opportunities;
    }

    private void OnSearchChanged(object sender, TextChangedEventArgs e)
    {
        var searchText = e.NewTextValue ?? string.Empty;
        OpportunitiesCollection.ItemsSource = SampleContent.Opportunities
            .Where(item => item.Title.Contains(searchText, StringComparison.OrdinalIgnoreCase))
            .ToList();
    }

    private async void OnDetailsClicked(object sender, EventArgs e)
    {
        if (sender is Button { CommandParameter: int opportunityId })
        {
            await Shell.Current.GoToAsync(
                $"{nameof(OpportunityDetailPage)}?opportunityId={opportunityId}");
        }
    }
}
