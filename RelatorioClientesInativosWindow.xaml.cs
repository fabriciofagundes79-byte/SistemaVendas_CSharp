using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace SistemaVendas
{
    public partial class RelatorioClientesInativosWindow : Window
    {
        private readonly RelatoriosDAL _relatoriosDal = new RelatoriosDAL();

        public RelatorioClientesInativosWindow()
        {
            InitializeComponent();
            CarregarDados();
        }

        private void CarregarDados()
        {
            if (int.TryParse(txtDias.Text, out int dias))
            {
                var dados = _relatoriosDal.GetClientesInativos(dias);
                dgRelatorio.ItemsSource = dados;
            }
        }

        private void btnFiltrar_Click(object sender, RoutedEventArgs e)
        {
            CarregarDados();
        }

        private void btnFechar_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void btnImprimir_Click(object sender, RoutedEventArgs e)
        {
            var dados = dgRelatorio.ItemsSource as List<ClienteInativo>;
            if (dados == null || !dados.Any()) return;

            string relatorio = "RELATÓRIO DE CLIENTES INATIVOS\n";
            relatorio += $"Inativos há mais de {txtDias.Text} dias\n";
            relatorio += new string('-', 90) + "\n";
            relatorio += string.Format("{0,-6} {1,-35} {2,-15} {3,-12} {4,-8} {5,-12}\n", "ID", "CLIENTE", "TELEFONE", "ÚLT. COMPRA", "DIAS", "TOTAL GASTO");
            relatorio += new string('-', 90) + "\n";

            foreach (ClienteInativo item in dados)
            {
                relatorio += string.Format("{0,-6} {1,-35} {2,-15} {3,-12:dd/MM/yyyy} {4,-8} {5,-12:C2}\n",
                    item.Id,
                    item.Nome.Length > 35 ? item.Nome.Substring(0, 32) + "..." : item.Nome,
                    item.Telefone,
                    item.UltimaCompra,
                    item.DiasInativo,
                    item.TotalGasto);
            }

            var preview = new PrintPreviewWindow(relatorio);
            preview.Owner = this;
            preview.ShowDialog();
        }

        private void btnExportarPDF_Click(object sender, RoutedEventArgs e)
        {
            var dados = dgRelatorio.ItemsSource as List<ClienteInativo>;
            if (dados == null || !dados.Any()) return;

            ExportacaoService.ExportarParaPDF<ClienteInativo>(
                "Relatório de Clientes Inativos",
                new List<string> { "ID", "Cliente", "Telefone", "Últ. Compra", "Dias", "Total Gasto" },
                dados,
                (ClienteInativo item) => new List<string> {
                    item.Id.ToString(),
                    item.Nome,
                    item.Telefone,
                    item.UltimaCompra?.ToString("dd/MM/yyyy") ?? "-",
                    item.DiasInativo.ToString(),
                    item.TotalGasto.ToString("C2")
                }
            );
        }

        private void btnExportarExcel_Click(object sender, RoutedEventArgs e)
        {
            var dados = dgRelatorio.ItemsSource as List<ClienteInativo>;
            if (dados == null || !dados.Any()) return;

            ExportacaoService.ExportarParaExcel<ClienteInativo>(
                "Relatório de Clientes Inativos",
                new List<string> { "ID", "Cliente", "Telefone", "Últ. Compra", "Dias", "Total Gasto" },
                dados,
                (ClienteInativo item) => new List<object> {
                    item.Id,
                    item.Nome,
                    item.Telefone,
                    item.UltimaCompra,
                    item.DiasInativo,
                    item.TotalGasto
                }
            );
        }
    }
}
