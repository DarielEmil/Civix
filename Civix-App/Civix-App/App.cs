using Xamarin.Forms;
using Xamarin.Forms.Xaml;
using CivixApp.Pages;
using CivixApp.Ui;

[assembly: XamlCompilation(XamlCompilationOptions.Compile)]
[assembly: ExportFont("CivixAppSans-Regular.ttf", Alias = "CivixAppRegular")]
[assembly: ExportFont("CivixAppSans-SemiBold.ttf", Alias = "CivixAppSemiBold")]
[assembly: ExportFont("CivixAppSans-Bold.ttf", Alias = "CivixAppBold")]
[assembly: ExportFont("CivixAppMono-SemiBold.ttf", Alias = "CivixAppMono")]
[assembly: ExportFont("CivixAppSymbols.ttf", Alias = "CivixAppSymbols")]

namespace CivixApp
{
    public class App : Application
    {
        public App()
        {
            Resources = CivixAppTheme.Shared;
            ShowLogin();
        }

        internal void ShowLogin() => MainPage = new NavigationPage(new LoginPage());

        internal void ShowHome() => MainPage = new NavigationPage(new HomePage());
    }
}
