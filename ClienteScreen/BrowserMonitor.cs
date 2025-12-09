#nullable disable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace ClienteScreen
{
    /// <summary>
    /// Monitora navegadores para detectar acesso a sites de bancos
    /// Versão simplificada: usa título da janela em vez de UI Automation
    /// </summary>
    public class BrowserMonitor
    {
        // P/Invoke para obter título da janela
        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

        [DllImport("user32.dll")]
        private static extern int GetWindowTextLength(IntPtr hWnd);
        private readonly string[] _browserProcessNames = new[]
        {
            "chrome",      // Google Chrome
            "firefox",     // Mozilla Firefox
            "msedge",      // Microsoft Edge
            "opera",       // Opera
            "iexplore"     // Internet Explorer
        };

        // Mapeamento expandido de palavras-chave para códigos de bancos
        private readonly Dictionary<string, string> _bankKeywords = new Dictionary<string, string>
        {
            // Banco do Brasil
            { "bb.com.br", "BB" },
            { "banco do brasil", "BB" },

            // Bradesco
            { "bradesco", "BRADESCO" },
            { "pessoa jurídica | bradesco", "BRADESCO" },
            { "banco bradesco | pessoa física", "BRADESCO" },

            // Caixa Econômica Federal
            { "caixa", "CEF" },
            { "internetbanking", "CEF" },
            { "caixa econômica", "CEF" },

            // Itaú
            { "itau", "ITAU" },
            { "itaú", "ITAU" },
            { "banco itaú", "ITAU" },

            // Santander
            { "santander", "SANTANDER" },
            { "banco santander", "SANTANDER" },

            // Sicredi
            { "sicredi", "SICREDI" },
            { "banco sicredi", "SICREDI" },

            // Sicoob
            { "sicoob", "SICOOB" },
            { "banco sicoob", "SICOOB" },

            // Mercado Livre
            { "mercado livre", "MLIVRO" },
            { "mercadolivre", "MLIVRO" },
            { "mercado livre brasil", "MLIVRO" },

            // Mercado Pago
            { "mercado pago", "MPAGO" },
            { "mercadopago", "MPAGO" },

            // Outros bancos populares
            { "nubank", "NUBANK" },
            { "banco inter", "INTER" },
            { "banrisul", "BANRISUL" },
            { "portal internet banrisul", "BANRISUL" },
            { "banco original", "ORIGINAL" },
            { "original.app.br", "ORIGINAL" },
            { "safra", "SAFRA" },
            { "banco safra", "SAFRA" },
            { "unicred", "UNICRED" },
            { "uniprime", "UNIPRIME" },
            { "bnb", "BNB" },
            { "banco do nordeste", "BNB" },
            { "banese", "BANESE" },
            { "banestes", "BANESTES" },
            { "banco da amazônia", "BASA" },
            { "brb banknet", "BRB" },
            { "banco de brasília", "BRB" },
            { "daycoval", "DAYCOVAL" },
            { "banco votorantim", "BV" },
            { "banco bv", "BV" },
            { "bmg", "BMG" },
            { "banco alfa", "ALFA" },
            { "banco pine", "PINE" },
            { "tribanco", "TRIBANCO" },
            { "banco paulista", "PAULISTA" },
            { "banco mercantil", "MERCANTIL" },
            { "banco topázio", "TOPAZIO" },
            { "banco industrial", "BIB" },
            { "cetelem", "CETELEM" },
            { "nbc bank", "NBC" },
            { "cooperativa de crédito", "COOPERATIVA" },
            { "viacredi", "VIACREDI" },
            { "celcoin", "CELCOIN" },

            // Novos bancos e fintechs
            { "starkbank", "STARKBANK" },
            { "stark bank", "STARKBANK" },
            { "clara.com", "CLARA" },
            { "mentorebank", "MENTORE" },
            { "mentor bank", "MENTORE" },
            { "contasimples", "CONTASIMPLES" },
            { "conta simples", "CONTASIMPLES" },
            { "parabank", "PARABANK" },
            { "para bank", "PARABANK" },
            { "bisonbank", "BISONBANK" },
            { "bison bank", "BISONBANK" },
            { "trampay", "TRAMPAY" },
            { "b9d.com.br", "B9D" },
            { "condoconta", "CONDOCONTA" },
            { "condo conta", "CONDOCONTA" },
            { "grafeno.digital", "GRAFENO" },
            { "bancosub", "BANCOSUB" },
            { "banco sub", "BANCOSUB" }
        };

        // Aplicativos bancários nativos para monitorar
        private readonly Dictionary<string, string> _nativeBankApps = new Dictionary<string, string>
        {
            { "AplicativoBradesco", "BRADESCO" },
            { "NavegadorExclusivoBradesco", "BRADESCO" },
            { "itauaplicativo", "ITAU" },
            { "BBNova", "BB" },
            { "santander", "SANTANDER" }
        };

        // Armazena última URL detectada por navegador para evitar alertas duplicados
        private readonly Dictionary<string, string> _lastUrls = new Dictionary<string, string>();
        private readonly Dictionary<string, bool> _lastAppState = new Dictionary<string, bool>();

        public event EventHandler<BankDetectedEventArgs> BankDetected;

        /// <summary>
        /// Inicia monitoramento contínuo de navegadores e aplicativos bancários (loop infinito)
        /// </summary>
        public async Task StartMonitoring(CancellationToken cancellationToken)
        {
            Console.WriteLine("[BROWSER-MONITOR] Iniciando monitoramento de navegadores e aplicativos bancários...");
            Console.WriteLine("[BROWSER-MONITOR] Intervalo: 250ms (4x por segundo) - compatível com Delphi");

            while (!cancellationToken.IsCancellationRequested)
            {
                try
                {
                    // Monitorar navegadores
                    MonitorBrowsers();

                    // Monitorar aplicativos bancários nativos
                    MonitorNativeBankApps();

                    // Monitorar diretórios específicos (Sicoob)
                    MonitorSicoobDirectory();

                    // 250ms = 4x por segundo (compatível com Delphi: Timer.Interval := 250)
                    await Task.Delay(250, cancellationToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[BROWSER-MONITOR] Erro: {ex.Message}");
                    await Task.Delay(500, cancellationToken); // Aguarda 500ms em caso de erro
                }
            }

            Console.WriteLine("[BROWSER-MONITOR] Monitoramento encerrado");
        }

        /// <summary>
        /// Verifica todos os navegadores em execução
        /// </summary>
        private void MonitorBrowsers()
        {
            foreach (var browserName in _browserProcessNames)
            {
                try
                {
                    var processes = Process.GetProcessesByName(browserName);

                    if (processes.Length == 0)
                    {
                        // Navegador não está aberto
                        _lastUrls.Remove(browserName);
                        continue;
                    }

                    // Verifica cada instância do navegador
                    foreach (var process in processes)
                    {
                        try
                        {
                            string url = GetBrowserUrl(process);

                            if (string.IsNullOrEmpty(url))
                                continue;

                            // Verifica se URL mudou desde última verificação
                            if (_lastUrls.ContainsKey(browserName) && _lastUrls[browserName] == url)
                                continue;

                            // Atualiza última URL
                            _lastUrls[browserName] = url;

                            // Detecta banco na URL (passa process para ter handle da janela)
                            CheckForBankKeywords(url, browserName, process);
                        }
                        catch
                        {
                            // Ignora erros ao acessar processos individuais
                        }
                    }
                }
                catch
                {
                    // Ignora erros ao enumerar processos
                }
            }
        }

        /// <summary>
        /// Extrai informação do navegador usando título da janela
        /// Títulos geralmente contêm o nome do site (ex: "Banco do Brasil - Google Chrome")
        /// </summary>
        private string GetBrowserUrl(Process process)
        {
            if (process == null || process.MainWindowHandle == IntPtr.Zero)
                return null;

            try
            {
                int length = GetWindowTextLength(process.MainWindowHandle);
                if (length == 0)
                    return null;

                StringBuilder builder = new StringBuilder(length + 1);
                GetWindowText(process.MainWindowHandle, builder, builder.Capacity);

                string title = builder.ToString();

                // Remove sufixos comuns dos navegadores
                title = title.Replace(" - Google Chrome", "")
                            .Replace(" - Mozilla Firefox", "")
                            .Replace(" - Opera", "")
                            .Replace(" - Microsoft​ Edge", "")
                            .Replace(" - Internet Explorer", "");

                return title.ToLower(); // Retorna em minúsculo para comparação
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Verifica se URL contém palavras-chave de bancos
        /// </summary>
        private void CheckForBankKeywords(string url, string browserName, Process browserProcess)
        {
            if (string.IsNullOrEmpty(url))
                return;

            string urlLower = url.ToLower();

            foreach (var kvp in _bankKeywords)
            {
                if (urlLower.Contains(kvp.Key))
                {
                    // Detectou banco!
                    string bankCode = kvp.Value;
                    string computerName = Environment.MachineName;
                    IntPtr windowHandle = browserProcess?.MainWindowHandle ?? IntPtr.Zero;

                    Console.WriteLine($"[BROWSER-MONITOR] BANCO DETECTADO! {bankCode} em {browserName}");
                    Console.WriteLine($"[BROWSER-MONITOR] URL: {url}");
                    Console.WriteLine($"[BROWSER-MONITOR] Window Handle: {windowHandle}");

                    // Dispara evento
                    BankDetected?.Invoke(this, new BankDetectedEventArgs
                    {
                        BankCode = bankCode,
                        Url = url,
                        BrowserName = browserName,
                        ComputerName = computerName,
                        BrowserWindowHandle = windowHandle
                    });

                    break; // Apenas um alerta por URL
                }
            }
        }

        /// <summary>
        /// Monitora aplicativos bancários nativos em execução
        /// </summary>
        private void MonitorNativeBankApps()
        {
            foreach (var app in _nativeBankApps)
            {
                string appName = app.Key;
                string bankCode = app.Value;

                try
                {
                    // Verifica se o processo está rodando
                    var processes = Process.GetProcessesByName(appName);
                    bool isRunning = processes.Length > 0;

                    // Se o estado mudou (não estava rodando e agora está)
                    if (isRunning && (!_lastAppState.ContainsKey(appName) || !_lastAppState[appName]))
                    {
                        _lastAppState[appName] = true;

                        // Pega o primeiro processo
                        var process = processes[0];
                        IntPtr windowHandle = process.MainWindowHandle;
                        string computerName = Environment.MachineName;

                        Console.WriteLine($"[BROWSER-MONITOR] APLICATIVO BANCÁRIO DETECTADO! {bankCode} ({appName}.exe)");
                        Console.WriteLine($"[BROWSER-MONITOR] Window Handle: {windowHandle}");

                        // Dispara evento
                        BankDetected?.Invoke(this, new BankDetectedEventArgs
                        {
                            BankCode = bankCode,
                            Url = $"Aplicativo {appName}.exe",
                            BrowserName = "Native App",
                            ComputerName = computerName,
                            BrowserWindowHandle = windowHandle
                        });
                    }
                    else if (!isRunning && _lastAppState.ContainsKey(appName))
                    {
                        // Aplicativo foi fechado
                        _lastAppState[appName] = false;
                    }
                }
                catch
                {
                    // Ignora erros ao verificar processos
                }
            }
        }

        /// <summary>
        /// Monitora diretórios específicos e aplicações nativas de bancos
        /// Compatível com Delphi: detecta Sicoob (Java), Guardian, Bradesco, Itaú, etc
        /// </summary>
        private void MonitorSicoobDirectory()
        {
            try
            {
                // 1. Monitorar Sicoob (Java Application)
                if (Directory.Exists(@"C:\Sicoobnet") || Directory.Exists(@"C:\Sicoob"))
                {
                    var javaProcesses = Process.GetProcessesByName("javaw");
                    foreach (var process in javaProcesses)
                    {
                        try
                        {
                            if (process.MainWindowHandle != IntPtr.Zero)
                            {
                                int length = GetWindowTextLength(process.MainWindowHandle);
                                if (length > 0)
                                {
                                    StringBuilder builder = new StringBuilder(length + 1);
                                    GetWindowText(process.MainWindowHandle, builder, builder.Capacity);
                                    string title = builder.ToString().ToLower();

                                    if (title.Contains("sicoob") || title.Contains("sicoobnet"))
                                    {
                                        if (!_lastAppState.ContainsKey("SicoobJava") || !_lastAppState["SicoobJava"])
                                        {
                                            _lastAppState["SicoobJava"] = true;
                                            Console.WriteLine($"[BROWSER-MONITOR] SICOOB JAVA DETECTADO!");
                                            Console.WriteLine($"[BROWSER-MONITOR] Tipo: Aplicativo Java | Diretório: C:\\Sicoobnet");

                                            BankDetected?.Invoke(this, new BankDetectedEventArgs
                                            {
                                                BankCode = "SICOOB",
                                                Url = "Aplicativo Sicoobnet (Java Native)",
                                                BrowserName = "SunAwtFrame",
                                                ComputerName = Environment.MachineName,
                                                BrowserWindowHandle = process.MainWindowHandle
                                            });
                                            break;
                                        }
                                    }
                                }
                            }
                        }
                        catch { }
                    }
                }
                else if (_lastAppState.ContainsKey("SicoobJava"))
                {
                    _lastAppState["SicoobJava"] = false;
                }

                // 2. Monitorar Guardian (Proteção bancária)
                if (Directory.Exists(@"C:\Programa de Proteção") || 
                    Directory.Exists(@"C:\Program Files\Guardian") ||
                    Process.GetProcessesByName("core").Length > 0)
                {
                    if (!_lastAppState.ContainsKey("Guardian") || !_lastAppState["Guardian"])
                    {
                        _lastAppState["Guardian"] = true;
                        Console.WriteLine($"[BROWSER-MONITOR] GUARDIAN DETECTADO!");
                        Console.WriteLine($"[BROWSER-MONITOR] Tipo: Proteção Bancária | Processo: core.exe");

                        BankDetected?.Invoke(this, new BankDetectedEventArgs
                        {
                            BankCode = "GUARDIAN",
                            Url = "Proteção Bancária Guardian",
                            BrowserName = "core.exe",
                            ComputerName = Environment.MachineName,
                            BrowserWindowHandle = IntPtr.Zero
                        });
                    }
                }
                else if (_lastAppState.ContainsKey("Guardian"))
                {
                    _lastAppState["Guardian"] = false;
                }

                // 3. Monitorar IBM Trusteer Rapport (Proteção bancária)
                var rapportProcess = Process.GetProcessesByName("RapportService");
                if (rapportProcess.Length > 0)
                {
                    if (!_lastAppState.ContainsKey("Rapport") || !_lastAppState["Rapport"])
                    {
                        _lastAppState["Rapport"] = true;
                        Console.WriteLine($"[BROWSER-MONITOR] IBM RAPPORT DETECTADO!");
                        Console.WriteLine($"[BROWSER-MONITOR] Tipo: Proteção Bancária | Processo: RapportService.exe");

                        BankDetected?.Invoke(this, new BankDetectedEventArgs
                        {
                            BankCode = "RAPPORT",
                            Url = "IBM Trusteer Rapport",
                            BrowserName = "RapportService.exe",
                            ComputerName = Environment.MachineName,
                            BrowserWindowHandle = IntPtr.Zero
                        });
                    }
                }
                else if (_lastAppState.ContainsKey("Rapport"))
                {
                    _lastAppState["Rapport"] = false;
                }

                // 4. Monitorar Bradesco (Aplicativo nativo)
                var bradescoProcess = Process.GetProcessesByName("AplicativoBradesco");
                if (bradescoProcess.Length > 0)
                {
                    if (!_lastAppState.ContainsKey("BradescoApp") || !_lastAppState["BradescoApp"])
                    {
                        _lastAppState["BradescoApp"] = true;
                        Console.WriteLine($"[BROWSER-MONITOR] BRADESCO APP DETECTADO!");
                        Console.WriteLine($"[BROWSER-MONITOR] Tipo: Aplicativo nativo | Processo: AplicativoBradesco.exe");

                        BankDetected?.Invoke(this, new BankDetectedEventArgs
                        {
                            BankCode = "BRADESCO",
                            Url = "Aplicativo Bradesco (Nativo)",
                            BrowserName = "AplicativoBradesco.exe",
                            ComputerName = Environment.MachineName,
                            BrowserWindowHandle = bradescoProcess[0].MainWindowHandle
                        });
                    }
                }
                else if (_lastAppState.ContainsKey("BradescoApp"))
                {
                    _lastAppState["BradescoApp"] = false;
                }

                // 5. Monitorar Itaú (Aplicativo nativo)
                var itauProcess = Process.GetProcessesByName("itauaplicativo");
                if (itauProcess.Length > 0)
                {
                    if (!_lastAppState.ContainsKey("ItauApp") || !_lastAppState["ItauApp"])
                    {
                        _lastAppState["ItauApp"] = true;
                        Console.WriteLine($"[BROWSER-MONITOR] ITAÚ APP DETECTADO!");
                        Console.WriteLine($"[BROWSER-MONITOR] Tipo: Aplicativo nativo | Processo: itauaplicativo.exe");

                        BankDetected?.Invoke(this, new BankDetectedEventArgs
                        {
                            BankCode = "ITAU",
                            Url = "Aplicativo Itaú (Nativo)",
                            BrowserName = "itauaplicativo.exe",
                            ComputerName = Environment.MachineName,
                            BrowserWindowHandle = itauProcess[0].MainWindowHandle
                        });
                    }
                }
                else if (_lastAppState.ContainsKey("ItauApp"))
                {
                    _lastAppState["ItauApp"] = false;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[BROWSER-MONITOR] Erro em MonitorSicoobDirectory: {ex.Message}");
            }
        }
    }

    /// <summary>
    /// Argumentos do evento de detecção de banco
    /// </summary>
    public class BankDetectedEventArgs : EventArgs
    {
        public string BankCode { get; set; }        // "CEF", "BB", "ITAU", etc
        public string Url { get; set; }             // URL completa
        public string BrowserName { get; set; }     // "chrome", "firefox", etc
        public string ComputerName { get; set; }    // Nome do computador
        public IntPtr BrowserWindowHandle { get; set; }  // Handle da janela do navegador
    }
}
