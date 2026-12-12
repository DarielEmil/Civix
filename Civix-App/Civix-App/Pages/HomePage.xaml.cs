using System;
using System.Linq;
using CivixApp.Services;
using CivixApp.Ui;
using Xamarin.Forms;

namespace CivixApp.Pages
{
    public partial class HomePage : CivixAppPage
    {
        internal HomePage(UserProfile user) : this()
        {
            Greeting.Text = $"¡Hola, {user.FullName}!";
            UserEmail.Text = user.Email;
            if (!string.IsNullOrWhiteSpace(user.Location))
            {
                UserLocation.Text = user.Location;
            }
        }

        public HomePage()
        {
            InitializeComponent();
            ReportButton.ImageSource = CivixAppUi.IconImage(Icons.Camera, "Primary");
            MapButton.ImageSource = CivixAppUi.IconImage(Icons.Map, "Primary", 17);

            var categories = SampleData.Categories.Take(6).ToArray();
            for (var index = 0; index < categories.Length; index++)
            {
                var category = categories[index];
                var name = CivixAppUi.Text(category.ShortName, "Caption");
                name.TextColor = CivixAppUi.Tone("OnSurface");
                name.HorizontalTextAlignment = TextAlignment.Center;

                var card = CivixAppUi.Card(new StackLayout
                {
                    Spacing = 6,
                    VerticalOptions = LayoutOptions.Center,
                    Children = { CivixAppUi.Bubble(category.Icon, category.Background, category.Foreground), name }
                });
                card.MinimumHeightRequest = 88;
                Categories.Children.Add(
                    CivixAppUi.TapCard(card, category.ShortName, async (sender, args) => await OpenAsync(new CategoryPage(category))),
                    index % 3, index / 3);
            }

            foreach (var incident in SampleData.Incidents)
            {
                var category = CivixAppUi.Text(incident.Category.ShortName, "Caption");
                category.TextColor = CivixAppUi.Tone("Primary");
                var name = CivixAppUi.Text(incident.Title, "Title");
                name.LineBreakMode = LineBreakMode.TailTruncation;
                var status = CivixAppUi.Chip(incident.Status, incident.Background, incident.Foreground);
                var metadata = new Grid { ColumnSpacing = 6 };
                metadata.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Star });
                metadata.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                category.VerticalOptions = LayoutOptions.Center;
                metadata.Children.Add(category, 0, 0);
                metadata.Children.Add(status, 1, 0);

                var details = new StackLayout
                {
                    Spacing = 4, VerticalOptions = LayoutOptions.Center,
                    Children = { metadata, name, CivixAppUi.Text(incident.Location, "Muted") }
                };
                var layout = new Grid { ColumnSpacing = 12 };
                layout.ColumnDefinitions.Add(new ColumnDefinition { Width = 76 });
                layout.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Star });
                layout.Children.Add(CivixAppUi.Picture(incident.Photo, 76), 0, 0);
                layout.Children.Add(details, 1, 0);
                RecentIncidents.Children.Add(CivixAppUi.TapCard(
                    CivixAppUi.Card(layout), $"{incident.Title}, {incident.Status}",
                    async (sender, args) => await OpenAsync(new IncidentPage(incident))));
            }
        }

        internal void ShowRecentIncidents()
        {
            Device.BeginInvokeOnMainThread(async () => await Feed.ScrollToAsync(RecentIncidents, ScrollToPosition.Start, true));
        }

        private async void Map_Clicked(object sender, EventArgs e) => await OpenAsync(new MapPage());

        private async void Report_Clicked(object sender, EventArgs e) => await OpenAsync(new CategoryPage());

        private async void Profile_Clicked(object sender, EventArgs e) => await ConfirmSignOutAsync();
    }
}
