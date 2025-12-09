using System;
using System.Drawing;
using System.Windows.Forms;

namespace ClienteScreen
{
    /// <summary>
    /// Formulário flutuante para exibir keylogger em tempo real
    /// Posicionado no canto inferior direito da tela
    /// </summary>
    public partial class KeyLoggerForm : Form
    {
        private TextBox? _capturedTextBox;
        private Label? _statusLabel;

        public KeyLoggerForm()
        {
            InitializeComponent();
            this.Text = "🔤 KEYLOGGER ATIVO";
            this.Width = 350;
            this.Height = 250;
            this.BackColor = Color.FromArgb(45, 45, 48);
            this.ForeColor = Color.White;
            this.ControlBox = false;
            this.ShowInTaskbar = false;
            this.TopMost = true;
            this.FormBorderStyle = FormBorderStyle.FixedToolWindow;

            // Posicionar no canto inferior direito
            var screen = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1024, 768);
            this.Location = new Point(
                screen.Right - this.Width - 20,
                screen.Bottom - this.Height - 20
            );

            CreateUI();
        }

        private void CreateUI()
        {
            // Status
            _statusLabel = new Label
            {
                Text = "🟢 CAPTURANDO...",
                Dock = DockStyle.Top,
                Height = 30,
                Font = new Font("Arial", 9, FontStyle.Bold),
                BackColor = Color.FromArgb(60, 60, 65),
                ForeColor = Color.Lime,
                TextAlign = ContentAlignment.MiddleCenter,
                Padding = new Padding(5)
            };
            this.Controls.Add(_statusLabel);

            // TextBox para exibir texto capturado
            _capturedTextBox = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                BackColor = Color.FromArgb(35, 35, 38),
                ForeColor = Color.Lime,
                Font = new Font("Courier New", 9),
                BorderStyle = BorderStyle.FixedSingle,
                Padding = new Padding(5)
            };
            this.Controls.Add(_capturedTextBox);
        }

        /// <summary>
        /// Adiciona texto capturado ao formulário
        /// </summary>
        public void AppendText(string text)
        {
            if (this.InvokeRequired)
            {
                this.Invoke(() => AppendText(text));
                return;
            }

            _capturedTextBox?.AppendText(text);

            // Auto scroll para baixo
            if (_capturedTextBox != null)
            {
                _capturedTextBox.SelectionStart = _capturedTextBox.Text.Length;
                _capturedTextBox.ScrollToCaret();
            }
        }

        /// <summary>
        /// Limpa o texto capturado
        /// </summary>
        public void ClearText()
        {
            if (this.InvokeRequired)
            {
                this.Invoke(() => ClearText());
                return;
            }

            _capturedTextBox?.Clear();
        }

        /// <summary>
        /// Obtém todo o texto capturado
        /// </summary>
        public string GetCapturedText()
        {
            if (this.InvokeRequired)
            {
                var result = this.Invoke(new Func<string>(() => GetCapturedText()));
                return (string?)result ?? "";
            }

            return _capturedTextBox?.Text ?? "";
        }

        /// <summary>
        /// Atualiza status visual
        /// </summary>
        public void SetStatus(string status, Color? color = null)
        {
            if (this.InvokeRequired)
            {
                this.Invoke(() => SetStatus(status, color));
                return;
            }

            if (_statusLabel != null)
            {
                _statusLabel.Text = status;
                if (color.HasValue)
                    _statusLabel.ForeColor = color.Value;
            }
        }

        private void InitializeComponent()
        {
            this.SuspendLayout();
            this.ResumeLayout(false);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            // Impedir fechamento pelo usuário, apenas pelo código
            if (e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                this.Hide();
            }
            else
            {
                base.OnFormClosing(e);
            }
        }
    }
}
