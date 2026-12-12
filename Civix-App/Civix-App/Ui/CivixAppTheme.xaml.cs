using Xamarin.Forms;

namespace CivixApp.Ui
{
    public partial class CivixAppTheme : ResourceDictionary
    {
        internal static CivixAppTheme Shared { get; } = new CivixAppTheme();

        public CivixAppTheme()
        {
            InitializeComponent();
        }
    }
}
