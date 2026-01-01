using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Documents;

namespace SistemaVendas
{
    public partial class RelatorioCurvaABCWindow : Window
    {
        private readonly RelatoriosDAL _relatoriosDal = new RelatoriosDAL();

        public RelatorioCurvaABCWindow()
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
            var dados = _relatoriosDal.GetCurvaABC(inicio, fim);
            dgRelatorio.ItemsSource = dados;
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
            var dados = dgRelatorio.ItemsSource as List<CurvaABCProduto>;
            if (dados == null || !dados.Any()) return;

            // Criar um preview textual simples por enquanto
            string relatorio = "RELATÓRIO CURVA ABC DE PRODUTOS\n";
            relatorio += $"Período: {dtInicio.SelectedDate:dd/MM/yyyy} a {dtFim.SelectedDate:dd/MM/yyyy}\n";
            relatorio += new string('-', 80) + "\n";
            relatorio += string.Format("{0,-10} {1,-40} {2,12} {3,8} {4,8}\n", "COD", "PRODUTO", "VENDA", "%", "CLASSE");
            relatorio += new string('-', 80) + "\n";

            foreach (CurvaABCProduto item in dados)
            {
                relatorio += string.Format("{0,-10} {1,-40} {2,12:C2} {3,8:N2} {4,8}\n",
                    item.ProdutoId,
                    item.Nome.Length > 40 ? item.Nome.Substring(0, 37) + "..." : item.Nome,
                    item.ValorVenda,
                    item.Percentual,
                    item.Classificacao);
            }

            var preview = new PrintPreviewWindow(relatorio);
            preview.Owner = this;
            preview.ShowDialog();
        }

        private void btnExportarPDF_Click(object sender, RoutedEventArgs e)
        {
            var dados = dgRelatorio.ItemsSource as List<CurvaABCProduto>;
            if (dados == null || !dados.Any()) return;

            ExportacaoService.ExportarParaPDF<CurvaABCProduto>(
                "Relatório Curva ABC de Produtos",
                new List<string> { "Cód", "Produto", "Venda Total", "%", "% Acum.", "Classe" },
                dados,
                (CurvaABCProduto item) => new List<string> {
                    item.ProdutoId.ToString(),
                    item.Nome,
                    item.ValorVenda.ToString("C2"),
                    item.Percentual.ToString("N2"),
                    item.PercentualAcumulado.ToString("N2"),
                    item.Classificacao
                }
            );
        }

        private void btnExportarExcel_Click(object sender, RoutedEventArgs e)
        {
            var dados = dgRelatorio.ItemsSource as List<CurvaABCProduto>;
            if (dados == null || !dados.Any()) return;

            ExportacaoService.ExportarParaExcel(
                "Relatório Curva ABC de Produtos",
                new List<string> { "Cód", "Produto", "Venda Total", "%", "% Acum.", "Classe" },
                dados,
                item => new List<object> {
                    item.ProdutoId,
                    item.Nome,
                    item.ValorVenda,
                    item.Percentual,
                    item.PercentualAcumulado,
                    item.Classificacao
                }
            );
        }
    }
}
