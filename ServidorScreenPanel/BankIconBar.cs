#nullable disable
using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Linq;
using ExemploGrpc;

namespace ServidorScreenPanel
{
    /// <summary>
    /// Barra de ícones de bancos que aparece ao passar o mouse
    /// Suporta Banco do Brasil, Bradesco, Caixa, Itaú, Santander, Sicoob, Sicredi, Mercado Livre e Mercado Pago
    /// </summary>
    public class BankIconBar : Panel
    {
        private readonly ClientSession _session;
        private readonly MainForm _mainForm;
        private readonly ScreenViewerForm _screenViewerForm; // Referência para atualizar flags
        private System.Windows.Forms.Timer _hideTimer;
        private System.Windows.Forms.Timer _monitorTimer; // Monitorar posição do mouse
        private bool _isVisible = false;
        private bool _alwaysVisible = false; // NOVO: Flag para manter sempre visível
        private const int ICON_SIZE = 48;
        private const int ICON_SPACING = 6;
        private const int BAR_PADDING = 8;
        private const int ACTIVATION_HEIGHT = 50; // Altura da área de ativação no topo

        // Definição dos bancos e plataformas suportados
        private readonly List<BankInfo> _banks = new List<BankInfo>
        {
            // Bancos principais (com ícones próprios)
            new BankInfo { Code = "BB", Name = "Banco do Brasil", OverlayCommand = "SHOW_BB1" },
            new BankInfo { Code = "BRADESCO", Name = "Bradesco", OverlayCommand = "SHOW_BRADESCO1" },
            new BankInfo { Code = "CEF", Name = "Caixa Econômica Federal", OverlayCommand = "SHOW_CEF1" },
            new BankInfo { Code = "ITAU", Name = "Itaú", OverlayCommand = "SHOW_ITAU1" },
            new BankInfo { Code = "SANTANDER", Name = "Santander", OverlayCommand = "SHOW_SANTANDER1" },
            new BankInfo { Code = "SICOOB", Name = "Sicoob", OverlayCommand = "SHOW_SICOOB1" },
            new BankInfo { Code = "SICREDI", Name = "Sicredi", OverlayCommand = "SHOW_SICREDI1" },
            new BankInfo { Code = "MLIVRO", Name = "Mercado Livre", OverlayCommand = "SHOW_MLIVRO1" },
            new BankInfo { Code = "MPAGO", Name = "Mercado Pago", OverlayCommand = "SHOW_MPAGO1" },

            // Bancos extras (usam extras.ico)
            new BankInfo { Code = "EXTRAS", Name = "Outros Bancos", OverlayCommand = "", IsExtraMenu = true },

            // Ferramenta sempre no final
            new BankInfo { Code = "FERRAMENTA", Name = "Ferramenta", OverlayCommand = "SHOW_FERRAMENTA1" }
        };

        // Lista de bancos extras para o menu
        private readonly List<BankInfo> _extraBanks = new List<BankInfo>
        {
            new BankInfo { Code = "NUBANK", Name = "Nubank", OverlayCommand = "SHOW_NUBANK1" },
            new BankInfo { Code = "INTER", Name = "Banco Inter", OverlayCommand = "SHOW_INTER1" },
            new BankInfo { Code = "BANRISUL", Name = "Banrisul", OverlayCommand = "SHOW_BANRISUL1" },
            new BankInfo { Code = "ORIGINAL", Name = "Banco Original", OverlayCommand = "SHOW_ORIGINAL1" },
            new BankInfo { Code = "SAFRA", Name = "Banco Safra", OverlayCommand = "SHOW_SAFRA1" },
            new BankInfo { Code = "UNICRED", Name = "Unicred", OverlayCommand = "SHOW_UNICRED1" },
            new BankInfo { Code = "UNIPRIME", Name = "Uniprime", OverlayCommand = "SHOW_UNIPRIME1" },
            new BankInfo { Code = "BNB", Name = "Banco do Nordeste", OverlayCommand = "SHOW_BNB1" },
            new BankInfo { Code = "BANESE", Name = "Banese", OverlayCommand = "SHOW_BANESE1" },
            new BankInfo { Code = "BANESTES", Name = "Banestes", OverlayCommand = "SHOW_BANESTES1" },
            new BankInfo { Code = "BASA", Name = "Banco da Amazônia", OverlayCommand = "SHOW_BASA1" },
            new BankInfo { Code = "BRB", Name = "BRB - Banco de Brasília", OverlayCommand = "SHOW_BRB1" },
            new BankInfo { Code = "DAYCOVAL", Name = "Daycoval", OverlayCommand = "SHOW_DAYCOVAL1" },
            new BankInfo { Code = "BV", Name = "Banco BV", OverlayCommand = "SHOW_BV1" },
            new BankInfo { Code = "BMG", Name = "Banco BMG", OverlayCommand = "SHOW_BMG1" },
            new BankInfo { Code = "ALFA", Name = "Banco Alfa", OverlayCommand = "SHOW_ALFA1" },
            new BankInfo { Code = "PINE", Name = "Banco Pine", OverlayCommand = "SHOW_PINE1" },
            new BankInfo { Code = "TRIBANCO", Name = "Tribanco", OverlayCommand = "SHOW_TRIBANCO1" },
            new BankInfo { Code = "PAULISTA", Name = "Banco Paulista", OverlayCommand = "SHOW_PAULISTA1" },
            new BankInfo { Code = "MERCANTIL", Name = "Banco Mercantil", OverlayCommand = "SHOW_MERCANTIL1" },
            new BankInfo { Code = "TOPAZIO", Name = "Banco Topázio", OverlayCommand = "SHOW_TOPAZIO1" },
            new BankInfo { Code = "BIB", Name = "Banco Industrial", OverlayCommand = "SHOW_BIB1" },
            new BankInfo { Code = "CETELEM", Name = "Cetelem", OverlayCommand = "SHOW_CETELEM1" },
            new BankInfo { Code = "NBC", Name = "NBC Bank", OverlayCommand = "SHOW_NBC1" },
            new BankInfo { Code = "COOPERATIVA", Name = "Cooperativa de Crédito", OverlayCommand = "SHOW_COOPERATIVA1" },
            new BankInfo { Code = "VIACREDI", Name = "Viacredi", OverlayCommand = "SHOW_VIACREDI1" },
            new BankInfo { Code = "CELCOIN", Name = "Celcoin", OverlayCommand = "SHOW_CELCOIN1" },
            new BankInfo { Code = "STARKBANK", Name = "Stark Bank", OverlayCommand = "SHOW_STARKBANK1" },
            new BankInfo { Code = "CLARA", Name = "Clara", OverlayCommand = "SHOW_CLARA1" },
            new BankInfo { Code = "MENTORE", Name = "Mentor Bank", OverlayCommand = "SHOW_MENTORE1" },
            new BankInfo { Code = "CONTASIMPLES", Name = "Conta Simples", OverlayCommand = "SHOW_CONTASIMPLES1" },
            new BankInfo { Code = "PARABANK", Name = "Para Bank", OverlayCommand = "SHOW_PARABANK1" },
            new BankInfo { Code = "BISONBANK", Name = "Bison Bank", OverlayCommand = "SHOW_BISONBANK1" },
            new BankInfo { Code = "TRAMPAY", Name = "Trampay", OverlayCommand = "SHOW_TRAMPAY1" },
            new BankInfo { Code = "B9D", Name = "B9D", OverlayCommand = "SHOW_B9D1" },
            new BankInfo { Code = "CONDOCONTA", Name = "Condo Conta", OverlayCommand = "SHOW_CONDOCONTA1" },
            new BankInfo { Code = "GRAFENO", Name = "Grafeno", OverlayCommand = "SHOW_GRAFENO1" },
            new BankInfo { Code = "BANCOSUB", Name = "Banco Sub", OverlayCommand = "SHOW_BANCOSUB1" }
        };

