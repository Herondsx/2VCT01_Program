using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Microsoft.Win32;

namespace _2VCT01_Program
{
    public partial class JtForCojt : Window
    {
        private List<string> _files = new();

        public JtForCojt()
        {
            InitializeComponent();

            MouseLeftButtonDown += (_, e) =>
            {
                if (e.LeftButton == System.Windows.Input.MouseButtonState.Pressed) DragMove();
            };
        }

        private void Close_Click(object sender, RoutedEventArgs e)
            => AnimateClose(() => Application.Current.Shutdown());

        private void Back_Click(object sender, RoutedEventArgs e)
            => AnimateClose(() =>
            {
                new MainMenu().Show();
                Close();
            });

        private void SelectFilesBtn_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Filter = "Arquivos JT (*.jt)|*.jt",
                Multiselect = true
            };
            if (dlg.ShowDialog() != true) return;

            _files = new List<string>(dlg.FileNames);
            SelectedFilesList.ItemsSource = _files;
            ConvertBtn.IsEnabled = _files.Count > 0;
        }

        private async void ConvertBtn_Click(object sender, RoutedEventArgs e)
        {
            ConvertBtn.IsEnabled = false;
            SelectFilesBtn.IsEnabled = false;
            SetProgress("Convertendo arquivos...");

            var resultMsg = await Task.Run(() => CojtProcessor.ConvertFilesAsync(_files, SetProgress));

            SetProgress(resultMsg);
            ConvertBtn.IsEnabled = true;
            SelectFilesBtn.IsEnabled = true;
        }

        private void SetProgress(string msg)
            => Dispatcher.Invoke(() =>
            {
                SelectedFilesList.ItemsSource = new List<string> { msg };
            });

        private void AnimateClose(Action after)
        {
            var fade = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(260));
            var slide = new DoubleAnimation(0, 60, TimeSpan.FromMilliseconds(260))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn }
            };
            var scale = new DoubleAnimation(1, 0.93, TimeSpan.FromMilliseconds(260))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn }
            };

            fade.Completed += (_, _) => after();

            BeginAnimation(OpacityProperty, fade);

            if (Content is FrameworkElement root &&
                root.RenderTransform is TransformGroup tg)
            {
                foreach (var tr in tg.Children)
                {
                    if (tr is TranslateTransform tt)
                        tt.BeginAnimation(TranslateTransform.YProperty, slide);
                    else if (tr is ScaleTransform st)
                    {
                        st.BeginAnimation(ScaleTransform.ScaleXProperty, scale);
                        st.BeginAnimation(ScaleTransform.ScaleYProperty, scale);
                    }
                }
            }
        }
    }
}