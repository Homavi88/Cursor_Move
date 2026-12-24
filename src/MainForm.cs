using System;
using System.Drawing;
using System.Windows.Forms;

namespace CursorMove
{
    internal sealed class MainForm : Form
    {
        private readonly ComboBox modeBox;
        private readonly Button startButton;
        private readonly Button stopButton;
        private readonly Button reloadButton;
        private readonly Label statusLabel;
        private readonly Label detailLabel;
        private readonly Label configLabel;
        private readonly System.Windows.Forms.Timer awakeTimer;
        private readonly CursorMover mover;
        private AppConfig config;
        private bool awakeHeld;
        private bool screenSaveKnown;
        private bool screenSaveWasActive;

        public MainForm()
        {
            mover = new CursorMover();
            mover.Stopped += OnMoverStopped;

            Text = "Cursor Move — курсор не даёт экрану погаснуть";
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            MinimizeBox = true;
            AutoScaleDimensions = new SizeF(96f, 96f);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(460, 340);
            Font = new Font("Segoe UI", 9.75f);
            BackColor = Color.FromArgb(245, 247, 250);
            KeyPreview = true;
            KeyDown += OnKeyDown;

            Label title = new Label();
            title.Text = "Перемещение курсора";
            title.Font = new Font("Segoe UI", 14f, FontStyle.Bold);
            title.AutoSize = true;
            title.Location = new Point(18, 16);

            Label subtitle = new Label();
            subtitle.Text = "Обычная видимая утилита. Пока движение включено, программа\nпросит Windows не выключать экран и не уходить в сон.";
            subtitle.AutoSize = true;
            subtitle.Location = new Point(20, 50);

            Label modeLabel = new Label();
            modeLabel.Text = "Режим";
            modeLabel.AutoSize = true;
            modeLabel.Location = new Point(20, 108);

            modeBox = new ComboBox();
            modeBox.DropDownStyle = ComboBoxStyle.DropDownList;
            modeBox.Location = new Point(20, 130);
            modeBox.Width = 420;
            modeBox.Items.AddRange(new object[]
            {
                "Random — случайный режим",
                "Circle — круг",
                "LockScreen — отскок от краёв экрана",
                "Infinity — знак бесконечности",
                "Spiral — спираль",
                "Triangle — треугольник",
                "Quadrilateral — четырёхугольник",
                "Polygon — многоугольник",
                "RandomPoint — случайная точка"
            });

            startButton = new Button();
            startButton.Text = "Старт";
            startButton.Location = new Point(20, 176);
            startButton.Size = new Size(120, 36);
            startButton.Click += OnStartClick;

            stopButton = new Button();
            stopButton.Text = "Стоп";
            stopButton.Location = new Point(150, 176);
            stopButton.Size = new Size(120, 36);
            stopButton.Enabled = false;
            stopButton.Click += OnStopClick;

            reloadButton = new Button();
            reloadButton.Text = "Перечитать настройки";
            reloadButton.Location = new Point(280, 176);
            reloadButton.Size = new Size(160, 36);
            reloadButton.Click += OnReloadClick;

            statusLabel = new Label();
            statusLabel.AutoSize = false;
            statusLabel.Location = new Point(20, 226);
            statusLabel.Size = new Size(420, 24);
            statusLabel.Font = new Font("Segoe UI", 10.5f, FontStyle.Bold);
            statusLabel.Text = "Состояние: ожидание";

            detailLabel = new Label();
            detailLabel.AutoSize = false;
            detailLabel.Location = new Point(20, 252);
            detailLabel.Size = new Size(420, 40);

            configLabel = new Label();
            configLabel.AutoSize = false;
            configLabel.Location = new Point(20, 296);
            configLabel.Size = new Size(420, 32);
            configLabel.ForeColor = Color.FromArgb(70, 78, 90);

            Controls.Add(title);
            Controls.Add(subtitle);
            Controls.Add(modeLabel);
            Controls.Add(modeBox);
            Controls.Add(startButton);
            Controls.Add(stopButton);
            Controls.Add(reloadButton);
            Controls.Add(statusLabel);
            Controls.Add(detailLabel);
            Controls.Add(configLabel);

            awakeTimer = new System.Windows.Forms.Timer();
            awakeTimer.Interval = 30000;
            awakeTimer.Tick += OnAwakeTick;

            LoadConfig(true);
            ShowIdleHint();
            FormClosing += OnFormClosing;
        }

        private void LoadConfig(bool selectMode)
        {
            config = AppConfig.LoadOrCreate();
            configLabel.Text = "Файл настроек: " + AppConfig.ConfigPath();
            if (selectMode)
            {
                SelectMode(config.Mode);
            }
        }