        public BankIconBar(ClientSession session, MainForm mainForm, ScreenViewerForm screenViewerForm = null)
        {
            _session = session;
            _mainForm = mainForm;
            _screenViewerForm = screenViewerForm;

            try
            {
                InitializeComponent();
                LoadBankIcons();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[BANK] Erro ao inicializar BankIconBar: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"[BANK] Stack: {ex.StackTrace}");
            }
        }

        // NOVO: Método para desabilitar o comportamento flutuante e manter sempre visível
        public void SetAlwaysVisible(bool alwaysVisible)
        {
            _alwaysVisible = alwaysVisible;
            if (alwaysVisible)
            {
                _isVisible = true;
                this.Visible = true;
                _monitorTimer?.Stop(); // Parar de monitorar mouse
                _hideTimer?.Stop();    // Parar de esconder
            }
        }

        private void InitializeComponent()
        {
            // Configuração do painel - SEMPRE VISÍVEL, FIXO
            this.BackColor = Color.FromArgb(45, 45, 48); // Fundo sólido
            this.Height = ICON_SIZE + (BAR_PADDING * 2);
            this.AutoSize = false;
            this.Visible = true; // Sempre visível
            this.BorderStyle = BorderStyle.None;

            // Sempre inicializar os timers para evitar null reference
            InitializeTimers();
        }

        private void InitializeTimers()
        {
            // Timer para esconder a barra rapidamente
            if (_hideTimer == null)
            {
                _hideTimer = new System.Windows.Forms.Timer
                {
                    Interval = 300 // Esconde após 300ms sem mouse na zona
                };
                _hideTimer.Tick += HideTimer_Tick;
            }

            // Timer para monitorar se mouse está na zona de ativação
            if (_monitorTimer == null)
            {
                _monitorTimer = new System.Windows.Forms.Timer
                {
                    Interval = 50 // Verificar a cada 50ms para resposta rápida
                };
                _monitorTimer.Tick += MonitorTimer_Tick;
            }
        }

