using System;
using System.Drawing;
using System.Windows.Forms;

namespace ServidorScreenPanel
{
    /// <summary>
    /// Formulário flutuante para exibir keylogger em tempo real
    /// Posicionado no canto inferior direito da tela
    /// </summary>
    public partial class KeyLoggerForm : Form
    {
        private TextBox? _capturedTextBox;
        private Label? _statusLabel;
        private Label? _pcNameLabel;

        public KeyLoggerForm(string pcName = "Cliente")
        {
            InitializeComponent();
            this.Text = $"🔤 KEYLOGGER - {pcName}";
            this.Width = 400;
            this.Height = 300;
            this.BackColor = Color.FromArgb(45, 45, 48);
            this.ForeColor = Color.White;
            this.ControlBox = true;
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
            // IMPORTANTE: Adicionar TextBox PRIMEIRO (Dock.Fill)
            // TextBox para exibir texto capturado
            _capturedTextBox = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                BackColor = Color.FromArgb(35, 35, 38),  // Cinza escuro (tema escuro)
                ForeColor = Color.Lime,                   // Verde limão
                Font = new Font("Courier New", 10),      // 10pt para boa legibilidade
                BorderStyle = BorderStyle.FixedSingle,
                Padding = new Padding(5)
            };
            this.Controls.Add(_capturedTextBox);

            // Status (Dock.Top - adicionar DEPOIS para ficar por cima)
            _statusLabel = new Label
            {
                Text = "🟢 CAPTURANDO...",
                Dock = DockStyle.Top,
                Height = 25,
                Font = new Font("Arial", 9, FontStyle.Bold),
                BackColor = Color.FromArgb(60, 60, 65),
                ForeColor = Color.Lime,
                TextAlign = ContentAlignment.MiddleCenter,
                Padding = new Padding(5)
            };
            this.Controls.Add(_statusLabel);

            // Nome do PC (Dock.Top - adicionar POR ÚLTIMO para ficar no topo)
            _pcNameLabel = new Label
            {
                Text = "👤 Cliente: ",
                Dock = DockStyle.Top,
                Height = 20,
                Font = new Font("Arial", 8),
                BackColor = Color.FromArgb(50, 50, 55),
                ForeColor = Color.Cyan,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(5)
            };
            this.Controls.Add(_pcNameLabel);
        }

        /// <summary>
        /// Define o nome do PC monitorado
        /// </summary>
        public void SetPcName(string pcName)
        {
            if (this.InvokeRequired)
            {
                this.Invoke(() => SetPcName(pcName));
                return;
            }

            if (_pcNameLabel != null)
            {
                _pcNameLabel.Text = $"👤 Cliente: {pcName}";
            }
        }

        /// <summary>
        /// Adiciona texto capturado ao formulário
        /// </summary>
        public void AppendText(string text)
        {
            var msg1 = $"[KEYLOG-FORM] AppendText chamado com '{text}' (Length={text?.Length ?? 0})";
            Console.WriteLine(msg1);
            ClientManager.Instance.AddLog(msg1);

            if (this.InvokeRequired)
            {
                var msg2 = "[KEYLOG-FORM] InvokeRequired=true, delegando para UI thread";
                Console.WriteLine(msg2);
                ClientManager.Instance.AddLog(msg2);
                this.Invoke(() => AppendText(text));
                return;
            }

            var msg3 = $"[KEYLOG-FORM] Na UI thread, _capturedTextBox={(_capturedTextBox != null ? "OK" : "NULL")}";
            Console.WriteLine(msg3);
            ClientManager.Instance.AddLog(msg3);

            if (_capturedTextBox == null)
            {
                var errorMsg = "[KEYLOG-FORM] ERRO: _capturedTextBox é NULL!";
                Console.WriteLine(errorMsg);
                ClientManager.Instance.AddLog(errorMsg);
                return;
            }

            var msg4 = $"[KEYLOG-FORM] TextBox atual: Text.Length={_capturedTextBox.Text.Length}";
            Console.WriteLine(msg4);
            ClientManager.Instance.AddLog(msg4);

            // Verificar cores e dimensões da TextBox
            var colorMsg = $"[KEYLOG-FORM] Cores da TextBox - BackColor=({_capturedTextBox.BackColor.R},{_capturedTextBox.BackColor.G},{_capturedTextBox.BackColor.B}), ForeColor=({_capturedTextBox.ForeColor.R},{_capturedTextBox.ForeColor.G},{_capturedTextBox.ForeColor.B}), Visible={_capturedTextBox.Visible}, Enabled={_capturedTextBox.Enabled}";
            Console.WriteLine(colorMsg);
            ClientManager.Instance.AddLog(colorMsg);

            var boundsMsg = $"[KEYLOG-FORM] Dimensões da TextBox - X={_capturedTextBox.Location.X}, Y={_capturedTextBox.Location.Y}, Width={_capturedTextBox.Width}, Height={_capturedTextBox.Height}, ClientSize={_capturedTextBox.ClientSize}";
            Console.WriteLine(boundsMsg);
            ClientManager.Instance.AddLog(boundsMsg);

            _capturedTextBox.AppendText(text);

            var msg5 = $"[KEYLOG-FORM] Após AppendText: Text.Length={_capturedTextBox.Text.Length}";
            Console.WriteLine(msg5);
            ClientManager.Instance.AddLog(msg5);

            var msg6 = $"[KEYLOG-FORM] Conteúdo completo: '{_capturedTextBox.Text}'";
            Console.WriteLine(msg6);
            ClientManager.Instance.AddLog(msg6);

            // Auto scroll para baixo
            if (_capturedTextBox != null)
            {
                _capturedTextBox.SelectionStart = _capturedTextBox.Text.Length;
                _capturedTextBox.ScrollToCaret();

                // Forçar repaint visual da TextBox
                _capturedTextBox.Refresh();
                _capturedTextBox.Invalidate();
                _capturedTextBox.Update();

                var msg7 = "[KEYLOG-FORM] Refresh/Invalidate/Update chamados para forçar repaint";
                Console.WriteLine(msg7);
                ClientManager.Instance.AddLog(msg7);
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
    }
}
