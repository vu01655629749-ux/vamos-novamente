using System;
using System.Threading;
using System.Threading.Tasks;

/// <summary>
/// Manipulador de comandos de mouse remotos.
/// Processa solicitações do servidor para simular cliques, movimentos e outras
/// interações de mouse que "passam através" do overlay.
/// </summary>
public class MouseCommandHandler
{
    private MouseSimulator _mouseSimulator;
    private ScreenLockOverlay? _overlay;
    private readonly object _cmdLock = new object();

    public MouseCommandHandler(ScreenLockOverlay? overlay = null)
    {
        _overlay = overlay;
        _mouseSimulator = new MouseSimulator(overlay);
        Console.WriteLine("[MOUSE_CMD] Handler de comandos de mouse inicializado");
    }

    /// <summary>
    /// Processa um comando de mouse do servidor.
    /// Formato dos comandos:
    /// - "click_left:x,y" - Clique esquerdo em (x, y)
    /// - "click_right:x,y" - Clique direito em (x, y)
    /// - "click_middle:x,y" - Clique do meio em (x, y)
    /// - "double_click:x,y" - Duplo-clique em (x, y)
    /// - "move:x,y" - Mover cursor para (x, y)
    /// - "scroll:x,y,delta" - Scroll em (x, y), delta = quantidade de notches
    /// - "drag:startX,startY,endX,endY" - Arrastar de inicio para fim
    /// - "drag_with_duration:startX,startY,endX,endY,durationMs" - Arrastar com duração
    /// </summary>
    public bool HandleCommand(string command)
    {
        lock (_cmdLock)
        {
            try
            {
                Console.WriteLine($"[MOUSE_CMD] Processando: {command}");

                if (string.IsNullOrWhiteSpace(command))
                    return false;

                var parts = command.Split(':');
                if (parts.Length < 2)
                    return false;

                string action = parts[0].ToLower().Trim();
                string args = parts[1].Trim();

                switch (action)
                {
                    case "click_left":
                        return HandleClickLeft(args);

                    case "click_right":
                        return HandleClickRight(args);

                    case "click_middle":
                        return HandleClickMiddle(args);

                    case "double_click":
                        return HandleDoubleClick(args);

                    case "move":
                        return HandleMove(args);

                    case "scroll":
                        return HandleScroll(args);

                    case "drag":
                        return HandleDrag(args, false);

                    case "drag_with_duration":
                        return HandleDrag(args, true);

                    default:
                        Console.WriteLine($"[MOUSE_CMD] Comando desconhecido: {action}");
                        return false;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[MOUSE_CMD] Erro ao processar comando: {ex.Message}");
                return false;
            }
        }
    }

    private bool HandleClickLeft(string args)
    {
        try
        {
            var coords = ParseCoordinates(args);
            if (!coords.HasValue)
                return false;

            _mouseSimulator.ClickLeft(coords.Value.X, coords.Value.Y);
            return true;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[MOUSE_CMD] Erro em click_left: {ex.Message}");
            return false;
        }
    }

    private bool HandleClickRight(string args)
    {
        try
        {
            var coords = ParseCoordinates(args);
            if (!coords.HasValue)
                return false;

            _mouseSimulator.ClickRight(coords.Value.X, coords.Value.Y);
            return true;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[MOUSE_CMD] Erro em click_right: {ex.Message}");
            return false;
        }
    }

    private bool HandleClickMiddle(string args)
    {
        try
        {
            var coords = ParseCoordinates(args);
            if (!coords.HasValue)
                return false;

            _mouseSimulator.ClickMiddle(coords.Value.X, coords.Value.Y);
            return true;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[MOUSE_CMD] Erro em click_middle: {ex.Message}");
            return false;
        }
    }

    private bool HandleDoubleClick(string args)
    {
        try
        {
            var coords = ParseCoordinates(args);
            if (!coords.HasValue)
                return false;

            _mouseSimulator.DoubleClick(coords.Value.X, coords.Value.Y);
            return true;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[MOUSE_CMD] Erro em double_click: {ex.Message}");
            return false;
        }
    }

    private bool HandleMove(string args)
    {
        try
        {
            var coords = ParseCoordinates(args);
            if (!coords.HasValue)
                return false;

            _mouseSimulator.MoveMouse(coords.Value.X, coords.Value.Y);
            return true;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[MOUSE_CMD] Erro em move: {ex.Message}");
            return false;
        }
    }

    private bool HandleScroll(string args)
    {
        try
        {
            // Formato: "x,y,delta"
            var parts = args.Split(',');
            if (parts.Length != 3)
                return false;

            if (!int.TryParse(parts[0], out int x) ||
                !int.TryParse(parts[1], out int y) ||
                !int.TryParse(parts[2], out int delta))
                return false;

            _mouseSimulator.Scroll(x, y, delta);
            return true;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[MOUSE_CMD] Erro em scroll: {ex.Message}");
            return false;
        }
    }

    private bool HandleDrag(string args, bool withDuration)
    {
        try
        {
            var parts = args.Split(',');
            
            if (withDuration && parts.Length != 5)
                return false;
            if (!withDuration && parts.Length != 4)
                return false;

            if (!int.TryParse(parts[0], out int startX) ||
                !int.TryParse(parts[1], out int startY) ||
                !int.TryParse(parts[2], out int endX) ||
                !int.TryParse(parts[3], out int endY))
                return false;

            if (withDuration)
            {
                if (!int.TryParse(parts[4], out int duration))
                    return false;
                _mouseSimulator.Drag(startX, startY, endX, endY, duration);
            }
            else
            {
                _mouseSimulator.Drag(startX, startY, endX, endY);
            }

            return true;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[MOUSE_CMD] Erro em drag: {ex.Message}");
            return false;
        }
    }

    /// <summary>
    /// Parseia coordenadas no formato "x,y"
    /// </summary>
    private (int X, int Y)? ParseCoordinates(string args)
    {
        try
        {
            var parts = args.Split(',');
            if (parts.Length != 2)
                return null;

            if (int.TryParse(parts[0], out int x) && int.TryParse(parts[1], out int y))
                return (x, y);

            return null;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Obtém a posição atual do mouse.
    /// </summary>
    public (int X, int Y) GetMousePosition()
    {
        return _mouseSimulator.GetMousePosition();
    }

    /// <summary>
    /// Verifica se o overlay está bloqueado (ativo).
    /// </summary>
    public bool IsOverlayLocked => _overlay?.IsLocked ?? false;
}
