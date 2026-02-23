using System;
using System.ComponentModel;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace HollowsongGRAPHICS
{
    public partial class StartScreen : Window
    {
        private readonly MediaPlayer player = new MediaPlayer();
        private bool isFadingOut = false;

        private System.Windows.Controls.Button StartButton;
        private System.Windows.Controls.Button QuitButton;

        public StartScreen()
        {
            InitializeComponent();

            // Initialize StartButton and QuitButton from XAML
            StartButton = (System.Windows.Controls.Button)FindName("StartButton");
            QuitButton = (System.Windows.Controls.Button)FindName("QuitButton");

            Loaded += StartScreen_Loaded;
            Closing += StartScreen_Closing;

            // Safe wiring in case XAML changes
            if (StartButton != null)
                StartButton.Click += StartButton_Click;

            if (QuitButton != null)
                QuitButton.Click += QuitButton_Click;
        }

        private void StartScreen_Loaded(object sender, RoutedEventArgs e)
        {
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            SizeToContent = SizeToContent.Manual;
            WindowStartupLocation = WindowStartupLocation.Manual;

            Left = SystemParameters.VirtualScreenLeft;
            Top = SystemParameters.VirtualScreenTop;

            WindowState = WindowState.Maximized;

            StartButton?.Focus();
            Keyboard.Focus(this);
            PlayMenuMusic();
        }

        private void PlayMenuMusic()
        {
            try
            {
                var audioPath = System.IO.Path.Combine(
                    AppDomain.CurrentDomain.BaseDirectory,
                    "Assets",
                    "audio",
                    "ES_Stain of Age - Goni.wav");

                player.Open(new Uri(audioPath, UriKind.Absolute));
                player.Volume = 0.35;

                player.MediaEnded -= LoopMusic;
                player.MediaEnded += LoopMusic;
                player.Play();
            }
            catch
            {
                // Prevent crash if audio missing
            }
        }

        private void LoopMusic(object sender, EventArgs e)
        {
            player.Position = TimeSpan.Zero;
            player.Play();
        }

        private async void StartButton_Click(object sender, RoutedEventArgs e)
        {
            if (isFadingOut) return;
            isFadingOut = true;

            await FadeOutAudio();

            var mainWindow = new MainWindow();
            mainWindow.Show();

            Close();
        }

        private async void QuitButton_Click(object sender, RoutedEventArgs e)
        {
            if (isFadingOut) return;
            isFadingOut = true;

            await FadeOutAudio();
            Application.Current.Shutdown();
        }

        private async Task FadeOutAudio()
        {
            double volume = player.Volume;

            while (volume > 0)
            {
                volume -= 0.05;
                if (volume < 0) volume = 0;

                player.Volume = volume;
                await Task.Delay(40);
            }
        }

        protected override void OnPreviewKeyDown(KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                QuitButton_Click(null, null);
                e.Handled = true;
            }

            base.OnPreviewKeyDown(e);
        }

        private void StartScreen_Closing(object sender, CancelEventArgs e)
        {
            try
            {
                player.Stop();
                player.Close();
            }
            catch { }
        }
    }
}