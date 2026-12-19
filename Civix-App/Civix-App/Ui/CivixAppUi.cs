using System;
using Xamarin.Forms;

namespace CivixApp.Ui
{
    public static class CivixAppUi
    {
        internal static Color Tone(string key) =>
            CivixAppTheme.Shared.TryGetValue(key ?? string.Empty, out var value) && value is Color color
                ? color
                : (Color)CivixAppTheme.Shared["OnSurfaceVariant"];

        internal static string IconGlyph(string key)
        {
            switch (key)
            {
                case "warning": return Icons.Warning;
                case "light": return Icons.Light;
                case "trash": return Icons.Trash;
                case "water": return Icons.Water;
                case "walk": return Icons.Walk;
                case "traffic": return Icons.Traffic;
                case "work": return Icons.Work;
                case "check": return Icons.Check;
                default: return Icons.More;
            }
        }

        internal static (string Label, string Background, string Foreground, string Icon) StatusPresentation(string status)
        {
            switch (status)
            {
                case "in_progress":
                    return ("En proceso", "PrimaryContainer", "OnPrimaryContainer", Icons.Work);
                case "in_review":
                    return ("En revisión", "PrimaryContainer", "OnPrimaryContainer", Icons.Check);
                case "resolved":
                    return ("Resuelto", "SuccessContainer", "OnSuccessContainer", Icons.CheckCircle);
                default:
                    return ("Pendiente", "WarningContainer", "OnWarningContainer", Icons.Reports);
            }
        }

        internal static string FormatTimestamp(long unixSeconds)
        {
            var local = DateTimeOffset.FromUnixTimeSeconds(unixSeconds).ToLocalTime();
            return local.ToString("dd MMM yyyy · HH:mm 'h'", System.Globalization.CultureInfo.GetCultureInfo("es-ES"));
        }

        internal static Style Style(string key) => (Style)CivixAppTheme.Shared[key];

        internal static ImageSource Photo(string file) =>
            ImageSource.FromResource($"CivixApp.Resources.Images.{file}", typeof(CivixAppUi));

        internal static Label Text(string text, string style = null)
        {
            var label = new Label { Text = text };
            if (style != null)
            {
                label.Style = Style(style);
            }

            return label;
        }

        internal static Label Icon(string glyph, string tone, double size = 22) =>
            new Label { Style = Style("Icon"), Text = glyph, TextColor = Tone(tone), FontSize = size };

        internal static FontImageSource IconImage(string glyph, string tone, double size = 20) =>
            new FontImageSource { FontFamily = "CivixAppSymbols", Glyph = glyph, Color = Tone(tone), Size = size };

        internal static Frame Card(View content) => new Frame { Style = Style("Card"), Content = content };

        internal static Frame Bubble(string glyph, string background, string foreground, int size = 40, double corner = 20) =>
            new Frame
            {
                BackgroundColor = Tone(background),
                Content = Icon(glyph, foreground),
                WidthRequest = size,
                HeightRequest = size,
                CornerRadius = (float)corner,
                HasShadow = false,
                Padding = 0,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center
            };

        internal static Frame Chip(string text, string background, string foreground)
        {
            var label = Text(text, "Caption");
            label.TextColor = Tone(foreground);
            return new Frame
            {
                Content = label,
                Padding = new Thickness(8, 4),
                BackgroundColor = Tone(background),
                CornerRadius = 14,
                HasShadow = false,
                VerticalOptions = LayoutOptions.Center,
                HorizontalOptions = LayoutOptions.Start
            };
        }

        internal static Frame Picture(string file, int size)
        {
            return new Frame
            {
                Padding = 0,
                HasShadow = false,
                CornerRadius = 12,
                IsClippedToBounds = true,
                WidthRequest = size,
                HeightRequest = size,
                VerticalOptions = LayoutOptions.Center,
                Content = new Image { Source = Photo(file), Aspect = Aspect.AspectFill }
            };
        }

        internal static Grid TapCard(Frame frame, string name, EventHandler clicked)
        {
            var target = new Button
            {
                BackgroundColor = Color.Transparent,
                Padding = 0,
                MinimumHeightRequest = 44
            };
            AutomationProperties.SetName(target, name);
            target.Clicked += clicked;
            frame.InputTransparent = true;
            AutomationProperties.SetIsInAccessibleTree(frame, false);
            return new Grid { Children = { frame, target } };
        }
    }
}
