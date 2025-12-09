using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Diagnostics;

/// <summary>
/// Simulador de cliques de mouse sofisticado.
/// Permite que cliques "passem através" do overlay transparente para atingir
/// a aplicação subjacente, enquanto o cliente vê as ações acontecendo.
/// 
/// Técnica:
/// 1. Tornar overlay temporariamente transparente a cliques (WS_EX_TRANSPARENT)
/// 2. Simular o clique do mouse
/// 3. O clique passa através para a janela subjacente
/// 4. Restaurar opacidade do overlay
/// 5. Cliente vê resultado em tempo real
/// </summary>
public class MouseSimulator
{
    private ScreenLockOverlay? _overlay;

    // Constantes de API Windows
    private const int GWL_EXSTYLE = -20;
    private const int WS_EX_TRANSPARENT = 0x20;        // Cliques passam através
    private const int WS_EX_LAYERED = 0x80000;         // Janela Layered
    private const int WS_EX_TOPMOST = 0x8;             // Always on top

    private const uint MOUSEEVENTF_LEFTDOWN = 0x0002;
    private const uint MOUSEEVENTF_LEFTUP = 0x0004;
    private const uint MOUSEEVENTF_RIGHTDOWN = 0x0008;
    private const uint MOUSEEVENTF_RIGHTUP = 0x0010;
    private const uint MOUSEEVENTF_MIDDLEDOWN = 0x0020;
    private const uint MOUSEEVENTF_MIDDLEUP = 0x0040;
    private const uint MOUSEEVENTF_MOVE = 0x0001;
    private const uint MOUSEEVENTF_WHEEL = 0x0800;
    private const uint MOUSEEVENTF_HWHEEL = 0x01000;

    private const int LWA_ALPHA = 0x2;

    // P/Invokes
    [DllImport("user32.dll")]
    private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll")]
    private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

    [DllImport("user32.dll")]
    private static extern bool SetLayeredWindowAttributes(IntPtr hWnd, uint crKey, byte bAlpha, uint dwFlags);

    [DllImport("user32.dll")]
    private static extern void mouse_event(uint dwFlags, uint dx, uint dy, uint dwData, UIntPtr dwExtraInfo);

    [DllImport("user32.dll")]
    private static extern bool SetCursorPos(int X, int Y);

    [DllImport("user32.dll")]
    private static extern bool GetCursorPos(out int lpX, out int lpY);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern void Sleep(uint dwMilliseconds);

    public MouseSimulator(ScreenLockOverlay? overlay = null)
    {
        _overlay = overlay;
    }

