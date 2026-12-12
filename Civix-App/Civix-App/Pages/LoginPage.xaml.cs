using System;
using CivixApp.Ui;
using Xamarin.Forms;

namespace CivixApp.Pages
{
    public partial class LoginPage : CivixAppPage
    {
        public LoginPage()
        {
            InitializeComponent();
        }

        private async void Register_Clicked(object sender, EventArgs e) => await OpenAsync(new RegisterPage());

        private void Recover_Clicked(object sender, EventArgs e) =>
            Show("La recuperación de contraseña no está incluida en esta vista previa.", false);

        private void Login_Clicked(object sender, EventArgs e)
        {
            if (!Email.Value.Contains("@") || string.IsNullOrWhiteSpace(Password.Value))
            {
                Show("Escribe un correo electrónico y una contraseña para probar el formulario.", true);
                return;
            }

            Password.Clear();
            ((App)Application.Current).ShowHome();
        }

        private void Show(string text, bool error)
        {
            Result.Text = text;
            Result.TextColor = CivixAppUi.Tone(error ? "Error" : "OnSurfaceVariant");
            Result.IsVisible = true;
        }
    }
}
