using System.Net.Mail;

namespace VolunteerConnect.Views;

public partial class RegistrationPage : ContentPage, IQueryAttributable
{
    private OpportunityItem? _opportunity;
    private RegistrationItem? _registration;

    public RegistrationPage()
    {
        InitializeComponent();
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (TryReadId(query, "registrationId", out var registrationId))
        {
            _registration = SampleContent.GetRegistration(registrationId);
            if (_registration is not null)
            {
                _opportunity = SampleContent.GetOpportunity(_registration.OpportunityId);
                PageTitleLabel.Text = "Update registration";
                SaveButton.Text = "Update registration";
                NameEntry.Text = _registration.PreferredName;
                ContactEntry.Text = _registration.ContactDetail;
                AvailabilityEntry.Text = _registration.Availability;
                NoteEditor.Text = _registration.Note;
                ConsentCheckBox.IsChecked = _registration.PrivacyConsent;
            }
        }
        else if (TryReadId(query, "opportunityId", out var opportunityId))
        {
            _opportunity = SampleContent.GetOpportunity(opportunityId);
        }

        OpportunityTitleLabel.Text = _opportunity?.Title ?? "Opportunity";
    }

    private async void OnSaveClicked(object sender, EventArgs e)
    {
        var error = ValidateForm();
        if (error is not null)
        {
            await DisplayAlert("Check your details", error, "OK");
            return;
        }

        var registration = _registration ?? new RegistrationItem
        {
            OpportunityId = _opportunity!.Id
        };

        registration.PreferredName = NameEntry.Text!.Trim();
        registration.ContactDetail = ContactEntry.Text!.Trim();
        registration.Availability = AvailabilityEntry.Text!.Trim();
        registration.Note = NoteEditor.Text?.Trim() ?? string.Empty;
        registration.PrivacyConsent = ConsentCheckBox.IsChecked;

        SampleContent.SaveRegistration(registration);
        await DisplayAlert("Saved", "The registration is available while the app remains open.", "OK");
        await Shell.Current.GoToAsync("//MyRegistrationsPage");
    }

    private string? ValidateForm()
    {
        if (_opportunity is null)
        {
            return "Select an opportunity first.";
        }

        if (string.IsNullOrWhiteSpace(NameEntry.Text))
        {
            return "Enter your preferred name.";
        }

        var contact = ContactEntry.Text?.Trim() ?? string.Empty;
        var digitCount = contact.Count(char.IsDigit);
        if (!MailAddress.TryCreate(contact, out _) && digitCount < 7)
        {
            return "Enter a valid email address or phone number.";
        }

        if (string.IsNullOrWhiteSpace(AvailabilityEntry.Text))
        {
            return "Enter your availability.";
        }

        if (!ConsentCheckBox.IsChecked)
        {
            return "Privacy consent is required.";
        }

        return null;
    }

    private static bool TryReadId(IDictionary<string, object> query, string key, out int id)
    {
        id = 0;
        return query.TryGetValue(key, out var value) && int.TryParse(value?.ToString(), out id);
    }
}
