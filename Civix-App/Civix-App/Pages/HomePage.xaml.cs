using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CivixApp.Services;
using CivixApp.Ui;
using Xamarin.Forms;

namespace CivixApp.Pages
{
    public partial class HomePage : CivixAppPage
    {
        private List<CategoryDto> categories = new List<CategoryDto>();
        private bool loading;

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
            ErrorBanner.IsVisible = false;
            LoadingIndicator.IsVisible = true;
            LoadingIndicator.IsRunning = true;

            try
            {
                var api = ((App)Application.Current).Api;
                var loadedCategories = await api.GetCategoriesAsync();
                var loadedIncidents = await api.GetIncidentsAsync();
                categories = loadedCategories;

                RenderCategories(loadedCategories);
                RenderSummary(loadedIncidents);
                RenderIncidents(loadedIncidents);
            }
            catch (AuthApiException error)
            {
                ErrorLabel.Text = error.Message;
                ErrorBanner.IsVisible = true;
            }
            finally
            {
                LoadingIndicator.IsRunning = false;
                LoadingIndicator.IsVisible = false;
                loading = false;
            }
        }

        private void RenderCategories(List<CategoryDto> items)
        {
            Categories.Children.Clear();
            var top = items.Take(6).ToArray();
            for (var index = 0; index < top.Length; index++)
            {
                var category = top[index];
                var name = CivixAppUi.Text(category.ShortName, "Caption");
                name.TextColor = CivixAppUi.Tone("OnSurface");
                name.HorizontalTextAlignment = TextAlignment.Center;

                var card = CivixAppUi.Card(new StackLayout
                {
                    Spacing = 6,
                    VerticalOptions = LayoutOptions.Center,
                    Children =
                    {
                        CivixAppUi.Bubble(CivixAppUi.IconGlyph(category.IconKey), category.BackgroundTone, category.ForegroundTone),
                        name
                    }
                });
                card.MinimumHeightRequest = 88;
                Categories.Children.Add(
                    CivixAppUi.TapCard(card, category.ShortName,
                        async (sender, args) => await OpenAsync(new CategoryPage(category, categories))),
                    index % 3, index / 3);
            }
        }

        private void RenderSummary(List<IncidentSummaryDto> items)
        {
            var resolved = items.Count(item => item.Status == "resolved");
            var active = items.Count - resolved;
            ActiveCount.Text = active.ToString();
            ResolvedCount.Text = resolved.ToString();
            TotalCount.Text = items.Count.ToString();
        }

        private void RenderIncidents(List<IncidentSummaryDto> items)
        {
            IncidentsList.Children.Clear();
            if (items.Count == 0)
            {
                IncidentsList.Children.Add(CivixAppUi.Card(new StackLayout
                {
                    Spacing = 6,
                    Children =
                    {
                        CivixAppUi.Text("Aún no hay incidencias reportadas", "Title"),
                        CivixAppUi.Text("Cuando tú u otros ciudadanos envíen un reporte aparecerá aquí.", "Muted")
                    }
                }));
                return;
            }

            foreach (var incident in items)
            {
                var status = CivixAppUi.StatusPresentation(incident.Status);
                var category = CivixAppUi.Text(incident.CategoryShortName, "Caption");
                category.TextColor = CivixAppUi.Tone("Primary");
                category.VerticalOptions = LayoutOptions.Center;

                var title = CivixAppUi.Text(incident.Title, "Title");
                title.LineBreakMode = LineBreakMode.TailTruncation;

                var metadata = new Grid { ColumnSpacing = 6 };
                metadata.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Star });
                metadata.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                metadata.Children.Add(category, 0, 0);
                metadata.Children.Add(CivixAppUi.Chip(status.Label, status.Background, status.Foreground), 1, 0);

                var details = new StackLayout
                {
                    Spacing = 4,
                    VerticalOptions = LayoutOptions.Center,
                    Children =
                    {
                        metadata,
                        title,
                        CivixAppUi.Text(incident.Location, "Muted")
                    }
                };

                var layout = new Grid { ColumnSpacing = 12 };
                layout.ColumnDefinitions.Add(new ColumnDefinition { Width = 56 });
                layout.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Star });
                layout.Children.Add(
                    CivixAppUi.Bubble(CivixAppUi.IconGlyph(incident.CategoryIconKey),
                        incident.CategoryBackgroundTone, incident.CategoryForegroundTone, 52, 14), 0, 0);
                layout.Children.Add(details, 1, 0);

                IncidentsList.Children.Add(CivixAppUi.TapCard(
                    CivixAppUi.Card(layout), $"{incident.Title}, {status.Label}",
                    async (sender, args) => await OpenAsync(new IncidentPage(incident.Id, incident))));
            }
        }

        internal void ShowRecentIncidents()
        {
            Device.BeginInvokeOnMainThread(async () => await Feed.ScrollToAsync(RecentIncidents, ScrollToPosition.Start, true));
        }

        private async void Retry_Clicked(object sender, EventArgs e) => await LoadDataAsync();

        private async void Map_Clicked(object sender, EventArgs e) => await OpenAsync(new MapPage());

        private async void Report_Clicked(object sender, EventArgs e) => await OpenAsync(new CategoryPage(null, categories));

        private async void Profile_Clicked(object sender, EventArgs e) => await ConfirmSignOutAsync();
    }
}
