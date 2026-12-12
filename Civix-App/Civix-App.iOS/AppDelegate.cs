using Foundation;
using ObjCRuntime;
using UIKit;
using Xamarin.Forms.Platform.iOS;

namespace CivixApp.iOS
{
    [Register("AppDelegate")]
    public class AppDelegate : FormsApplicationDelegate
    {
        public override bool FinishedLaunching(UIApplication application, NSDictionary launchOptions)
        {
            Xamarin.Forms.Forms.Init();
            LoadApplication(new App(isIosSimulator: Runtime.Arch == Arch.SIMULATOR));
            return base.FinishedLaunching(application, launchOptions);
        }
    }
}
