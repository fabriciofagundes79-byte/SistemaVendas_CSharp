using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows;

namespace SistemaVendas
{
    public partial class RelatorioFluxoCaixaWindow : Window
    {
        private readonly RelatoriosDAL _relatoriosDal = new RelatoriosDAL();

        public RelatorioFluxoCaixaWindow()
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
            var dados = _relatoriosDal.GetFluxoCaixa(inicio, fim);
            dgRelatorio.ItemsSource = dados;
        }

        private void btnFiltrar_Click(object sender, RoutedEventArgs e)
        {
            CarregarDados();
        }

        private void btnImprimir_Click(object sender, RoutedEventArgs e)
        {
            var dados = dgRelatorio.ItemsSource as List<FluxoCaixaRelatorio>;
            if (dados == null || !dados.Any())
            {
                MessageBox.Show("Não há dados para visualizar.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("RELATÓRIO DE FLUXO DE CAIXA (REALIZADO)");
            sb.AppendLine($"Período: {dtInicio.SelectedDate:dd/MM/yyyy} a {dtFim.SelectedDate:dd/MM/yyyy}");
            sb.AppendLine($"Emissão: {DateTime.Now:dd/MM/yyyy HH:mm}");
            sb.AppendLine(new string('-', 80));
            sb.AppendLine(string.Format("{0,-12} | {1,12} | {2,12} | {3,12} | {4,12}", "Data", "Entradas", "Saídas", "Saldo Dia", "Acumulado"));
            sb.AppendLine(new string('-', 80));

            foreach (FluxoCaixaRelatorio item in dados)
            {
                sb.AppendLine(string.Format("{0,-12:dd/MM/yyyy} | {1,12:C2} | {2,12:C2} | {3,12:C2} | {4,12:C2}",
                    item.Data, item.Entradas, item.Saidas, item.Saldo, item.Acumulado));
            }

            var preview = new PrintPreviewWindow(sb.ToString());
            preview.Owner = this;
            preview.ShowDialog();
        }

        private void btnExportarPDF_Click(object sender, RoutedEventArgs e)
        {
            var dados = dgRelatorio.ItemsSource as List<FluxoCaixaRelatorio>;
            if (dados == null || !dados.Any()) return;

            ExportacaoService.ExportarParaPDF<FluxoCaixaRelatorio>(
                "Relatório de Fluxo de Caixa",
                new List<string> { "Data", "Entradas", "Saídas", "Saldo Dia", "Acumulado" },
                dados,
                (FluxoCaixaRelatorio item) => new List<string> {
                    item.Data.ToString("dd/MM/yyyy"),
                    item.Entradas.ToString("C2"),
                    item.Saidas.ToString("C2"),
                    item.Saldo.ToString("C2"),
                    item.Acumulado.ToString("C2")
                }
            );
        }

        private void btnExportarExcel_Click(object sender, RoutedEventArgs e)
        {
            var dados = dgRelatorio.ItemsSource as List<FluxoCaixaRelatorio>;
            if (dados == null || !dados.Any()) return;

            ExportacaoService.ExportarParaExcel(
                "Relatório de Fluxo de Caixa",
                new List<string> { "Data", "Entradas", "Saídas", "Saldo Dia", "Acumulado" },
                dados,
                item => new List<object> {
                    item.Data,
                    item.Entradas,
                    item.Saidas,
                    item.Saldo,
                    item.Acumulado
                }
            );
        }

        private void btnFechar_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
