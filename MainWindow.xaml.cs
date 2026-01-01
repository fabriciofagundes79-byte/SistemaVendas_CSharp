using System.Windows;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using System;
using System.Windows.Threading;
using System.Linq;
using System.Text;
using System.Collections.Generic;

// Aliases para evitar ambiguidades com WinForms
using MessageBox = System.Windows.MessageBox;

namespace SistemaVendas
{
    public partial class MainWindow : Window
    {
        private DashboardDAL _dashboardDal = new DashboardDAL();
        private DispatcherTimer? _timerExterno;

        public MainWindow()
        {
            InitializeComponent();
            
            CarregarDashboard();
            ExibirInformacoesSessao();
            IniciarTimerInformacoesExternas();
            _ = CarregarInformacoesExternas(); // Chamada assíncrona inicial
            VerificarDespesasVencidas();
        }

        private void VerificarDespesasVencidas()
        {
            DespesaDAL despesaDal = new DespesaDAL();
            int vencidas = despesaDal.ContarVencidas();
            if (vencidas > 0)
            {
                MessageBox.Show($"Atenção! Existem {vencidas} despesa(s) VENCIDA(S) no sistema.\nVerifique o módulo de Gerenciamento de Despesas.", 
                    "Alerta de Vencimento", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void IniciarTimerInformacoesExternas()
        {
            _timerExterno = new DispatcherTimer();
            _timerExterno.Interval = TimeSpan.FromMinutes(30); // Atualiza a cada 30 min
            _timerExterno.Tick += (s, e) => _ = CarregarInformacoesExternas();
            _timerExterno.Start();
        }

        private async Task CarregarInformacoesExternas()
        {
            try
            {
                using (HttpClient client = new HttpClient())
                {
                    client.DefaultRequestHeaders.Add("User-Agent", "C# App");

                    double lat = -23.5505; // Default SP
                    double lon = -46.6333;
                    string cidade = "São Paulo, SP";

                    // Tentar carregar localização salva (simulado por enquanto, pode usar um arquivo de config)
                    bool localizacaoManual = false;
                    string configPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "config_local.txt");
                    
                    if (System.IO.File.Exists(configPath))
                    {
                        var parts = System.IO.File.ReadAllText(configPath).Split('|');
                        if (parts.Length >= 3)
                        {
                            cidade = parts[0];
                            double.TryParse(parts[1], System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out lat);
                            double.TryParse(parts[2], System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out lon);
                            localizacaoManual = true;
                        }
                    }

                    if (!localizacaoManual)
                    {
                        // 1. Localização por IP (Geolocalização Grátis) como fallback
                        try
                        {
                            var responseGeo = await client.GetStringAsync("http://ip-api.com/json/");
                            using (JsonDocument docGeo = JsonDocument.Parse(responseGeo))
                            {
                                if (docGeo.RootElement.GetProperty("status").GetString() == "success")
                                {
                                    lat = docGeo.RootElement.GetProperty("lat").GetDouble();
                                    lon = docGeo.RootElement.GetProperty("lon").GetDouble();
                                    var city = docGeo.RootElement.GetProperty("city").GetString();
                                    var region = docGeo.RootElement.GetProperty("region").GetString();
                                    cidade = $"{city}, {region}";
                                }
                            }
                        }
                        catch { /* Mantém default ou manual */ }
                    }

                    // 2. Cotações Dólar/Euro
                    try
                    {
                        var responseCambio = await client.GetStringAsync("https://economia.awesomeapi.com.br/json/last/USD-BRL,EUR-BRL");
                        using (JsonDocument doc = JsonDocument.Parse(responseCambio))
                        {
                            var usd = doc.RootElement.GetProperty("USDBRL").GetProperty("bid").GetString();
                            var eur = doc.RootElement.GetProperty("EURBRL").GetProperty("bid").GetString();

                            if (decimal.TryParse(usd, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out decimal vUsd))
                                lblDolar.Text = vUsd.ToString("C2");

                            if (decimal.TryParse(eur, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out decimal vEur))
                                lblEuro.Text = vEur.ToString("C2");
                        }
                    }
                    catch { lblDolar.Text = "Erro"; lblEuro.Text = "Erro"; }

                    // 3. Tempo (Usando coordenadas detectadas ou manuais)
                    try
                    {
                        var responseTempo = await client.GetStringAsync($"https://api.open-meteo.com/v1/forecast?latitude={lat.ToString(System.Globalization.CultureInfo.InvariantCulture)}&longitude={lon.ToString(System.Globalization.CultureInfo.InvariantCulture)}&current_weather=true");
                        using (JsonDocument doc = JsonDocument.Parse(responseTempo))
                        {
                            var temp = doc.RootElement.GetProperty("current_weather").GetProperty("temperature").GetDouble();
                            var code = doc.RootElement.GetProperty("current_weather").GetProperty("weathercode").GetInt32();
                            
                            string condicao = TraduzirCodigoTempo(code);
                            lblTempo.Text = $"{temp:N1}°C - {condicao}";
                            lblCidade.Text = $"📍 {cidade}";
                        }
                    }
                    catch { lblTempo.Text = "Indisponível"; }
                }
            }
            catch (Exception)
            {
                lblDolar.Text = "Erro";
                lblEuro.Text = "Erro";
                lblTempo.Text = "Indisponível";
            }
        }

        private async void btnConfigurarLocal_Click(object sender, RoutedEventArgs e)
        {
            // Diálogo simples para entrada de cidade
            string cidadeBusca = Microsoft.VisualBasic.Interaction.InputBox("Digite o nome da sua cidade e UF (ex: Londrina, PR):", "Configurar Localização", "");
            
            if (string.IsNullOrWhiteSpace(cidadeBusca)) return;

            try
            {
                using (HttpClient client = new HttpClient())
                {
                    client.DefaultRequestHeaders.Add("User-Agent", "C# App");
                    
                    // Buscar coordenadas via Nominatim (OpenStreetMap)
                    var response = await client.GetStringAsync($"https://nominatim.openstreetmap.org/search?q={Uri.EscapeDataString(cidadeBusca)}&format=json&limit=1");
                    using (JsonDocument doc = JsonDocument.Parse(response))
                    {
                        if (doc.RootElement.GetArrayLength() > 0)
                        {
                            var first = doc.RootElement[0];
                            string lat = first.GetProperty("lat").GetString();
                            string lon = first.GetProperty("lon").GetString();
                            string displayName = first.GetProperty("display_name").GetString().Split(',')[0].Trim();

                            // Salvar configuração
                            string configPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "config_local.txt");
                            System.IO.File.WriteAllText(configPath, $"{cidadeBusca}|{lat}|{lon}");

                            MessageBox.Show($"Localização alterada para: {cidadeBusca}", "Sucesso");
                            _ = CarregarInformacoesExternas(); // Recarregar com novo local
                        }
                        else
                        {
                            MessageBox.Show("Cidade não encontrada. Verifique a digitação.", "Erro");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao buscar localização: " + ex.Message);
            }
        }

        private string TraduzirCodigoTempo(int code)
        {
            // Mapeamento simplificado WMO Weather interpretation codes
            if (code == 0) return "Céu Limpo";
            if (code <= 3) return "Parcial. Nublado";
            if (code <= 48) return "Nevoeiro";
            if (code <= 55) return "Garoa";
            if (code <= 65) return "Chuva";
            if (code <= 77) return "Neve";
            if (code <= 82) return "Pancadas Chuva";
            if (code <= 99) return "Tempestade";
            return "Desconhecido";
        }

        private void ExibirInformacoesSessao()
        {
            lblUsuarioLogado.Text = Sessao.UsuarioNome?.ToUpper() ?? "DESCONHECIDO";
            lblDataSessao.Text = System.DateTime.Now.ToString("dddd, dd de MMMM de yyyy");
        }

        private void btnLogoff_Click(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show("Deseja realmente sair do sistema?", "Confirmação", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                LoginWindow login = new LoginWindow();
                login.Show();
                this.Close();
            }
        }

        private void CarregarDashboard()
        {
            try
            {
                var dados = _dashboardDal.ObterDados();
                lblVendasHoje.Text = dados.VendasHoje.ToString("C2");
                lblContasReceber.Text = dados.ContasReceber.ToString("C2");
                lblTotalClientes.Text = dados.TotalClientes.ToString();
                dgEstoqueBaixo.ItemsSource = dados.ProdutosEstoqueBaixo;
            }
            catch (System.Exception ex)
            {
                MessageBox.Show("Erro ao carregar dashboard: " + ex.Message);
            }
        }

        private void btnProdutos_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                ProdutosPage janela = new ProdutosPage();
                janela.ShowDialog();
                CarregarDashboard(); // Atualiza ao fechar
            }
            catch (System.Exception ex)
            {
                MessageBox.Show("Erro ao abrir cadastro de produtos: " + ex.Message);
            }
        }

        private void btnVendas_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                VendasWindow janela = new VendasWindow();
                janela.ShowDialog(); // Mudado para ShowDialog para atualizar o dashboard ao voltar
                CarregarDashboard();
            }
            catch (System.Exception ex)
            {
                MessageBox.Show("Erro ao abrir tela de vendas: " + ex.Message);
            }
        }

