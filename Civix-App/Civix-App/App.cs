using System.Net.Http;
using System.Threading.Tasks;
using Xamarin.Forms;
using Xamarin.Forms.Xaml;
using CivixApp.Pages;
using CivixApp.Services;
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
        private static readonly HttpClient Client = new HttpClient(new HttpClientHandler
        {
            AllowAutoRedirect = false,
            UseCookies = false
        });

        internal AuthApiService Auth { get; }
        internal CivixApiService Api { get; }

        public App() : this(false)
        {
        }

        public App(bool isIosSimulator)
        {
            var developmentHost = Device.RuntimePlatform == Device.Android ? "10.0.2.2" :
                isIosSimulator ? "127.0.0.1" : null;
            var baseAddress = ApiConfiguration.GetBaseAddress(developmentHost);
            Auth = new AuthApiService(Client, baseAddress);
            Api = new CivixApiService(Client, baseAddress, Auth);
            Resources = CivixAppTheme.Shared;
            ShowLogin();
        }

        internal void ShowLogin(string email = null, string message = null)
        {
            Auth.SignOut();
            MainPage = new NavigationPage(new LoginPage(email, message));
        }

        internal async Task SignInAsync(string email, string password)
        {
            await Auth.LoginAsync(email, password);
            UserProfile user;
            try
            {
                user = await Auth.GetCurrentUserAsync();
            }
            catch (AuthApiException)
            {
                Auth.SignOut();
                throw;
            }

            MainPage = new NavigationPage(new HomePage(user));
        }
    }
}
