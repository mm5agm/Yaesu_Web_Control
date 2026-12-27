using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using RadioWebControl.Core.Services.TxSafety;

namespace Yaesu_Web_Control.Services
{
    /// <summary>
    /// The red window shown when another copy of YWC or IWC is running. It says
    /// the radio is in danger and asks which copy to run. Enter, Escape and the X
    /// all keep the one that is running.
    /// </summary>
    public sealed class OneCopyWindow : IOneCopyPrompt
    {
        private static readonly Color Danger = Color.FromArgb(0xA4, 0x00, 0x0F);

        public bool AskToClose(OneCopyQuestion q) => Show(q.Heading, q.Text, q.KeepButton, q.CloseButton) == 1;

        public void Tell(string heading, string text) => Show(heading, text, "OK");

        public void Open(CopyInfo running)
        {
            if (running.Url.Length == 0) return;
            // Only this app knows its own page names; the other opens at its start page.
            var url = running.App == AppFolder.AppName ? LaunchPage.At(running.Url) : running.Url.TrimEnd('/') + "/start";
            try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); } catch { /* no browser */ }
        }

        /// <summary>Which button was pressed; the first when the window was just closed.</summary>
        private static int Show(string heading, string text, params string[] buttons)
        {
            int pressed = 0;
            // Windows Forms needs a single-threaded apartment, which the main thread isn't.
            var ui = new Thread(() =>
            {
                using var window = Build(heading, text, buttons, i => pressed = i);
                Application.Run(window);
            });
            ui.SetApartmentState(ApartmentState.STA);
            ui.Start();
            ui.Join();
            return pressed;
        }

        internal static Form Build(string heading, string text, string[] buttons, Action<int> press)
        {
            const int width = 640;
            var window = new Form
            {
                Text = AppFolder.AppName,
                BackColor = Danger,
                ForeColor = Color.White,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                StartPosition = FormStartPosition.CenterScreen,
                TopMost = true,
                AutoScaleDimensions = new SizeF(96, 96),
                AutoScaleMode = AutoScaleMode.Dpi,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(24),
                AccessibleRole = AccessibleRole.Alert,
            };
            var rows = new TableLayoutPanel
            {
                ColumnCount = 1,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Location = new Point(24, 24),
            };
            rows.Controls.Add(new Label
            {
                Text = heading, UseMnemonic = false, AutoSize = true, MaximumSize = new Size(width, 0),
                Font = new Font("Segoe UI", 20, FontStyle.Bold), Margin = new Padding(0, 0, 0, 14),
            });
            rows.Controls.Add(new Label
            {
                Text = text, UseMnemonic = false, AutoSize = true, MaximumSize = new Size(width, 0),
                Font = new Font("Segoe UI", 12), Margin = new Padding(0, 0, 0, 18),
            });
            for (int i = 0; i < buttons.Length; i++)
            {
                int index = i;
                var button = new Button
                {
                    Text = buttons[i],
                    UseMnemonic = false,
                    AutoSize = true,
                    MinimumSize = new Size(width, 48),
                    Font = new Font("Segoe UI", 12, FontStyle.Bold),
                    BackColor = i == 0 ? Color.White : Danger,
                    ForeColor = i == 0 ? Danger : Color.White,
                    FlatStyle = FlatStyle.Flat,
                    Margin = new Padding(0, 0, 0, 10),
                };
                button.FlatAppearance.BorderColor = Color.White;
                button.FlatAppearance.BorderSize = 2;
                button.Click += (_, _) => { press(index); window.Close(); };
                rows.Controls.Add(button);
                if (i == 0) { window.AcceptButton = button; window.CancelButton = button; }
            }
            window.Controls.Add(rows);
            window.Shown += (_, _) => window.Activate();
            return window;
        }
    }
}
