using System.Windows;
using System.Windows.Input;
using System.Windows.Media;          //  ← para Brushes
using _2VCT01_Program.ControllerStatus;
using MaterialDesignThemes.Wpf;

namespace _2VCT01_Program
{
    public partial class MainMenu : Window
    {
        public MainMenu()
        {
            InitializeComponent();
        }

        /*──────── barra de título ────────*/
        private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
            {
                if (e.ClickCount == 2)
                    ToggleMaximize();
                else
                    DragMove();
            }
        }

        private void Minimize_Click(object sender, RoutedEventArgs e) =>
            WindowState = WindowState.Minimized;

        private void MaxRestore_Click(object sender, RoutedEventArgs e) =>
            ToggleMaximize();

        private void Close_Click(object sender, RoutedEventArgs e) =>
            Close();

        private void ToggleMaximize()
        {
            if (WindowState == WindowState.Maximized)
            {
                WindowState = WindowState.Normal;
                MaxIcon.Kind = PackIconKind.WindowMaximize;
            }
            else
            {
                WindowState = WindowState.Maximized;
                MaxIcon.Kind = PackIconKind.WindowRestore;
            }
        }

        /*──────── cartões existentes ────────*/
        private void PDLBroker_Click(object sender, MouseButtonEventArgs e)
        {
            new MainWindow().Show();
            Close();
        }

        private void RebuildCodVar_Click(object sender, MouseButtonEventArgs e) =>
            MessageBox.Show("Em desenvolvimento.");

        private void JtForCojt_Click(object sender, MouseButtonEventArgs e)
        {
            new JtForCojt().Show();
            Close();
        }

        private void WeldScanner_Click(object sender, MouseButtonEventArgs e)
        {
            new WeldScanner().Show();
            Close();
        }

        /*──────── NOVO: Controle de Status ────────*/
        private void StatusControl_Click(object sender, MouseButtonEventArgs e)
        {
            /* cria uma janela “embrulho” simples para hospedar o UserControl */
            var win = new Window
            {
                Title = "Controle de Status",
                Content = new ScreenController(),   //  <- o seu UserControl
                Width = 1100,
                Height = 800,
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                WindowStyle = WindowStyle.None,
                ResizeMode = ResizeMode.NoResize,
                Background = Brushes.Transparent,
                AllowsTransparency = true
            };

            win.Show();
            Close();   // fecha o menu depois de abrir a ferramenta
        }
    }
}