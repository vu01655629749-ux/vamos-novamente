using System;
using System.Windows.Forms;
using System.Runtime.InteropServices;

namespace ClienteScreen
{
    /// <summary>
    /// Janela oculta para manter message loop ativo
    /// Necessária para hooks globais do Windows funcionarem em aplicação console
    /// </summary>
    public class HiddenWindow : Form
    {
        public HiddenWindow()
        {
            // Criar janela completamente invisível
            this.Text = "HiddenKeyboardHookWindow";
            this.Width = 0;
            this.Height = 0;
            this.StartPosition = FormStartPosition.Manual;
            this.Location = new System.Drawing.Point(-9999, -9999);
            this.FormBorderStyle = FormBorderStyle.None;
            this.ShowInTaskbar = false;
            this.ControlBox = false;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Opacity = 0;
            
            // Aplicar estilos de janela
            this.CreateParams.Style = unchecked((int)0x80000000);  // WS_POPUP
            this.CreateParams.ExStyle = 0x00000080;  // WS_EX_TOOLWINDOW
        }

        /// <summary>
        /// Processa mensagens de janela
        /// </summary>
        protected override void WndProc(ref Message m)
        {
            try
            {
                base.WndProc(ref m);
            }
            catch { }
        }

        /// <summary>
        /// Torna a janela invisível
        /// </summary>
        protected override void SetVisibleCore(bool value)
        {
            base.SetVisibleCore(false);
        }
    }

    /// <summary>
    /// Gerenciador de message loop para hooks globais
    /// </summary>
    public static class HookWindowManager
    {
        private static HiddenWindow? _hiddenWindow = null;
        private static System.Threading.Thread? _messageLoopThread = null;

        /// <summary>
        /// Inicia o message loop em thread separada
        /// Necessário para hooks globais funcionarem
        /// </summary>
        public static void Start()
        {
            if (_messageLoopThread != null && _messageLoopThread.IsAlive)
                return;

            _messageLoopThread = new System.Threading.Thread(() =>
            {
                try
                {
                    _hiddenWindow = new HiddenWindow();
                    _hiddenWindow.Show();
                    
                    // Log apenas se compilado em Debug
                    #if DEBUG
                    Console.WriteLine("[HIDDEN-WINDOW] Message loop iniciado para hooks globais");
                    #endif
                    
                    Application.Run(_hiddenWindow);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[HIDDEN-WINDOW] ERRO ao iniciar message loop: {ex.Message}");
                }
            })
            {
                IsBackground = true,
                Name = "HookMessageLoopThread"
            };

            _messageLoopThread.Start();
            
            // Aguardar um pouco para a janela ser criada
            System.Threading.Thread.Sleep(100);
        }

        /// <summary>
        /// Para o message loop e fecha a janela
        /// </summary>
        public static void Stop()
        {
            try
            {
                if (_hiddenWindow != null && !_hiddenWindow.IsDisposed)
                {
                    _hiddenWindow.Invoke(new Action(() =>
                    {
                        _hiddenWindow.Close();
                        _hiddenWindow.Dispose();
                    }));
                    _hiddenWindow = null;
                }
            }
            catch { }
        }
    }
}
