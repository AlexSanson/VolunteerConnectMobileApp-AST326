namespace VolunteerConnect.Views;

public partial class OpportunityDetailPage : ContentPage, IQueryAttributable
{
    private OpportunityItem? _opportunity;

    public OpportunityDetailPage()
    {
        InitializeComponent();
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("opportunityId", out var value) &&
            int.TryParse(value?.ToString(), out var opportunityId))
        {
            _opportunity = SampleContent.GetOpportunity(opportunityId);
            BindingContext = _opportunity;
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
}
