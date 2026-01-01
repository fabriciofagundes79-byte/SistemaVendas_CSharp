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
    public partial class LivroCaixaWindow : Window
    {
        private CaixaDAL _dal = new CaixaDAL();

        public LivroCaixaWindow()
        {
            InitializeComponent();
            dtInicio.SelectedDate = DateTime.Now.AddDays(-7);
            dtFim.SelectedDate = DateTime.Now;
            CarregarDados();
        }

        private void btnFiltrar_Click(object sender, RoutedEventArgs e)
        {
            CarregarDados();
        }

        private void CarregarDados()
        {
            try
            {
                DateTime inicio = dtInicio.SelectedDate ?? DateTime.Now.AddDays(-7);
                DateTime fim = dtFim.SelectedDate ?? DateTime.Now;

                var movimentacoes = _dal.ListarPorPeriodo(inicio, fim);
                
                decimal totalEntradas = 0;
                decimal totalSaidas = 0;
                
                var listaGrid = movimentacoes.Select(m => {
                    decimal vEntrada = m.Tipo == "ENTRADA" ? m.Valor : 0;
                    decimal vSaida = m.Tipo == "SAIDA" ? m.Valor : 0;
                    
                    totalEntradas += vEntrada;
                    totalSaidas += vSaida;

                    return new LivroCaixaGridItem
                    {
                        Id = m.Id,
                        DataLancamento = m.DataLancamento,
                        Tipo = m.Tipo,
                        Descricao = m.Descricao,
                        ValorEntrada = vEntrada > 0 ? (decimal?)vEntrada : null,
                        ValorSaida = vSaida > 0 ? (decimal?)vSaida : null,
                        FormaPagamento = m.FormaPagamento,
                        Observacao = m.Observacao
                    };
                }).ToList();

                dgMovimentacoes.ItemsSource = listaGrid;

                decimal saldoInicial = 0;
                decimal.TryParse(txtSaldoInicial.Text, out saldoInicial);

                decimal saldoFinal = saldoInicial + totalEntradas - totalSaidas;

                lblTotalEntradas.Text = totalEntradas.ToString("C2");
                lblTotalSaidas.Text = totalSaidas.ToString("C2");
                lblSaldoFinal.Text = saldoFinal.ToString("C2");
                lblSaldoFinal.Foreground = saldoFinal >= 0 ? System.Windows.Media.Brushes.Blue : System.Windows.Media.Brushes.Red;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao carregar livro caixa: " + ex.Message);
            }
        }

        private void btnImprimir_Click(object sender, RoutedEventArgs e)
        {
            var dados = dgMovimentacoes.ItemsSource as List<LivroCaixaGridItem>;
            if (dados == null || !dados.Any())
            {
                MessageBox.Show("Não há dados para visualizar.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("RELATÓRIO DE LIVRO CAIXA");
            sb.AppendLine($"Período: {dtInicio.SelectedDate:dd/MM/yyyy} a {dtFim.SelectedDate:dd/MM/yyyy}");
            sb.AppendLine($"Saldo Inicial: {txtSaldoInicial.Text}");
            sb.AppendLine($"Emissão: {DateTime.Now:dd/MM/yyyy HH:mm}");
            sb.AppendLine(new string('-', 120));
            sb.AppendLine(string.Format("{0,-5} | {1,-10} | {2,-10} | {3,-30} | {4,12} | {5,12} | {6,-15}", "ID", "Data", "Tipo", "Descrição", "Entrada (+)", "Saída (-)", "Forma"));
            sb.AppendLine(new string('-', 120));

            foreach (var item in dados)
            {
                sb.AppendLine(string.Format("{0,-5} | {1,-10:dd/MM/yyyy} | {2,-10} | {3,-30} | {4,12:C2} | {5,12:C2} | {6,-15}",
                    item.Id,
                    item.DataLancamento,
                    item.Tipo,
                    item.Descricao.Length > 30 ? item.Descricao.Substring(0, 27) + "..." : item.Descricao,
                    item.ValorEntrada ?? 0,
                    item.ValorSaida ?? 0,
                    item.FormaPagamento));
            }

            sb.AppendLine(new string('-', 120));
            sb.AppendLine($"TOTAIS - Entradas: {lblTotalEntradas.Text} | Saídas: {lblTotalSaidas.Text} | Saldo Final: {lblSaldoFinal.Text}");

            var preview = new PrintPreviewWindow(sb.ToString());
            preview.Owner = this;
            preview.ShowDialog();
        }

        private void btnExportarPDF_Click(object sender, RoutedEventArgs e)
        {
            var dados = dgMovimentacoes.ItemsSource as List<LivroCaixaGridItem>;
            if (dados == null || !dados.Any()) return;

            ExportacaoService.ExportarParaPDF(
                "Livro Caixa",
                new List<string> { "Data", "Tipo", "Descrição", "Entrada (+)", "Saída (-)", "Forma" },
                dados,
                item => new List<string> {
                    item.DataLancamento.ToString("dd/MM/yyyy"),
                    item.Tipo,
                    item.Descricao,
                    (item.ValorEntrada ?? 0).ToString("C2"),
                    (item.ValorSaida ?? 0).ToString("C2"),
                    item.FormaPagamento
                }
            );
        }

        private void btnExportarExcel_Click(object sender, RoutedEventArgs e)
        {
            var dados = dgMovimentacoes.ItemsSource as List<LivroCaixaGridItem>;
            if (dados == null || !dados.Any()) return;

            ExportacaoService.ExportarParaExcel(
                "Livro Caixa",
                new List<string> { "Data", "Tipo", "Descrição", "Entrada (+)", "Saída (-)", "Forma", "Observação" },
                dados,
                item => new List<object> {
                    item.DataLancamento,
                    item.Tipo,
                    item.Descricao,
                    item.ValorEntrada ?? 0,
                    item.ValorSaida ?? 0,
                    item.FormaPagamento,
                    item.Observacao
                }
            );
        }

        private void btnEntrada_Click(object sender, RoutedEventArgs e)
        {
            RealizarLancamento("ENTRADA");
        }

        private void btnSaida_Click(object sender, RoutedEventArgs e)
        {
            RealizarLancamento("SAIDA");
        }

        private void RealizarLancamento(string tipo)
        {
            LancamentoCaixaWindow win = new LancamentoCaixaWindow(tipo);
            win.Owner = this;
            if (win.ShowDialog() == true)
            {
                CarregarDados();
            }
        }

        private void btnExcluir_Click(object sender, RoutedEventArgs e)
        {
            if (dgMovimentacoes.SelectedItem is LivroCaixaGridItem item)
            {
                if (MessageBox.Show($"Deseja realmente excluir o lançamento '{item.Descricao}'?", "Confirmação", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                {
                    try
                    {
                        _dal.Excluir(item.Id);
                        CarregarDados();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Erro ao excluir: " + ex.Message);
                    }
                }
            }
            else
            {
                MessageBox.Show("Selecione um lançamento para excluir.");
            }
        }

        private void btnFechar_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }

    public class LivroCaixaGridItem
    {
        public int Id { get; set; }
        public DateTime DataLancamento { get; set; }
        public string Tipo { get; set; }
        public string Descricao { get; set; }
        public decimal? ValorEntrada { get; set; }
        public decimal? ValorSaida { get; set; }
        public string FormaPagamento { get; set; }
        public string Observacao { get; set; }
    }
}