using System;
using Xamarin.Forms;

namespace CivixApp.Ui
{
    public class CivixAppTabBar : Grid
    {
        private readonly Button home;
        private readonly Button map;

        public CivixAppTabBar()
        {
            RowDefinitions.Add(new RowDefinition { Height = 1 });
            RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            for (var index = 0; index < 5; index++)
            {
                ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Star });
            }

            ColumnSpacing = 0;
            RowSpacing = 0;
            BackgroundColor = CivixAppUi.Tone("CardSurface");
            Children.Add(new BoxView { Color = CivixAppUi.Tone("OutlineVariant") }, 0, 5, 0, 1);

            home = Tab("Inicio", Icons.Home, () => HomeTapped?.Invoke(this, EventArgs.Empty));
            map = Tab("Explorar", Icons.Explore, () => MapTapped?.Invoke(this, EventArgs.Empty));
            var report = new Button { Style = CivixAppUi.Style("PrimaryButton"), FontFamily = "CivixAppSymbols", Text = Icons.Add };
            report.FontSize = 28;
            report.CornerRadius = 24;
            report.WidthRequest = 48;
            report.HeightRequest = 48;
            report.Padding = 0;
            report.HorizontalOptions = LayoutOptions.Center;
            AutomationProperties.SetName(report, "Reportar un problema");
            report.Clicked += (sender, args) => ReportTapped?.Invoke(this, EventArgs.Empty);

            var reportText = CivixAppUi.Text("Reportar", "Caption");
            reportText.HorizontalTextAlignment = TextAlignment.Center;
            AutomationProperties.SetIsInAccessibleTree(reportText, false);
            var reportTab = new StackLayout
            {
                Spacing = 2,
                Margin = new Thickness(0, 2, 0, 5),
                Children = { report, reportText }
            };

            Children.Add(home, 0, 1);
            Children.Add(map, 1, 1);
            Children.Add(reportTab, 2, 1);
            Children.Add(Tab("Reportes", Icons.Reports, null), 3, 1);
            Children.Add(Tab("Perfil", Icons.Person, () => ProfileTapped?.Invoke(this, EventArgs.Empty)), 4, 1);
            Highlight();
        }

        public bool OnMap
        {
            get => onMap;
            set
            {
                onMap = value;
                Highlight();
            }
        }

        private bool onMap;

        public event EventHandler HomeTapped;
        public event EventHandler MapTapped;
        public event EventHandler ReportTapped;
        public event EventHandler ProfileTapped;

        private void Highlight()
        {
            SetTabTone(home, Icons.Home, !OnMap);
            SetTabTone(map, Icons.Explore, OnMap);
        }

        private static void SetTabTone(Button button, string glyph, bool selected)
        {
            var tone = selected ? "Primary" : "OnSurfaceVariant";
            button.TextColor = CivixAppUi.Tone(tone);
            button.ImageSource = CivixAppUi.IconImage(glyph, tone, 22);
        }

        private static Button Tab(string title, string glyph, Action tapped)
        {
            var button = new Button
            {
                Style = CivixAppUi.Style("LinkButton"),
                Text = title,
                FontSize = 11,
                Padding = new Thickness(0, 6),
                ContentLayout = new Button.ButtonContentLayout(Button.ButtonContentLayout.ImagePosition.Top, 3),
                VerticalOptions = LayoutOptions.Fill,
                IsEnabled = tapped != null
            };
            SetTabTone(button, glyph, false);
            if (tapped != null)
            {
                button.Clicked += (sender, args) => tapped();
            }

            return button;
        }
    }
}
