using System;
using System.Collections.Generic;
using CivixApp.Ui;
using Xamarin.Forms;

namespace CivixApp.Pages
{
    public partial class CategoryPage : CivixAppPage
    {
        private readonly Dictionary<Category, (Frame Card, Label Check, Button Target)> options =
            new Dictionary<Category, (Frame Card, Label Check, Button Target)>();

        public CategoryPage() : this(SampleData.Categories[0])
        {
        }

        internal CategoryPage(Category selected)
        {
            InitializeComponent();
            foreach (var category in SampleData.Categories)
            {
                var content = new Grid { ColumnSpacing = 12 };
                content.ColumnDefinitions.Add(new ColumnDefinition { Width = 48 });
                content.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Star });
                content.ColumnDefinitions.Add(new ColumnDefinition { Width = 24 });
                content.Children.Add(CivixAppUi.Bubble(category.Icon, category.Background, category.Foreground, 48, 12), 0, 0);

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
                options.Add(category, (card, check, (Button)option.Children[1]));
            }

            Select(selected);
        }

        private void Select(Category selected)
        {
            foreach (var option in options)
            {
                var active = option.Key == selected;
                var (card, check, target) = option.Value;
                card.BackgroundColor = CivixAppUi.Tone(active ? "PrimaryContainer" : "CardSurface");
                card.BorderColor = CivixAppUi.Tone(active ? "Primary" : "OutlineVariant");
                check.IsVisible = active;
                AutomationProperties.SetName(target, active ? $"{option.Key.Name}, seleccionada" : option.Key.Name);
            }
        }

        private async void Back_Clicked(object sender, EventArgs args) => await CloseAsync();

        private void Continue_Clicked(object sender, EventArgs args)
        {
            PreviewMessage.Text = "El paso de evidencias no está incluido en esta vista previa.";
            PreviewMessage.IsVisible = true;
        }
    }
}
