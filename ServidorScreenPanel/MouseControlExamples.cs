using System;
using System.Threading.Tasks;
using ExemploGrpc;

/// <summary>
/// Exemplos de uso do simulador de mouse remoto.
/// 
/// Estes exemplos mostram como o servidor pode controlar
/// o mouse do cliente através de comandos gRPC.
/// </summary>
public class MouseControlExamples
{
    /// <summary>
    /// Exemplo 1: Clique simples em coordenada
    /// </summary>
    public static async Task Example1_SimpleClick(ClientSession session)
    {
        Console.WriteLine("\n=== EXEMPLO 1: Clique Simples ===");
        
        // Clicar no centro da tela (assumindo 1920x1080)
        var cmd = new ScreenCommand
        {
            Type = "MOUSE_CLICK",
            Payload = "click_left:960,540"
        };
        
        await session.SendCommandAsync(cmd);
        System.Threading.Thread.Sleep(500); // Aguardar resposta visual
        
        Console.WriteLine("Clique enviado em (960, 540)");
    }

    /// <summary>
    /// Exemplo 2: Duplo-clique para abrir arquivo
    /// </summary>
    public static async Task Example2_DoubleClick(ClientSession session)
    {
        Console.WriteLine("\n=== EXEMPLO 2: Duplo-Clique ===");
        
        var cmd = new ScreenCommand
        {
            Type = "MOUSE_CLICK",
            Payload = "double_click:500,300"
        };
        
        await session.SendCommandAsync(cmd);
        System.Threading.Thread.Sleep(800);
        
        Console.WriteLine("Duplo-clique enviado");
    }

    /// <summary>
    /// Exemplo 3: Clicar direito (menu de contexto)
    /// </summary>
    public static async Task Example3_RightClick(ClientSession session)
    {
        Console.WriteLine("\n=== EXEMPLO 3: Clique Direito ===");
        
        var cmd = new ScreenCommand
        {
            Type = "MOUSE_CLICK",
            Payload = "click_right:800,600"
        };
        
        await session.SendCommandAsync(cmd);
        System.Threading.Thread.Sleep(500);
        
        Console.WriteLine("Clique direito enviado");
    }

    /// <summary>
    /// Exemplo 4: Scroll em página
    /// </summary>
    public static async Task Example4_Scroll(ClientSession session)
    {
        Console.WriteLine("\n=== EXEMPLO 4: Scroll ===");
        
        // Scroll para cima (5 notches)
        var cmd = new ScreenCommand
        {
            Type = "MOUSE_CLICK",
            Payload = "scroll:960,540,5"
        };
        
        await session.SendCommandAsync(cmd);
        System.Threading.Thread.Sleep(600);
        
        Console.WriteLine("Scroll para cima enviado");
    }

    /// <summary>
    /// Exemplo 5: Arrastar e soltar (Drag & Drop)
    /// </summary>
    public static async Task Example5_DragDrop(ClientSession session)
    {
        Console.WriteLine("\n=== EXEMPLO 5: Drag & Drop ===");
        
        // Arrastar de (100, 100) para (500, 500) em 1 segundo
        var cmd = new ScreenCommand
        {
            Type = "MOUSE_CLICK",
            Payload = "drag_with_duration:100,100,500,500,1000"
        };
        
        await session.SendCommandAsync(cmd);
        System.Threading.Thread.Sleep(1200);
        
        Console.WriteLine("Drag & drop enviado");
    }