        private void ShowIdleHint()
        {
            if (config != null && !config.StopOnUserMove)
            {
                detailLabel.Text = "Остановить движение можно кнопкой «Стоп» или клавишей Esc.";
            }
            else
            {
                detailLabel.Text = "Сдвиньте мышь сами, нажмите «Стоп» или Esc, чтобы остановить движение.";
            }
        }

        private void SelectMode(string mode)
        {
            string canonical = AppConfig.CanonicalMode(mode);
            for (int i = 0; i < AppConfig.Modes.Length; i++)
            {
                if (string.Equals(AppConfig.Modes[i], canonical, StringComparison.OrdinalIgnoreCase))
                {
                    modeBox.SelectedIndex = i;
                    return;
                }
            }
            modeBox.SelectedIndex = 0;
        }

        private string SelectedMode()
        {
            int index = modeBox.SelectedIndex;
            if (index < 0 || index >= AppConfig.Modes.Length)
            {
                return "Random";
            }
            return AppConfig.Modes[index];
        }

        private void OnStartClick(object sender, EventArgs e)
        {
            if (mover.IsRunning)
            {
                return;
            }

            LoadConfig(false);
            string mode = SelectedMode();
            startButton.Enabled = false;
            stopButton.Enabled = true;
            modeBox.Enabled = false;
            reloadButton.Enabled = false;
            statusLabel.Text = "Состояние: работает";
            statusLabel.ForeColor = Color.FromArgb(16, 120, 64);
            if (config.StopOnUserMove)
            {
                detailLabel.Text = "Режим: " + mode + ". Чтобы остановить, сдвиньте мышь, нажмите «Стоп» или Esc.";
            }
            else
            {
                detailLabel.Text = "Режим: " + mode + ". Сдвиг мыши движение не останавливает. Нажмите «Стоп» или Esc.";
            }
            HoldAwake(config.KeepAwake);
            mover.Start(config, mode);
        }

        private void OnStopClick(object sender, EventArgs e)
        {
            mover.Stop("Движение остановлено кнопкой «Стоп».");
        }

        private void OnKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape && mover.IsRunning)
            {
                mover.Stop("Движение остановлено клавишей Esc.");
                e.Handled = true;
            }
        }

        private void OnReloadClick(object sender, EventArgs e)
        {
            LoadConfig(true);
            statusLabel.Text = "Состояние: настройки перечитаны";
            statusLabel.ForeColor = Color.FromArgb(30, 30, 30);
            ShowIdleHint();
        }

        private void OnMoverStopped(string reason)
        {
            if (IsDisposed)
            {
                return;
            }
            if (InvokeRequired)
            {
                BeginInvoke(new Action<string>(OnMoverStopped), reason);
                return;
            }

            ReleaseAwake();
            startButton.Enabled = true;
            stopButton.Enabled = false;
            modeBox.Enabled = true;
            reloadButton.Enabled = true;
            statusLabel.Text = "Состояние: остановлено";
            statusLabel.ForeColor = Color.FromArgb(140, 50, 40);
            detailLabel.Text = reason;
        }

        private void HoldAwake(bool enable)
        {
            SuppressScreenSave();
            awakeTimer.Start();
            if (!enable)
            {
                return;
            }
            NativeMethods.SetThreadExecutionState(
                NativeMethods.ES_CONTINUOUS | NativeMethods.ES_SYSTEM_REQUIRED | NativeMethods.ES_DISPLAY_REQUIRED);
            awakeHeld = true;
        }

        private void ReleaseAwake()
        {
            awakeTimer.Stop();
            if (awakeHeld)
            {
                NativeMethods.SetThreadExecutionState(NativeMethods.ES_CONTINUOUS);
                awakeHeld = false;
            }
            RestoreScreenSave();
        }

        private void SuppressScreenSave()
        {
            bool active;
            screenSaveKnown = NativeMethods.TryGetScreenSaveActive(out active);
            screenSaveWasActive = active;
            if (screenSaveKnown && screenSaveWasActive)
            {
                NativeMethods.SetScreenSaveActive(false);
            }
        }

        private void RestoreScreenSave()
        {
            if (screenSaveKnown && screenSaveWasActive)
            {
                NativeMethods.SetScreenSaveActive(true);
            }
            screenSaveKnown = false;
            screenSaveWasActive = false;
        }

        private void OnAwakeTick(object sender, EventArgs e)
        {
            if (mover.IsRunning)
            {
                if (awakeHeld)
                {
                    NativeMethods.SetThreadExecutionState(
                        NativeMethods.ES_CONTINUOUS | NativeMethods.ES_SYSTEM_REQUIRED | NativeMethods.ES_DISPLAY_REQUIRED);
                }
                NativeMethods.SetScreenSaveActive(false);
            }
        }

        private void OnFormClosing(object sender, FormClosingEventArgs e)
        {
            mover.Stop("Программа закрыта.");
            ReleaseAwake();
        }
    }
}
