using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows;
using LiveCharts;
using LiveCharts.Wpf;
using MessageBox = System.Windows.MessageBox;

namespace SistemaVendas
{
    public partial class DashboardDespesasWindow : Window
    {
        private DespesaDAL _dal = new DespesaDAL();

        public DashboardDespesasWindow()
        {
            InitializeComponent();
            dtInicio.SelectedDate = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
            dtFim.SelectedDate = DateTime.Now;
            CarregarDados();
        }

        private void btnFiltrar_Click(object sender, RoutedEventArgs e)
        {
            CarregarDados();
        }

        private void CarregarDados()
        {
            if (dtInicio.SelectedDate == null || dtFim.SelectedDate == null) return;

            var totais = _dal.GetTotaisPorTipo(dtInicio.SelectedDate.Value, dtFim.SelectedDate.Value);
            
            SeriesCollection series = new SeriesCollection();
            var resumo = new List<dynamic>();

            foreach (var item in totais.OrderByDescending(x => x.Value))
            {
                series.Add(new PieSeries
                {
                    Title = item.Key,
                    Values = new ChartValues<decimal> { item.Value },
                    DataLabels = true,
                    LabelPoint = chartPoint => string.Format("{0} ({1:P})", chartPoint.SeriesView.Title, chartPoint.Participation)
                });

                resumo.Add(new { Chave = item.Key, Valor = item.Value });
            }

            chartDespesas.Series = series;
            icResumo.ItemsSource = resumo;

            if (totais.Count == 0)
            {
                MessageBox.Show("Nenhuma despesa encontrada para o período selecionado.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void btnImprimir_Click(object sender, RoutedEventArgs e)
        {
            var itens = icResumo.ItemsSource as IEnumerable<dynamic>;
            if (itens == null || !itens.Any())
            {
                MessageBox.Show("Não há dados para visualizar.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("DASHBOARD DE DESPESAS - RESUMO POR CATEGORIA");
            sb.AppendLine($"Período: {dtInicio.SelectedDate:dd/MM/yyyy} a {dtFim.SelectedDate:dd/MM/yyyy}");
            sb.AppendLine($"Emissão: {DateTime.Now:dd/MM/yyyy HH:mm}");
            sb.AppendLine(new string('-', 60));
            sb.AppendLine(string.Format("{0,-40} | {1,15}", "Categoria", "Valor Total"));
            sb.AppendLine(new string('-', 60));

            decimal totalGeral = 0;
            foreach (var item in itens)
            {
                sb.AppendLine(string.Format("{0,-40} | {1,15:C2}", item.Chave, item.Valor));
                totalGeral += (decimal)item.Valor;
            }

            sb.AppendLine(new string('-', 60));
            sb.AppendLine(string.Format("{0,-40} | {1,15:C2}", "TOTAL GERAL", totalGeral));

            var preview = new PrintPreviewWindow(sb.ToString());
            preview.Owner = this;
            preview.ShowDialog();
        }

        private void btnExportarPDF_Click(object sender, RoutedEventArgs e)
        {
            var itens = icResumo.ItemsSource as IEnumerable<dynamic>;
            if (itens == null || !itens.Any()) return;

            var dadosList = itens.ToList();

            ExportacaoService.ExportarParaPDF(
                "Resumo de Despesas por Categoria",
                new List<string> { "Categoria", "Valor Total" },
                dadosList,
                item => new List<string> {
                    item.Chave.ToString(),
                    ((decimal)item.Valor).ToString("C2")
                }
            );
        }

        private void btnExportarExcel_Click(object sender, RoutedEventArgs e)
        {
            var itens = icResumo.ItemsSource as IEnumerable<dynamic>;
            if (itens == null || !itens.Any()) return;

            var dadosList = itens.ToList();

            ExportacaoService.ExportarParaExcel(
                "Resumo de Despesas por Categoria",
                new List<string> { "Categoria", "Valor Total" },
                dadosList,
                item => new List<object> {
                    item.Chave.ToString(),
                    (decimal)item.Valor
                }
            );
        }
    }
}
