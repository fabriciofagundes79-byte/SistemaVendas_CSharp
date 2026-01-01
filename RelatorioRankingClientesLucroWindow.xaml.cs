using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows;

namespace SistemaVendas
{
    public partial class RelatorioRankingClientesLucroWindow : Window
    {
        private readonly RelatoriosDAL _relatoriosDal = new RelatoriosDAL();

        public RelatorioRankingClientesLucroWindow()
        {
            InitializeComponent();
            dtInicio.SelectedDate = DateTime.Now.AddMonths(-1);
            dtFim.SelectedDate = DateTime.Now;
            CarregarDados();
        }

        private void CarregarDados()
        {
            DateTime inicio = dtInicio.SelectedDate ?? DateTime.Now.AddMonths(-1);
            DateTime fim = dtFim.SelectedDate ?? DateTime.Now;
            var dados = _relatoriosDal.GetRankingClientesLucro(inicio, fim);
            dgRelatorio.ItemsSource = dados;
        }

        private void btnFiltrar_Click(object sender, RoutedEventArgs e)
        {
            CarregarDados();
        }

        private void btnImprimir_Click(object sender, RoutedEventArgs e)
        {
            var dados = dgRelatorio.ItemsSource as List<RankingClienteLucro>;
            if (dados == null || !dados.Any())
            {
                MessageBox.Show("Não há dados para visualizar.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("RANKING DE CLIENTES POR LUCRATIVIDADE");
            sb.AppendLine($"Período: {dtInicio.SelectedDate:dd/MM/yyyy} a {dtFim.SelectedDate:dd/MM/yyyy}");
            sb.AppendLine($"Emissão: {DateTime.Now:dd/MM/yyyy HH:mm}");
            sb.AppendLine(new string('-', 90));
            sb.AppendLine(string.Format("{0,-40} | {1,12} | {2,12} | {3,12} | {4,8}", "Cliente", "Venda Total", "Custo Total", "Lucro Líq.", "Marg%"));
            sb.AppendLine(new string('-', 90));

            foreach (RankingClienteLucro item in dados)
            {
                sb.AppendLine(string.Format("{0,-40} | {1,12:C2} | {2,12:C2} | {3,12:C2} | {4,8:N1}%",
                    item.Nome.Length > 40 ? item.Nome.Substring(0, 37) + "..." : item.Nome,
                    item.ValorVenda,
                    item.ValorCusto,
                    item.Lucro,
                    item.Margem));
            }

            var preview = new PrintPreviewWindow(sb.ToString());
            preview.Owner = this;
            preview.ShowDialog();
        }

        private void btnExportarPDF_Click(object sender, RoutedEventArgs e)
        {
            var dados = dgRelatorio.ItemsSource as List<RankingClienteLucro>;
            if (dados == null || !dados.Any()) return;

            ExportacaoService.ExportarParaPDF<RankingClienteLucro>(
                "Ranking de Clientes por Lucratividade",
                new List<string> { "Cliente", "Venda Total", "Custo Total", "Lucro Líquido", "Margem (%)" },
                dados,
                (RankingClienteLucro item) => new List<string> {
                    item.Nome,
                    item.ValorVenda.ToString("C2"),
                    item.ValorCusto.ToString("C2"),
                    item.Lucro.ToString("C2"),
                    item.Margem.ToString("N2") + "%"
                }
            );
        }

        private void btnExportarExcel_Click(object sender, RoutedEventArgs e)
        {
            var dados = dgRelatorio.ItemsSource as List<RankingClienteLucro>;
            if (dados == null || !dados.Any()) return;

            ExportacaoService.ExportarParaExcel(
                "Ranking de Clientes por Lucratividade",
                new List<string> { "Cliente", "Venda Total", "Custo Total", "Lucro Líquido", "Margem (%)" },
                dados,
                item => new List<object> {
                    item.Nome,
                    item.ValorVenda,
                    item.ValorCusto,
                    item.Lucro,
                    item.Margem
                }
            );
        }

        private void btnFechar_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
