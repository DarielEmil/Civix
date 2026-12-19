using System;
using CivixApp.Services;
using CivixApp.Ui;
using Xamarin.Forms;

namespace CivixApp.Pages
{
    public partial class RegisterPage : CivixAppPage
    {
        public RegisterPage()
        {
            InitializeComponent();

            if (Device.RuntimePlatform == Device.iOS)
            {
                AutomationProperties.SetName(AcceptTerms, TermsLabel.Text);
            }
        }

        protected override bool OnBackButtonPressed() => !Form.IsEnabled || base.OnBackButtonPressed();

        private void Video_Clicked(object sender, EventArgs e)
        {
            Video.IsPlaying = !Video.IsPlaying;
            DescribeVideoButton();
        }

        private void Video_Ended(object sender, EventArgs e) => DescribeVideoButton();

        private void DescribeVideoButton() => AutomationProperties.SetName(
            VideoButton, $"{(Video.IsPlaying ? "Pausar" : "Reproducir")} el video sobre cómo usar Civix");

        private void Video_Failed(object sender, EventArgs e) => VideoCard.IsVisible = false;

        private async void Back_Clicked(object sender, EventArgs e)
        {
            if (!Form.IsEnabled)
            {
                return;
            }

            Form.IsEnabled = false;
            try
            {
                Password.Clear();
                Confirmation.Clear();
                await CloseAsync();
            }
            finally
            {
                Form.IsEnabled = true;
            }
        }

        private async void Create_Clicked(object sender, EventArgs e)
        {
            if (!Form.IsEnabled)
            {
                return;
            }

            var fullName = FullName.Value.Trim();
            var email = Email.Value.Trim();
            var location = UserLocation.Value.Trim();
            var password = Password.Value;
            if (fullName.Length == 0 || !email.Contains("@") || password.Length == 0)
            {
                Show("Completa el nombre, el correo electrónico y la contraseña.", true);
                return;
            }

            if (password != Confirmation.Value)
            {
                Show("Las contraseñas deben coincidir.", true);
                return;
            }

            if (!AcceptTerms.IsChecked)
            {
                Show("Acepta los términos y condiciones y el aviso de privacidad para crear tu cuenta.", true);
                return;
            }

            var app = (App)Application.Current;
            var accountCreated = false;
            Form.IsEnabled = false;
            Show("Creando tu cuenta…", false);
            try
            {
                await app.Auth.RegisterAsync(fullName, email, password, location.Length == 0 ? null : location);
                accountCreated = true;
                Show("Iniciando sesión…", false);
                await app.SignInAsync(email, password);
            }
            catch (AuthApiException exception)
            {
                if (accountCreated || exception.AccountCreated)
                {
                    app.ShowLogin(email, "Tu cuenta ya fue creada. No pudimos iniciar sesión automáticamente; ingresa tu contraseña para continuar.");
                }
                else
                {
                    Show(exception.Message, true);
                }
            }
            finally
            {
                Password.Clear();
                Confirmation.Clear();
                Form.IsEnabled = true;
            }
        }

        private void Show(string text, bool error)
        {
            Result.Text = text;
            Result.TextColor = CivixAppUi.Tone(error ? "Error" : "OnSurfaceVariant");
            Result.IsVisible = true;
        }
    }
}
