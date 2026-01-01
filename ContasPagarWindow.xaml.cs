using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;

// Aliases para evitar ambiguidades com WinForms
using MessageBox = System.Windows.MessageBox;

namespace SistemaVendas
{
    public partial class ContasPagarWindow : Window
    {
        private ContasPagarDAL _dal = new ContasPagarDAL();
        private FornecedorDAL _fornDal = new FornecedorDAL();

        public ContasPagarWindow()
        {
            InitializeComponent();
            CarregarFornecedores();
            dtInicio.SelectedDate = DateTime.Now.AddMonths(-1);
            dtFim.SelectedDate = DateTime.Now.AddMonths(1);
            Filtrar();
        }

        private void CarregarFornecedores()
        {
            try
            {
                var fornecedores = _fornDal.Listar();
                fornecedores.Insert(0, new Fornecedor { Id = 0, RazaoSocial = "TODOS" });
                cbFornecedores.ItemsSource = fornecedores;
                cbFornecedores.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao carregar fornecedores: " + ex.Message);
            }
        }

        private void btnFiltrar_Click(object sender, RoutedEventArgs e)
        {
            Filtrar();
        }

        private void Filtrar()
        {
            try
            {
                int? fornId = null;
                if (cbFornecedores.SelectedValue != null && (int)cbFornecedores.SelectedValue > 0)
                    fornId = (int)cbFornecedores.SelectedValue;

                string status = (cbStatus.SelectedItem as ComboBoxItem)?.Content.ToString();
                DateTime? ini = dtInicio.SelectedDate;
                DateTime? fim = dtFim.SelectedDate;

                var contas = _dal.ListarPorFiltros(fornId, status, ini, fim);
                dgContas.ItemsSource = contas;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao filtrar contas: " + ex.Message);
            }
        }

        private void btnImprimir_Click(object sender, RoutedEventArgs e)
        {
            var dados = dgContas.ItemsSource as List<ContasPagar>;
            if (dados == null || !dados.Any())
            {
                MessageBox.Show("Não há dados para visualizar.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("RELATÓRIO DE CONTAS A PAGAR");
            sb.AppendLine($"Período: {dtInicio.SelectedDate:dd/MM/yyyy} a {dtFim.SelectedDate:dd/MM/yyyy}");
            sb.AppendLine($"Emissão: {DateTime.Now:dd/MM/yyyy HH:mm}");
            sb.AppendLine(new string('-', 100));
            sb.AppendLine(string.Format("{0,-5} | {1,-30} | {2,-12} | {3,12} | {4,12} | {5,12} | {6,10} | {7,-20}", "ID", "Fornecedor", "Vencimento", "Valor Orig.", "Valor Pago", "Saldo", "Status", "Observação"));
            sb.AppendLine(new string('-', 140));

            foreach (var item in dados)
            {
                sb.AppendLine(string.Format("{0,-5} | {1,-30} | {2,-12:dd/MM/yyyy} | {3,12:C2} | {4,12:C2} | {5,12:C2} | {6,10} | {7,-20}",
                    item.Id,
                    item.NomeFornecedor.Length > 30 ? item.NomeFornecedor.Substring(0, 27) + "..." : item.NomeFornecedor,
                    item.DataVencimento,
                    item.ValorOriginal,
                    item.ValorPago,
                    item.SaldoDevedor,
                    item.Status,
                    item.Observacao != null && item.Observacao.Length > 20 ? item.Observacao.Substring(0, 17) + "..." : item.Observacao ?? ""));
            }

            var preview = new PrintPreviewWindow(sb.ToString());
            preview.Owner = this;
            preview.ShowDialog();
        }

        private void btnExportarPDF_Click(object sender, RoutedEventArgs e)
        {
            var dados = dgContas.ItemsSource as List<ContasPagar>;
            if (dados == null || !dados.Any()) return;

            ExportacaoService.ExportarParaPDF(
                "Relatório de Contas a Pagar",
                new List<string> { "ID", "Fornecedor", "Vencimento", "Valor Original", "Valor Pago", "Saldo", "Status", "Observação" },
                dados,
                item => new List<string> {
                    item.Id.ToString(),
                    item.NomeFornecedor,
                    item.DataVencimento.ToString("dd/MM/yyyy"),
                    item.ValorOriginal.ToString("C2"),
                    item.ValorPago.ToString("C2"),
                    item.SaldoDevedor.ToString("C2"),
                    item.Status,
                    item.Observacao ?? ""
                }
            );
        }

        private void btnExportarExcel_Click(object sender, RoutedEventArgs e)
        {
            var dados = dgContas.ItemsSource as List<ContasPagar>;
            if (dados == null || !dados.Any()) return;

            ExportacaoService.ExportarParaExcel(
                "Relatório de Contas a Pagar",
                new List<string> { "ID", "Fornecedor", "Vencimento", "Valor Original", "Valor Pago", "Saldo", "Status", "Observação" },
                dados,
                item => new List<object> {
                    item.Id,
                    item.NomeFornecedor,
                    item.DataVencimento,
                    item.ValorOriginal,
                    item.ValorPago,
                    item.SaldoDevedor,
                    item.Status,
                    item.Observacao ?? ""
                }
            );
        }

        private void btnBaixar_Click(object sender, RoutedEventArgs e)
        {
            if (dgContas.SelectedItem is ContasPagar conta)
            {
                if (conta.Status == "PAGO")
                {
                    MessageBox.Show("Esta conta já está paga.");
                    return;
                }

                BaixaContaPagarWindow win = new BaixaContaPagarWindow(conta);
                win.Owner = this;
                if (win.ShowDialog() == true)
                {
                    Filtrar();
                }
            }
            else
            {
                MessageBox.Show("Selecione uma conta para baixar.");
            }
        }

        private void btnEstornar_Click(object sender, RoutedEventArgs e)
        {
            if (dgContas.SelectedItem is ContasPagar conta)
            {
                if (conta.Status != "PAGO")
                {
                    MessageBox.Show("Somente contas pagas podem ser estornadas.");
                    return;
                }

                if (MessageBox.Show($"Deseja realmente estornar o pagamento da conta ID {conta.Id}?", "Confirmação", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                {
                    try
                    {
                        // Lógica de estorno: Volta para pendente, zera valor pago e exclui do caixa
                        // (Simplificado para o C#, em produção ideal usar transação)
                        _dal.BaixarConta(conta.Id, -conta.ValorPago, "PENDENTE", DateTime.Now, "", "ESTORNO");
                        
                        // Lançamento de estorno no caixa (como uma ENTRADA compensatória ou excluindo o registro)
                        // Aqui vamos lançar uma ENTRADA para anular a SAÍDA anterior
                        new CaixaDAL().Inserir(new MovimentacaoCaixa
                        {
                            Tipo = "ENTRADA",
                            Descricao = $"ESTORNO PAGTO ID {conta.Id} - {conta.NomeFornecedor}",
                            DataLancamento = DateTime.Now,
                            Valor = conta.ValorPago,
                            FormaPagamento = conta.FormaPagamento,
                            Observacao = $"Ref. Estorno Conta Pagar {conta.Id}"
                        });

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

        private void btnFechar_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}