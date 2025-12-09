#nullable disable
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace ClienteScreen
{
    /// <summary>
    /// Captura direta de janela do navegador usando PrintWindow
    /// Ignora overlays WS_EX_LAYERED que estão sobre a janela
    /// </summary>
    public class MagnificationCapturer : IDisposable
    {
        // ========== Windows API P/Invoke ==========
        [DllImport("user32.dll")]
        private static extern bool PrintWindow(IntPtr hwnd, IntPtr hdcBlt, uint nFlags);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll")]
        private static extern IntPtr GetDC(IntPtr hwnd);

        [DllImport("user32.dll")]
        private static extern int ReleaseDC(IntPtr hwnd, IntPtr hdc);

        [DllImport("gdi32.dll")]
        private static extern IntPtr CreateCompatibleDC(IntPtr hdc);

        [DllImport("gdi32.dll")]
        private static extern IntPtr CreateCompatibleBitmap(IntPtr hdc, int nWidth, int nHeight);

        [DllImport("gdi32.dll")]
        private static extern IntPtr SelectObject(IntPtr hdc, IntPtr hgdiobj);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteObject(IntPtr hObject);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteDC(IntPtr hdc);

        [DllImport("gdi32.dll")]
        private static extern bool BitBlt(IntPtr hdcDest, int nXDest, int nYDest, int nWidth, int nHeight,
            IntPtr hdcSrc, int nXSrc, int nYSrc, int dwRop);

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        private const int SRCCOPY = 0x00CC0020;
        private const uint PW_RENDERFULLCONTENT = 0x00000002;

        private IntPtr _browserWindowHandle = IntPtr.Zero;

        /// <summary>
        /// Inicializa o capturador com handle da janela do navegador
        /// </summary>
        public bool Initialize(IntPtr browserWindowHandle)
        {
            _browserWindowHandle = browserWindowHandle;
            bool valid = _browserWindowHandle != IntPtr.Zero;
            Console.WriteLine($"[PRINT-WINDOW] Inicializado com handle: {_browserWindowHandle} (válido={valid})");
            return valid;
        }

        /// <summary>
        /// Captura diretamente a janela do navegador, ignorando overlays sobre ela
        /// </summary>
        public Bitmap CaptureWindow()
        {
            if (_browserWindowHandle == IntPtr.Zero)
            {
                Console.WriteLine("[PRINT-WINDOW] ERRO: Handle da janela é zero");
                return null;
            }

            // Obter dimensões da janela
            if (!GetWindowRect(_browserWindowHandle, out RECT rect))
            {
                Console.WriteLine("[PRINT-WINDOW] ERRO: Não foi possível obter retângulo da janela");
                return null;
            }

            int width = rect.Right - rect.Left;
            int height = rect.Bottom - rect.Top;

            if (width <= 0 || height <= 0)
            {
                Console.WriteLine($"[PRINT-WINDOW] ERRO: Dimensões inválidas: {width}x{height}");
                return null;
            }

            IntPtr hdcScreen = IntPtr.Zero;
            IntPtr hdcMem = IntPtr.Zero;
            IntPtr hBitmap = IntPtr.Zero;
            IntPtr hOld = IntPtr.Zero;

            try
            {
                // Criar DC de memória
                hdcScreen = GetDC(IntPtr.Zero);
                hdcMem = CreateCompatibleDC(hdcScreen);
                hBitmap = CreateCompatibleBitmap(hdcScreen, width, height);
                hOld = SelectObject(hdcMem, hBitmap);

                // PrintWindow captura APENAS a janela especificada, ignorando overlays
                bool success = PrintWindow(_browserWindowHandle, hdcMem, PW_RENDERFULLCONTENT);

                if (!success)
                {
                    Console.WriteLine("[PRINT-WINDOW] AVISO: PrintWindow retornou false, tentando sem flag...");
                    // Tentar sem flag
                    success = PrintWindow(_browserWindowHandle, hdcMem, 0);
                }

                if (!success)
                {
                    Console.WriteLine("[PRINT-WINDOW] ERRO: PrintWindow falhou");
                    return null;
                }

                // Converter HBITMAP para Bitmap managed
                Bitmap bitmap = Image.FromHbitmap(hBitmap);
                return bitmap;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[PRINT-WINDOW] Erro: {ex.Message}");
                return null;
            }
            finally
            {
                // Limpar recursos
                if (hOld != IntPtr.Zero) SelectObject(hdcMem, hOld);
                if (hBitmap != IntPtr.Zero) DeleteObject(hBitmap);
                if (hdcMem != IntPtr.Zero) DeleteDC(hdcMem);
                if (hdcScreen != IntPtr.Zero) ReleaseDC(IntPtr.Zero, hdcScreen);
            }
        }

        /// <summary>
        /// Captura a tela inteira como fallback
        /// </summary>
        public Bitmap CaptureScreen(int width, int height)
        {
            IntPtr hdcScreen = IntPtr.Zero;
            IntPtr hdcMem = IntPtr.Zero;
            IntPtr hBitmap = IntPtr.Zero;
            IntPtr hOld = IntPtr.Zero;

            try
            {
                hdcScreen = GetDC(IntPtr.Zero);
                hdcMem = CreateCompatibleDC(hdcScreen);
                hBitmap = CreateCompatibleBitmap(hdcScreen, width, height);
                hOld = SelectObject(hdcMem, hBitmap);

                // BitBlt da tela inteira (inclui overlay)
                BitBlt(hdcMem, 0, 0, width, height, hdcScreen, 0, 0, SRCCOPY);

                Bitmap bitmap = Image.FromHbitmap(hBitmap);
                return bitmap;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[PRINT-WINDOW] Erro fallback: {ex.Message}");
                return null;
            }
            finally
            {
                if (hOld != IntPtr.Zero) SelectObject(hdcMem, hOld);
                if (hBitmap != IntPtr.Zero) DeleteObject(hBitmap);
                if (hdcMem != IntPtr.Zero) DeleteDC(hdcMem);
                if (hdcScreen != IntPtr.Zero) ReleaseDC(IntPtr.Zero, hdcScreen);
            }
        }

        public void Dispose()
        {
            _browserWindowHandle = IntPtr.Zero;
            Console.WriteLine("[PRINT-WINDOW] Liberado");
        }
    }
}
