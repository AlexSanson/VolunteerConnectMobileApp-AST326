namespace VolunteerConnect.Views;

public partial class HomePage : ContentPage
{
    public HomePage()
    {
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        try
        {
            var opportunities = await App.DataService.GetOpportunitiesAsync();
            OpportunityCountLabel.Text = opportunities.Count == 1
                ? "1 opportunity available"
                : $"{opportunities.Count} opportunities available";
            FeaturedCard.BindingContext = opportunities.FirstOrDefault();
            FeaturedCard.IsVisible = opportunities.Count > 0;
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

    private async void OnDetailsClicked(object sender, EventArgs e)
    {
        if (sender is Button { CommandParameter: int opportunityId })
        {
            await Shell.Current.GoToAsync(
                $"{nameof(OpportunityDetailPage)}?opportunityId={opportunityId}");
        }
    }
}
