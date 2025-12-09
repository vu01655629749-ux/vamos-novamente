#nullable disable
using System;
using System.Runtime.InteropServices;
using Hook;

namespace ClienteScreen
{
    /// <summary>
    /// Envia comandos de mouse/teclado diretamente para uma janela específica
    /// Usado quando overlay está sobre a janela para passar cliques através
    /// </summary>
    public class WindowInputSender
    {
        // Mensagens do Windows
        private const int WM_MOUSEMOVE = 0x0200;
        private const int WM_LBUTTONDOWN = 0x0201;
        private const int WM_LBUTTONUP = 0x0202;
        private const int WM_RBUTTONDOWN = 0x0204;
        private const int WM_RBUTTONUP = 0x0205;
        private const int WM_KEYDOWN = 0x0100;
        private const int WM_KEYUP = 0x0101;
        private const int WM_CHAR = 0x0102;

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int Msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool PostMessage(IntPtr hWnd, int Msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern IntPtr SetFocus(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern IntPtr SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool AttachThreadInput(uint idAttach, uint idAttachTo, bool fAttach);

        [DllImport("kernel32.dll")]
        private static extern uint GetCurrentThreadId();

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll")]
        private static extern bool ScreenToClient(IntPtr hWnd, ref POINT lpPoint);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT
        {
            public int X;
            public int Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        private static IntPtr MakeLParam(int x, int y)
        {
            return (IntPtr)((y << 16) | (x & 0xFFFF));
        }

        /// <summary>
        /// Move mouse para coordenadas na janela
        /// </summary>
        public static bool MoveMouseInWindow(IntPtr windowHandle, int screenX, int screenY)
        {
            if (windowHandle == IntPtr.Zero)
                return false;

            try
            {
                // Converter coordenadas de tela para coordenadas da janela
                POINT pt = new POINT { X = screenX, Y = screenY };
                if (!ScreenToClient(windowHandle, ref pt))
                {
                    Console.WriteLine($"[WINDOW-INPUT] ScreenToClient falhou");
                    return false;
                }

                // Enviar WM_MOUSEMOVE
                IntPtr lParam = MakeLParam(pt.X, pt.Y);
                PostMessage(windowHandle, WM_MOUSEMOVE, IntPtr.Zero, lParam);
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[WINDOW-INPUT] Erro em MoveMouseInWindow: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Clique esquerdo em coordenadas da janela
        /// </summary>
        public static bool LeftClickInWindow(IntPtr windowHandle, int screenX, int screenY)
        {
            if (windowHandle == IntPtr.Zero)
                return false;

            try
            {
                // Converter para coordenadas da janela
                POINT pt = new POINT { X = screenX, Y = screenY };
                if (!ScreenToClient(windowHandle, ref pt))
                    return false;

                IntPtr lParam = MakeLParam(pt.X, pt.Y);

                // Enviar sequência: DOWN → UP
                PostMessage(windowHandle, WM_LBUTTONDOWN, (IntPtr)0x0001, lParam); // MK_LBUTTON = 0x0001
                System.Threading.Thread.Sleep(10); // Pequeno delay
                PostMessage(windowHandle, WM_LBUTTONUP, IntPtr.Zero, lParam);

                Console.WriteLine($"[WINDOW-INPUT] Clique esquerdo em janela: tela({screenX},{screenY}) → cliente({pt.X},{pt.Y})");
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[WINDOW-INPUT] Erro em LeftClickInWindow: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Clique direito em coordenadas da janela
        /// </summary>
        public static bool RightClickInWindow(IntPtr windowHandle, int screenX, int screenY)
        {
            if (windowHandle == IntPtr.Zero)
                return false;

            try
            {
                // Converter para coordenadas da janela
                POINT pt = new POINT { X = screenX, Y = screenY };
                if (!ScreenToClient(windowHandle, ref pt))
                    return false;

                IntPtr lParam = MakeLParam(pt.X, pt.Y);

                // Enviar sequência: DOWN → UP
                PostMessage(windowHandle, WM_RBUTTONDOWN, (IntPtr)0x0002, lParam); // MK_RBUTTON = 0x0002
                System.Threading.Thread.Sleep(10);
                PostMessage(windowHandle, WM_RBUTTONUP, IntPtr.Zero, lParam);

                Console.WriteLine($"[WINDOW-INPUT] Clique direito em janela: tela({screenX},{screenY}) → cliente({pt.X},{pt.Y})");
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[WINDOW-INPUT] Erro em RightClickInWindow: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Envia texto para janela (dando foco primeiro)
        /// </summary>
        public static bool SendTextToWindow(IntPtr windowHandle, string text)
        {
            if (windowHandle == IntPtr.Zero || string.IsNullOrEmpty(text))
                return false;

            try
            {
                // CRÍTICO: Dar foco na janela primeiro
                ForceFocus(windowHandle);
                System.Threading.Thread.Sleep(5); // Reduzido de 30ms para 5ms - mínimo para Windows processar foco

                // Enviar caractere por caractere diretamente via WM_CHAR (mais confiável)
                foreach (char c in text)
                {
                    // Usar PostMessage com WM_CHAR para enviar o caractere Unicode
                    IntPtr charCode = (IntPtr)(uint)c;
                    PostMessage(windowHandle, WM_CHAR, charCode, IntPtr.Zero);
                    // Removido Sleep(5) - agora sem delay entre caracteres
                }

                Console.WriteLine($"[WINDOW-INPUT] Texto enviado via WM_CHAR (com foco): {text.Length} caracteres");
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[WINDOW-INPUT] Erro em SendTextToWindow: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Força foco em uma janela
        /// </summary>
        private static void ForceFocus(IntPtr windowHandle)
        {
            try
            {
                // Obter thread da janela alvo
                uint targetThreadId = GetWindowThreadProcessId(windowHandle, out _);
                uint currentThreadId = GetCurrentThreadId();

                bool threadsAttached = false;
                
                // Anexar input threads APENAS se forem diferentes
                if (targetThreadId != currentThreadId)
                {
                    threadsAttached = AttachThreadInput(currentThreadId, targetThreadId, true);
                    if (!threadsAttached)
                    {
                        Console.WriteLine($"[WINDOW-INPUT] Aviso: AttachThreadInput falhou");
                    }
                }

                // Trazer para frente e dar foco (sem delays intermediários)
                SetForegroundWindow(windowHandle);
                SetFocus(windowHandle);

                // Desanexar apenas se foi anexado
                if (threadsAttached && targetThreadId != currentThreadId)
                {
                    System.Threading.Thread.Sleep(10); // Reduzido de 100ms para 10ms
                    AttachThreadInput(currentThreadId, targetThreadId, false);
                }
                
                Console.WriteLine($"[WINDOW-INPUT] Foco forçado na janela {windowHandle}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[WINDOW-INPUT] Erro ao forçar foco: {ex.Message}");
            }
        }

        /// <summary>
        /// Envia tecla para janela (otimizado - sem delay)
        /// </summary>
        public static bool SendKeyToWindow(IntPtr windowHandle, int virtualKeyCode)
        {
            if (windowHandle == IntPtr.Zero)
                return false;

            try
            {
                // PostMessage não bloqueia - envia e retorna imediatamente
                PostMessage(windowHandle, WM_KEYDOWN, (IntPtr)virtualKeyCode, IntPtr.Zero);
                // Sem delay - Windows processa automaticamente
                PostMessage(windowHandle, WM_KEYUP, (IntPtr)virtualKeyCode, IntPtr.Zero);

                Console.WriteLine($"[WINDOW-INPUT] Tecla enviada para janela: VK={virtualKeyCode}");
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[WINDOW-INPUT] Erro em SendKeyToWindow: {ex.Message}");
                return false;
            }
        }
    }
}
