using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;

// Aliases para evitar ambiguidades com WinForms
using MessageBox = System.Windows.MessageBox;

namespace SistemaVendas
{    public partial class HistoricoBaixasWindow : Window
    {
        private ContasReceberDAL _dal = new ContasReceberDAL();
        private ClienteDAL _cliDal = new ClienteDAL();

        public HistoricoBaixasWindow()
        {
            InitializeComponent();
            CarregarClientes();
            dtInicio.SelectedDate = DateTime.Now.AddMonths(-1);
            dtFim.SelectedDate = DateTime.Now;
            Filtrar();
        }

        private void CarregarClientes()
        {
            try
            {
                var clientes = _cliDal.Listar();
                clientes.Insert(0, new Cliente { Id = 0, Nome = "TODOS" });
                cbClientes.ItemsSource = clientes;
                cbClientes.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao carregar clientes: " + ex.Message);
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
                int? cliId = null;
                if (cbClientes.SelectedValue != null && (int)cbClientes.SelectedValue > 0)
                    cliId = (int)cbClientes.SelectedValue;

                DateTime? ini = dtInicio.SelectedDate;
                DateTime? fim = dtFim.SelectedDate;

                dgBaixas.ItemsSource = _dal.ListarBaixas(cliId, ini, fim);
                dgItens.ItemsSource = null;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao filtrar baixas: " + ex.Message);
            }
        }

        private void dgBaixas_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (dgBaixas.SelectedItem is BaixaConta baixa)
            {
                try
                {
                    dgItens.ItemsSource = _dal.ListarItensBaixa(baixa.Id);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Erro ao carregar itens da baixa: " + ex.Message);
                }
            }
        }

        private void btnEstornar_Click(object sender, RoutedEventArgs e)
        {
            if (dgBaixas.SelectedItem is BaixaConta baixa)
            {
                string msg = $"Deseja realmente estornar COMPLETAMENTE a baixa ID {baixa.Id}?\n\n" +
                             $"Cliente: {baixa.NomeCliente}\n" +
                             $"Valor: {baixa.ValorPago:C2}\n\n" +
                             "Isso irá:\n" +
                             "- Reverter o saldo dos títulos para o estado anterior\n" +
                             "- Reverter créditos utilizados nesta baixa\n" +
                             "- Remover créditos gerados (sobra) por esta baixa\n" +
                             "- Remover os lançamentos do livro caixa\n" +
                             "- Excluir o registro desta baixa do histórico";

                if (MessageBox.Show(msg, "Confirmar Estorno Total", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
                {
                    try
                    {
                        _dal.EstornarBaixaCompleta(baixa.Id);
                        MessageBox.Show("Baixa estornada com sucesso!");
                        Filtrar();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Erro ao estornar: " + ex.Message);
                    }
                }
            }
            else
            {
                MessageBox.Show("Selecione uma baixa para estornar.");
            }
        }

        private void btnFechar_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void btnImprimir_Click(object sender, RoutedEventArgs e)
        {
            var dados = dgBaixas.ItemsSource as List<BaixaConta>;
            if (dados == null || !dados.Any())
            {
                MessageBox.Show("Não há dados para imprimir.", "Aviso");
                return;
            }

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("HISTÓRICO DE BAIXAS DE CONTAS A RECEBER");
            sb.AppendLine($"Cliente: {cbClientes.Text}");
            sb.AppendLine($"Período: {dtInicio.SelectedDate:dd/MM/yyyy} a {dtFim.SelectedDate:dd/MM/yyyy}");
            sb.AppendLine($"Data Impressão: {DateTime.Now:dd/MM/yyyy HH:mm}");
            sb.AppendLine(new string('-', 80));
            sb.AppendLine(string.Format("{0,-6} {1,-12} {2,-30} {3,12} {4,15}", "ID", "DATA", "CLIENTE", "VALOR PAGO", "FORMA"));
            sb.AppendLine(new string('-', 80));

            foreach (BaixaConta item in dados)
            {
                string nome = item.NomeCliente ?? "";
                if (nome.Length > 27) nome = nome.Substring(0, 27) + "...";

                sb.AppendLine(string.Format("{0,-6} {1,-12} {2,-30} {3,12:C2} {4,15}",
                    item.Id,
                    item.DataBaixa.ToString("dd/MM/yyyy"),
                    nome,
                    item.ValorPago,
                    item.FormaPagamento ?? ""));
            }

            sb.AppendLine(new string('-', 80));
            sb.AppendLine($"Total de Baixas: {dados.Count}");
            sb.AppendLine($"Total Recebido: {dados.Sum(x => x.ValorPago):C2}");

            var preview = new PrintPreviewWindow(sb.ToString());
            preview.Owner = this;
            preview.Title = "Impressão de Histórico de Baixas";
            preview.ShowDialog();
        }

        private void btnExportarPDF_Click(object sender, RoutedEventArgs e)
        {
            var dados = dgBaixas.ItemsSource as List<BaixaConta>;
            if (dados == null || !dados.Any())
            {
                MessageBox.Show("Não há dados para exportar.", "Aviso");
                return;
            }

            ExportacaoService.ExportarParaPDF<BaixaConta>(
                "Histórico de Baixas de Contas a Receber",
                new List<string> { "ID", "DATA", "CLIENTE", "VALOR PAGO", "FORMA" },
                dados,
                (BaixaConta item) => new List<string> {
                    item.Id.ToString(),
                    item.DataBaixa.ToString("dd/MM/yyyy"),
                    item.NomeCliente ?? "",
                    item.ValorPago.ToString("C2"),
                    item.FormaPagamento ?? ""
                }
            );
        }

        private void btnExportarExcel_Click(object sender, RoutedEventArgs e)
        {
            var dados = dgBaixas.ItemsSource as List<BaixaConta>;
            if (dados == null || !dados.Any())
            {
                MessageBox.Show("Não há dados para exportar.", "Aviso");
                return;
            }

            ExportacaoService.ExportarParaExcel<BaixaConta>(
                "Histórico de Baixas",
                new List<string> { "ID", "DATA", "CLIENTE", "VALOR PAGO", "FORMA" },
                dados,
                (BaixaConta item) => new List<object> {
                    item.Id,
                    item.DataBaixa,
                    item.NomeCliente ?? "",
                    item.ValorPago,
                    item.FormaPagamento ?? ""
                }
            );
        }
    }
}
