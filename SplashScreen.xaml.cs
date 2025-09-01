using System.Windows;
using System.Windows.Media.Animation;

namespace _2VCT01_Program
{
    public partial class SplashScreen : Window
    {
        public SplashScreen()
        {
            InitializeComponent();
        }

        private void SplashStoryboard_Completed(object sender, System.EventArgs e)
        {
            var mainMenu = new MainMenu();
            Application.Current.MainWindow = mainMenu;
            mainMenu.Show();
            this.Close();
        }
    }
}