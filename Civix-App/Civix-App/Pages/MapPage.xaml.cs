using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CivixApp.Services;
using CivixApp.Ui;
using Xamarin.Forms;

namespace CivixApp.Pages
{
    public partial class MapPage : CivixAppPage
    {
        private readonly List<Button> filters = new List<Button>();
        private readonly List<(Button Pin, IncidentSummaryDto Incident)> pins = new List<(Button, IncidentSummaryDto)>();
        private List<IncidentSummaryDto> incidents = new List<IncidentSummaryDto>();
        private List<CategoryDto> categories = new List<CategoryDto>();
        private IncidentSummaryDto selected;
        private bool loading;

        public MapPage()
        {
            InitializeComponent();
            ListButton.ImageSource = CivixAppUi.IconImage(Icons.List, "Primary", 17);
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await LoadDataAsync();
        }

        private async Task LoadDataAsync()
        {
            if (loading)
            {
                return;
            }

            loading = true;
            StateBox.IsVisible = false;
            IncidentCard.IsVisible = false;
            LoadingIndicator.IsVisible = true;
            LoadingIndicator.IsRunning = true;

            try
            {
                var api = ((App)Application.Current).Api;
                categories = await api.GetCategoriesAsync();
                incidents = await api.GetIncidentsAsync();

                BuildPins();
                BuildFilters();
                ApplyFilter(0, null, null);
            }
            catch (AuthApiException error)
            {
                ShowState("No se pudieron cargar las incidencias", error.Message, true);
            }
            finally
            {
                LoadingIndicator.IsRunning = false;
                LoadingIndicator.IsVisible = false;
                loading = false;
            }
        }

        private void BuildPins()
        {
            foreach (var entry in pins)
            {
                Map.Children.Remove(entry.Pin);
            }
            pins.Clear();

            var defaultPositions = new[]
            {
                (0.49, 0.48), (0.77, 0.39), (0.20, 0.77),
                (0.32, 0.35), (0.65, 0.68), (0.18, 0.52)
            };

            for (var index = 0; index < incidents.Count; index++)
            {
                var incident = incidents[index];
                var fallback = defaultPositions[index % defaultPositions.Length];
                var x = fallback.Item1;
                var y = fallback.Item2;

                var pin = new Button
                {
                    Style = CivixAppUi.Style("IconButton"),
                    Text = CivixAppUi.IconGlyph(incident.CategoryIconKey),
                    BackgroundColor = CivixAppUi.Tone(incident.CategoryBackgroundTone),
                    TextColor = CivixAppUi.Tone(incident.CategoryForegroundTone)
                };
                AutomationProperties.SetName(pin, incident.Title);
                pin.Clicked += (sender, args) => Show(incident);
                pins.Add((pin, incident));
                Map.AddPin(pin, x, y);
            }
        }

        private void BuildFilters()
        {
            Filters.Children.Clear();
            filters.Clear();

            AddFilter($"Todas ({incidents.Count})", null, null);
            AddFilter("Pendientes", null, "pending");
            AddFilter("En proceso", null, "in_progress");
            AddFilter("Resueltas", null, "resolved");

            foreach (var category in categories.Take(4))
            {
                AddFilter(category.ShortName, category.Id, null);
            }
        }

        private void AddFilter(string text, long? categoryId, string status)
        {
            var index = filters.Count;
            var button = new Button
            {
                Style = CivixAppUi.Style("LinkButton"),
                Text = text,
                Padding = new Thickness(12, 0),
                CornerRadius = 22,
                FontSize = 12
            };
            button.Clicked += (sender, args) => ApplyFilter(index, categoryId, status);
            filters.Add(button);
            Filters.Children.Add(button);
        }

        private void ApplyFilter(int index, long? categoryId, string status)
        {
            for (var i = 0; i < filters.Count; i++)
            {
                filters[i].BackgroundColor = CivixAppUi.Tone(i == index ? "Primary" : "CardSurface");
                filters[i].TextColor = CivixAppUi.Tone(i == index ? "OnPrimary" : "OnSurface");
            }

            IncidentSummaryDto firstVisible = null;
            foreach (var (pin, incident) in pins)
            {
                var visible = (!categoryId.HasValue || incident.CategoryId == categoryId.Value) &&
                              (status == null || incident.Status == status);
                pin.IsVisible = visible;
                if (visible && firstVisible == null)
                {
                    firstVisible = incident;
                }
            }

            if (firstVisible != null)
            {
                Show(firstVisible);
            }
            else if (incidents.Count == 0)
            {
                selected = null;
                ShowState("Aún no hay incidencias", "Crea el primer reporte desde la pantalla de inicio o con el botón Reportar.", false);
            }
            else
            {
                selected = null;
                ShowState("Sin coincidencias", "No hay incidencias para este filtro.", false);
            }
        }

        private void Show(IncidentSummaryDto incident)
        {
            selected = incident;
            StateBox.IsVisible = false;
            IncidentCard.IsVisible = true;

            var status = CivixAppUi.StatusPresentation(incident.Status);
            IncidentTitle.Text = incident.Title;
            IncidentCategory.Text = incident.CategoryShortName;
            IncidentLocation.Text = incident.Location;
            IncidentBadge.Content = CivixAppUi.Chip(status.Label, status.Background, status.Foreground);
            ThumbnailIcon.Content = CivixAppUi.Bubble(
                CivixAppUi.IconGlyph(incident.CategoryIconKey),
                incident.CategoryBackgroundTone,
                incident.CategoryForegroundTone, 56, 16);
        }

        private void ShowState(string title, string message, bool showRetry)
        {
            IncidentCard.IsVisible = false;
            StateBox.IsVisible = true;
            StateTitle.Text = title;
            StateMessage.Text = message;
            RetryButton.IsVisible = showRetry;
        }

        private async void Retry_Clicked(object sender, EventArgs e) => await LoadDataAsync();

        private async void Detail_Clicked(object sender, EventArgs e)
        {
            if (selected != null)
            {
                await OpenAsync(new IncidentPage(selected.Id, selected));
            }
        }

        private async void Report_Clicked(object sender, EventArgs e) => await OpenAsync(new CategoryPage(null, categories));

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
