namespace VolunteerConnect
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();

            Routing.RegisterRoute(
                nameof(Views.OpportunityDetailPage),
                typeof(Views.OpportunityDetailPage));
            Routing.RegisterRoute(
                nameof(Views.RegistrationPage),
                typeof(Views.RegistrationPage));
            Routing.RegisterRoute(
                nameof(Views.OpportunityFormPage),
                typeof(Views.OpportunityFormPage));
        }
    }
}
