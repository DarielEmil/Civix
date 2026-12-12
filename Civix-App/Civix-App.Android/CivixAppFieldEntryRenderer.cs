using Android.Content;
using Android.Content.Res;
using CivixApp.Droid;
using CivixApp.Ui;
using Xamarin.Forms;
using Xamarin.Forms.Platform.Android;

[assembly: ExportRenderer(typeof(CivixAppFieldEntry), typeof(CivixAppFieldEntryRenderer))]

namespace CivixApp.Droid
{
    public class CivixAppFieldEntryRenderer : EntryRenderer
    {
        public CivixAppFieldEntryRenderer(Context context) : base(context)
        {
        }

        protected override FormsEditText CreateNativeControl()
        {
            var editText = base.CreateNativeControl();
            editText.BackgroundTintList = ColorStateList.ValueOf(Android.Graphics.Color.Transparent);
            return editText;
        }
    }
}
