using System;
using CivixApp.Services;
using CivixApp.Ui;
using Xamarin.Forms;

namespace CivixApp.Pages
{
    public partial class LoginPage : CivixAppPage
    {
        public LoginPage() : this(null, null)
        {
        }

        internal LoginPage(string email, string message)
        {
            InitializeComponent();
            Email.Value = email;
            if (!string.IsNullOrEmpty(message))
            {
                Show(message, false);
            }
        }

        protected override bool OnBackButtonPressed() => !Form.IsEnabled || base.OnBackButtonPressed();

        private async void Register_Clicked(object sender, EventArgs e)
        {
            if (!Form.IsEnabled)
            {
                return;
            }

            Form.IsEnabled = false;
            try
            {
                Password.Clear();
                await OpenAsync(new RegisterPage());
            }
            finally
            {
                Form.IsEnabled = true;
            }
        }

        private void Recover_Clicked(object sender, EventArgs e) =>
            Show("La recuperación de contraseña aún no está disponible.", false);

        private async void Login_Clicked(object sender, EventArgs e)
        {
            if (!Form.IsEnabled)
            {
                return;
            }

            var email = Email.Value.Trim();
            var password = Password.Value;
            if (!email.Contains("@") || password.Length == 0)
            {
                Show("Escribe un correo electrónico válido y tu contraseña.", true);
                return;
            }

            Form.IsEnabled = false;
            Show("Iniciando sesión…", false);
            try
            {
                await ((App)Application.Current).SignInAsync(email, password);
            }
            catch (AuthApiException exception)
            {
                Show(exception.Message, true);
            }
            finally
            {
                Password.Clear();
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
