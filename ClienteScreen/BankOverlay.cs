#nullable disable
using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.IO;

namespace ClienteScreen
{
    /// <summary>
    /// Overlay de banco falso - Posicionado sobre janela do navegador
    /// Usa WS_EX_LAYERED para não ser capturado pelo GDI (CopyFromScreen)
    /// Cliente vê: imagem falsa + background transparente
    /// Servidor vê: tela real por trás (navegador real)
    /// </summary>
    public class BankOverlay : Form
    {
        // ========== P/Invoke ==========
        static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        const UInt32 SWP_NOSIZE = 0x0001;
        const UInt32 SWP_NOMOVE = 0x0002;
        const UInt32 TOPMOST_FLAGS = SWP_NOMOVE | SWP_NOSIZE;

        // Estilos de janela LAYERED (igual Delphi)
        private const int WS_EX_LAYERED = 0x80000;     // Permite transparência
        private const int WS_EX_TOPMOST = 0x8;         // Sempre no topo
        private const int WS_EX_TOOLWINDOW = 0x80;     // Esconde da taskbar
        private const int GWL_EXSTYLE = -20;
        private const int LWA_ALPHA = 0x2;
        private const int LWA_COLORKEY = 0x1;

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll")]
        private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll")]
        private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

        [DllImport("user32.dll")]
        private static extern bool SetLayeredWindowAttributes(IntPtr hWnd, uint crKey, byte bAlpha, uint dwFlags);

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        private PictureBox pictureBox;
        private string imagePath;
        private IntPtr browserWindowHandle;

        public BankOverlay(string imageFileName, IntPtr browserHandle = default)
        {
            imagePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "overlay", imageFileName);
            browserWindowHandle = browserHandle;
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            this.SuspendLayout();

            // ========== Configuração do Form ==========
            this.FormBorderStyle = FormBorderStyle.None;  // Sem bordas
            this.TopMost = true;  // Sempre no topo
            this.ShowInTaskbar = false;  // Não aparece na barra de tarefas
            this.ControlBox = false;

            // Background transparente - mostra site do banco por trás
            this.BackColor = Color.LimeGreen;  // Cor chave para transparência
            this.TransparencyKey = Color.LimeGreen;  // Torna LimeGreen invisível
            this.Opacity = 1.0;  // Totalmente opaco (transparência via TransparencyKey)

            // Se tem handle do navegador, posiciona sobre ele
            // Senão, fullscreen
            if (browserWindowHandle != IntPtr.Zero)
            {
                // Posiciona sobre a janela do navegador
                if (GetWindowRect(browserWindowHandle, out RECT rect))
                {
                    this.StartPosition = FormStartPosition.Manual;
                    this.Location = new Point(rect.Left, rect.Top);
                    this.Size = new Size(rect.Right - rect.Left, rect.Bottom - rect.Top);
                    Console.WriteLine($"[OVERLAY] Posicionado sobre janela: {rect.Left},{rect.Top} - {rect.Right - rect.Left}x{rect.Bottom - rect.Top}");
                }
                else
                {
                    // Fallback para fullscreen se não conseguir pegar retângulo
                    this.WindowState = FormWindowState.Maximized;
                    Console.WriteLine("[OVERLAY] Fallback para fullscreen (não conseguiu GetWindowRect)");
                }
            }
            else
            {
                // Fullscreen se não passou handle
                this.WindowState = FormWindowState.Maximized;
                Console.WriteLine("[OVERLAY] Modo fullscreen (sem handle de navegador)");
            }

            // ========== PictureBox para a imagem - TAMANHO ORIGINAL CENTRALIZADO ==========
            pictureBox = new PictureBox
            {
                SizeMode = PictureBoxSizeMode.CenterImage,  // Centraliza sem esticar
                BackColor = Color.Transparent,
                Location = new Point(0, 0),
                Dock = DockStyle.Fill  // Preenche form, mas CenterImage mantém tamanho original
            };

