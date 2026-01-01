using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace SistemaVendas
{
    public partial class RelatorioInventarioWindow : Window
    {
        private readonly RelatoriosDAL _relatoriosDal = new RelatoriosDAL();

        public RelatorioInventarioWindow()
        {
            InitializeComponent();
            CarregarDados();
        }

        private void CarregarDados()
        {
            var dados = _relatoriosDal.GetInventarioProdutos();
            dgRelatorio.ItemsSource = dados;

            if (dados != null && dados.Any())
            {
                decimal totalCusto = dados.Sum(x => x.TotalCusto);
                decimal totalVenda = dados.Sum(x => x.TotalVenda);
                decimal lucroTotal = totalVenda - totalCusto;
                
                lblResumo.Text = $"Total Custo: {totalCusto:C2}  |  Total Venda: {totalVenda:C2}  |  Lucro Estimado: {lucroTotal:C2}";
            }
            else
            {
                lblResumo.Text = "Nenhum produto ativo encontrado.";
            }
        }

        private void btnAtualizar_Click(object sender, RoutedEventArgs e)
        {
            CarregarDados();
        }

        private void btnFechar_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void btnImprimir_Click(object sender, RoutedEventArgs e)
        {
            var items = dgRelatorio.ItemsSource as List<InventarioProdutoRelatorio>;
            if (items == null || !items.Any()) return;

            try
            {
                string relatorio = "RELATÓRIO DE INVENTÁRIO (CUSTO VS VENDA)\n";
                relatorio += $"Gerado em: {DateTime.Now:dd/MM/yyyy HH:mm}\n";
                relatorio += new string('-', 100) + "\n";
                relatorio += string.Format("{0,-10} {1,-40} {2,8} {3,12} {4,12} {5,12}\n", 
                    "CÓDIGO", "PRODUTO", "QTD", "VL.CUSTO", "TOT.CUSTO", "TOT.VENDA");
                relatorio += new string('-', 100) + "\n";

                foreach (InventarioProdutoRelatorio item in items)
                {
                    relatorio += string.Format("{0,-10} {1,-40} {2,8:N2} {3,12:C2} {4,12:C2} {5,12:C2}\n",
                        item.Codigo.Length > 10 ? item.Codigo.Substring(0, 10) : item.Codigo,
                        item.Nome.Length > 40 ? item.Nome.Substring(0, 40) : item.Nome,
                        item.Quantidade,
                        item.ValorCusto,
                        item.TotalCusto,
                        item.TotalVenda);
                }

                relatorio += new string('-', 100) + "\n";
                decimal totalCusto = items.Sum(x => x.TotalCusto);
                decimal totalVenda = items.Sum(x => x.TotalVenda);
                relatorio += $"RESUMO GERAL:\n";
                relatorio += $"TOTAL CUSTO: {totalCusto:C2}\n";
                relatorio += $"TOTAL VENDA: {totalVenda:C2}\n";
                relatorio += $"LUCRO ESTIMADO: {(totalVenda - totalCusto):C2}\n";

                var preview = new PrintPreviewWindow(relatorio);
                preview.Owner = this;
                preview.ShowDialog();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao imprimir: " + ex.Message);
            }
        }

        private void btnExportarPDF_Click(object sender, RoutedEventArgs e)
        {
            var items = dgRelatorio.ItemsSource as List<InventarioProdutoRelatorio>;
            if (items == null || !items.Any()) return;

            ExportacaoService.ExportarParaPDF<InventarioProdutoRelatorio>(
                "Relatório de Inventário (Custo vs Venda)",
                new List<string> { "Código", "Produto", "Qtd", "Vl. Custo", "Total Custo", "Vl. Venda", "Total Venda", "Lucro", "%" },
                items,
                (InventarioProdutoRelatorio item) => new List<string> {
                    item.Codigo,
                    item.Nome,
                    item.Quantidade.ToString("N2"),
                    item.ValorCusto.ToString("C2"),
                    item.TotalCusto.ToString("C2"),
                    item.ValorVenda.ToString("C2"),
                    item.TotalVenda.ToString("C2"),
                    item.LucroEstimado.ToString("C2"),
                    item.MargemEstimada.ToString("N2") + "%"
                }
            );
        }

        private void btnExportarExcel_Click(object sender, RoutedEventArgs e)
        {
            var dados = dgRelatorio.ItemsSource as List<InventarioProdutoRelatorio>;
            if (dados == null || !dados.Any()) return;

            ExportacaoService.ExportarParaExcel(
                "Relatório de Inventário (Custo vs Venda)",
                new List<string> { "Código", "Produto", "Qtd", "Vl. Custo", "Total Custo", "Vl. Venda", "Total Venda", "Lucro", "%" },
                dados,
                item => new List<object> {
                    item.Codigo,
                    item.Nome,
                    item.Quantidade,
                    item.ValorCusto,
                    item.TotalCusto,
                    item.ValorVenda,
                    item.TotalVenda,
                    item.LucroEstimado,
                    item.MargemEstimada
                }
            );
        }
    }
}