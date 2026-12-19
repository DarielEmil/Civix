using System.ComponentModel;
using AVFoundation;
using CivixApp.iOS;
using CivixApp.Ui;
using CoreMedia;
using Foundation;
using ObjCRuntime;
using UIKit;
using Xamarin.Forms;
using Xamarin.Forms.Platform.iOS;

[assembly: ExportRenderer(typeof(CivixAppVideo), typeof(CivixAppVideoRenderer))]

namespace CivixApp.iOS
{
    public class CivixAppVideoRenderer : ViewRenderer<CivixAppVideo, CivixAppVideoRenderer.PlayerView>
    {
        private AVPlayer player;
        private NSObject endObserver;
        private NSObject foregroundObserver;
        private bool ended;

        protected override void OnElementChanged(ElementChangedEventArgs<CivixAppVideo> e)
        {
            base.OnElementChanged(e);
            if (e.NewElement == null || Control != null)
            {
                return;
            }

            SetNativeControl(new PlayerView());
            var url = NSBundle.MainBundle.GetUrlForResource(e.NewElement.Source, "mp4");
            if (url == null)
            {
                e.NewElement.NotifyFailed();
                return;
            }

            // Ambient: playing the video does not stop the person's music.
            AVAudioSession.SharedInstance().SetCategory(AVAudioSessionCategory.Ambient);
            player = new AVPlayer(url) { ActionAtItemEnd = AVPlayerActionAtItemEnd.Pause };
            ((AVPlayerLayer)Control.Layer).Player = player;
            endObserver = NSNotificationCenter.DefaultCenter.AddObserver(
                AVPlayerItem.DidPlayToEndTimeNotification, OnEnded, player.CurrentItem);
            foregroundObserver = NSNotificationCenter.DefaultCenter.AddObserver(
                UIApplication.WillEnterForegroundNotification, _ => Sync());
            Sync();
        }

        protected override void OnElementPropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            base.OnElementPropertyChanged(sender, e);
            if (e.PropertyName == CivixAppVideo.IsPlayingProperty.PropertyName)
            {
                Sync();
            }
        }

        public override void MovedToWindow()
        {
            base.MovedToWindow();
            Sync();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && player != null)
            {
                NSNotificationCenter.DefaultCenter.RemoveObserver(endObserver);
                NSNotificationCenter.DefaultCenter.RemoveObserver(foregroundObserver);
                player.Pause();
                player.Dispose();
                player = null;
            }

            base.Dispose(disposing);
        }

        private void OnEnded(NSNotification notification)
        {
            ended = true;
            Element?.NotifyEnded();
        }

        private void Sync()
        {
            if (player == null || Element == null)
            {
                return;
            }

            if (!Element.IsPlaying || Window == null)
            {
                player.Pause();
                return;
            }

            if (ended)
            {
                ended = false;
                player.Seek(CMTime.Zero);
            }

            player.Play();
        }

        public class PlayerView : UIView
        {
            [Export("layerClass")]
            public static Class LayerClass() => new Class(typeof(AVPlayerLayer));
        }
    }
}
