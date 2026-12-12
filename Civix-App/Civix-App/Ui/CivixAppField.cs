using Xamarin.Forms;

namespace CivixApp.Ui
{
    public class CivixAppField : StackLayout
    {
        private readonly Entry entry;
        private readonly Label caption;
        private readonly Label icon;
        private readonly Button toggle;

        public CivixAppField()
        {
            Spacing = 4;
            caption = CivixAppUi.Text(string.Empty, "Caption");
            caption.FontSize = 14;
            caption.TextColor = CivixAppUi.Tone("OnSurface");
            icon = CivixAppUi.Icon(string.Empty, "OnSurfaceVariant", 20);
            entry = new CivixAppFieldEntry { Style = CivixAppUi.Style("Field") };
            toggle = new Button
            {
                Style = CivixAppUi.Style("IconButton"),
                BackgroundColor = Color.Transparent,
                BorderWidth = 0,
                Text = Icons.Eye,
                TextColor = CivixAppUi.Tone("OnSurfaceVariant"),
                IsVisible = false
            };
            toggle.Clicked += (sender, args) =>
            {
                entry.IsPassword = !entry.IsPassword;
                AutomationProperties.SetName(toggle, entry.IsPassword ? "Mostrar " + FieldName.ToLowerInvariant() : "Ocultar " + FieldName.ToLowerInvariant());
            };

            var row = new Grid { ColumnSpacing = 8 };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = 22 });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Star });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            row.Children.Add(icon, 0, 0);
            row.Children.Add(entry, 1, 0);
            row.Children.Add(toggle, 2, 0);
            var box = CivixAppUi.Card(row);
            box.Padding = new Thickness(10, 0, 3, 0);
            entry.Focused += (sender, args) => box.BorderColor = CivixAppUi.Tone("Primary");
            entry.Unfocused += (sender, args) => box.BorderColor = CivixAppUi.Tone("OutlineVariant");
            Children.Add(caption);
            Children.Add(box);
        }

        public string FieldName
        {
            get => caption.Text;
            set
            {
                caption.Text = value;
                AutomationProperties.SetName(entry, value);
                AutomationProperties.SetName(toggle, "Mostrar " + value.ToLowerInvariant());
            }
        }

        public string Glyph
        {
            get => icon.Text;
            set => icon.Text = value;
        }

        public string Placeholder
        {
            get => entry.Placeholder;
            set => entry.Placeholder = value;
        }

        public bool IsEmail
        {
            get => entry.Keyboard == Keyboard.Email;
            set => entry.Keyboard = value ? Keyboard.Email : Keyboard.Default;
        }

        public bool HasPassword
        {
            get => toggle.IsVisible;
            set
            {
                toggle.IsVisible = value;
                entry.IsPassword = value;
            }
        }

        public string Value
        {
            get => entry.Text ?? string.Empty;
            set => entry.Text = value;
        }

        public void Clear() => entry.Text = string.Empty;
    }
}
