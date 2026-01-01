using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows;

namespace SistemaVendas
{
    public partial class RelatorioGiroEstoqueWindow : Window
    {
        private readonly RelatoriosDAL _relatoriosDal = new RelatoriosDAL();

        public RelatorioGiroEstoqueWindow()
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
            var dados = _relatoriosDal.GetGiroEstoque(inicio, fim);
            dgRelatorio.ItemsSource = dados;
        }

        private void btnFiltrar_Click(object sender, RoutedEventArgs e)
        {
            CarregarDados();
        }

        private void btnImprimir_Click(object sender, RoutedEventArgs e)
        {
            var dados = dgRelatorio.ItemsSource as List<GiroEstoqueRelatorio>;
            if (dados == null || !dados.Any())
            {
                MessageBox.Show("Não há dados para visualizar.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("RELATÓRIO DE GIRO DE ESTOQUE E PREVISÃO");
            sb.AppendLine($"Período Analisado: {dtInicio.SelectedDate:dd/MM/yyyy} a {dtFim.SelectedDate:dd/MM/yyyy}");
            sb.AppendLine($"Emissão: {DateTime.Now:dd/MM/yyyy HH:mm}");
            sb.AppendLine(new string('-', 100));
            sb.AppendLine(string.Format("{0,-40} | {1,12} | {2,12} | {3,12} | {4,12}", "Produto", "Estoque", "Vendido", "Média Dia", "Previsão"));
            sb.AppendLine(new string('-', 100));

            foreach (GiroEstoqueRelatorio item in dados)
            {
                sb.AppendLine(string.Format("{0,-40} | {1,12:N2} | {2,12:N2} | {3,12:N3} | {4,15}",
                    item.Nome.Length > 40 ? item.Nome.Substring(0, 37) + "..." : item.Nome,
                    item.EstoqueAtual,
                    item.VendidoNoPeriodo,
                    item.MediaVendaDiaria,
                    item.PrevisaoFormatada));
            }

            var preview = new PrintPreviewWindow(sb.ToString());
            preview.Owner = this;
            preview.ShowDialog();
        }

        private void btnExportarPDF_Click(object sender, RoutedEventArgs e)
        {
            var dados = dgRelatorio.ItemsSource as List<GiroEstoqueRelatorio>;
            if (dados == null || !dados.Any()) return;

            ExportacaoService.ExportarParaPDF<GiroEstoqueRelatorio>(
                "Relatório de Giro de Estoque",
                new List<string> { "Produto", "Estoque Atual", "Vendido (Per.)", "Média Diária", "Dias p/ Esgotar" },
                dados,
                (GiroEstoqueRelatorio item) => new List<string> {
                    item.Nome,
                    item.EstoqueAtual.ToString("N2"),
                    item.VendidoNoPeriodo.ToString("N2"),
                    item.MediaVendaDiaria.ToString("N3"),
                    item.PrevisaoFormatada
                }
            );
        }

        private void btnExportarExcel_Click(object sender, RoutedEventArgs e)
        {
            var dados = dgRelatorio.ItemsSource as List<GiroEstoqueRelatorio>;
            if (dados == null || !dados.Any()) return;

            ExportacaoService.ExportarParaExcel<GiroEstoqueRelatorio>(
                "Relatório de Giro de Estoque",
                new List<string> { "Produto", "Estoque Atual", "Vendido (Per.)", "Média Diária", "Dias p/ Esgotar" },
                dados,
                (GiroEstoqueRelatorio item) => new List<object> {
                    item.Nome,
                    item.EstoqueAtual,
                    item.VendidoNoPeriodo,
                    item.MediaVendaDiaria,
                    item.PrevisaoFormatada
                }
            );
        }

        private void btnFechar_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