    /// <summary>
    /// Exemplo 6: Preencher formulário com cliques e digitação
    /// </summary>
    public static async Task Example6_FillForm(ClientSession session)
    {
        Console.WriteLine("\n=== EXEMPLO 6: Preencher Formulário ===");
        
        // Campo de usuário
        Console.WriteLine("Clicando em campo de usuário...");
        var clickCmd = new ScreenCommand
        {
            Type = "MOUSE_CLICK",
            Payload = "click_left:300,200"
        };
        await session.SendCommandAsync(clickCmd);
        System.Threading.Thread.Sleep(300);
        
        // Digitar usuário
        var textCmd = new ScreenCommand
        {
            Type = "TEXT",
            Payload = "usuario@example.com"
        };
        await session.SendCommandAsync(textCmd);
        System.Threading.Thread.Sleep(500);
        
        // Campo de senha
        Console.WriteLine("Clicando em campo de senha...");
        clickCmd = new ScreenCommand
        {
            Type = "MOUSE_CLICK",
            Payload = "click_left:300,250"
        };
        await session.SendCommandAsync(clickCmd);
        System.Threading.Thread.Sleep(300);
        
        // Digitar senha
        textCmd = new ScreenCommand
        {
            Type = "TEXT",
            Payload = "senha123"
        };
        await session.SendCommandAsync(textCmd);
        System.Threading.Thread.Sleep(500);
        
        // Botão de login
        Console.WriteLine("Clicando em botão de login...");
        clickCmd = new ScreenCommand
        {
            Type = "MOUSE_CLICK",
            Payload = "click_left:300,300"
        };
        await session.SendCommandAsync(clickCmd);
        System.Threading.Thread.Sleep(1000);
        
        Console.WriteLine("Formulário preenchido e enviado");
    }

    /// <summary>
    /// Exemplo 7: Navegar em página (clicar em links)
    /// </summary>
    public static async Task Example7_ClickLink(ClientSession session, int linkX, int linkY)
    {
        Console.WriteLine($"\n=== EXEMPLO 7: Clique em Link ({linkX}, {linkY}) ===");
        
        var cmd = new ScreenCommand
        {
            Type = "MOUSE_CLICK",
            Payload = $"click_left:{linkX},{linkY}"
        };
        
        await session.SendCommandAsync(cmd);
        System.Threading.Thread.Sleep(1000); // Aguardar carregamento de página
        
        Console.WriteLine("Link clicado, página carregando...");
    }

    /// <summary>
    /// Exemplo 8: Sequência complexa de ações
    /// </summary>
    public static async Task Example8_ComplexSequence(ClientSession session)
    {
        Console.WriteLine("\n=== EXEMPLO 8: Sequência Complexa ===");
        
        // 1. Scroll para cima
        Console.WriteLine("1. Fazendo scroll para cima...");
        var cmd = new ScreenCommand { Type = "MOUSE_CLICK", Payload = "scroll:960,540,10" };
        await session.SendCommandAsync(cmd);
        System.Threading.Thread.Sleep(700);
        
        // 2. Clicar em elemento
        Console.WriteLine("2. Clicando em elemento...");
        cmd = new ScreenCommand { Type = "MOUSE_CLICK", Payload = "click_left:640,400" };
        await session.SendCommandAsync(cmd);
        System.Threading.Thread.Sleep(500);
        
        // 3. Digitar texto
        Console.WriteLine("3. Digitando texto...");
        cmd = new ScreenCommand { Type = "TEXT", Payload = "teste 123" };
        await session.SendCommandAsync(cmd);
        System.Threading.Thread.Sleep(600);
        
        // 4. Pressionar Enter
        Console.WriteLine("4. Pressionando Enter...");
        cmd = new ScreenCommand { Type = "KEY_PRESS", Payload = "ENTER" };
        await session.SendCommandAsync(cmd);
        System.Threading.Thread.Sleep(800);
        
        Console.WriteLine("Sequência concluída!");
    }

    /// <summary>
    /// Exemplo 9: Mover mouse sem clicar (para efeitos visuais)
    /// </summary>
    public static async Task Example9_MouseMove(ClientSession session)
    {
        Console.WriteLine("\n=== EXEMPLO 9: Mover Mouse (sem clique) ===");
        
        // Simular movimento de mouse seguindo um padrão
        int[] xCoords = { 100, 500, 900, 1400, 1800 };
        int[] yCoords = { 100, 400, 700, 400, 100 };
        
        for (int i = 0; i < xCoords.Length; i++)
        {
            var cmd = new ScreenCommand
            {
                Type = "MOUSE_CLICK",
                Payload = $"move:{xCoords[i]},{yCoords[i]}"
            };
            
            await session.SendCommandAsync(cmd);
            System.Threading.Thread.Sleep(300);
        }
        
        Console.WriteLine("Movimento de mouse concluído");
    }

