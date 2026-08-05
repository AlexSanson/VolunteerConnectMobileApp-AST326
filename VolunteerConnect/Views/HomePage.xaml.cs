namespace VolunteerConnect.Views;

public partial class HomePage : ContentPage
{
    public HomePage()
    {
        InitializeComponent();

        OpportunityCountLabel.Text = $"{SampleContent.Opportunities.Count} opportunities available";
        FeaturedCard.BindingContext = SampleContent.Opportunities.First();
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
