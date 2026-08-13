using System.Net.Mail;
using VolunteerConnect.Models;

namespace VolunteerConnect.Views;

public partial class RegistrationPage : ContentPage, IQueryAttributable
{
    private VolunteerOpportunities? _opportunity;
    private VolunteerRegistration? _registration;

    public RegistrationPage()
    {
        InitializeComponent();
    }

    public async void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        SaveButton.IsEnabled = false;

        try
        {
            if (TryReadId(query, "registrationId", out var registrationId))
            {
                _registration = await App.DataService.GetRegistrationAsync(registrationId);
                if (_registration is null)
                {
                    await DisplayAlert("Not found", "This registration no longer exists.", "OK");
                    await Shell.Current.GoToAsync("//MyRegistrationsPage");
                    return;
                }

                _opportunity = await App.DataService.GetOpportunityAsync(_registration.OpportunityId);
                PageTitleLabel.Text = "Update registration";
                SaveButton.Text = "Update registration";
                PreferredNameEntry.Text = _registration.PreferredName;
                ContactDetailEntry.Text = _registration.ContactDetail;
                AvailabilityEntry.Text = _registration.Availability;
                NotesEditor.Text = _registration.Notes;
                ConsentGivenCheckBox.IsChecked = _registration.ConsentGiven;
            }
            else if (TryReadId(query, "opportunityId", out var opportunityId))
            {
                _opportunity = await App.DataService.GetOpportunityAsync(opportunityId);
            }

            OpportunityTitleLabel.Text = _opportunity?.Title ?? "Opportunity not found";
            SaveButton.IsEnabled = _opportunity is not null;
        }
        catch (Exception exception)
        {
            await DisplayAlert("Unable to load", exception.Message, "OK");
        }
    }

    private async void OnSaveClicked(object sender, EventArgs e)
    {
        var error = ValidateForm();
        if (error is not null)
        {
            await DisplayAlert("Check your details", error, "OK");
            return;
        }

        var registration = _registration ?? new VolunteerRegistration
        {
            OpportunityId = _opportunity!.Id
        };

        registration.PreferredName = PreferredNameEntry.Text!.Trim();
        registration.ContactDetail = ContactDetailEntry.Text!.Trim();
        registration.Availability = AvailabilityEntry.Text!.Trim();
        registration.Notes = NotesEditor.Text?.Trim() ?? string.Empty;
        registration.ConsentGiven = ConsentGivenCheckBox.IsChecked;

        try
        {
            SaveButton.IsEnabled = false;
            await App.DataService.SaveRegistrationAsync(registration);
            await DisplayAlert("Saved", "Your registration has been saved on this device.", "OK");
            await Shell.Current.GoToAsync("//MyRegistrationsPage");
        }
        catch (Exception exception)
        {
            SaveButton.IsEnabled = true;
            await DisplayAlert("Unable to save", exception.Message, "OK");
        }
    }

    private string? ValidateForm()
    {
        return ValidateRegistration(
            _opportunity,
            PreferredNameEntry.Text,
            ContactDetailEntry.Text,
            AvailabilityEntry.Text,
            ConsentGivenCheckBox.IsChecked);
    }

    internal static string? ValidateRegistration(
        VolunteerOpportunities? opportunity,
        string? preferredName,
        string? contactDetail,
        string? availability,
        bool consentGiven)
    {
        if (opportunity is null)
        {
            return "Select an opportunity first.";
        }

        if (string.IsNullOrWhiteSpace(preferredName))
        {
            return "Enter your preferred name.";
        }

        var contact = contactDetail?.Trim() ?? string.Empty;
        var digitCount = contact.Count(char.IsDigit);
        if (!MailAddress.TryCreate(contact, out _) && digitCount < 7)
        {
            return "Enter a valid email address or phone number.";
        }

        if (string.IsNullOrWhiteSpace(availability))
        {
            return "Enter your availability.";
        }

        if (!consentGiven)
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