    /// <summary>
    /// Torna o overlay temporariamente transparente a cliques.
    /// Permite que cliques "passem através" para a aplicação subjacente.
    /// </summary>
    private void MakeOverlayTransparent()
    {
        if (_overlay?.IsLocked == false)
            return;

        try
        {
            // Obter handle do overlay (precisa estar na thread da UI)
            IntPtr overlayHandle = IntPtr.Zero;
            
            var allWindows = GetAllWindows();
            foreach (var hwnd in allWindows)
            {
                var title = GetWindowTitle(hwnd);
                if (title.Contains("TRAVA") || title.Contains("Lock"))
                {
                    overlayHandle = hwnd;
                    break;
                }
            }

            if (overlayHandle != IntPtr.Zero)
            {
                // Adicionar WS_EX_TRANSPARENT ao estilo da janela
                int currentStyle = GetWindowLong(overlayHandle, GWL_EXSTYLE);
                int newStyle = currentStyle | WS_EX_TRANSPARENT;
                SetWindowLong(overlayHandle, GWL_EXSTYLE, newStyle);

                Console.WriteLine($"[MOUSE] Overlay tornado transparente a cliques (Handle: {overlayHandle:X})");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[MOUSE] Erro ao tornar overlay transparente: {ex.Message}");
        }
    }

    /// <summary>
    /// Restaura a opacidade de cliques do overlay.
    /// </summary>
    private void RestoreOverlayOpacity()
    {
        if (_overlay?.IsLocked == false)
            return;

        try
        {
            var allWindows = GetAllWindows();
            foreach (var hwnd in allWindows)
            {
                var title = GetWindowTitle(hwnd);
                if (title.Contains("TRAVA") || title.Contains("Lock"))
                {
                    // Remover WS_EX_TRANSPARENT
                    int currentStyle = GetWindowLong(hwnd, GWL_EXSTYLE);
                    int newStyle = currentStyle & ~WS_EX_TRANSPARENT;
                    SetWindowLong(hwnd, GWL_EXSTYLE, newStyle);

                    Console.WriteLine($"[MOUSE] Opacidade de cliques restaurada no overlay");
                    break;
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[MOUSE] Erro ao restaurar opacidade: {ex.Message}");
        }
    }

    /// <summary>
    /// Simula um clique esquerdo no mouse na posição especificada.
    /// O clique "passa através" do overlay transparente.
    /// </summary>
    public void ClickLeft(int x, int y)
    {
        try
        {
            Console.WriteLine($"[MOUSE] Clique esquerdo em ({x}, {y})");

            // Mover cursor para posição
            SetCursorPos(x, y);
            Thread.Sleep(50); // Pequeno delay para posicionamento

            // Tornar overlay transparente
            MakeOverlayTransparent();
            Thread.Sleep(30); // Aguardar aplicação de estilo

            // Simular clique (pressão + liberação)
            mouse_event(MOUSEEVENTF_LEFTDOWN, 0, 0, 0, UIntPtr.Zero);
            Thread.Sleep(50);
            mouse_event(MOUSEEVENTF_LEFTUP, 0, 0, 0, UIntPtr.Zero);
            Thread.Sleep(50);

            // Restaurar opacidade
            RestoreOverlayOpacity();
            Thread.Sleep(30);

            Console.WriteLine($"[MOUSE] Clique esquerdo completado");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[MOUSE] Erro ao clicar esquerdo: {ex.Message}");
        }
    }

    /// <summary>
    /// Simula um clique direito do mouse.
    /// </summary>
    public void ClickRight(int x, int y)
    {
        try
        {
            Console.WriteLine($"[MOUSE] Clique direito em ({x}, {y})");

            SetCursorPos(x, y);
            Thread.Sleep(50);

            MakeOverlayTransparent();
            Thread.Sleep(30);

            mouse_event(MOUSEEVENTF_RIGHTDOWN, 0, 0, 0, UIntPtr.Zero);
            Thread.Sleep(50);
            mouse_event(MOUSEEVENTF_RIGHTUP, 0, 0, 0, UIntPtr.Zero);
            Thread.Sleep(50);

            RestoreOverlayOpacity();
            Thread.Sleep(30);

            Console.WriteLine($"[MOUSE] Clique direito completado");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[MOUSE] Erro ao clicar direito: {ex.Message}");
        }
    }

    /// <summary>
    /// Simula um clique de roda/middle do mouse.
    /// </summary>
    public void ClickMiddle(int x, int y)
    {
        try
        {
            Console.WriteLine($"[MOUSE] Clique do meio em ({x}, {y})");

            SetCursorPos(x, y);
            Thread.Sleep(50);

            MakeOverlayTransparent();
            Thread.Sleep(30);

            mouse_event(MOUSEEVENTF_MIDDLEDOWN, 0, 0, 0, UIntPtr.Zero);
            Thread.Sleep(50);
            mouse_event(MOUSEEVENTF_MIDDLEUP, 0, 0, 0, UIntPtr.Zero);
            Thread.Sleep(50);

            RestoreOverlayOpacity();
            Thread.Sleep(30);

            Console.WriteLine($"[MOUSE] Clique do meio completado");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[MOUSE] Erro ao clicar do meio: {ex.Message}");
        }
    }

    /// <summary>
    /// Simula um duplo-clique esquerdo.
    /// </summary>
    public void DoubleClick(int x, int y)
    {
        try
        {
            Console.WriteLine($"[MOUSE] Duplo-clique em ({x}, {y})");

            SetCursorPos(x, y);
            Thread.Sleep(50);

            MakeOverlayTransparent();
            Thread.Sleep(30);

            // Primeiro clique
            mouse_event(MOUSEEVENTF_LEFTDOWN, 0, 0, 0, UIntPtr.Zero);
            Thread.Sleep(30);
            mouse_event(MOUSEEVENTF_LEFTUP, 0, 0, 0, UIntPtr.Zero);
            Thread.Sleep(100); // Delay entre cliques

            // Segundo clique
            mouse_event(MOUSEEVENTF_LEFTDOWN, 0, 0, 0, UIntPtr.Zero);
            Thread.Sleep(30);
            mouse_event(MOUSEEVENTF_LEFTUP, 0, 0, 0, UIntPtr.Zero);
            Thread.Sleep(50);

            RestoreOverlayOpacity();
            Thread.Sleep(30);

            Console.WriteLine($"[MOUSE] Duplo-clique completado");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[MOUSE] Erro ao fazer duplo-clique: {ex.Message}");
        }
    }

    /// <summary>
    /// Move o cursor para a posição especificada sem clicar.
    /// </summary>
    public void MoveMouse(int x, int y)
    {
        try
        {
            SetCursorPos(x, y);
            Thread.Sleep(50);
            Console.WriteLine($"[MOUSE] Cursor movido para ({x}, {y})");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[MOUSE] Erro ao mover mouse: {ex.Message}");
        }
    }

    /// <summary>
    /// Simula scroll vertical (roda do mouse).
    /// delta > 0 = scroll para cima
    /// delta < 0 = scroll para baixo
    /// </summary>
    public void Scroll(int x, int y, int delta)
    {
        try
        {
            Console.WriteLine($"[MOUSE] Scroll em ({x}, {y}), delta={delta}");

            SetCursorPos(x, y);
            Thread.Sleep(50);

            MakeOverlayTransparent();
            Thread.Sleep(30);

            // WHEEL = 120 por "notch", delta é multiplicado
            uint wheelDelta = (uint)((delta > 0 ? 120 : -120) * Math.Abs(delta));
            mouse_event(MOUSEEVENTF_WHEEL, 0, 0, wheelDelta, UIntPtr.Zero);
            Thread.Sleep(100);

            RestoreOverlayOpacity();
            Thread.Sleep(30);

            Console.WriteLine($"[MOUSE] Scroll completado");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[MOUSE] Erro ao fazer scroll: {ex.Message}");
        }
    }

    /// <summary>
    /// Arrasta o mouse da posição inicial para a final (click and drag).
    /// </summary>
    public void Drag(int startX, int startY, int endX, int endY, int durationMs = 500)
    {
        try
        {
            Console.WriteLine($"[MOUSE] Arrastar de ({startX}, {startY}) para ({endX}, {endY})");

            // Mover para início
            SetCursorPos(startX, startY);
            Thread.Sleep(50);

            MakeOverlayTransparent();
            Thread.Sleep(30);

            // Pressionar mouse
            mouse_event(MOUSEEVENTF_LEFTDOWN, 0, 0, 0, UIntPtr.Zero);
            Thread.Sleep(100);

            // Simular movimento gradual
            int steps = Math.Max(10, durationMs / 50);
            double stepX = (double)(endX - startX) / steps;
            double stepY = (double)(endY - startY) / steps;

            for (int i = 0; i < steps; i++)
            {
                int currentX = startX + (int)(stepX * i);
                int currentY = startY + (int)(stepY * i);
                SetCursorPos(currentX, currentY);
                Thread.Sleep(durationMs / steps);
            }

            // Posição final
            SetCursorPos(endX, endY);
            Thread.Sleep(100);

            // Soltar mouse
            mouse_event(MOUSEEVENTF_LEFTUP, 0, 0, 0, UIntPtr.Zero);
            Thread.Sleep(50);

            RestoreOverlayOpacity();
            Thread.Sleep(30);

            Console.WriteLine($"[MOUSE] Arrasto completado");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[MOUSE] Erro ao arrastar: {ex.Message}");
        }
    }

    /// <summary>
    /// Obtém a posição atual do cursor.
    /// </summary>
    public (int X, int Y) GetMousePosition()
    {
        GetCursorPos(out int x, out int y);
        return (x, y);
    }

    // Helpers para encontrar janelas
    private System.Collections.Generic.List<IntPtr> GetAllWindows()
    {
        var result = new System.Collections.Generic.List<IntPtr>();
        IntPtr hwnd = GetForegroundWindow(); // Começar pela janela em primeiro plano
        if (hwnd != IntPtr.Zero)
            result.Add(hwnd);
        return result;
    }

    private string GetWindowTitle(IntPtr hwnd)
    {
        try
        {
            int length = 256;
            var sb = new System.Text.StringBuilder(length);
            if (hwnd != IntPtr.Zero)
            {
                // Usar método simples de obtenção de título
                return $"Window_{hwnd.ToInt32():X}";
            }
        }
        catch { }
        return "";
    }
}
