using System;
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

        private async void Back_Clicked(object sender, EventArgs e) => await CloseAsync();

        private void Create_Clicked(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(FullName.Value) || !Email.Value.Contains("@") || string.IsNullOrWhiteSpace(Password.Value))
            {
                ShowError("Completa el nombre, el correo electrónico y la contraseña.");
                return;
            }

            if (Password.Value != Confirmation.Value)
            {
                ShowError("Las contraseñas deben coincidir.");
                return;
            }

            if (!AcceptTerms.IsChecked)
            {
                ShowError("Marca la casilla de términos para probar el formulario.");
                return;
            }

            Password.Clear();
            Confirmation.Clear();
            ((App)Application.Current).ShowHome();
        }

        private void ShowError(string text)
        {
            Result.Text = text;
            Result.TextColor = CivixAppUi.Tone("Error");
            Result.IsVisible = true;
        }
    }
}
