using System.Threading.Tasks;
using Xamarin.Forms;

namespace CivixApp.Ui
{
    public class CivixAppPage : ContentPage
    {
        private bool navigating;

        public CivixAppPage()
        {
            BackgroundColor = CivixAppUi.Tone("Surface");
            NavigationPage.SetHasNavigationBar(this, false);
            Xamarin.Forms.PlatformConfiguration.iOSSpecific.Page.SetUseSafeArea(this, true);
        }

        protected Task OpenAsync(Page page) => NavigateAsync(() => Navigation.PushAsync(page));

        protected Task CloseAsync() => NavigateAsync(() => Navigation.PopAsync());

        protected Task ConfirmSignOutAsync() => NavigateAsync(async () =>
        {
            if (await DisplayAlert("Cerrar sesión", "¿Quieres volver a Inicio de sesión?", "Cerrar sesión", "Cancelar"))
            {
                ((App)Application.Current).ShowLogin();
            }
        });

        private async Task NavigateAsync(System.Func<Task> action)
        {
            if (navigating)
            {
                return;
            }

            navigating = true;
            try
            {
                await action();
            }
            finally
            {
                navigating = false;
            }
        }
    }
}
