using System.ComponentModel;
using Android.Content;
using Android.Graphics;
using Android.Media;
using Android.Runtime;
using Android.Views;
using CivixApp.Droid;
using CivixApp.Ui;
using Xamarin.Forms;
using Xamarin.Forms.Platform.Android;

[assembly: ExportRenderer(typeof(CivixAppVideo), typeof(CivixAppVideoRenderer))]

namespace CivixApp.Droid
{
    // TextureView scrolls and clips with the page; a SurfaceView would not.
    public class CivixAppVideoRenderer : ViewRenderer<CivixAppVideo, TextureView>, TextureView.ISurfaceTextureListener
    {
        private MediaPlayer player;
        private Surface surface;
        private bool prepared;
        private int position;

        public CivixAppVideoRenderer(Context context) : base(context)
        {
        }

        protected override void OnElementChanged(ElementChangedEventArgs<CivixAppVideo> e)
        {
            base.OnElementChanged(e);
            if (e.NewElement != null && Control == null)
            {
                var view = new TextureView(Context) { SurfaceTextureListener = this };
                view.SetOpaque(false);
                SetNativeControl(view);
            }
        }

        protected override void OnElementPropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            base.OnElementPropertyChanged(sender, e);
            if (e.PropertyName == CivixAppVideo.IsPlayingProperty.PropertyName)
            {
                Sync();
            }
        }

        // Also runs when the app goes to the background and comes back.
        protected override void OnWindowVisibilityChanged([GeneratedEnum] ViewStates visibility)
        {
            base.OnWindowVisibilityChanged(visibility);
            Sync();
        }

        public void OnSurfaceTextureAvailable(SurfaceTexture texture, int width, int height)
        {
            if (Element == null)
            {
                return;
            }

            try
            {
                surface = new Surface(texture);
                player = new MediaPlayer();
                player.SetSurface(surface);
                player.Prepared += Player_Prepared;
                player.Completion += Player_Completion;
                player.Error += Player_Error;
                var id = Resources.GetIdentifier(Element.Source, "raw", Context.PackageName);
                using (var file = Resources.OpenRawResourceFd(id))
                {
                    player.SetDataSource(file.FileDescriptor, file.StartOffset, file.Length);
                }

                player.PrepareAsync();
            }
            catch (System.Exception exception) when (exception is Java.Lang.Throwable || exception is System.IO.IOException)
            {
                Fail();
            }
        }

        public bool OnSurfaceTextureDestroyed(SurfaceTexture texture)
        {
            Release();
            return true;
        }

        public void OnSurfaceTextureSizeChanged(SurfaceTexture texture, int width, int height)
        {
        }

        public void OnSurfaceTextureUpdated(SurfaceTexture texture)
        {
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                Release();
            }

            base.Dispose(disposing);
        }

        private void Player_Prepared(object sender, System.EventArgs e)
        {
            prepared = true;
            player.SeekTo(position);
            Sync();
        }

        private void Player_Completion(object sender, System.EventArgs e) => Element?.NotifyEnded();

        private void Player_Error(object sender, MediaPlayer.ErrorEventArgs e)
        {
            e.Handled = true;
            Fail();
        }

        private void Sync()
        {
            if (!prepared || Element == null)
            {
                return;
            }

            if (Element.IsPlaying && WindowVisibility == ViewStates.Visible)
            {
                player.Start();
            }
            else if (player.IsPlaying)
            {
                player.Pause();
            }
        }

        private void Fail()
        {
            Release();
            Element?.NotifyFailed();
        }

        private void Release()
        {
            if (player != null)
            {
                if (prepared)
                {
                    // Start over if it had already reached the end.
                    position = player.CurrentPosition < player.Duration - 250 ? player.CurrentPosition : 0;
                }

                prepared = false;
                player.Prepared -= Player_Prepared;
                player.Completion -= Player_Completion;
                player.Error -= Player_Error;
                player.Release();
                player = null;
            }

            surface?.Release();
            surface = null;
        }
    }
}
