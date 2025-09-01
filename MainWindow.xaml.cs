using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Microsoft.Win32;
using PdlTools;

namespace _2VCT01_Program
{
    public partial class MainWindow : Window
    {
        sealed class PdlFileTab
        {
            public string? FilePath { get; set; }
            public string FileName => Path.GetFileName(FilePath ?? string.Empty);
            public string? OriginalContent { get; set; }
            public string? CorrectedContent { get; set; }
        }

        readonly List<PdlFileTab> _tabs = new();
        int _cur = -1;
        bool _syncing;
        string _selectedPattern = string.Empty;

        public MainWindow() => InitializeComponent();

        void MainBorder_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed) DragMove();
        }

        void SelectFiles_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Multiselect = true,
                Filter = "Arquivos PDL (*.pdl)|*.pdl"
            };
            if (dlg.ShowDialog() != true) return;

            var chooser = new PatternChoiceWindow { Owner = this };
            if (chooser.ShowDialog() != true) return;
            _selectedPattern = chooser.SelectedPattern;

            _tabs.Clear();
            TabsComboBox.Items.Clear();

            foreach (string p in dlg.FileNames)
            {
                _tabs.Add(new PdlFileTab
                {
                    FilePath = p,
                    OriginalContent = File.ReadAllText(p),
                    CorrectedContent = string.Empty
                });
                TabsComboBox.Items.Add(Path.GetFileName(p));
            }

            TabsComboBox.SelectedIndex = _tabs.Count > 0 ? 0 : -1;
        }

        async void ProcessAll_Click(object sender, RoutedEventArgs e)
        {
            if (_tabs.Count == 0)
            {
                MessageBox.Show("Selecione ao menos um arquivo .pdl.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (string.IsNullOrEmpty(_selectedPattern))
            {
                MessageBox.Show("Escolha o padrão antes de processar.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            foreach (var t in _tabs)
            {
                string path = t.FilePath!;
                t.CorrectedContent = await Task.Run(() =>
                    PdlProcessor.ProcessFile(path, _selectedPattern));

                string backup = Path.Combine(Path.GetDirectoryName(path)!, $"{Path.GetFileNameWithoutExtension(path)}_Backup{Path.GetExtension(path)}");
                if (File.Exists(backup)) File.Delete(backup);
                File.Move(path, backup);
                File.WriteAllText(path, t.CorrectedContent!);
            }

            UpdateView(_cur);
            MessageBox.Show("Processamento concluído!", "Informação", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        void TabsComboBox_SelectionChanged(object? s, SelectionChangedEventArgs e)
        {
            if (TabsComboBox.SelectedIndex < 0) return;
            _cur = TabsComboBox.SelectedIndex;
            UpdateView(_cur);
        }

        void UpdateView(int idx)
        {
            if (idx < 0 || idx >= _tabs.Count) return;

            OriginalTextLines.Items.Clear();
            CorrectedTextLines.Items.Clear();

            string[] oLines = (_tabs[idx].OriginalContent ?? string.Empty).Replace("\r", string.Empty).Split('\n');
            string[] cLines = (_tabs[idx].CorrectedContent ?? string.Empty).Replace("\r", string.Empty).Split('\n');

            int max = Math.Max(oLines.Length, cLines.Length);

            for (int i = 0; i < max; i++)
            {
                string ol = i < oLines.Length ? oLines[i] : string.Empty;
                string cl = i < cLines.Length ? cLines[i] : string.Empty;

                OriginalTextLines.Items.Add(new TextBlock { Text = ol, Foreground = Brushes.Black });

                CorrectedTextLines.Items.Add(new TextBox
                {
                    Text = cl,
                    BorderThickness = new Thickness(0),
                    Padding = new Thickness(0),
                    AcceptsReturn = false,
                    AcceptsTab = false,
                    Background = ol == cl ? Brushes.Transparent : (Brush)FindResource("HighlightBrush"),
                    Foreground = ol == cl ? Brushes.Black : Brushes.White
                });
            }
        }

        void SyncScrollViewer_ScrollChanged(object s, ScrollChangedEventArgs e)
        {
            if (_syncing) return;
            _syncing = true;
            SyncScrollViewerRight.ScrollToVerticalOffset(SyncScrollViewer.VerticalOffset);
            _syncing = false;
        }

        void SyncScrollViewerRight_ScrollChanged(object s, ScrollChangedEventArgs e)
        {
            if (_syncing) return;
            _syncing = true;
            SyncScrollViewer.ScrollToVerticalOffset(SyncScrollViewerRight.VerticalOffset);
            _syncing = false;
        }

        void AnimateClose(Action after)
        {
            var fade = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(260));
            var slide = new DoubleAnimation(0, 60, TimeSpan.FromMilliseconds(260)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn } };
            var scale = new DoubleAnimation(1, 0.93, TimeSpan.FromMilliseconds(260)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn } };
            fade.Completed += (_, _) => after();

            BeginAnimation(OpacityProperty, fade);
            MainBorderTranslate.BeginAnimation(TranslateTransform.YProperty, slide);
            MainBorderScale.BeginAnimation(ScaleTransform.ScaleXProperty, scale);
            MainBorderScale.BeginAnimation(ScaleTransform.ScaleYProperty, scale);
        }

        void Close_Click(object sender, RoutedEventArgs e) => AnimateClose(() => Application.Current.Shutdown());

        void Back_Click(object sender, RoutedEventArgs e) => AnimateClose(() =>
        {
            new MainMenu().Show();
            Close();
        });
    }
}