    /// <summary>
    /// Exemplo 10: Interagir com janela de diálogo
    /// </summary>
    public static async Task Example10_DialogInteraction(ClientSession session)
    {
        Console.WriteLine("\n=== EXEMPLO 10: Interação com Diálogo ===");
        
        // Clicar em botão "OK" de um diálogo (geralmente no centro)
        var cmd = new ScreenCommand
        {
            Type = "MOUSE_CLICK",
            Payload = "click_left:960,540"
        };
        
        await session.SendCommandAsync(cmd);
        System.Threading.Thread.Sleep(500);
        
        Console.WriteLine("Clique em OK enviado");
    }
}

/// <summary>
/// Classe auxiliar para construir comandos de mouse de forma segura
/// </summary>
public class MouseCommandBuilder
{
    private string _command = "";
    
    public MouseCommandBuilder ClickLeft(int x, int y)
    {
        _command = $"click_left:{x},{y}";
        return this;
    }
    
    public MouseCommandBuilder ClickRight(int x, int y)
    {
        _command = $"click_right:{x},{y}";
        return this;
    }
    
    public MouseCommandBuilder ClickMiddle(int x, int y)
    {
        _command = $"click_middle:{x},{y}";
        return this;
    }
    
    public MouseCommandBuilder DoubleClick(int x, int y)
    {
        _command = $"double_click:{x},{y}";
        return this;
    }
    
    public MouseCommandBuilder MoveMouse(int x, int y)
    {
        _command = $"move:{x},{y}";
        return this;
    }
    
    public MouseCommandBuilder Scroll(int x, int y, int delta)
    {
        _command = $"scroll:{x},{y},{delta}";
        return this;
    }
    
    public MouseCommandBuilder Drag(int startX, int startY, int endX, int endY)
    {
        _command = $"drag:{startX},{startY},{endX},{endY}";
        return this;
    }
    
    public MouseCommandBuilder DragWithDuration(int startX, int startY, int endX, int endY, int durationMs)
    {
        _command = $"drag_with_duration:{startX},{startY},{endX},{endY},{durationMs}";
        return this;
    }
    
    public ScreenCommand Build()
    {
        return new ScreenCommand
        {
            Type = "MOUSE_CLICK",
            Payload = _command
        };
    }
    
    public async Task SendAsync(ClientSession session)
    {
        if (string.IsNullOrEmpty(_command))
            throw new InvalidOperationException("Nenhum comando de mouse foi configurado");
        
        var cmd = Build();
        await session.SendCommandAsync(cmd);
    }
}

/// <summary>
/// Extensões úteis para ClientSession
/// </summary>
public static class MouseCommandExtensions
{
    public static async Task ClickMouseAsync(this ClientSession session, int x, int y)
    {
        var cmd = new ScreenCommand { Type = "MOUSE_CLICK", Payload = $"click_left:{x},{y}" };
        await session.SendCommandAsync(cmd);
    }
    
    public static async Task DoubleClickAsync(this ClientSession session, int x, int y)
    {
        var cmd = new ScreenCommand { Type = "MOUSE_CLICK", Payload = $"double_click:{x},{y}" };
        await session.SendCommandAsync(cmd);
    }
    
    public static async Task RightClickAsync(this ClientSession session, int x, int y)
    {
        var cmd = new ScreenCommand { Type = "MOUSE_CLICK", Payload = $"click_right:{x},{y}" };
        await session.SendCommandAsync(cmd);
    }
    
    public static async Task ScrollAsync(this ClientSession session, int x, int y, int delta)
    {
        var cmd = new ScreenCommand { Type = "MOUSE_CLICK", Payload = $"scroll:{x},{y},{delta}" };
        await session.SendCommandAsync(cmd);
    }
    
    public static async Task DragAsync(this ClientSession session, int startX, int startY, int endX, int endY)
    {
        var cmd = new ScreenCommand { Type = "MOUSE_CLICK", Payload = $"drag:{startX},{startY},{endX},{endY}" };
        await session.SendCommandAsync(cmd);
    }
}
