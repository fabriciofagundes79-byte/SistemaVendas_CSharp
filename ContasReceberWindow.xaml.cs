using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Text;
using System.IO;
using Microsoft.Win32;

// Aliases para evitar ambiguidades com WinForms
using MessageBox = System.Windows.MessageBox;

namespace SistemaVendas
{
    public partial class ContasReceberWindow : Window
    {
        private ContasReceberDAL _dal = new ContasReceberDAL();
        private ClienteDAL _cliDal = new ClienteDAL();
        private CreditosClienteDAL _creditoDal = new CreditosClienteDAL();
        private decimal _creditoDisponivel;
        private List<ContaReceber> _contasSelecionadas = new List<ContaReceber>();
        private decimal _totalSaldoSelecionado;
        private Cliente? _clienteFiltro;

        public ContasReceberWindow()
        {
            InitializeComponent();
            dtInicio.SelectedDate = DateTime.Now.AddMonths(-1);
            dtFim.SelectedDate = DateTime.Now.AddMonths(1);
            dtPagamento.SelectedDate = DateTime.Now;
            // Filtrar(); // Não filtra automaticamente sem cliente
        }

        private void btnBuscarCliente_Click(object sender, RoutedEventArgs e)
        {
            BuscaClienteWindow busca = new BuscaClienteWindow();
            if (busca.ShowDialog() == true && busca.ClienteSelecionado != null)
            {
                _clienteFiltro = busca.ClienteSelecionado;
                txtFiltroCliente.Text = _clienteFiltro.Nome;
                Filtrar();
            }
        }

        private void btnLimparCliente_Click(object sender, RoutedEventArgs e)
        {
            _clienteFiltro = null;
            txtFiltroCliente.Text = "";
            dgContas.ItemsSource = null;
            AtualizarTotais();
        }

        private void btnFiltrar_Click(object sender, RoutedEventArgs e)
        {
            Filtrar();
        }