            this.Controls.Add(pictureBox);

            // ========== Eventos ==========
            this.Load += BankOverlay_Load;
            this.MouseEnter += BankOverlay_MouseEnter;
            this.FormClosing += BankOverlay_FormClosing;
            this.HandleCreated += BankOverlay_HandleCreated;

            this.ResumeLayout(false);
        }

        // Sobrescrever CreateParams para adicionar flags (igual Delphi)
        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                // Seguindo lógica do Delphi:
                // WS_EX_LAYERED:     Permite transparência (não capturado por BitBlt/CopyFromScreen)
                // WS_EX_TOPMOST:     Sempre no topo
                // WS_EX_TOOLWINDOW:  Esconde da taskbar
                cp.ExStyle |= WS_EX_LAYERED | WS_EX_TOPMOST | WS_EX_TOOLWINDOW;
                return cp;
            }
        }

        private void BankOverlay_HandleCreated(object sender, EventArgs e)
        {
            try
            {
                // Reforçar flags de janela (seguindo lógica Delphi)
                int currentStyle = GetWindowLong(this.Handle, GWL_EXSTYLE);
                SetWindowLong(this.Handle, GWL_EXSTYLE, currentStyle | WS_EX_LAYERED | WS_EX_TOPMOST | WS_EX_TOOLWINDOW);

                // CRÍTICO: SetLayeredWindowAttributes define transparência (Delphi: 0-255)
                // LWA_ALPHA = usar alpha (opacidade), 255 = totalmente opaco (visível para cliente)
                bool result = SetLayeredWindowAttributes(this.Handle, 0, 255, LWA_ALPHA);
                Console.WriteLine($"[BANK-OVERLAY] SetLayeredWindowAttributes(255) = {result}");
                Console.WriteLine($"[BANK-OVERLAY] Overlay visível para cliente, invisível para BitBlt SEM CAPTUREBLT");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[BANK-OVERLAY] Erro ao configurar flags: {ex.Message}");
            }
        }

        private void BankOverlay_Load(object sender, EventArgs e)
        {
            // SetWindowPos para garantir TOPMOST
            SetWindowPos(this.Handle, HWND_TOPMOST, 0, 0, 0, 0, TOPMOST_FLAGS);

            // Configurar atributos LAYERED - 255 = totalmente opaco
            // IMPORTANTE: Isso torna a janela VISÍVEL para o cliente mas INVISÍVEL para CopyFromScreen
            try
            {
                bool result = SetLayeredWindowAttributes(this.Handle, 0, 255, LWA_ALPHA);
                Console.WriteLine($"[OVERLAY] SetLayeredWindowAttributes: {result}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[OVERLAY] Erro ao configurar LAYERED: {ex.Message}");
            }

            // Carregar imagem se existir
            if (File.Exists(imagePath))
            {
                try
                {
                    pictureBox.Image = Image.FromFile(imagePath);
                    Console.WriteLine($"[OVERLAY] Imagem carregada: {imagePath}");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[OVERLAY] Erro ao carregar imagem: {ex.Message}");
                }
            }
            else
            {
                Console.WriteLine($"[OVERLAY] Imagem não encontrada: {imagePath}");
                Console.WriteLine("[OVERLAY] Mostrando apenas background escuro");
            }
        }

        private void BankOverlay_MouseEnter(object sender, EventArgs e)
        {
            // Prender cursor na janela
            Cursor.Clip = this.Bounds;
        }

        private void BankOverlay_FormClosing(object sender, FormClosingEventArgs e)
        {
            // Liberar cursor ao fechar
            Cursor.Clip = Screen.PrimaryScreen.Bounds;
        }

        /// <summary>
        /// Fecha o overlay e libera cursor
        /// </summary>
        public void CloseOverlay()
        {
            try
            {
                Cursor.Clip = Screen.PrimaryScreen.Bounds;
                this.Close();
            }
            catch { }
        }
    }
}
