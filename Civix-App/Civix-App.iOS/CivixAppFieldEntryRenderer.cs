using CivixApp.iOS;
using CivixApp.Ui;
using UIKit;
using Xamarin.Forms;
using Xamarin.Forms.Platform.iOS;

[assembly: ExportRenderer(typeof(CivixAppFieldEntry), typeof(CivixAppFieldEntryRenderer))]

namespace CivixApp.iOS
{
    public class CivixAppFieldEntryRenderer : EntryRenderer
    {
        protected override UITextField CreateNativeControl()
        {
            var textField = base.CreateNativeControl();
            textField.BorderStyle = UITextBorderStyle.None;
            return textField;
        }
    }
}
