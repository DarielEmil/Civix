using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CivixApp.Services;
using CivixApp.Ui;
using Xamarin.Forms;

namespace CivixApp.Pages
{
    public partial class CategoryPage : CivixAppPage
    {
        private readonly Dictionary<long, (CategoryDto Category, Frame Card, Label Check, Button Target)> options =
            new Dictionary<long, (CategoryDto, Frame, Label, Button)>();
        private List<CategoryDto> categories = new List<CategoryDto>();
        private CategoryDto selected;
        private bool onDetailsStep;
        private bool loading;
        private bool submitting;

        public CategoryPage() : this(null, null)
        {
        }

        internal CategoryPage(CategoryDto initialSelection, List<CategoryDto> preloadedCategories = null)
        {
            InitializeComponent();
            selected = initialSelection;
            if (preloadedCategories != null && preloadedCategories.Count > 0)
            {
                categories = new List<CategoryDto>(preloadedCategories);
                RenderCategories();
            }
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            if (categories.Count == 0)
            {
                await LoadCategoriesAsync();
            }
        }

        private async Task LoadCategoriesAsync()
        {
            if (loading)
            {
                return;
            }

            loading = true;
            ErrorBanner.IsVisible = false;
            LoadingIndicator.IsVisible = true;
            LoadingIndicator.IsRunning = true;
            PrimaryActionButton.IsEnabled = false;

            try
            {
                var api = ((App)Application.Current).Api;
                categories = await api.GetCategoriesAsync();
                RenderCategories();
                PrimaryActionButton.IsEnabled = selected != null;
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

        private void RenderCategories()
        {
            Options.Children.Clear();
            options.Clear();

            foreach (var category in categories)
            {
                var content = new Grid { ColumnSpacing = 12 };
                content.ColumnDefinitions.Add(new ColumnDefinition { Width = 48 });
                content.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Star });
                content.ColumnDefinitions.Add(new ColumnDefinition { Width = 24 });
                content.Children.Add(
                    CivixAppUi.Bubble(CivixAppUi.IconGlyph(category.IconKey),
                        category.BackgroundTone, category.ForegroundTone, 48, 12), 0, 0);

                var description = new StackLayout { Spacing = 3, VerticalOptions = LayoutOptions.Center };
                description.Children.Add(CivixAppUi.Text(category.Name, "Title"));
                description.Children.Add(CivixAppUi.Text(category.Description, "Muted"));
                content.Children.Add(description, 1, 0);

                var check = CivixAppUi.Icon(Icons.CheckCircle, "Primary", 24);
                content.Children.Add(check, 2, 0);
                var card = CivixAppUi.Card(content);
                card.Padding = new Thickness(14);
                var option = CivixAppUi.TapCard(card, category.Name, (sender, args) => Select(category));
                Options.Children.Add(option);
                options[category.Id] = (category, card, check, (Button)option.Children[1]);
            }

            if (categories.Count > 0)
            {
                var initial = selected != null
                    ? categories.FirstOrDefault(item => item.Id == selected.Id) ?? categories[0]
                    : categories[0];
                Select(initial);
                PrimaryActionButton.IsEnabled = true;
            }
        }

        private void Select(CategoryDto category)
        {
            selected = category;
            foreach (var entry in options)
            {
                var active = entry.Key == category.Id;
                var (item, card, check, target) = entry.Value;
                card.BackgroundColor = CivixAppUi.Tone(active ? "PrimaryContainer" : "CardSurface");
                card.BorderColor = CivixAppUi.Tone(active ? "Primary" : "OutlineVariant");
                check.IsVisible = active;
                AutomationProperties.SetName(target, active ? $"{item.Name}, seleccionada" : item.Name);
            }
        }

        private void ShowStep(bool details)
        {
            onDetailsStep = details;
            ValidationMessage.IsVisible = false;
            CategoryStep.IsVisible = !details;
            DetailsStep.IsVisible = details;
            StepLabel.Text = details ? "Paso 2 de 2 · Detalles" : "Paso 1 de 2 · Categoría";
            StepProgress.Progress = details ? 1.0 : 0.5;
            PrimaryActionButton.Text = details ? "Enviar reporte" : "Continuar a detalles";
            if (details && selected != null)
            {
                SelectedCategoryHint.Text = $"Categoría seleccionada: {selected.Name}";
            }
        }

        private async void Retry_Clicked(object sender, EventArgs args) => await LoadCategoriesAsync();

        private async void Back_Clicked(object sender, EventArgs args)
        {
            if (onDetailsStep)
            {
                ShowStep(false);
                return;
            }

            await CloseAsync();
        }

        private async void Action_Clicked(object sender, EventArgs args)
        {
            if (submitting)
            {
                return;
            }

            if (!onDetailsStep)
            {
                if (selected == null)
                {
                    ValidationMessage.Text = "Selecciona una categoría para continuar.";
                    ValidationMessage.IsVisible = true;
                    return;
                }

                ShowStep(true);
                return;
            }

            await SubmitReportAsync();
        }

        private async Task SubmitReportAsync()
        {
            var title = TitleEntry.Text?.Trim() ?? string.Empty;
            var location = LocationEntry.Text?.Trim() ?? string.Empty;
            var description = DescriptionEditor.Text?.Trim() ?? string.Empty;

            if (title.Length < 3)
            {
                ValidationMessage.Text = "El título debe tener al menos 3 caracteres.";
                ValidationMessage.IsVisible = true;
                return;
            }
            if (location.Length < 3)
            {
                ValidationMessage.Text = "La ubicación debe tener al menos 3 caracteres.";
                ValidationMessage.IsVisible = true;
                return;
            }
            if (description.Length < 5)
            {
                ValidationMessage.Text = "La descripción debe tener al menos 5 caracteres.";
                ValidationMessage.IsVisible = true;
                return;
            }

            submitting = true;
            ValidationMessage.IsVisible = false;
            PrimaryActionButton.IsEnabled = false;
            PrimaryActionButton.Text = "Enviando reporte…";

            try
            {
                var api = ((App)Application.Current).Api;
                var created = await api.CreateIncidentAsync(new CreateIncidentRequest
                {
                    CategoryId = selected.Id,
                    Title = title,
                    Location = location,
                    Description = description
                });

                Navigation.InsertPageBefore(new IncidentPage(created.Id, created), this);
                await Navigation.PopAsync();
            }
            catch (AuthApiException error)
            {
                ValidationMessage.Text = error.Message;
                ValidationMessage.IsVisible = true;
                PrimaryActionButton.IsEnabled = true;
                PrimaryActionButton.Text = "Enviar reporte";
            }
            finally
            {
                submitting = false;
            }
        }
    }
}
