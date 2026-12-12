using System;
using System.Collections.Generic;
using System.Linq;
using CivixApp.Ui;
using Xamarin.Forms;

namespace CivixApp.Pages
{
    public partial class MapPage : CivixAppPage
    {
        private readonly List<Button> filters = new List<Button>();
        private readonly List<Button> pins = new List<Button>();
        private Incident selected;

        public MapPage()
        {
            InitializeComponent();
            ListButton.ImageSource = CivixAppUi.IconImage(Icons.List, "Primary", 17);
            var incidents = SampleData.Incidents;
            AddPin(incidents[0], .49, .48);
            AddPin(incidents[1], .77, .39);
            AddPin(incidents[2], .20, .77);
            AddFilter("Todas (18)", 0);
            AddFilter("Baches", 1);
            AddFilter("Alumbrado", 2);
            AddFilter("En proceso", 1);
            Filter(0, 0);
        }

        private void AddPin(Incident incident, double x, double y)
        {
            var pin = new Button
            {
                Style = CivixAppUi.Style("IconButton"),
                Text = incident.Category.Icon,
                BackgroundColor = CivixAppUi.Tone(incident.Category.Background),
                TextColor = CivixAppUi.Tone(incident.Category.Foreground)
            };
            AutomationProperties.SetName(pin, incident.Title);
            pin.Clicked += (sender, args) => Show(incident);
            pins.Add(pin);
            Map.AddPin(pin, x, y);
        }

        private void AddFilter(string text, int incident)
        {
            var index = filters.Count;
            var button = new Button
            {
                Style = CivixAppUi.Style("LinkButton"), Text = text,
                Padding = new Thickness(12, 0), CornerRadius = 22, FontSize = 12
            };
            button.Clicked += (sender, args) => Filter(index, incident);
            filters.Add(button);
            Filters.Children.Add(button);
        }

        private void Filter(int index, int incident)
        {
            for (var i = 0; i < filters.Count; i++)
            {
                filters[i].BackgroundColor = CivixAppUi.Tone(i == index ? "Primary" : "CardSurface");
                filters[i].TextColor = CivixAppUi.Tone(i == index ? "OnPrimary" : "OnSurface");
            }

            for (var i = 0; i < pins.Count; i++)
            {
                pins[i].IsVisible = incident == 0 || i == incident - 1;
            }

            Show(SampleData.Incidents[Math.Max(0, incident - 1)]);
        }

        private void Show(Incident incident)
        {
            selected = incident;
            IncidentTitle.Text = incident.Title;
            IncidentCategory.Text = incident.Category.ShortName;
            IncidentLocation.Text = incident.Location;
            IncidentBadge.Content = CivixAppUi.Chip(incident.Status, incident.Background, incident.Foreground);
            Thumbnail.Source = CivixAppUi.Photo(incident.Photo);
        }

        private async void Detail_Clicked(object sender, EventArgs e) => await OpenAsync(new IncidentPage(selected));

        private async void Report_Clicked(object sender, EventArgs e) => await OpenAsync(new CategoryPage());

        private async void Profile_Clicked(object sender, EventArgs e) => await ConfirmSignOutAsync();

        private async void Home_Clicked(object sender, EventArgs e) => await CloseAsync();

        private async void List_Clicked(object sender, EventArgs e)
        {
            var home = Navigation.NavigationStack.FirstOrDefault() as HomePage;
            await CloseAsync();
            home?.ShowRecentIncidents();
        }
    }
}