        private void Filtrar()
        {
            try
            {
                if (_clienteFiltro == null)
                {
                    MessageBox.Show("Selecione um cliente para filtrar as contas.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                int? cliId = _clienteFiltro.Id;

                string status = (cbStatus.SelectedItem as ComboBoxItem)?.Content.ToString();
                DateTime? ini = dtInicio.SelectedDate;
                DateTime? fim = dtFim.SelectedDate;

                var contas = _dal.ListarPorFiltros(cliId, status, ini, fim);
                dgContas.ItemsSource = contas;
                AtualizarTotais();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao filtrar contas: " + ex.Message);
            }
        }

        private void AtualizarTotais()
        {
            var lista = dgContas.ItemsSource as List<ContaReceber>;
            if (lista == null) return;

            // Pega todos os marcados pelo Checkbox
            var marcados = lista.Where(c => c.IsSelected).ToList();
            
            // Pega todos selecionados pela linha do Grid
            var selecionados = dgContas.SelectedItems.Cast<ContaReceber>().ToList();

            // Une as duas listas sem duplicatas
            _contasSelecionadas = marcados.Union(selecionados).ToList();

            _totalSaldoSelecionado = _contasSelecionadas.Sum(c => c.SaldoDevedor);
            int qtd = _contasSelecionadas.Count;

            lblQtdSelecionada.Text = qtd.ToString();
            lblTotalSelecionado.Text = _totalSaldoSelecionado.ToString("C2");

            // Atualizar sempre o painel de baixa
            AtualizarDadosPainelBaixa();
        }

        private void AtualizarDadosPainelBaixa()
        {
            if (_contasSelecionadas.Count > 0)
            {
                string nomeCliente = _contasSelecionadas[0].NomeCliente;
                int qtd = _contasSelecionadas.Count;
                
                if (qtd > 1)
                    lblClienteBaixa.Text = $"Cliente: {nomeCliente} ({qtd} títulos)";
                else
                    lblClienteBaixa.Text = $"Cliente: {nomeCliente}";

                lblTotalBaixa.Text = $"Total: {_totalSaldoSelecionado:C2}";
                CarregarCreditos(_contasSelecionadas[0].IdCliente);
                
                // Se o valor pago estiver zerado ou for o valor anterior, sugere o novo total
                if (string.IsNullOrEmpty(txtValorPago.Text) || txtValorPago.Text == "0,00" || txtValorPago.Text == "0")
                {
                    txtValorPago.Text = _totalSaldoSelecionado.ToString("N2");
                }
            }
            else
            {
                lblClienteBaixa.Text = "Cliente: -";
                lblTotalBaixa.Text = "Total: R$ 0,00";
                lblCreditoDisponivel.Text = "R$ 0,00";
                _creditoDisponivel = 0;
                txtValorPago.Text = "0,00";
                txtCreditoUsar.Text = "0,00";
                txtDesconto.Text = "0,00";
                txtJuros.Text = "0,00";
            }
            CalcularTotaisBaixa();
        }

        private void CarregarCreditos(int idCliente)
        {
            try
            {
                _creditoDisponivel = _creditoDal.ObterSaldoCliente(idCliente);
                lblCreditoDisponivel.Text = _creditoDisponivel.ToString("C2");
                
                if (_creditoDisponivel <= 0)
                {
                    txtCreditoUsar.IsEnabled = false;
                    txtCreditoUsar.Text = "0,00";
                }
                else
                {
                    txtCreditoUsar.IsEnabled = true;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao carregar créditos: " + ex.Message);
            }
        }

        private void txtBaixa_TextChanged(object sender, TextChangedEventArgs e)
        {
            CalcularTotaisBaixa();
        }

        private void CalcularTotaisBaixa()
        {
            if (!IsLoaded) return;

            decimal.TryParse(txtValorPago.Text, out decimal valorPago);
            decimal.TryParse(txtCreditoUsar.Text, out decimal creditoUsar);
            decimal.TryParse(txtDesconto.Text, out decimal valorDesconto);
            decimal.TryParse(txtJuros.Text, out decimal valorJuros);

            // Validar se o crédito usado não excede o disponível
            if (creditoUsar > _creditoDisponivel)
            {
                creditoUsar = _creditoDisponivel;
                txtCreditoUsar.Text = creditoUsar.ToString("N2");
            }

            // O total pago efetivamente (dinheiro/pix) + crédito + desconto - juros
            decimal totalDisponivelParaBaixa = valorPago + creditoUsar + valorDesconto - valorJuros;
            lblTotalRecebido.Text = (valorPago + creditoUsar).ToString("C2");

            decimal saldoRestante = _totalSaldoSelecionado - totalDisponivelParaBaixa;

            if (saldoRestante > 0)
            {
                lblStatusBaixa.Text = $"Saldo Restante: {saldoRestante:C2}";
                lblStatusBaixa.Foreground = System.Windows.Media.Brushes.Red;
            }
            else if (saldoRestante < 0)
            {
                lblStatusBaixa.Text = $"Excedente (Crédito): {Math.Abs(saldoRestante):C2}";
                lblStatusBaixa.Foreground = System.Windows.Media.Brushes.Green;
            }
            else
            {
                lblStatusBaixa.Text = "Pagamento Total";
                lblStatusBaixa.Foreground = System.Windows.Media.Brushes.Blue;
            }
        }

        private void btnConfirmarBaixa_Click(object sender, RoutedEventArgs e)
        {
            if (_clienteFiltro == null)
            {
                MessageBox.Show("Você deve selecionar um cliente primeiro.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (_contasSelecionadas.Count == 0)
            {
                MessageBox.Show("Selecione um ou mais títulos para baixar.");
                return;
            }

            // Validar se todos são do mesmo cliente
            int firstClientId = _contasSelecionadas[0].IdCliente;
            if (_contasSelecionadas.Any(s => s.IdCliente != firstClientId))
            {
                MessageBox.Show("A baixa em lote deve ser feita para apenas um cliente por vez. " +
                                "Você selecionou títulos de clientes diferentes. Por favor, filtre por cliente ou selecione apenas títulos do mesmo cliente.");
                return;
            }

            // Validar se algum já está pago
            if (_contasSelecionadas.Any(s => s.Status == "PAGO"))
            {
                MessageBox.Show("Um ou mais títulos selecionados já estão pagos.");
                return;
            }

            try
            {
                decimal.TryParse(txtValorPago.Text, out decimal valorPago);
                decimal.TryParse(txtCreditoUsar.Text, out decimal creditoUsar);
                decimal.TryParse(txtDesconto.Text, out decimal valorDesconto);
                decimal.TryParse(txtJuros.Text, out decimal valorJuros);

                decimal totalPagoSoma = valorPago + creditoUsar;

                if (totalPagoSoma <= 0 && valorDesconto <= 0)
                {
                    MessageBox.Show("Informe um valor pago, crédito a utilizar ou desconto.");
                    return;
                }

                if (MessageBox.Show($"Confirmar o recebimento no valor de {totalPagoSoma:C2}?", "Confirmação", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.No)
                    return;

                string formaPagto = (cbForma.SelectedItem as ComboBoxItem)?.Content.ToString();
                string obs = txtObservacao.Text;
                DateTime dataPagto = dtPagamento.SelectedDate ?? DateTime.Now;

                _dal.RealizarBaixaLote(_contasSelecionadas, valorPago, valorDesconto, valorJuros, creditoUsar, formaPagto, obs, dataPagto);

                MessageBox.Show("Baixa realizada com sucesso!");
                
                // Limpar campos e recarregar
                txtValorPago.Text = "0,00";
                txtCreditoUsar.Text = "0,00";
                txtDesconto.Text = "0,00";
                txtJuros.Text = "0,00";
                txtObservacao.Text = "";
                
                Filtrar();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao realizar baixa: " + ex.Message);
            }
        }

        private void dgContas_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            AtualizarTotais();
        }

        private void CheckBox_Click(object sender, RoutedEventArgs e)
        {
            // Pequeno delay para garantir que o binding atualizou a propriedade IsSelected
            Dispatcher.BeginInvoke(new Action(() => {
                AtualizarTotais();
            }), System.Windows.Threading.DispatcherPriority.Background);
        }

        private void btnEstornar_Click(object sender, RoutedEventArgs e)
        {
            if (dgContas.SelectedItem is ContaReceber conta)
            {
                if (conta.Status == "PENDENTE")
                {
                    MessageBox.Show("Este título ainda não foi pago.");
                    return;
                }

                if (conta.IdBaixa.HasValue)
                {
                    string msg = $"Este título faz parte de uma baixa registrada (ID {conta.IdBaixa}).\n\n" +
                                 "Para manter a integridade dos dados (créditos, descontos rateados e caixa), " +
                                 "é recomendado estornar a BAIXA COMPLETA através do Histórico de Baixas.\n\n" +
                                 "Deseja abrir o Histórico de Baixas agora?";

                    if (MessageBox.Show(msg, "Título com Baixa Registrada", MessageBoxButton.YesNo, MessageBoxImage.Information) == MessageBoxResult.Yes)
                    {
                        btnHistorico_Click(this, new RoutedEventArgs());
                        return;
                    }
                }
                else
                {
                    if (MessageBox.Show($"Deseja realmente estornar o recebimento do título ID {conta.Id}?\n\nO valor pago será zerado e uma saída de compensação será lançada no caixa.", "Confirmação", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                    {
                        try
                        {
                            _dal.EstornarTitulo(conta.Id);

                            MessageBox.Show("Estorno realizado com sucesso!");
                            Filtrar();
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show("Erro ao estornar: " + ex.Message);
                        }
                    }
                }
            }
        }

        private void btnHistorico_Click(object sender, RoutedEventArgs e)
        {
            HistoricoBaixasWindow win = new HistoricoBaixasWindow();
            win.Owner = this;
            win.ShowDialog();
            Filtrar();
        }

        private void btnImprimir_Click(object sender, RoutedEventArgs e)
        {
            var dados = dgContas.ItemsSource as List<ContaReceber>;
            if (dados == null || !dados.Any())
            {
                RelatorioContasReceberWindow win = new RelatorioContasReceberWindow();
                win.ShowDialog();
                return;
            }

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("RELATÓRIO DE CONTAS A RECEBER (VISTA ATUAL)");
            sb.AppendLine($"Cliente: {txtFiltroCliente.Text}");
            sb.AppendLine($"Data: {DateTime.Now:dd/MM/yyyy HH:mm}");
            sb.AppendLine(new string('-', 80));
            sb.AppendLine(string.Format("{0,-6} {1,-30} {2,-12} {3,12} {4,12}", "ID", "CLIENTE", "VENC.", "VALOR", "SALDO"));
            sb.AppendLine(new string('-', 80));

            foreach (var item in dados)
            {
                string nome = item.NomeCliente ?? "";
                if (nome.Length > 27) nome = nome.Substring(0, 27) + "...";

                sb.AppendLine(string.Format("{0,-6} {1,-30} {2,-12} {3,12:C2} {4,12:C2}",
                    item.Id,
                    nome,
                    item.DataVencimento.ToString("dd/MM/yyyy"),
                    item.ValorOriginal,
                    item.SaldoDevedor));
            }

            sb.AppendLine(new string('-', 80));
            sb.AppendLine($"Total de itens: {dados.Count}");
            sb.AppendLine($"Saldo Total: {dados.Sum(x => x.SaldoDevedor):C2}");

            var preview = new PrintPreviewWindow(sb.ToString());
            preview.Owner = this;
            preview.Title = "Impressão de Contas a Receber";
            preview.ShowDialog();
        }

        private void btnExportarPDF_Click(object sender, RoutedEventArgs e)
        {
            var dados = dgContas.ItemsSource as List<ContaReceber>;
            if (dados == null || !dados.Any())
            {
                MessageBox.Show("Não há dados para exportar.", "Aviso");
                return;
            }

            ExportacaoService.ExportarParaPDF(
                "Contas a Receber",
                new List<string> { "ID", "Cliente", "Vencimento", "Valor Original", "Saldo" },
                dados,
                item => new List<string> {
                    item.Id.ToString(),
                    item.NomeCliente ?? "",
                    item.DataVencimento.ToString("dd/MM/yyyy"),
                    item.ValorOriginal.ToString("C2"),
                    item.SaldoDevedor.ToString("C2")
                }
            );
        }

        private void btnExportarExcel_Click(object sender, RoutedEventArgs e)
        {
            var dados = dgContas.ItemsSource as List<ContaReceber>;
            if (dados == null || !dados.Any())
            {
                MessageBox.Show("Não há dados para exportar.", "Aviso");
                return;
            }

            ExportacaoService.ExportarParaExcel(
                "Contas a Receber",
                new List<string> { "ID", "Cliente", "Vencimento", "Valor Original", "Valor Pago", "Saldo", "Status" },
                dados,
                item => new List<object> {
                    item.Id,
                    item.NomeCliente ?? "",
                    item.DataVencimento,
                    item.ValorOriginal,
                    item.ValorPago,
                    item.SaldoDevedor,
                    item.Status ?? ""
                }
            );
        }

        private void btnFechar_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}