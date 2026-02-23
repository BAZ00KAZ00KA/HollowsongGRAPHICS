using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;

namespace HollowsongGRAPHICS
{
    public partial class MainWindow : Window
    {
        private GameEngine game;
        private CancellationTokenSource outputTokenSource;

        public MainWindow()
        {
            InitializeComponent();
            game = new GameEngine();
            Loaded += MainWindow_Loaded;
            CommandInputTextBox.Focus();
        }

        private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            await DisplayOutputAsync(game.GetRoomDescription());
        }

        private async void CommandInputTextBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Enter)
                return;

            e.Handled = true;

            string input = CommandInputTextBox.Text;
            if (string.IsNullOrWhiteSpace(input))
                return;

            CommandInputTextBox.Clear();

            var result = game.ProcessCommandForUi(input);

            if (!string.IsNullOrWhiteSpace(result.OutputText))
                await DisplayOutputAsync(result.OutputText);

            if (!string.IsNullOrWhiteSpace(result.ActionText))
            {
                ActionConsoleTextBox.Text = ActionConsoleTextBox.Text.TrimEnd()
                    + Environment.NewLine
                    + result.ActionText
                    + Environment.NewLine;

                ActionConsoleTextBox.CaretIndex = ActionConsoleTextBox.Text.Length;
                ActionConsoleTextBox.ScrollToEnd();
            }
        }

        private void ActionConsoleTextBox_KeyDown(object sender, KeyEventArgs e)
        {
            e.Handled = true;
            CommandInputTextBox.Focus();
        }

        private async Task DisplayOutputAsync(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return;

            outputTokenSource?.Cancel();
            outputTokenSource = new CancellationTokenSource();
            var token = outputTokenSource.Token;

            OutputTextBox.Clear();
            OutputTextBox.AppendText(Environment.NewLine);
            OutputTextBox.ScrollToEnd();

            try
            {
                foreach (char ch in text)
                {
                    token.ThrowIfCancellationRequested();
                    OutputTextBox.AppendText(ch.ToString());

                    if (ch == '\n')
                        OutputTextBox.ScrollToEnd();

                    int delay = ch == '\n' ? 40 : 8;
                    await Task.Delay(delay, token).ConfigureAwait(true);
                }

                OutputTextBox.ScrollToEnd();
            }
            catch (TaskCanceledException)
            {
            }
        }

        private void PhysicalAttackButton_Click(object sender, RoutedEventArgs e)
        {
            string attacksText = game.GetPhysicalAttacksForUi();
            if (string.IsNullOrWhiteSpace(attacksText))
                return;

            ActionConsoleTextBox.Text = ActionConsoleTextBox.Text.TrimEnd()
                + Environment.NewLine
                + attacksText
                + Environment.NewLine;

            ActionConsoleTextBox.CaretIndex = ActionConsoleTextBox.Text.Length;
            ActionConsoleTextBox.ScrollToEnd();
        }
    }
}