        private void btnEntradaNotas_Click(object sender, RoutedEventArgs e)
        {
            EntradaNotasWindow entrada = new EntradaNotasWindow();
            entrada.ShowDialog();
            CarregarDashboard(); // Atualiza dashboard após entrada
        }

        private void btnClientes_Click(object sender, RoutedEventArgs e)
        {
            ClientesWindow win = new ClientesWindow();
            win.ShowDialog();
            CarregarDashboard();
        }

        private void btnFornecedores_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                FornecedoresWindow win = new FornecedoresWindow();
                win.ShowDialog();
                CarregarDashboard();
            }
            catch (System.Exception ex)
            {
                MessageBox.Show("Erro ao abrir cadastro de fornecedores: " + ex.Message);
            }
        }

        private void btnFuncionarios_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                FuncionariosWindow win = new FuncionariosWindow();
                win.ShowDialog();
                CarregarDashboard();
            }
            catch (System.Exception ex)
            {
                MessageBox.Show("Erro ao abrir cadastro de funcionários: " + ex.Message);
            }
        }

        private void btnAdiantamentos_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                AdiantamentoSalarialWindow win = new AdiantamentoSalarialWindow();
                win.ShowDialog();
                CarregarDashboard();
            }
            catch (System.Exception ex)
            {
                MessageBox.Show("Erro ao abrir adiantamentos: " + ex.Message);
            }
        }

        private void btnGruposProdutos_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                GrupoProdutosWindow win = new GrupoProdutosWindow();
                win.ShowDialog();
                CarregarDashboard();
            }
            catch (System.Exception ex)
            {
                MessageBox.Show("Erro ao abrir grupos de produtos: " + ex.Message);
            }
        }

        private void btnGruposClientes_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                GrupoClientesWindow win = new GrupoClientesWindow();
                win.ShowDialog();
                CarregarDashboard();
            }
            catch (System.Exception ex)
            {
                MessageBox.Show("Erro ao abrir grupos de clientes: " + ex.Message);
            }
        }

        private void btnUsuarios_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                UsuariosWindow win = new UsuariosWindow();
                win.ShowDialog();
                CarregarDashboard();
            }
            catch (System.Exception ex)
            {
                MessageBox.Show("Erro ao abrir cadastro de usuários: " + ex.Message);
            }
        }
        private void btnRelatorioContasReceber_Click(object sender, RoutedEventArgs e)
        {
            ContasReceberWindow win = new ContasReceberWindow();
            win.ShowDialog();
        }

        private void btnRelatorioVendasProduto_Click(object sender, RoutedEventArgs e)
        {
            RelatorioVendasProdutoWindow win = new RelatorioVendasProdutoWindow();
            win.ShowDialog();
        }

        private void btnRomaneio_Click(object sender, RoutedEventArgs e)
        {
            RomaneioSelecaoWindow win = new RomaneioSelecaoWindow();
            win.ShowDialog();
        }

        private void btnRelatorioInventario_Click(object sender, RoutedEventArgs e)
        {
            try
            { 
                RelatorioInventarioWindow win = new RelatorioInventarioWindow();
                win.ShowDialog();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao abrir inventário: " + ex.Message);
            }
        }

        private void btnAuditoriaEstoque_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                AuditoriaEstoqueWindow win = new AuditoriaEstoqueWindow();
                win.ShowDialog();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao abrir auditoria de estoque: " + ex.Message);
            }
        }

        private void btnCurvaABC_Click(object sender, RoutedEventArgs e)
        {
            RelatorioCurvaABCWindow win = new RelatorioCurvaABCWindow();
            win.ShowDialog();
        }

        private void btnClientesInativos_Click(object sender, RoutedEventArgs e)
        {
            RelatorioClientesInativosWindow win = new RelatorioClientesInativosWindow();
            win.ShowDialog();
        }

        private void btnFluxoCaixa_Click(object sender, RoutedEventArgs e)
        {
            RelatorioFluxoCaixaWindow win = new RelatorioFluxoCaixaWindow();
            win.ShowDialog();
        }

        private void btnGiroEstoque_Click(object sender, RoutedEventArgs e)
        {
            RelatorioGiroEstoqueWindow win = new RelatorioGiroEstoqueWindow();
            win.ShowDialog();
        }

        private void btnRankingClientesLucro_Click(object sender, RoutedEventArgs e)
        {
            RelatorioRankingClientesLucroWindow win = new RelatorioRankingClientesLucroWindow();
            win.ShowDialog();
        }

        private void btnContasPagar_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                ContasPagarWindow win = new ContasPagarWindow();
                win.ShowDialog();
                CarregarDashboard();
            }
            catch (System.Exception ex)
            {
                MessageBox.Show("Erro ao abrir Contas a Pagar: " + ex.Message);
            }
        }

        private void btnDespesas_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                DespesaWindow win = new DespesaWindow();
                win.ShowDialog();
                CarregarDashboard();
            }
            catch (System.Exception ex)
            {
                MessageBox.Show("Erro ao abrir Despesas: " + ex.Message);
            }
        }

        private void btnTiposDespesas_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                TipoDespesaWindow win = new TipoDespesaWindow();
                win.ShowDialog();
                CarregarDashboard();
            }
            catch (System.Exception ex)
            {
                MessageBox.Show("Erro ao abrir Tipos de Despesas: " + ex.Message);
            }
        }

        private void btnLivroCaixa_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                LivroCaixaWindow win = new LivroCaixaWindow();
                win.ShowDialog();
                CarregarDashboard();
            }
            catch (System.Exception ex)
            {
                MessageBox.Show("Erro ao abrir Livro Caixa: " + ex.Message);
            }
        }

        private void btnImprimirEstoque_Click(object sender, RoutedEventArgs e)
        {
            var dados = dgEstoqueBaixo.ItemsSource as List<Produto>;
            if (dados == null || !dados.Any())
            {
                MessageBox.Show("Não há dados para imprimir.", "Aviso");
                return;
            }

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("RELATÓRIO DE PRODUTOS COM ESTOQUE BAIXO");
            sb.AppendLine($"Data: {DateTime.Now:dd/MM/yyyy HH:mm}");
            sb.AppendLine(new string('-', 60));
            sb.AppendLine(string.Format("{0,-10} {1,-30} {2,-10} {3,-10}", "CÓD.", "PRODUTO", "QTD", "MIN"));
            sb.AppendLine(new string('-', 60));

            foreach (var item in dados)
            {
                string nome = item.Nome ?? "";
                if (nome.Length > 27) nome = nome.Substring(0, 27) + "...";
                
                sb.AppendLine(string.Format("{0,-10} {1,-30} {2,-10} {3,-10}", 
                    item.Codigo ?? "", 
                    nome, 
                    item.Quantidade, 
                    item.EstoqueMinimo));
            }

            sb.AppendLine(new string('-', 60));
            sb.AppendLine($"Total de itens: {dados.Count}");

            var preview = new PrintPreviewWindow(sb.ToString());
            preview.Owner = this;
            preview.Title = "Impressão de Estoque Baixo";
            preview.ShowDialog();
        }

        private void btnExportarEstoquePDF_Click(object sender, RoutedEventArgs e)
        {
            var dados = dgEstoqueBaixo.ItemsSource as List<Produto>;
            if (dados == null || !dados.Any()) return;

            ExportacaoService.ExportarParaPDF<Produto>(
                "Produtos com Estoque Baixo",
                new List<string> { "Cód. Barra", "Produto", "Qtd Atual", "Mínimo" },
                dados,
                (Produto item) => new List<string> {
                    item.Codigo ?? "",
                    item.Nome ?? "",
                    item.Quantidade.ToString(),
                    item.EstoqueMinimo.ToString()
                }
            );
        }

        private void btnExportarEstoqueExcel_Click(object sender, RoutedEventArgs e)
        {
            var dados = dgEstoqueBaixo.ItemsSource as List<Produto>;
            if (dados == null || !dados.Any()) return;

            ExportacaoService.ExportarParaExcel<Produto>(
                "Estoque Baixo",
                new List<string> { "Cód. Barra", "Produto", "Qtd Atual", "Mínimo" },
                dados,
                (Produto item) => new List<object> {
                    item.Codigo ?? "",
                    item.Nome ?? "",
                    item.Quantidade,
                    item.EstoqueMinimo
                }
            );
        }

        private void CarregarDashboard_Click(object sender, RoutedEventArgs e)
        {
            CarregarDashboard();
        }
    }
}