        private void LoadBankIcons()
        {
            try
            {
                int x = 50; // Começar bem à direita para garantir que o BB apareça totalmente visível
                // Tentar diferentes caminhos possíveis
                string[] possiblePaths = new[]
                {
                    Path.Combine(AppContext.BaseDirectory, "icones bancos"),
                    Path.Combine(AppContext.BaseDirectory, "..", "icones bancos"),
                    Path.Combine(AppContext.BaseDirectory, "..", "..", "icones bancos"),
                    @"C:\Users\Sousa Filho JR\OneDrive\Desktop\tentando a kl nova\lll\ServidorScreenPanel\icones bancos"
                };

                string iconBasePath = null;
                foreach (var path in possiblePaths)
                {
                    var fullPath = Path.GetFullPath(path);
                    if (Directory.Exists(fullPath))
                    {
                        iconBasePath = fullPath;
                        System.Diagnostics.Debug.WriteLine($"[BANK] Pasta de ícones encontrada: {iconBasePath}");
                        break;
                    }
                }

                if (iconBasePath == null)
                {
                    System.Diagnostics.Debug.WriteLine("[BANK] Pasta 'icones bancos' não encontrada. Usando recursos embutidos.");
                }

                foreach (var bank in _banks)
                {
                    System.Diagnostics.Debug.WriteLine($"[BANK] Processando banco: {bank.Code} ({bank.Name})");

                    // Tentar carregar imagem real
                    Image bankImage = LoadBankImage(iconBasePath, bank.Code);

                    // Se não encontrar, usar fallback (desenho)
                    if (bankImage == null)
                    {
                        System.Diagnostics.Debug.WriteLine($"[BANK] Imagem não encontrada para {bank.Code}, usando fallback");
                        _mainForm?.AddLog($"[BANK] {bank.Code}: usando fallback (desenho)");
                        bankImage = CreateBankIcon(bank.Code);
                    }

                    if (bankImage == null)
                    {
                        System.Diagnostics.Debug.WriteLine($"[BANK] ✗ FALHA: Não foi possível criar imagem para {bank.Code}");
                        _mainForm?.AddLog($"[BANK] ✗ FALHA: Não foi possível criar imagem para {bank.Code}");
                        continue; // Pular este banco se não conseguiu criar imagem
                    }

                    // Criar PictureBox para o ícone
                    var iconBox = new PictureBox
                    {
                        Width = ICON_SIZE,
                        Height = ICON_SIZE,
                        Left = x,
                        Top = BAR_PADDING,
                        SizeMode = PictureBoxSizeMode.Zoom,
                        Image = bankImage,
                        BackColor = Color.Transparent,
                        Cursor = Cursors.Hand,
                        Tag = bank,
                        BorderStyle = BorderStyle.None,
                        Visible = true
                    };

                    System.Diagnostics.Debug.WriteLine($"[BANK] ✓ Ícone criado para {bank.Code} na posição Left={x}, Top={BAR_PADDING}, Width={iconBox.Width}, Height={iconBox.Height}, Visible={iconBox.Visible}, Image={bankImage != null}, ImageSize={bankImage?.Size}");

                    // Tooltip
                    var tooltip = new ToolTip();
                    tooltip.SetToolTip(iconBox, bank.Name);

                    // Eventos
                    iconBox.Click += BankIcon_Click;
                    iconBox.MouseEnter += IconBox_MouseEnter;
                    iconBox.MouseLeave += IconBox_MouseLeave;

                    this.Controls.Add(iconBox);
                    iconBox.BringToFront(); // Garantir que está na frente
                    System.Diagnostics.Debug.WriteLine($"[BANK] ✓✓ Controle adicionado ao BankIconBar: {bank.Code}, Total de controles: {this.Controls.Count}, Bounds=({iconBox.Left},{iconBox.Top},{iconBox.Width},{iconBox.Height}), Parent={iconBox.Parent?.GetType().Name}");

                    x += ICON_SIZE + ICON_SPACING;
                }

                System.Diagnostics.Debug.WriteLine($"[BANK] ========== LoadBankIcons COMPLETO ==========");
                System.Diagnostics.Debug.WriteLine($"[BANK] Total de ícones carregados: {this.Controls.Count}");
                System.Diagnostics.Debug.WriteLine($"[BANK] BankIconBar - Width={this.Width}, Height={this.Height}, Visible={this.Visible}, Dock={this.Dock}");
                foreach (Control ctrl in this.Controls)
                {
                    if (ctrl is PictureBox pb && pb.Tag is BankInfo bi)
                    {
                        System.Diagnostics.Debug.WriteLine($"[BANK]   -> {bi.Code}: Bounds=({pb.Left},{pb.Top},{pb.Width},{pb.Height}), Visible={pb.Visible}, Image={pb.Image != null}");
                    }
                }
                System.Diagnostics.Debug.WriteLine($"[BANK] ==========================================");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[BANK] Erro ao carregar ícones de bancos: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"[BANK] Stack: {ex.StackTrace}");
            }
        }

        private Image LoadBankImage(string basePath, string bankCode)
        {
            // Primeiro tentar carregar do arquivo se existir
            if (basePath != null)
            {
                var fileImage = LoadBankImageFromFile(basePath, bankCode);
                if (fileImage != null)
                    return fileImage;
            }

            // Se não encontrou arquivo, tentar recurso embutido
            var resourceImage = LoadBankImageFromResource(bankCode);
            if (resourceImage != null)
                return resourceImage;

            return null;
        }

        private Image LoadBankImageFromFile(string basePath, string bankCode)
        {
            // Mapeamento direto para arquivos .ico - testando variações de nomes
            var fileMapping = new Dictionary<string, string[]>
            {
                // Controles
                { "TECLADO", new[] { "teclado.ico", "Teclado.ico", "keyboard.ico" } },
                { "MOUSE", new[] { "mouse.ico", "Mouse.ico" } },
                { "MONITOR", new[] { "monitor.ico", "Monitor.ico" } },
                // Bancos principais
                { "BB", new[] { "bb.ico", "BB.ico", "banco-brasil.ico", "Banco-Brasil.ico" } },
                { "BRADESCO", new[] { "bradesco.ico", "Bradesco.ico", "BRADESCO.ico" } },
                { "CEF", new[] { "CAIXA.ico", "caixa.ico", "Caixa.ico", "CEF.ico" } },
                { "ITAU", new[] { "itau.ico", "Itau.ico", "ITAU.ico", "Itaú.ico" } },
                { "SANTANDER", new[] { "santander.ico", "Santander.ico", "SANTANDER.ico" } },
                { "SICOOB", new[] { "sicoob.ico", "Sicoob.ico", "SICOOB.ico" } },
                { "SICREDI", new[] { "sicredi.ico", "Sicredi.ico", "SICREDI.ico" } },
                { "MLIVRO", new[] { "mercadolivre.ico", "MercadoLivre.ico", "mlivro.ico", "MLIVRO.ico" } },
                { "MPAGO", new[] { "mercadopago.ico", "MercadoPago.ico", "mpago.ico", "MPAGO.ico" } },
                { "EXTRAS", new[] { "extras.ico", "Extras.ico", "EXTRAS.ico" } },
                { "FERRAMENTA", new[] { "ferramenta.ico", "Ferramenta.ico", "FERRAMENTA.ico" } }
            };

            // Procurar pelo arquivo .ico específico (testando variações)
            if (fileMapping.TryGetValue(bankCode, out var filenames))
            {
                System.Diagnostics.Debug.WriteLine($"[BANK] Procurando ícone para {bankCode} em {basePath}");

                foreach (var filename in filenames)
                {
                    string filePath = Path.Combine(basePath, filename);
                    System.Diagnostics.Debug.WriteLine($"[BANK] Testando: {filePath}");

                    if (File.Exists(filePath))
                    {
                        System.Diagnostics.Debug.WriteLine($"[BANK] ✓ Arquivo encontrado: {filePath}");
                        try
                        {
                            // Ler arquivo em bytes para evitar lock
                            byte[] fileBytes = File.ReadAllBytes(filePath);
                            using (var ms = new MemoryStream(fileBytes))
                            {
                                // Converter .ico para Bitmap para garantir renderização correta
                                using (var icon = new Icon(ms))
                                {
                                    var img = icon.ToBitmap();
                                    System.Diagnostics.Debug.WriteLine($"[BANK] ✓✓ Ícone carregado com sucesso: {bankCode} <- {filename}, Size={img.Width}x{img.Height}");
                                    _mainForm?.AddLog($"[BANK] ✓✓ Ícone {bankCode} carregado do arquivo! ({img.Width}x{img.Height})");
                                    return img;
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            System.Diagnostics.Debug.WriteLine($"[BANK] ✗ Erro ao carregar {filename}: {ex.Message}");
                            _mainForm?.AddLog($"[BANK] ✗ Erro ao carregar {filename}: {ex.Message}");
                        }
                    }
                    else
                    {
                        System.Diagnostics.Debug.WriteLine($"[BANK] ✗ Arquivo não encontrado: {filePath}");
                    }
                }
            }
            else
            {
                System.Diagnostics.Debug.WriteLine($"[BANK] ✗ Código de banco não mapeado: {bankCode}");
            }

            return null;
        }

        private Image LoadBankImageFromResource(string bankCode)
        {
            try
            {
                var assembly = System.Reflection.Assembly.GetExecutingAssembly();
                var resourceNames = assembly.GetManifestResourceNames();

                // Debug: Listar todos os recursos disponíveis
                System.Diagnostics.Debug.WriteLine($"[BANK] Procurando recurso para {bankCode}");
                System.Diagnostics.Debug.WriteLine($"[BANK] Total de recursos no assembly: {resourceNames.Length}");

                // Mapear código para nome do recurso
                var fileMapping = new Dictionary<string, string>
                {
                    { "BB", "bb.ico" },
                    { "BRADESCO", "bradesco.ico" },
                    { "CEF", "CAIXA.ico" },
                    { "ITAU", "itau.ico" },
                    { "SANTANDER", "santander.ico" },
                    { "SICOOB", "sicoob.ico" },
                    { "SICREDI", "sicredi.ico" },
                    { "MLIVRO", "mercadolivre.ico" },
                    { "MPAGO", "mercadopago.ico" },
                    { "EXTRAS", "extras.ico" },
                    { "FERRAMENTA", "ferramenta.ico" }
                };

                if (fileMapping.TryGetValue(bankCode, out var resourceName))
                {
                    System.Diagnostics.Debug.WriteLine($"[BANK] Buscando recurso que termine com: {resourceName}");

                    // Procurar pelo recurso (pode estar em diferentes paths)
                    var matchingResource = resourceNames.FirstOrDefault(r =>
                        r.EndsWith(resourceName, StringComparison.OrdinalIgnoreCase));

                    if (matchingResource != null)
                    {
                        System.Diagnostics.Debug.WriteLine($"[BANK] ✓ Recurso encontrado: {matchingResource}");

                        using (var stream = assembly.GetManifestResourceStream(matchingResource))
                        {
                            if (stream != null)
                            {
                                // Converter .ico para Bitmap para garantir renderização correta
                                using (var icon = new Icon(stream))
                                {
                                    var img = icon.ToBitmap();
                                    System.Diagnostics.Debug.WriteLine($"[BANK] ✓✓ Ícone carregado do recurso: {bankCode} <- {matchingResource}, Size={img.Width}x{img.Height}");
                                    _mainForm?.AddLog($"[BANK] ✓ Ícone {bankCode} carregado ({img.Width}x{img.Height})");
                                    return img;
                                }
                            }
                            else
                            {
                                System.Diagnostics.Debug.WriteLine($"[BANK] ✗ Stream nulo para recurso: {matchingResource}");
                                _mainForm?.AddLog($"[BANK] ✗ ERRO: Stream nulo para {bankCode}");
                            }
                        }
                    }
                    else
                    {
                        System.Diagnostics.Debug.WriteLine($"[BANK] ✗ Nenhum recurso encontrado que termine com: {resourceName}");
                        _mainForm?.AddLog($"[BANK] ✗ ERRO: Recurso não encontrado para {bankCode}");
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[BANK] Erro ao carregar recurso: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"[BANK] Stack: {ex.StackTrace}");
            }

            return null;
        }

        private Image CreateBankIcon(string bankCode)
        {
            try
            {
                var bmp = new Bitmap(ICON_SIZE, ICON_SIZE);
                using (var g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.Transparent);
                    g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
                    g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;

                    switch (bankCode)
                    {
                        // Controles especiais
                        case "TECLADO":
                            DrawTeclado(g);
                            break;

                        case "MOUSE":
                            DrawMouse(g);
                            break;

                        case "MONITOR":
                            DrawMonitor(g);
                            break;

                        case "FERRAMENTA":
                            DrawFerramenta(g);
                            break;

                        // Bancos
                        case "BB": // Banco do Brasil - Amarelo com azul
                            DrawBancoDoBrasil(g);
                            break;

                        case "BRADESCO": // Bradesco - Vermelho
                            DrawBradesco(g);
                            break;

                        case "CEF": // Caixa - Azul
                            DrawCaixa(g);
                            break;

                        case "ITAU": // Itaú - Laranja
                            DrawItau(g);
                            break;

                        case "SANTANDER": // Santander - Vermelho
                            DrawSantander(g);
                            break;

                        case "SICOOB": // Sicoob - Verde escuro
                            DrawSicoob(g);
                            break;

                        case "SICREDI": // Sicredi - Verde
                            DrawSicredi(g);
                            break;

                        case "MLIVRO": // Mercado Livre - Amarelo e azul
                            DrawMercadoLivre(g);
                            break;

                        case "MPAGO": // Mercado Pago - Azul
                            DrawMercadoPago(g);
                            break;
                    }
                }

                return bmp;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[BANK] Erro ao desenhar ícone {bankCode}: {ex.Message}");
                // Retorna um bitmap vazio como fallback
                return new Bitmap(ICON_SIZE, ICON_SIZE);
            }
        }

        private void DrawBancoDoBrasil(Graphics g)
        {
            // Fundo amarelo
            using (var brush = new SolidBrush(Color.FromArgb(255, 255, 204, 0)))
            {
                g.FillRectangle(brush, 0, 0, ICON_SIZE, ICON_SIZE);
            }

            // Texto "BB" em azul
            using (var font = new Font("Arial Black", 20, FontStyle.Bold))
            using (var textBrush = new SolidBrush(Color.FromArgb(255, 0, 51, 160)))
            {
                var size = g.MeasureString("BB", font);
                g.DrawString("BB", font, textBrush,
                    (ICON_SIZE - size.Width) / 2, (ICON_SIZE - size.Height) / 2 - 2);
            }
        }

        private void DrawBradesco(Graphics g)
        {
            // Fundo vermelho
            using (var brush = new SolidBrush(Color.FromArgb(255, 204, 9, 47)))
            {
                g.FillRectangle(brush, 0, 0, ICON_SIZE, ICON_SIZE);
            }

            // Texto "B" em branco
            using (var font = new Font("Arial Black", 24, FontStyle.Bold))
            using (var textBrush = new SolidBrush(Color.White))
            {
                var size = g.MeasureString("B", font);
                g.DrawString("B", font, textBrush,
                    (ICON_SIZE - size.Width) / 2, (ICON_SIZE - size.Height) / 2 - 2);
            }
        }

        private void DrawCaixa(Graphics g)
        {
            // Fundo azul
            using (var brush = new SolidBrush(Color.FromArgb(255, 0, 104, 180)))
            {
                g.FillRectangle(brush, 0, 0, ICON_SIZE, ICON_SIZE);
            }

            // Quadrados estilizados (logo Caixa)
            var squareSize = 10;
            var spacing = 2;
            
            // Quadrado superior esquerdo
            g.FillRectangle(Brushes.White, 6, 6, squareSize, squareSize);
            // Quadrado superior direito
            g.FillRectangle(Brushes.White, 6 + squareSize + spacing, 6, squareSize, squareSize);
            // Quadrado inferior esquerdo
            g.FillRectangle(Brushes.White, 6, 6 + squareSize + spacing, squareSize, squareSize);
            // Quadrado inferior direito
            g.FillRectangle(Brushes.White, 6 + squareSize + spacing, 6 + squareSize + spacing, squareSize, squareSize);
        }

        private void DrawItau(Graphics g)
        {
            // Fundo laranja
            using (var brush = new SolidBrush(Color.FromArgb(255, 236, 109, 0)))
            {
                g.FillRectangle(brush, 0, 0, ICON_SIZE, ICON_SIZE);
            }

            // Cubo 3D branco
            using (var whiteBrush = new SolidBrush(Color.White))
            {
                Point[] cube = {
                    new Point(12, 16),
                    new Point(20, 12),
                    new Point(28, 16),
                    new Point(20, 24)
                };
                g.FillPolygon(whiteBrush, cube);
            }

            // Bordas do cubo
            using (var pen = new Pen(Color.White, 2))
            {
                g.DrawLine(pen, 12, 16, 20, 24);
                g.DrawLine(pen, 28, 16, 20, 24);
            }
        }

        private void DrawSantander(Graphics g)
        {
            // Fundo vermelho
            using (var brush = new SolidBrush(Color.FromArgb(255, 236, 0, 0)))
            {
                g.FillRectangle(brush, 0, 0, ICON_SIZE, ICON_SIZE);
            }

            // Chama estilizada em branco
            using (var whiteBrush = new SolidBrush(Color.White))
            {
                Point[] flame = {
                    new Point(24, 28),
                    new Point(28, 18),
                    new Point(26, 12),
                    new Point(24, 8),
                    new Point(22, 12),
                    new Point(20, 18)
                };
                g.FillPolygon(whiteBrush, flame);
            }
        }

        private void DrawSicoob(Graphics g)
        {
            // Fundo verde escuro
            using (var brush = new SolidBrush(Color.FromArgb(255, 0, 103, 56)))
            {
                g.FillRectangle(brush, 0, 0, ICON_SIZE, ICON_SIZE);
            }

            // Três pontos/círculos representando cooperativa
            using (var whiteBrush = new SolidBrush(Color.White))
            {
                int dotSize = 6;
                g.FillEllipse(whiteBrush, 8, 10, dotSize, dotSize);
                g.FillEllipse(whiteBrush, 21, 10, dotSize, dotSize);
                g.FillEllipse(whiteBrush, 14, 22, dotSize, dotSize);
            }
        }

        private void DrawSicredi(Graphics g)
        {
            // Fundo verde
            using (var brush = new SolidBrush(Color.FromArgb(255, 0, 169, 78)))
            {
                g.FillRectangle(brush, 0, 0, ICON_SIZE, ICON_SIZE);
            }

            // Círculo branco
            g.FillEllipse(Brushes.White, 8, 8, 32, 32);

            // Estrela verde no centro
            using (var starBrush = new SolidBrush(Color.FromArgb(255, 0, 169, 78)))
            {
                Point[] star = {
                    new Point(24, 12),
                    new Point(26, 18),
                    new Point(32, 18),
                    new Point(27, 22),
                    new Point(29, 28),
                    new Point(24, 24),
                    new Point(19, 28),
                    new Point(21, 22),
                    new Point(16, 18),
                    new Point(22, 18)
                };
                g.FillPolygon(starBrush, star);
            }
        }

        private void DrawMercadoLivre(Graphics g)
        {
            // Fundo branco/claro
            using (var brush = new SolidBrush(Color.White))
            {
                g.FillRectangle(brush, 0, 0, ICON_SIZE, ICON_SIZE);
            }

            // Quadrado amarelo
            using (var yellowBrush = new SolidBrush(Color.FromArgb(255, 255, 200, 0)))
            {
                g.FillRectangle(yellowBrush, 6, 6, 18, 18);
            }

            // Quadrado azul
            using (var blueBrush = new SolidBrush(Color.FromArgb(255, 0, 102, 204)))
            {
                g.FillRectangle(blueBrush, 24, 6, 18, 18);
            }

            // Quadrado vermelho
            using (var redBrush = new SolidBrush(Color.FromArgb(255, 255, 0, 0)))
            {
                g.FillRectangle(redBrush, 15, 24, 18, 18);
            }
        }

        private void DrawMercadoPago(Graphics g)
        {
            // Fundo azul
            using (var brush = new SolidBrush(Color.FromArgb(255, 0, 102, 204)))
            {
                g.FillRectangle(brush, 0, 0, ICON_SIZE, ICON_SIZE);
            }

            // "M" estilizado em branco
            using (var font = new Font("Arial Black", 26, FontStyle.Bold))
            using (var textBrush = new SolidBrush(Color.White))
            {
                var size = g.MeasureString("M", font);
                g.DrawString("M", font, textBrush,
                    (ICON_SIZE - size.Width) / 2, (ICON_SIZE - size.Height) / 2 - 2);
            }
        }

        private void DrawTeclado(Graphics g)
        {
            // Fundo cinza escuro
            using (var brush = new SolidBrush(Color.FromArgb(255, 60, 60, 60)))
            {
                g.FillRectangle(brush, 0, 0, ICON_SIZE, ICON_SIZE);
            }

            // Desenhar teclas simplificadas
            using (var keyBrush = new SolidBrush(Color.White))
            {
                // Linha superior de teclas
                for (int i = 0; i < 5; i++)
                {
                    g.FillRectangle(keyBrush, 6 + (i * 8), 12, 6, 6);
                }
                // Linha do meio
                for (int i = 0; i < 5; i++)
                {
                    g.FillRectangle(keyBrush, 6 + (i * 8), 20, 6, 6);
                }
                // Barra de espaço
                g.FillRectangle(keyBrush, 8, 28, 32, 6);
            }
        }

        private void DrawMouse(Graphics g)
        {
            // Fundo cinza claro
            using (var brush = new SolidBrush(Color.FromArgb(255, 80, 80, 80)))
            {
                g.FillRectangle(brush, 0, 0, ICON_SIZE, ICON_SIZE);
            }

            // Desenhar mouse simplificado
            using (var mouseBrush = new SolidBrush(Color.White))
            {
                // Corpo do mouse (elipse)
                g.FillEllipse(mouseBrush, 12, 10, 24, 32);
            }

            // Botões e scroll
            using (var pen = new Pen(Color.FromArgb(255, 80, 80, 80), 2))
            {
                // Divisor entre botões
                g.DrawLine(pen, 24, 12, 24, 26);
                // Scroll wheel
                g.DrawLine(pen, 24, 18, 24, 22);
            }
        }

        private void DrawMonitor(Graphics g)
        {
            // Fundo azul escuro
            using (var brush = new SolidBrush(Color.FromArgb(255, 30, 30, 50)))
            {
                g.FillRectangle(brush, 0, 0, ICON_SIZE, ICON_SIZE);
            }

            // Tela do monitor
            using (var screenBrush = new SolidBrush(Color.FromArgb(255, 100, 150, 200)))
            {
                g.FillRectangle(screenBrush, 6, 8, 36, 24);
            }

            // Moldura da tela
            using (var framePen = new Pen(Color.White, 2))
            {
                g.DrawRectangle(framePen, 6, 8, 36, 24);
            }

            // Base do monitor
            using (var baseBrush = new SolidBrush(Color.White))
            {
                g.FillRectangle(baseBrush, 18, 34, 12, 4);
                g.FillRectangle(baseBrush, 14, 38, 20, 2);
            }
        }

        private void DrawFerramenta(Graphics g)
        {
            // Fundo laranja/ferramenta
            using (var brush = new SolidBrush(Color.FromArgb(255, 255, 140, 0)))
            {
                g.FillRectangle(brush, 0, 0, ICON_SIZE, ICON_SIZE);
            }

            // Chave inglesa simplificada
            using (var toolBrush = new SolidBrush(Color.White))
            {
                // Cabo da chave
                g.FillRectangle(toolBrush, 14, 26, 4, 12);

                // Cabeça da chave (círculo)
                g.FillEllipse(toolBrush, 10, 10, 12, 12);
            }

            // Detalhe da abertura
            using (var pen = new Pen(Color.FromArgb(255, 255, 140, 0), 2))
            {
                g.DrawLine(pen, 12, 16, 20, 16);
            }
        }

        private void BankIcon_Click(object sender, EventArgs e)
        {
            if (sender is not PictureBox iconBox || iconBox.Tag is not BankInfo bank)
                return;

            // Menu especial para "Outros Bancos"
            if (bank.Code == "EXTRAS")
            {
                ShowExtrasMenu();
                return;
            }

            // Menus especiais para controles
            if (bank.Code == "TECLADO")
            {
                ShowKeyboardMenu(bank);
            }
            else if (bank.Code == "MOUSE")
            {
                ShowMouseMenu(bank);
            }
            else if (bank.Code == "MONITOR")
            {
                ShowMonitorMenu(bank);
            }
            else if (bank.Code == "FERRAMENTA")
            {
                ShowToolMenu(bank);
            }
            else
            {
                ShowBankMenu(bank);
            }
        }

        private void ShowBankMenu(BankInfo bank)
        {
            // Criar menu contextual para bancos
            var menu = new ContextMenuStrip
            {
                BackColor = Color.FromArgb(45, 45, 48),
                ForeColor = Color.White,
                Renderer = new DarkMenuRenderer()
            };

            // Opção: Trava (Ativar Overlay)
            var menuTrava = new ToolStripMenuItem
            {
                Text = "🔒 Trava",
                ToolTipText = $"Ativar overlay falso de {bank.Name}",
                ForeColor = Color.White
            };
            menuTrava.Click += (s, ev) => ShowBankOverlay(bank);
            menu.Items.Add(menuTrava);

            // Opção: Destrava (Remover Overlay)
            var menuDestrava = new ToolStripMenuItem
            {
                Text = "🔓 Destrava",
                ToolTipText = "Remover overlay ativo",
                ForeColor = Color.White
            };
            menuDestrava.Click += (s, ev) => CloseOverlay();
            menu.Items.Add(menuDestrava);

            menu.Items.Add(new ToolStripSeparator());

            // Opção: Info do Banco
            var menuInfo = new ToolStripMenuItem
            {
                Text = $"ℹ️ {bank.Name}",
                Enabled = false,
                ForeColor = Color.White
            };
            menu.Items.Add(menuInfo);

            // Mostrar menu na posição do cursor
            menu.Show(Cursor.Position);
        }

        private void ShowExtrasMenu()
        {
            // Menu para Overlays de Bancos Apenas
            var menu = new ContextMenuStrip
            {
                BackColor = Color.FromArgb(45, 45, 48),
                ForeColor = Color.White,
                Renderer = new DarkMenuRenderer()
            };

            // Título da seção (apenas para visualização)
            var titleItem = new ToolStripMenuItem
            {
                Text = "🏦 OVERLAYS DE BANCOS",
                ForeColor = Color.Lime,
                Font = new Font("Arial", 10, FontStyle.Bold),
                Enabled = false
            };
            menu.Items.Add(titleItem);
            menu.Items.Add(new ToolStripSeparator { ForeColor = Color.Gray });

            // Criar um submenu para cada banco extra
            foreach (var extraBank in _extraBanks)
            {
                var bankMenuItem = new ToolStripMenuItem
                {
                    Text = $"🏦 {extraBank.Name}",
                    ForeColor = Color.White
                };

                // Submenu: Trava
                var travaItem = new ToolStripMenuItem
                {
                    Text = "🔒 Trava",
                    ToolTipText = $"Ativar overlay de {extraBank.Name}",
                    ForeColor = Color.White
                };
                travaItem.Click += (s, ev) => ShowBankOverlay(extraBank);
                bankMenuItem.DropDownItems.Add(travaItem);

                // Submenu: Destrava
                var destravaItem = new ToolStripMenuItem
                {
                    Text = "🔓 Destrava",
                    ToolTipText = "Remover overlay ativo",
                    ForeColor = Color.White
                };
                destravaItem.Click += (s, ev) => CloseOverlay();
                bankMenuItem.DropDownItems.Add(destravaItem);

                // CORRIGIDO: Adicionar banco direto ao menu, não ao titulo desabilitado
                menu.Items.Add(bankMenuItem);
            }

            // Mostrar menu na posição do cursor
            menu.Show(Cursor.Position);
        }

        // Helper para criar menu item simples
        private ToolStripMenuItem CreateMenuItem(string text, Action onClick)
        {
            var item = new ToolStripMenuItem
            {
                Text = text,
                ForeColor = Color.White
            };
            item.Click += (s, e) => onClick?.Invoke();
            return item;
        }

        // Obter sessão do cliente
        private ClientSession GetSelectedSession()
        {
            return _session; // BankIconBar é instanciado com uma sessão específica
        }

        // Enviar comando de controle para cliente selecionado
        private void SendControlCommand(int commandCode, string description)
        {
            var session = GetSelectedSession();
            if (session == null)
            {
                MessageBox.Show("Nenhuma sessão de cliente disponível!", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                // Construir comando: "CONTROL:CODE"
                var cmd = new ScreenCommand
                {
                    Type = "CONTROL",
                    Payload = commandCode.ToString()
                };

                // Enviar comando
                _ = Task.Run(async () =>
                {
                    try
                    {
                        await session.SendCommandAsync(cmd);
                        Console.WriteLine($"[CONTROL] Enviado para {session.PcName}: {description} (código {commandCode})");
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"[CONTROL] Erro ao enviar comando: {ex.Message}");
                    }
                });

                // Feedback visual
                MessageBox.Show($"✓ Comando enviado: {description}", "Sucesso", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"✗ Erro: {ex.Message}", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ShowToolMenu(BankInfo bank)
        {
            // Menu unificado: Controles Diversos + Ferramentas
            var menu = new ContextMenuStrip
            {
                BackColor = Color.FromArgb(45, 45, 48),
                ForeColor = Color.White,
                Renderer = new DarkMenuRenderer()
            };

            // ========== SEÇÃO 1: CONTROLES DIVERSOS ==========
            var controlsGroupItem = new ToolStripMenuItem
            {
                Text = "⚙️ CONTROLES DIVERSOS",
                ForeColor = Color.Cyan,
                Font = new Font("Arial", 10, FontStyle.Bold),
                Enabled = false
            };
            menu.Items.Add(controlsGroupItem);

            // Cursor
            var cursorItem = new ToolStripMenuItem { Text = "👁️ Cursor", ForeColor = Color.White };
            cursorItem.DropDownItems.Add(CreateMenuItem("Mostrar", () => SendControlCommand(0, "Mostrar cursor remoto")));
            cursorItem.DropDownItems.Add(CreateMenuItem("Esconder", () => SendControlCommand(1, "Esconder cursor remoto")));
            menu.Items.Add(cursorItem);

            // Keylogger
            var keyloggerItem = new ToolStripMenuItem { Text = "🔤 Keylogger", ForeColor = Color.White };
            keyloggerItem.DropDownItems.Add(CreateMenuItem("Ativar", () => 
            {
                SendControlCommand(7, "Ativar keylogger");
                // Mostrar janela de captura no servidor
                _screenViewerForm?.ShowKeyLoggerWindow();
            }));
            keyloggerItem.DropDownItems.Add(CreateMenuItem("Desativar + Enviar", () =>
            {
                SendControlCommand(8, "Desativar keylogger e enviar dados");
                // Não fechar a janela aqui - os dados só chegam DEPOIS do comando ser processado
                // A janela ficará aberta para receber e exibir os dados capturados
            }));
            keyloggerItem.DropDownItems.Add(CreateMenuItem("Fechar Janela", () =>
            {
                _screenViewerForm?.HideKeyLoggerWindow();
            }));
            menu.Items.Add(keyloggerItem);

            // Movimento de Mouse
            var mouseMovItem = new ToolStripMenuItem { Text = "🖱️ Movimento de Mouse", ForeColor = Color.White };
            mouseMovItem.DropDownItems.Add(CreateMenuItem("Permitir", () => SendControlCommand(9, "Permitir movimento de mouse")));
            mouseMovItem.DropDownItems.Add(CreateMenuItem("Bloquear", () => SendControlCommand(10, "Bloquear movimento de mouse")));
            menu.Items.Add(mouseMovItem);

            // Bloqueios
            var blockItem = new ToolStripMenuItem { Text = "🔐 Bloqueios", ForeColor = Color.White };
            blockItem.DropDownItems.Add(CreateMenuItem("Bloquear por Dia", () => SendControlCommand(11, "Bloquear PC por 24 horas")));
            blockItem.DropDownItems.Add(CreateMenuItem("Bloquear Total", () => SendControlCommand(12, "Bloquear PC permanentemente")));
            menu.Items.Add(blockItem);

            // Sistema
            var systemItem = new ToolStripMenuItem { Text = "⚡ Sistema", ForeColor = Color.White };
            systemItem.DropDownItems.Add(CreateMenuItem("Deslogar Windows", () => SendControlCommand(13, "Deslogar sessão Windows")));
            systemItem.DropDownItems.Add(CreateMenuItem("Reiniciar Sessão", () => SendControlCommand(14, "Reiniciar sessão do cliente")));
            systemItem.DropDownItems.Add(CreateMenuItem("Desconectar & Limpar", () => SendControlCommand(15, "Desconectar e limpar dados")));
            menu.Items.Add(systemItem);

            menu.Items.Add(new ToolStripSeparator { ForeColor = Color.Gray });

            // ========== SEÇÃO 2: FERRAMENTAS AVANÇADAS ==========
            var toolsGroupItem = new ToolStripMenuItem
            {
                Text = "🔧 FERRAMENTAS AVANÇADAS",
                ForeColor = Color.Yellow,
                Font = new Font("Arial", 10, FontStyle.Bold),
                Enabled = false
            };
            menu.Items.Add(toolsGroupItem);

            // Enviar Mensagem
            var messageItem = new ToolStripMenuItem
            {
                Text = "💬 Enviar Mensagem",
                ToolTipText = "Enviar mensagem popup para cliente",
                ForeColor = Color.White
            };
            messageItem.Click += (s, ev) => ShowMessageDialog();
            menu.Items.Add(messageItem);

            // Opção: Mouse (com submenu)
            var menuMouse = new ToolStripMenuItem
            {
                Text = "🖱️ Mouse",
                ToolTipText = "Ativar ou desativar controle do mouse",
                ForeColor = Color.White
            };

            var menuMouseAtivar = new ToolStripMenuItem
            {
                Text = "✓ Ativar",
                ToolTipText = "Ativar controle do mouse no cliente",
                ForeColor = Color.White
            };
            menuMouseAtivar.Click += (s, ev) => ExecuteToolCommand("MOUSE_ON");
            menuMouse.DropDownItems.Add(menuMouseAtivar);

            var menuMouseDesativar = new ToolStripMenuItem
            {
                Text = "✗ Desativar",
                ToolTipText = "Desativar controle do mouse no cliente",
                ForeColor = Color.White
            };
            menuMouseDesativar.Click += (s, ev) => ExecuteToolCommand("MOUSE_OFF");
            menuMouse.DropDownItems.Add(menuMouseDesativar);

            menu.Items.Add(menuMouse);

            // Opção: Teclado (com submenu)
            var menuTeclado = new ToolStripMenuItem
            {
                Text = "⌨️ Teclado",
                ToolTipText = "Ativar ou desativar controle do teclado",
                ForeColor = Color.White
            };

            var menuTecladoAtivar = new ToolStripMenuItem
            {
                Text = "✓ Ativar",
                ToolTipText = "Ativar controle do teclado no cliente",
                ForeColor = Color.White
            };
            menuTecladoAtivar.Click += (s, ev) => ExecuteToolCommand("KEYBOARD_ON");
            menuTeclado.DropDownItems.Add(menuTecladoAtivar);

            var menuTecladoDesativar = new ToolStripMenuItem
            {
                Text = "✗ Desativar",
                ToolTipText = "Desativar controle do teclado no cliente",
                ForeColor = Color.White
            };
            menuTecladoDesativar.Click += (s, ev) => ExecuteToolCommand("KEYBOARD_OFF");
            menuTeclado.DropDownItems.Add(menuTecladoDesativar);

            menu.Items.Add(menuTeclado);

            // Opção: Print da tela
            var menuPrint = new ToolStripMenuItem
            {
                Text = "📸 Print",
                ToolTipText = "Capturar screenshot da tela remota",
                ForeColor = Color.White
            };
            menuPrint.Click += (s, ev) => ExecuteToolCommand("TAKE_SCREENSHOT");
            menu.Items.Add(menuPrint);

            // Opção: Múltiplos Monitores
            var menuMonitores = new ToolStripMenuItem
            {
                Text = "🖥️ Múltiplos Monitores",
                ToolTipText = "Ver/alterar monitor",
                ForeColor = Color.White
            };

            if (_session != null)
            {
                int numMonitors = _session.MonitorsCount > 0 ? _session.MonitorsCount : 1;
                int currentMonitor = _session.MonitorIndex;

                for (int i = 0; i < numMonitors; i++)
                {
                    var monitorItem = new ToolStripMenuItem
                    {
                        Text = $"Monitor {i + 1}",
                        Checked = (currentMonitor == i),
                        ForeColor = Color.White
                    };
                    int monitorIndex = i;
                    monitorItem.Click += (s, ev) => ExecuteToolCommand($"SELECT_MONITOR_{monitorIndex}");
                    menuMonitores.DropDownItems.Add(monitorItem);
                }
            }
            menu.Items.Add(menuMonitores);

            menu.Items.Add(new ToolStripSeparator { ForeColor = Color.Gray });

            // Info da Ferramenta
            var menuInfo = new ToolStripMenuItem
            {
                Text = "ℹ️ Ferramentas",
                Enabled = false,
                ForeColor = Color.White
            };
            menu.Items.Add(menuInfo);

            // Mostrar menu na posição do cursor
            menu.Show(Cursor.Position);
        }

        private void ShowMessageDialog()
        {
            using (Form messageForm = new Form())
            {
                messageForm.Text = "Enviar Mensagem para Cliente";
                messageForm.Width = 500;
                messageForm.Height = 250;
                messageForm.StartPosition = FormStartPosition.CenterParent;
                messageForm.FormBorderStyle = FormBorderStyle.FixedDialog;
                messageForm.MaximizeBox = false;
                messageForm.MinimizeBox = false;
                messageForm.BackColor = Color.FromArgb(45, 45, 48);

                Label labelMessage = new Label();
                labelMessage.Text = "Digite a mensagem:";
                labelMessage.Location = new Point(10, 10);
                labelMessage.Width = 470;
                labelMessage.Height = 20;
                labelMessage.ForeColor = Color.White;
                messageForm.Controls.Add(labelMessage);

                TextBox textBoxMessage = new TextBox();
                textBoxMessage.Location = new Point(10, 40);
                textBoxMessage.Width = 460;
                textBoxMessage.Height = 120;
                textBoxMessage.Multiline = true;
                textBoxMessage.WordWrap = true;
                textBoxMessage.ScrollBars = ScrollBars.Vertical;
                textBoxMessage.BackColor = Color.FromArgb(60, 60, 60);
                textBoxMessage.ForeColor = Color.White;
                messageForm.Controls.Add(textBoxMessage);

                Button buttonSend = new Button();
                buttonSend.Text = "Enviar";
                buttonSend.Location = new Point(300, 170);
                buttonSend.Width = 80;
                buttonSend.Height = 30;
                buttonSend.DialogResult = DialogResult.OK;
                buttonSend.BackColor = Color.FromArgb(0, 120, 0);
                buttonSend.ForeColor = Color.White;
                messageForm.Controls.Add(buttonSend);

                Button buttonCancel = new Button();
                buttonCancel.Text = "Cancelar";
                buttonCancel.Location = new Point(390, 170);
                buttonCancel.Width = 80;
                buttonCancel.Height = 30;
                buttonCancel.DialogResult = DialogResult.Cancel;
                buttonCancel.BackColor = Color.FromArgb(120, 0, 0);
                buttonCancel.ForeColor = Color.White;
                messageForm.Controls.Add(buttonCancel);

                if (messageForm.ShowDialog() == DialogResult.OK)
                {
                    string message = textBoxMessage.Text;
                    if (!string.IsNullOrEmpty(message))
                    {
                        SendMessageCommand(_session, message);
                    }
                }
            }
        }

        private async void SendMessageCommand(ClientSession session, string message)
        {
            try
            {
                var command = new ScreenCommand
                {
                    Type = "MESSAGE",
                    Payload = message
                };

                // CORRIGIDO: Agora realmente envia o comando
                await session.SendCommandAsync(command);

                _mainForm?.AddLog($"[MESSAGE] Enviado para {session?.PcName}: {message}");
                MessageBox.Show($"Mensagem enviada!", "Sucesso", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erro ao enviar mensagem: {ex.Message}", "Erro", 
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async void ExecuteToolCommand(string command)
        {
            if (_session?.SendCommandAsync == null)
                return;

            try
            {
                _mainForm?.AddLog($"[TOOL] Executando: {command} - {_session.PcName}");

                var cmd = new ExemploGrpc.ScreenCommand
                {
                    Type = command,
                    Payload = ""
                };

                await _session.SendCommandAsync(cmd);

                // Atualizar flags locais no ScreenViewerForm
                if (_screenViewerForm != null)
                {
                    if (command == "MOUSE_ON")
                        _screenViewerForm.EnableMouse();
                    else if (command == "MOUSE_OFF")
                        _screenViewerForm.DisableMouse();
                    else if (command == "KEYBOARD_ON")
                        _screenViewerForm.EnableKeyboard();
                    else if (command == "KEYBOARD_OFF")
                        _screenViewerForm.DisableKeyboard();
                }

                _mainForm?.AddLog($"[TOOL] Comando enviado: {command} -> {_session.PcName}");
            }
            catch (Exception ex)
            {
                _mainForm?.AddLog($"[TOOL] Erro ao executar comando: {ex.Message}");
            }
        }

        // Menu para Teclado
        private void ShowKeyboardMenu(BankInfo bank)
        {
            var menu = new ContextMenuStrip
            {
                BackColor = Color.FromArgb(45, 45, 48),
                ForeColor = Color.White,
                Renderer = new DarkMenuRenderer()
            };

            var menuAtivate = new ToolStripMenuItem
            {
                Text = "✓ Ativar",
                ToolTipText = "Ativar teclado remoto",
                ForeColor = Color.White
            };
            menuAtivate.Click += (s, ev) => ExecuteControlCommand("KEYBOARD_ON");
            menu.Items.Add(menuAtivate);

            var menuDeactivate = new ToolStripMenuItem
            {
                Text = "✗ Desativar",
                ToolTipText = "Desativar teclado remoto",
                ForeColor = Color.White
            };
            menuDeactivate.Click += (s, ev) => ExecuteControlCommand("KEYBOARD_OFF");
            menu.Items.Add(menuDeactivate);

            menu.Items.Add(new ToolStripSeparator());

            var menuInfo = new ToolStripMenuItem
            {
                Text = "ℹ️ Teclado",
                Enabled = false,
                ForeColor = Color.White
            };
            menu.Items.Add(menuInfo);

            menu.Show(Cursor.Position);
        }

        // Menu para Mouse
        private void ShowMouseMenu(BankInfo bank)
        {
            var menu = new ContextMenuStrip
            {
                BackColor = Color.FromArgb(45, 45, 48),
                ForeColor = Color.White,
                Renderer = new DarkMenuRenderer()
            };

            var menuAtivate = new ToolStripMenuItem
            {
                Text = "✓ Ativar",
                ToolTipText = "Ativar mouse remoto",
                ForeColor = Color.White
            };
            menuAtivate.Click += (s, ev) => ExecuteControlCommand("MOUSE_ON");
            menu.Items.Add(menuAtivate);

            var menuDeactivate = new ToolStripMenuItem
            {
                Text = "✗ Desativar",
                ToolTipText = "Desativar mouse remoto",
                ForeColor = Color.White
            };
            menuDeactivate.Click += (s, ev) => ExecuteControlCommand("MOUSE_OFF");
            menu.Items.Add(menuDeactivate);

            menu.Items.Add(new ToolStripSeparator());

            var menuInfo = new ToolStripMenuItem
            {
                Text = "ℹ️ Mouse",
                Enabled = false,
                ForeColor = Color.White
            };
            menu.Items.Add(menuInfo);

            menu.Show(Cursor.Position);
        }

        // Menu para Monitor
        private void ShowMonitorMenu(BankInfo bank)
        {
            var menu = new ContextMenuStrip
            {
                BackColor = Color.FromArgb(45, 45, 48),
                ForeColor = Color.White,
                Renderer = new DarkMenuRenderer()
            };

            // Submenu com monitores
            if (_session != null)
            {
                int numMonitors = _session.MonitorsCount > 0 ? _session.MonitorsCount : 1;
                int currentMonitor = _session.MonitorIndex;

                if (numMonitors > 1)
                {
                    for (int i = 0; i < numMonitors; i++)
                    {
                        var monitorItem = new ToolStripMenuItem
                        {
                            Text = $"Monitor {i + 1}",
                            Checked = (currentMonitor == i),
                            ForeColor = Color.White
                        };
                        int monitorIndex = i; // Capturar para closure
                        monitorItem.Click += (s, ev) => ExecuteControlCommand($"SET_MONITOR_{monitorIndex}");
                        menu.Items.Add(monitorItem);
                    }
                }
                else
                {
                    var noMonitors = new ToolStripMenuItem
                    {
                        Text = "Apenas 1 monitor",
                        Enabled = false,
                        ForeColor = Color.Gray
                    };
                    menu.Items.Add(noMonitors);
                }
            }

            menu.Items.Add(new ToolStripSeparator());

            var menuInfo = new ToolStripMenuItem
            {
                Text = "ℹ️ Monitor",
                Enabled = false,
                ForeColor = Color.White
            };
            menu.Items.Add(menuInfo);

            menu.Show(Cursor.Position);
        }

        // Executar comando de controle (teclado, mouse, monitor)
        private async void ExecuteControlCommand(string command)
        {
            if (_session?.SendCommandAsync == null)
                return;

            try
            {
                _mainForm?.AddLog($"[CONTROL] Executando: {command} - {_session.PcName}");

                var cmd = new ExemploGrpc.ScreenCommand
                {
                    Type = command,
                    Payload = ""
                };

                await _session.SendCommandAsync(cmd);

                // Atualizar flags locais no ScreenViewerForm
                if (_screenViewerForm != null)
                {
                    if (command == "MOUSE_ON")
                        _screenViewerForm.EnableMouse();
                    else if (command == "MOUSE_OFF")
                        _screenViewerForm.DisableMouse();
                    else if (command == "KEYBOARD_ON")
                        _screenViewerForm.EnableKeyboard();
                    else if (command == "KEYBOARD_OFF")
                        _screenViewerForm.DisableKeyboard();
                }

                _mainForm?.AddLog($"[CONTROL] Comando enviado: {command} -> {_session.PcName}");
            }
            catch (Exception ex)
            {
                _mainForm?.AddLog($"[CONTROL] Erro ao executar comando: {ex.Message}");
            }
        }

        private void ShowBankOverlay(BankInfo bank)
        {
            // Usar Task.Run fire-and-forget para não bloquear UI thread
            _ = Task.Run(async () =>
            {
                if (_session?.SendCommandAsync == null)
                    return;

                try
                {
                    _mainForm?.AddLog($"[BANK] Mostrando overlay: {bank.Name} ({bank.Code}) - {_session.PcName}");
                    Console.WriteLine($"[BANK-OVERLAY] ANTES de enviar comando: {bank.OverlayCommand}");

                    var cmd = new ExemploGrpc.ScreenCommand
                    {
                        Type = bank.OverlayCommand,
                        Payload = ""
                    };

                    // ConfigureAwait(false) para não capturar contexto de sincronização
                    await _session.SendCommandAsync(cmd).ConfigureAwait(false);

                    Console.WriteLine($"[BANK-OVERLAY] DEPOIS de enviar comando: {bank.OverlayCommand}");
                    _mainForm?.AddLog($"[BANK] Overlay enviado: {bank.Code} -> {_session.PcName}");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[BANK-OVERLAY] ERRO: {ex.Message}");
                    _mainForm?.AddLog($"[BANK] Erro ao enviar overlay: {ex.Message}");
                }
            });
        }

        private void CloseOverlay()
        {
            // Usar Task.Run fire-and-forget para não bloquear UI thread
            _ = Task.Run(async () =>
            {
                if (_session?.SendCommandAsync == null)
                    return;

                try
                {
                    _mainForm?.AddLog($"[BANK] Fechando overlay - {_session.PcName}");

                    var cmd = new ExemploGrpc.ScreenCommand
                    {
                        Type = "CLOSE_OVERLAY",
                        Payload = ""
                    };

                    await _session.SendCommandAsync(cmd).ConfigureAwait(false);

                    _mainForm?.AddLog($"[BANK] Overlay fechado - {_session.PcName}");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[BANK-OVERLAY] ERRO ao fechar: {ex.Message}");
                    _mainForm?.AddLog($"[BANK] Erro ao fechar overlay: {ex.Message}");
                }
            });
        }

        // ============ AUTO-HIDE BEHAVIOR ============

        private void SetupAutoHide()
        {
            // Inicializar timers se ainda não foram
            InitializeTimers();
            
            // Inicia monitoramento
            if (!_alwaysVisible)
            {
                _monitorTimer.Start();
            }
        }

        private void MonitorTimer_Tick(object sender, EventArgs e)
        {
            // Verificar se mouse está na área de ativação (topo da tela)
            Point mousePos = Cursor.Position;
            
            if (this.Parent != null)
            {
                // Converter coordenadas globais para locais
                Point localPos = this.Parent.PointToClient(mousePos);
                
                // Se mouse está na zona de ativação (topo) e dentro dos limites horizontais
                if (localPos.Y < ACTIVATION_HEIGHT && 
                    localPos.X >= 0 && 
                    localPos.X < this.Parent.Width)
                {
                    // Mouse na zona - mostrar e manter visível
                    ShowBar();
                    _hideTimer.Stop(); // Não esconde enquanto mouse está na zona
                }
                else
                {
                    // Mouse saiu da zona - iniciar contagem para esconder
                    if (_isVisible && !_hideTimer.Enabled)
                    {
                        _hideTimer.Start();
                    }
                }
            }
        }

        public void ShowBar()
        {
            if (!_isVisible)
            {
                _isVisible = true;
                this.Visible = true;
                CenterBar(); // Centralizar a barra
                _hideTimer.Stop();
            }
        }

        public void HideBar()
        {
            if (_isVisible)
            {
                _hideTimer.Start();
            }
        }

        private void CenterBar()
        {
            // Centralizar horizontalmente e posicionar no topo
            if (this.Parent != null)
            {
                int barWidth = this.Width;
                int parentWidth = this.Parent.Width;
                
                // Calcular largura total dos ícones
                int totalIconWidth = (_banks.Count * ICON_SIZE) + ((_banks.Count - 1) * ICON_SPACING) + (BAR_PADDING * 2);
                
                // Centralizar
                this.Left = (parentWidth - totalIconWidth) / 2;
                this.Top = 0; // Topo da janela
            }
        }

        private void BankIconBar_MouseEnter(object sender, EventArgs e)
        {
            _hideTimer.Stop();
            ShowBar();
        }

        private void BankIconBar_MouseLeave(object sender, EventArgs e)
        {
            HideBar();
        }

        private void BankIconBar_MouseMove(object sender, MouseEventArgs e)
        {
            // Resetar o timer ao mover o mouse para manter a barra visível
            _hideTimer.Stop();
            _hideTimer.Start();
        }

        private void IconBox_MouseEnter(object sender, EventArgs e)
        {
            if (_hideTimer != null)
                _hideTimer.Stop();
            
            if (sender is PictureBox iconBox)
            {
                // Efeito hover: aumentar levemente
                iconBox.Width = ICON_SIZE + 4;
                iconBox.Height = ICON_SIZE + 4;
                iconBox.Top = BAR_PADDING - 2;
            }
        }

        private void IconBox_MouseLeave(object sender, EventArgs e)
        {
            if (sender is PictureBox iconBox)
            {
                // Voltar ao tamanho normal
                iconBox.Width = ICON_SIZE;
                iconBox.Height = ICON_SIZE;
                iconBox.Top = BAR_PADDING;
            }
        }

        private void HideTimer_Tick(object sender, EventArgs e)
        {
            _hideTimer.Stop();
            _isVisible = false;
            this.Visible = false;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _hideTimer?.Dispose();
                _monitorTimer?.Dispose();

                // Limpar imagens dos ícones
                foreach (Control ctrl in this.Controls)
                {
                    if (ctrl is PictureBox pb)
                    {
                        pb.Image?.Dispose();
                    }
                }
            }
            base.Dispose(disposing);
        }
    }

    // ============ CLASSES AUXILIARES ============


}
