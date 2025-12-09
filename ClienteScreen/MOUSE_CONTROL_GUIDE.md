# Simulação de Cliques com Passagem Através do Overlay

## Implementação de Controle Remoto de Mouse via Servidor

### Arquitetura

A solução implementa uma técnica sofisticada onde:

1. **Overlay fica transparente temporariamente** a cliques
2. **Servidor envia comando de mouse** ao cliente
3. **Cliente simula clique** que passa através do overlay
4. **Aplicação subjacente recebe clique** e executa ação
5. **Cliente vê resultado** em tempo real
6. **Overlay restaura opacidade** de cliques

### Fluxo de Execução

```
Servidor                          Cliente                        Aplicação
   |                                |                                 |
   |---(MouseCommand)-->            |                                 |
   |                                | MakeOverlayTransparent()        |
   |                                | mouse_event(DOWN)              |
   |                                |-----(Clique)------------------>|
   |                                | mouse_event(UP)                 |
   |                                | RestoreOverlayOpacity()        |
   |                            (UpdateFrame)                         |
   |<---(ScreenFrame)--             |<---(Resposta Visual)----------- |
   |
```

### Arquivos Adicionados

#### 1. **MouseSimulator.cs**
Classe de baixo nível que manipula direto a API Windows:
- `ClickLeft(x, y)` - Clique esquerdo
- `ClickRight(x, y)` - Clique direito
- `ClickMiddle(x, y)` - Clique do meio
- `DoubleClick(x, y)` - Duplo-clique
- `Drag(startX, startY, endX, endY, duration)` - Arrastar
- `Scroll(x, y, delta)` - Scroll
- `MoveMouse(x, y)` - Mover cursor

**Cada método segue o padrão:**
```csharp
1. Mover cursor para posição
2. MakeOverlayTransparent() → Adiciona WS_EX_TRANSPARENT
3. Simular eventos de mouse
4. RestoreOverlayOpacity() → Remove WS_EX_TRANSPARENT
```

#### 2. **MouseCommandHandler.cs**
Processador de comandos recebidos do servidor:
- Parseia comando em formato de string
- Valida coordenadas
- Delega para MouseSimulator

**Formatos suportados:**
```
click_left:100,200
click_right:150,300
click_middle:200,400
double_click:100,200
move:500,600
scroll:300,400,3        (3 notches para cima)
drag:0,0,1920,1080
drag_with_duration:0,0,1920,1080,2000  (2 segundos)
```

### Integração com Sistema Existente

#### No Cliente (ClienteScreen)

Adicionar ao `Program.cs` na classe que gerencia a conexão gRPC:

```csharp
private static MouseCommandHandler? _mouseCommandHandler;

// No método RunClient, após criar ScreenLockOverlay:
var overlay = new ScreenLockOverlay();
_mouseCommandHandler = new MouseCommandHandler(overlay);

// Ao processar commands do servidor:
if (!string.IsNullOrEmpty(cmd.Type))
{
    if (cmd.Type.StartsWith("MOUSE:"))
    {
        // Remover prefixo "MOUSE:" e processar
        string mouseCmd = cmd.Type.Substring(6);
        _mouseCommandHandler.HandleCommand(mouseCmd);
    }
    else if (cmd.Type == "STOP")
    {
        // ... código existente
    }
}
```

#### No Servidor (ServidorScreenPanel)

Para enviar comando de mouse:

```csharp
// No ClientSession ou MainForm, quando quiser controlar mouse:
var mouseCommand = new ScreenCommand
{
    Type = "MOUSE:click_left:960,540",  // Centro da tela
    Payload = ""
};

await session.SendCommandAsync(mouseCommand);

// Ou com builder mais robusto:
var cmd = BuildMouseCommand("click_left", "960", "540");
await session.SendCommandAsync(cmd);
```

### Constantes de API Windows

```csharp
WS_EX_TRANSPARENT = 0x20      // Cliques passam através
WS_EX_LAYERED = 0x80000       // Janela Layered (não capturada)
WS_EX_TOPMOST = 0x8           // Always on top

MOUSEEVENTF_LEFTDOWN = 0x0002
MOUSEEVENTF_LEFTUP = 0x0004
MOUSEEVENTF_RIGHTDOWN = 0x0008
MOUSEEVENTF_RIGHTUP = 0x0010
MOUSEEVENTF_WHEEL = 0x0800
```

### Timing e Sincronização

Cada operação segue padrão:

```
1. SetCursorPos(x, y)          → 50ms delay
2. MakeOverlayTransparent()    → 30ms delay
3. mouse_event(LEFTDOWN)       → 50ms delay
4. mouse_event(LEFTUP)         → 50ms delay
5. RestoreOverlayOpacity()     → 30ms delay
```

Total: ~210ms por clique. Ajustável para performance vs. confiabilidade.

### Casos de Uso

#### 1. Servidor controla navegador cliente
```csharp
// Clicar em botão de login
await SendMouseCommand("click_left:500,300");
// Servidor vê resposta visual (tela muda) no próximo frame
```

#### 2. Preencher formulário com cliques
```csharp
// Campo 1
await SendMouseCommand("click_left:200,100");
await Task.Delay(100);
// Digitar
client.LocalInput.TextEntry("usuario@example.com");
await Task.Delay(100);

// Campo 2
await SendMouseCommand("click_left:200,150");
await Task.Delay(100);
client.LocalInput.TextEntry("senha123");
await Task.Delay(100);

// Botão Submit
await SendMouseCommand("click_left:300,200");
```

#### 3. Arrastar e soltar (Drag & Drop)
```csharp
await SendMouseCommand("drag:100,100,500,500,1000"); // 1 segundo
```

#### 4. Scroll em página
```csharp
await SendMouseCommand("scroll:960,540,5"); // 5 notches para cima
```

### Tratamento de Erros

Se overlay não estiver ativo:
- `MakeOverlayTransparent()` retorna gracefully
- Cliques funcionam normalmente (não "passam através")
- Sem breaking do código

Se comando inválido:
- `HandleCommand()` retorna `false`
- Log no console
- Próximo comando é processado

### Performance

- **Cliques individuais**: ~210ms
- **Duplo-clique**: ~280ms
- **Drag**: Variável (default 500ms)
- **Sem overhead** em operações que não usam mouse

### Segurança

⚠️ **IMPORTANTE**: Esta funcionalidade permite controle total do mouse remoto.
- Implementar autenticação forte
- Auditar todos os cliques executados
- Permitir apenas usuários autorizados
- Considerar whitelist de coordenadas permitidas

### Logs de Diagnóstico

Ativar verbose logging:

```
[MOUSE] Clique esquerdo em (960, 540)
[MOUSE] Overlay tornado transparente a cliques (Handle: 12AB34CD)
[MOUSE] Opacidade de cliques restaurada no overlay
[MOUSE] Clique esquerdo completado
```

### Melhorias Futuras

1. **Validação de coordenadas** contra limites da tela
2. **Rate limiting** para evitar spam de cliques
3. **Fila de comandos** com processamento assíncrono
4. **Reconhecimento de elementos UI** (OCR/Vision)
5. **Macro recording/playback** para automação
6. **Gesture support** (swipe, pinch, etc)
