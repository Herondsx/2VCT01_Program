using System;
using System.Windows;
using System.Windows.Media.Animation;

namespace _2VCT01_Program
{
    public partial class PatternChoiceWindow : Window
    {
        public string SelectedPattern { get; private set; } = string.Empty;

        public PatternChoiceWindow()
        {
            InitializeComponent();
        }

        private void Betim_Click(object sender, RoutedEventArgs e)
        {
            SelectedPattern = "Betim";
            CloseWithFade();
        }

        private void Pern_Click(object sender, RoutedEventArgs e)
        {
            SelectedPattern = "Pernambuco";
            CloseWithFade();
        }

        private void CloseWithFade()
        {
            var fade = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(180));
            fade.Completed += (_, _) => DialogResult = true;
            BeginAnimation(OpacityProperty, fade);
        }
    }
}