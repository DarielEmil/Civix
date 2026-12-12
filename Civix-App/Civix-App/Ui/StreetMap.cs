using Xamarin.Forms;

namespace CivixApp.Ui
{
    public class StreetMap : AbsoluteLayout
    {
        public StreetMap()
        {
            BackgroundColor = CivixAppUi.Tone("SurfaceLow");
            IsClippedToBounds = true;
            Tile(.05, .22, .23, .24, "SuccessContainer");
            Tile(.39, .16, .23, .17, "SurfaceContainer");
            Tile(.91, .16, .30, .17, "SurfaceContainer");
            Tile(.39, .49, .23, .21, "SurfaceContainer");
            Tile(.91, .49, .30, .21, "SurfaceContainer");
            Tile(.05, .80, .23, .23, "SurfaceContainer");
            Tile(.39, .82, .23, .17, "SurfaceContainer");
            Tile(.91, .82, .30, .17, "SuccessContainer");

            Tile(.00, .32, 1, .028, "CardSurface", 0);
            Tile(.00, .66, 1, .022, "CardSurface", 0);
            Tile(.33, .00, .032, 1, "CardSurface", 0);
            Tile(.63, .00, .025, 1, "CardSurface", 0);

            Street("Av. Álvaro Obregón", .63, .31);
            Street("Calle Colima", .13, .66);
        }

        internal void AddPin(View pin, double x, double y)
        {
            SetLayoutFlags(pin, AbsoluteLayoutFlags.PositionProportional);
            SetLayoutBounds(pin, new Rectangle(x, y, AbsoluteLayout.AutoSize, AbsoluteLayout.AutoSize));
            Children.Add(pin);
        }

        private void Tile(double x, double y, double width, double height, string tone, int radius = 8)
        {
            var tile = new BoxView { Color = CivixAppUi.Tone(tone), CornerRadius = radius, InputTransparent = true };
            SetLayoutFlags(tile, AbsoluteLayoutFlags.All);
            SetLayoutBounds(tile, new Rectangle(x, y, width, height));
            Children.Add(tile);
        }

        private void Street(string name, double x, double y)
        {
            var label = CivixAppUi.Text(name, "Caption");
            label.FontSize = 10;
            label.InputTransparent = true;
            AutomationProperties.SetIsInAccessibleTree(label, false);
            AddPin(label, x, y);
        }
    }
}
