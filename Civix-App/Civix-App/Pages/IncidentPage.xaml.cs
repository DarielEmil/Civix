using System;
using CivixApp.Ui;
using Xamarin.Forms;

namespace CivixApp.Pages
{
    public partial class IncidentPage : CivixAppPage
    {
        internal IncidentPage(Incident incident)
        {
            InitializeComponent();
            Photo.Source = CivixAppUi.Photo(incident.Photo);
            AutomationProperties.SetName(Photo, incident.Title);
            CategoryName.Text = incident.Category.Name;
            StatusBadge.Content = CivixAppUi.Chip(incident.Status, incident.Background, incident.Foreground);
            Location.Text = incident.Location;
            IncidentTitle.Text = incident.Title;
            MiniMap.AddPin(CivixAppUi.Bubble(incident.Category.Icon, "Primary", "OnPrimary", 32, 16), .53, .45);
            ConfirmButton.ImageSource = CivixAppUi.IconImage(Icons.Confirm, "OnPrimary", 18);

            var pothole = incident == SampleData.Incidents[0];
            Reference.IsVisible = pothole;
            Date.IsVisible = pothole;
            Confirmations.IsVisible = pothole;
            Description.Text = pothole
                ? "Hundimiento de aproximadamente 50 cm de diámetro en el carril derecho, frente a la parada de autobús. Representa riesgo para ciclistas y automóviles."
                : incident.Category.Description;

            if (pothole)
            {
                IncidentTitle.Text += " 145";
                Location.Text = $"Av. Álvaro Obregón 145, {incident.Location}";
                AddStep("En proceso", "Hoy, 14:20 h", "Cuadrilla de bacheo asignada. Programada reparación de carpeta asfáltica.", Icons.Work);
                AddStep("En revisión", "Hoy, 11:05 h", "Incidencia validada por Obras Públicas.", Icons.Check);
                AddStep("Pendiente (Reportado)", "Hoy, 10:15 h", "Reporte ciudadano recibido con 2 fotografías.", Icons.Check);
            }
            else
            {
                Timeline.Children.Add(CivixAppUi.Chip(incident.Status, incident.Background, incident.Foreground));
            }
        }

        private void AddStep(string title, string time, string description, string icon)
        {
            var row = new Grid { ColumnSpacing = 10 };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = 36 });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Star });
            var marker = CivixAppUi.Bubble(icon, "PrimaryContainer", "OnPrimaryContainer", 36, 18);
            marker.VerticalOptions = LayoutOptions.Start;
            row.Children.Add(marker, 0, 0);
            row.Children.Add(new StackLayout
            {
                Spacing = 2,
                Children =
                {
                    CivixAppUi.Text(title, "Title"),
                    CivixAppUi.Text(time, "Caption"),
                    CivixAppUi.Text(description, "Muted")
                }
            }, 1, 0);
            Timeline.Children.Add(row);
        }

        private async void Back_Clicked(object sender, EventArgs e) => await CloseAsync();

        private async void Confirm_Clicked(object sender, EventArgs e) =>
            await DisplayAlert("Vista previa", "No se envía ninguna confirmación.", "Cerrar");
    }
}
