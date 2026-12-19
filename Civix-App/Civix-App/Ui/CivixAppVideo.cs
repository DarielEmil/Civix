using System;
using Xamarin.Forms;

namespace CivixApp.Ui
{
    /// <summary>Plays a silent 16:9 MP4 bundled with the Android (Resources/raw) and iOS (bundle) apps.</summary>
    public sealed class CivixAppVideo : View
    {
        public static readonly BindableProperty SourceProperty =
            BindableProperty.Create(nameof(Source), typeof(string), typeof(CivixAppVideo));

        public static readonly BindableProperty IsPlayingProperty =
            BindableProperty.Create(nameof(IsPlaying), typeof(bool), typeof(CivixAppVideo), false);

        public event EventHandler Ended;

        public event EventHandler Failed;

        /// <summary>File name without its extension.</summary>
        public string Source
        {
            get => (string)GetValue(SourceProperty);
            set => SetValue(SourceProperty, value);
        }

        public bool IsPlaying
        {
            get => (bool)GetValue(IsPlayingProperty);
            set => SetValue(IsPlayingProperty, value);
        }

        public void NotifyEnded()
        {
            IsPlaying = false;
            Ended?.Invoke(this, EventArgs.Empty);
        }

        public void NotifyFailed()
        {
            IsPlaying = false;
            Failed?.Invoke(this, EventArgs.Empty);
        }

        protected override SizeRequest OnMeasure(double widthConstraint, double heightConstraint)
        {
            var width = double.IsInfinity(widthConstraint) ? 320 : widthConstraint;
            return new SizeRequest(new Size(width, width * 9 / 16));
        }
    }
}
