using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

/// <summary>
/// Captura de tela usando BitBlt/StretchBlt (Método 2 - Fallback)
/// Compatível com Delphi: StretchBlt para redimensionamento automático
/// 
/// Mais compatível com sistemas que bloqueiam DirectX/DXGI
/// Usado como fallback quando GDI CopyFromScreen falha
/// </summary>
public class BitBltScreenCapturer : IDisposable
{
    #region P/Invokes Windows GDI
    [DllImport("user32.dll")]
    private static extern IntPtr GetDC(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

    [DllImport("gdi32.dll")]
    private static extern IntPtr CreateCompatibleDC(IntPtr hDC);

    [DllImport("gdi32.dll")]
    private static extern IntPtr CreateCompatibleBitmap(IntPtr hDC, int nWidth, int nHeight);

    [DllImport("gdi32.dll")]
    private static extern IntPtr SelectObject(IntPtr hDC, IntPtr hObject);

    [DllImport("gdi32.dll")]
    private static extern bool BitBlt(IntPtr hDestDC, int x, int y, int nWidth, int nHeight,
        IntPtr hSrcDC, int xSrc, int ySrc, uint dwRop);

    [DllImport("gdi32.dll")]
    private static extern bool StretchBlt(IntPtr hDestDC, int x, int y, int nWidth, int nHeight,
        IntPtr hSrcDC, int xSrc, int ySrc, int nSrcWidth, int nSrcHeight, uint dwRop);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteObject(IntPtr hObject);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteDC(IntPtr hDC);

    [DllImport("user32.dll")]
    private static extern bool GetCursorInfo(out CURSORINFO pci);

    [DllImport("user32.dll")]
    private static extern bool DrawIcon(IntPtr hDC, int x, int y, IntPtr hIcon);

    [DllImport("user32.dll")]
    private static extern int GetSystemMetrics(int nIndex);

    private const uint SRCCOPY = 0xCC0020;      // Raster operation: copy source to destination
    private const uint SRCAND = 0x8800C6;       // AND operação (para cursor)
    private const int SM_CXSCREEN = 0;          // Screen width
    private const int SM_CYSCREEN = 1;          // Screen height
    private const int CURSOR_SHOWING = 0x0001;
    #endregion

    #region Estruturas
    [StructLayout(LayoutKind.Sequential)]
    private struct CURSORINFO
    {
        public int cbSize;
        public int flags;
        public IntPtr hCursor;
        public POINT ptScreenPos;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT
    {
        public int x;
        public int y;
    }
    #endregion

    #region Campos Privados
    private readonly int _monitorIndex;
    private Rectangle _bounds;
    private Bitmap? _bitmap;
    private IntPtr _screenDC = IntPtr.Zero;
    private IntPtr _memDC = IntPtr.Zero;
    private IntPtr _memBitmap = IntPtr.Zero;
    private bool _isDisposed = false;
    #endregion

    #region Construtor
    public BitBltScreenCapturer(int monitorIndex = 0)
    {
        _monitorIndex = monitorIndex;

        // Obter bounds do monitor
        var screens = System.Windows.Forms.Screen.AllScreens;
        if (monitorIndex >= 0 && monitorIndex < screens.Length)
        {
            _bounds = screens[monitorIndex].Bounds;
        }
        else
        {
            _bounds = System.Windows.Forms.Screen.PrimaryScreen?.Bounds ?? 
                new Rectangle(0, 0, 1024, 768);
        }

        try
        {
            // Inicializar contexto GDI
            _screenDC = GetDC(IntPtr.Zero);
            if (_screenDC == IntPtr.Zero)
            {
                throw new Exception("Falha ao obter device context da tela");
            }

            // Criar device context compatível em memória
            _memDC = CreateCompatibleDC(_screenDC);
            if (_memDC == IntPtr.Zero)
            {
                ReleaseDC(IntPtr.Zero, _screenDC);
                throw new Exception("Falha ao criar compatible DC");
            }

            // Criar bitmap compatível
            _memBitmap = CreateCompatibleBitmap(_screenDC, _bounds.Width, _bounds.Height);
            if (_memBitmap == IntPtr.Zero)
            {
                DeleteDC(_memDC);
                ReleaseDC(IntPtr.Zero, _screenDC);
                throw new Exception("Falha ao criar compatible bitmap");
            }

            // Selecionar bitmap no contexto de memória
            SelectObject(_memDC, _memBitmap);

            Console.WriteLine($"[BITBLT-CAPTURE] Inicializado com sucesso");
            Console.WriteLine($"[BITBLT-CAPTURE] Resolução: {_bounds.Width}x{_bounds.Height}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[BITBLT-CAPTURE] Erro na inicialização: {ex.Message}");
            Cleanup();
            throw;
        }
    }
    #endregion

    #region Captura de Frame
    /// <summary>
    /// Captura frame usando BitBlt (cópia direta, sem redimensionamento)
    /// </summary>
    public byte[] CaptureFrameJpeg(out int width, out int height)
    {
        width = _bounds.Width;
        height = _bounds.Height;

        if (_screenDC == IntPtr.Zero || _memDC == IntPtr.Zero)
        {
            return Array.Empty<byte>();
        }

        try
        {
            // BITBLT: Copia a tela para o contexto de memória
            // StretchBlt seria usado se redimensionássemos, mas aqui usamos tamanho original
            bool success = BitBlt(
                _memDC,           // Destino
                0, 0,              // Coordenadas destino
                _bounds.Width,     // Largura
                _bounds.Height,    // Altura
                _screenDC,         // Origem (tela)
                0, 0,              // Coordenadas origem
                SRCCOPY            // Operação: cópia simples
            );

            if (!success)
            {
                Console.WriteLine("[BITBLT-CAPTURE] BitBlt falhou");
                return Array.Empty<byte>();
            }

            // Criar bitmap .NET a partir do contexto de memória
            _bitmap = Image.FromHbitmap(_memBitmap);

            // Adicionar cursor
            try
            {
                DrawCursorOnBitmap(_bitmap);
            }
            catch
            {
                // Ignorar erros de cursor
            }

            // Converter para JPEG
            using var ms = new MemoryStream();
            _bitmap.Save(ms, ImageFormat.Jpeg);
            return ms.ToArray();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[BITBLT-CAPTURE] Erro ao capturar: {ex.Message}");
            return Array.Empty<byte>();
        }
        finally
        {
            _bitmap?.Dispose();
        }
    }

    /// <summary>
    /// Captura frame com redimensionamento usando StretchBlt
    /// Compatível com Delphi: StretchBlt(dest, 0, 0, destWidth, destHeight, src, 0, 0, srcWidth, srcHeight, SRCCOPY)
    /// </summary>
    public byte[] CaptureFrameScaledJpeg(int targetWidth, int targetHeight, out int width, out int height)
    {
        width = targetWidth;
        height = targetHeight;

        if (_screenDC == IntPtr.Zero || _memDC == IntPtr.Zero)
        {
            return Array.Empty<byte>();
        }

        IntPtr scaledDC = IntPtr.Zero;
        IntPtr scaledBitmap = IntPtr.Zero;

        try
        {
            // Criar um segundo contexto para o bitmap redimensionado
            scaledDC = CreateCompatibleDC(_screenDC);
            if (scaledDC == IntPtr.Zero)
                return Array.Empty<byte>();

            scaledBitmap = CreateCompatibleBitmap(_screenDC, targetWidth, targetHeight);
            if (scaledBitmap == IntPtr.Zero)
            {
                DeleteDC(scaledDC);
                return Array.Empty<byte>();
            }

            SelectObject(scaledDC, scaledBitmap);

            // STRETCHBLT: Redimensiona enquanto copia
            // Compatível com Delphi: StretchBlt(canvas, 0, 0, newWidth, newHeight, screen, 0, 0, oldWidth, oldHeight, SRCCOPY)
            bool success = StretchBlt(
                scaledDC,           // DC destino
                0, 0,               // Coordenadas destino
                targetWidth,        // Largura destino
                targetHeight,       // Altura destino
                _screenDC,          // DC origem (tela)
                0, 0,               // Coordenadas origem
                _bounds.Width,      // Largura origem
                _bounds.Height,     // Altura origem
                SRCCOPY             // Operação: cópia
            );

            if (!success)
            {
                Console.WriteLine("[BITBLT-CAPTURE] StretchBlt falhou");
                return Array.Empty<byte>();
            }

            // Criar bitmap .NET
            _bitmap = Image.FromHbitmap(scaledBitmap);

            // Converter para JPEG
            using var ms = new MemoryStream();
            _bitmap.Save(ms, ImageFormat.Jpeg);
            return ms.ToArray();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[BITBLT-CAPTURE] Erro ao capturar com StretchBlt: {ex.Message}");
            return Array.Empty<byte>();
        }
        finally
        {
            _bitmap?.Dispose();
            if (scaledBitmap != IntPtr.Zero)
                DeleteObject(scaledBitmap);
            if (scaledDC != IntPtr.Zero)
                DeleteDC(scaledDC);
        }
    }
    #endregion

    #region Desenho de Cursor
    /// <summary>
    /// Desenha o cursor na posição atual sobre o bitmap
    /// </summary>
    private void DrawCursorOnBitmap(Bitmap bitmap)
    {
        try
        {
            CURSORINFO cursorInfo = new CURSORINFO();
            cursorInfo.cbSize = Marshal.SizeOf(typeof(CURSORINFO));

            if (!GetCursorInfo(out cursorInfo) || cursorInfo.flags != CURSOR_SHOWING)
                return;

            // Calcular posição relativa ao monitor
            int cursorX = cursorInfo.ptScreenPos.x - _bounds.X;
            int cursorY = cursorInfo.ptScreenPos.y - _bounds.Y;

            // Verificar se cursor está dentro dos bounds
            if (cursorX >= 0 && cursorX < _bounds.Width && cursorY >= 0 && cursorY < _bounds.Height)
            {
                using (Graphics g = Graphics.FromImage(bitmap))
                {
                    IntPtr hdc = g.GetHdc();
                    try
                    {
                        DrawIcon(hdc, cursorX, cursorY, cursorInfo.hCursor);
                    }
                    finally
                    {
                        g.ReleaseHdc(hdc);
                    }
                }
            }
        }
        catch
        {
            // Ignorar erros de cursor
        }
    }
    #endregion

    #region Limpeza
    private void Cleanup()
    {
        if (_memBitmap != IntPtr.Zero)
        {
            DeleteObject(_memBitmap);
            _memBitmap = IntPtr.Zero;
        }

        if (_memDC != IntPtr.Zero)
        {
            DeleteDC(_memDC);
            _memDC = IntPtr.Zero;
        }

        if (_screenDC != IntPtr.Zero)
        {
            ReleaseDC(IntPtr.Zero, _screenDC);
            _screenDC = IntPtr.Zero;
        }
    }

    public void Dispose()
    {
        if (_isDisposed)
            return;

        Cleanup();
        _bitmap?.Dispose();
        _isDisposed = true;
        Console.WriteLine("[BITBLT-CAPTURE] Finalizado");
    }

    ~BitBltScreenCapturer()
    {
        Dispose();
    }
    #endregion

    #region Propriedades
    /// <summary>
    /// Largura da captura
    /// </summary>
    public int Width => _bounds.Width;

    /// <summary>
    /// Altura da captura
    /// </summary>
    public int Height => _bounds.Height;

    /// <summary>
    /// Capturador está funcional?
    /// </summary>
    public bool IsValid => _screenDC != IntPtr.Zero && _memDC != IntPtr.Zero;
    #endregion
}
