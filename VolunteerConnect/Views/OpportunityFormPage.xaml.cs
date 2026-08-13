using VolunteerConnect.Models;

namespace VolunteerConnect.Views;

public partial class OpportunityFormPage : ContentPage, IQueryAttributable
{
    private VolunteerOpportunities? _opportunity;

    public OpportunityFormPage()
    {
        InitializeComponent();
        OpportunityDatePicker.Date = DateTime.Today.AddDays(7);
        OpportunityTimePicker.Time = new TimeSpan(9, 0, 0);
    }

    public async void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (!query.TryGetValue("opportunityId", out var value) ||
            !int.TryParse(value?.ToString(), out var opportunityId))
        {
            return;
        }

        SaveButton.IsEnabled = false;

        try
        {
            _opportunity = await App.DataService.GetOpportunityAsync(opportunityId);
            if (_opportunity is null)
            {
                await DisplayAlert("Not found", "This opportunity no longer exists.", "OK");
                await Shell.Current.GoToAsync("//OpportunitiesPage");
                return;
            }

            PageTitleLabel.Text = "Update opportunity";
            SaveButton.Text = "Update opportunity";
            TitleEntry.Text = _opportunity.Title;
            CategoryEntry.Text = _opportunity.Category;
            OpportunityDatePicker.Date = _opportunity.Date;
            OpportunityTimePicker.Time = _opportunity.Time;
            LocationEntry.Text = _opportunity.Location;
            DescriptionEditor.Text = _opportunity.Description;
            RequirementsEditor.Text = _opportunity.Requirements;
            AvailablePlacesEntry.Text = _opportunity.AvailablePlaces.ToString();
            ImageNameEntry.Text = _opportunity.ImageName;
            IsAvailableSwitch.IsToggled = _opportunity.IsAvailable;
            SaveButton.IsEnabled = true;
        }
        catch (Exception exception)
        {
            await DisplayAlert("Unable to load", exception.Message, "OK");
        }
    }

    private async void OnSaveClicked(object sender, EventArgs e)
    {
        var validationError = ValidateForm();
        if (validationError is not null)
        {
            await DisplayAlert("Check the opportunity", validationError, "OK");
            return;
        }

        var opportunity = _opportunity ?? new VolunteerOpportunities();
        opportunity.Title = TitleEntry.Text!.Trim();
        opportunity.Category = CategoryEntry.Text!.Trim();
        opportunity.Date = OpportunityDatePicker.Date;
        opportunity.Time = OpportunityTimePicker.Time;
        opportunity.Location = LocationEntry.Text!.Trim();
        opportunity.Description = DescriptionEditor.Text!.Trim();
        opportunity.Requirements = RequirementsEditor.Text!.Trim();
        opportunity.AvailablePlaces = int.Parse(AvailablePlacesEntry.Text!);
        opportunity.ImageName = ImageNameEntry.Text?.Trim() ?? string.Empty;
        opportunity.IsAvailable = IsAvailableSwitch.IsToggled;

        try
        {
            SaveButton.IsEnabled = false;
            await App.DataService.SaveOpportunityAsync(opportunity);
            await DisplayAlert("Saved", "The opportunity has been saved.", "OK");
            await Shell.Current.GoToAsync("//OpportunitiesPage");
        }
        catch (Exception exception)
        {
            SaveButton.IsEnabled = true;
            await DisplayAlert("Unable to save", exception.Message, "OK");
        }
    }

    private async void OnCancelClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("..");
    }

    private string? ValidateForm()
    {
        return ValidateOpportunity(
            TitleEntry.Text,
            CategoryEntry.Text,
            LocationEntry.Text,
            DescriptionEditor.Text,
            RequirementsEditor.Text,
            AvailablePlacesEntry.Text,
            ImageNameEntry.Text);
    }

    internal static string? ValidateOpportunity(
        string? title,
        string? category,
        string? location,
        string? description,
        string? requirements,
        string? availablePlacesText,
        string? imageNameText)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            return "Enter a title.";
        }

        if (string.IsNullOrWhiteSpace(category))
        {
            return "Enter a category.";
        }

        if (string.IsNullOrWhiteSpace(location))
        {
            return "Enter a location.";
        }

        if (string.IsNullOrWhiteSpace(description))
        {
            return "Enter a description.";
        }

        if (string.IsNullOrWhiteSpace(requirements))
        {
            return "Enter the volunteer requirements.";
        }

        if (!int.TryParse(availablePlacesText, out var availablePlaces) ||
            availablePlaces < 0)
        {
            return "Available places must be zero or more.";
        }

        var imageName = imageNameText?.Trim() ?? string.Empty;
        if (imageName.StartsWith("http", StringComparison.OrdinalIgnoreCase) &&
            (!Uri.TryCreate(imageName, UriKind.Absolute, out var imageUri) ||
             (imageUri.Scheme != Uri.UriSchemeHttp &&
              imageUri.Scheme != Uri.UriSchemeHttps)))
        {
            return "Enter a valid HTTP or HTTPS image address.";
        }

        return null;
    }
}
