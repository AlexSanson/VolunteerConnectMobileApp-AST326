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
        }
    }
}
