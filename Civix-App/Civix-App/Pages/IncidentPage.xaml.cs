using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CivixApp.Services;
using CivixApp.Ui;
using Xamarin.Forms;

namespace CivixApp.Pages
{
    public partial class IncidentPage : CivixAppPage
    {
        private readonly long incidentId;
        private IncidentDetailDto currentDetail;
        private View miniMapPin;
        private bool loading;
        private bool confirming;

        internal IncidentPage(long incidentId, IncidentSummaryDto preview = null)
        {
            InitializeComponent();
            this.incidentId = incidentId;
            ConfirmButton.ImageSource = CivixAppUi.IconImage(Icons.Confirm, "OnPrimary", 18);

            if (preview != null)
            {
                ApplySummary(preview);
            }
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await LoadDetailAsync();
        }

        private async Task LoadDetailAsync()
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
                var detail = await api.GetIncidentAsync(incidentId);
                currentDetail = detail;
                ApplySummary(detail);
                RenderTimeline(detail.Updates);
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

        private void ApplySummary(IncidentSummaryDto incident)
        {
            var status = CivixAppUi.StatusPresentation(incident.Status);
            Reference.Text = incident.ReferenceCode;
            Reference.IsVisible = !string.IsNullOrWhiteSpace(incident.ReferenceCode);
            HeaderBanner.BackgroundColor = CivixAppUi.Tone(incident.CategoryBackgroundTone);
            HeaderIcon.Content = CivixAppUi.Bubble(
                CivixAppUi.IconGlyph(incident.CategoryIconKey),
                "CardSurface",
                incident.CategoryForegroundTone, 64, 32);

            CategoryName.Text = incident.CategoryName;
            StatusBadge.Content = CivixAppUi.Chip(status.Label, status.Background, status.Foreground);
            IncidentTitle.Text = incident.Title;
            Description.Text = incident.Description;
            Location.Text = incident.Location;
            Date.Text = $"Publicado el {CivixAppUi.FormatTimestamp(incident.CreatedAt)}";
            Date.IsVisible = true;

            if (miniMapPin != null)
            {
                MiniMap.Children.Remove(miniMapPin);
            }
            miniMapPin = CivixAppUi.Bubble(CivixAppUi.IconGlyph(incident.CategoryIconKey), "Primary", "OnPrimary", 32, 16);
            MiniMap.AddPin(miniMapPin, .53, .45);

            UpdateConfirmationUi(incident.ConfirmationCount, incident.ConfirmedByMe);
        }

        private void UpdateConfirmationUi(int count, bool confirmedByMe)
        {
            ConfirmationCountLabel.Text = count == 1 ? "1 ciudadano" : $"{count} ciudadanos";
            ConfirmButton.IsEnabled = !confirmedByMe;
            ConfirmButton.Text = confirmedByMe
                ? "Ya confirmaste este problema"
                : "Confirmar que el problema existe";
            ConfirmButton.BackgroundColor = CivixAppUi.Tone(confirmedByMe ? "Success" : "Primary");
        }

        private void RenderTimeline(List<IncidentUpdateDto> updates)
        {
            TimelineItems.Children.Clear();
            if (updates == null || updates.Count == 0)
            {
                TimelineItems.Children.Add(CivixAppUi.Text("Sin actualizaciones registradas todavía.", "Muted"));
                return;
            }

            foreach (var update in updates)
            {
                var status = CivixAppUi.StatusPresentation(update.Status);
                var row = new Grid { ColumnSpacing = 10 };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = 36 });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Star });

                var marker = CivixAppUi.Bubble(status.Icon, status.Background, status.Foreground, 36, 18);
                marker.VerticalOptions = LayoutOptions.Start;
                row.Children.Add(marker, 0, 0);
                row.Children.Add(new StackLayout
                {
                    Spacing = 2,
                    Children =
                    {
                        CivixAppUi.Text(update.Title, "Title"),
                        CivixAppUi.Text(CivixAppUi.FormatTimestamp(update.CreatedAt), "Caption"),
                        CivixAppUi.Text(update.Description, "Muted")
                    }
                }, 1, 0);
                TimelineItems.Children.Add(row);
            }
        }

        private async void Retry_Clicked(object sender, EventArgs e) => await LoadDetailAsync();

        private async void Back_Clicked(object sender, EventArgs e) => await CloseAsync();

        private async void Confirm_Clicked(object sender, EventArgs e)
        {
            if (confirming || (currentDetail != null && currentDetail.ConfirmedByMe))
            {
                return;
            }

            confirming = true;
            ConfirmButton.IsEnabled = false;
            try
            {
                var api = ((App)Application.Current).Api;
                var result = await api.ConfirmIncidentAsync(incidentId);
                if (currentDetail != null)
                {
                    currentDetail.ConfirmationCount = result.ConfirmationCount;
                    currentDetail.ConfirmedByMe = result.ConfirmedByMe;
                }
                UpdateConfirmationUi(result.ConfirmationCount, result.ConfirmedByMe);
            }
            catch (AuthApiException error)
            {
                ConfirmButton.IsEnabled = true;
                await DisplayAlert("No se pudo confirmar", error.Message, "Cerrar");
            }
            finally
            {
                confirming = false;
            }
        }
    }
}
