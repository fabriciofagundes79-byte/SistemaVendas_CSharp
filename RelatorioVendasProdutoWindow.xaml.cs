using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace SistemaVendas
{
    public partial class RelatorioVendasProdutoWindow : Window
    {
        private VendaDAL _vendaDal = new VendaDAL();
        private RelatoriosDAL _relatoriosDal = new RelatoriosDAL();
        private Produto? _produtoSelecionado;

        public RelatorioVendasProdutoWindow()
        {
            InitializeComponent();
            dtInicio.SelectedDate = DateTime.Now.AddMonths(-1);
            dtFim.SelectedDate = DateTime.Now;
            dtInicioHist.SelectedDate = DateTime.Now.AddMonths(-1);
            dtFimHist.SelectedDate = DateTime.Now;
        }

        private void btnFiltrar_Click(object sender, RoutedEventArgs e)
        {
            CarregarDados();
        }

        private void CarregarDados()
        {
            DateTime inicio = dtInicio.SelectedDate ?? DateTime.Now.AddMonths(-1);
            DateTime fim = dtFim.SelectedDate ?? DateTime.Now;

            var dados = _vendaDal.RelatorioVendasPorProduto(inicio, fim);
            dgRelatorio.ItemsSource = dados;

            decimal totalVendas = dados.Sum(d => d.ValorVenda);
            decimal totalLucro = dados.Sum(d => d.LucroTotal);
            decimal margemMedia = totalVendas > 0 ? (totalLucro / totalVendas) * 100 : 0;

            txtTotalVendas.Text = totalVendas.ToString("C2");
            txtTotalLucro.Text = $"{totalLucro:C2} ({margemMedia:N2}%)";
        }

        private void btnBuscarProduto_Click(object sender, RoutedEventArgs e)
        {
            var busca = new BuscaProdutoWindow();
            if (busca.ShowDialog() == true)
            {
                _produtoSelecionado = busca.ProdutoSelecionado;
                if (_produtoSelecionado != null)
                {
                    txtProdutoSelecionado.Text = _produtoSelecionado.Nome;
                }
            }
        }

        private void btnFiltrarHist_Click(object sender, RoutedEventArgs e)
        {
            if (_produtoSelecionado == null)
            {
                MessageBox.Show("Selecione um produto primeiro.", "Aviso");
                return;
            }

            DateTime inicio = dtInicioHist.SelectedDate ?? DateTime.Now.AddMonths(-1);
            DateTime fim = dtFimHist.SelectedDate ?? DateTime.Now;

            var vendas = _relatoriosDal.GetVendasDetalheProduto(_produtoSelecionado.Id, inicio, fim);
            var compras = _relatoriosDal.GetComprasDetalheProduto(_produtoSelecionado.Id, inicio, fim);

            dgVendasHist.ItemsSource = vendas;
            dgComprasHist.ItemsSource = compras;

            txtTotalVendidoHist.Text = vendas.Sum(v => v.Quantidade).ToString("N2");
            txtValorVendidoHist.Text = vendas.Sum(v => v.ValorTotal).ToString("C2");

            txtTotalCompradoHist.Text = compras.Sum(c => c.Quantidade).ToString("N2");
            txtValorCompradoHist.Text = compras.Sum(c => c.ValorTotal).ToString("C2");
        }

        private void btnImprimir_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var dados = dgRelatorio.ItemsSource as List<ProdutoRelatorio>;
                if (dados == null || !dados.Any())
                {
                    MessageBox.Show("Não há dados para visualizar.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                FlowDocument doc = CriarDocumentoRelatorio(dados);
                PrintPreviewWindow preview = new PrintPreviewWindow(doc);
                preview.ShowDialog();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao abrir visualização de impressão: " + ex.Message, "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private FlowDocument CriarDocumentoRelatorio(List<ProdutoRelatorio> dados)
        {
            FlowDocument doc = new FlowDocument();
            doc.PagePadding = new Thickness(40);
            doc.ColumnWidth = 800;

            // Título
            Paragraph pTitulo = new Paragraph(new Run("RELATÓRIO DE VENDAS POR PRODUTO"))
            {
                FontSize = 18,
                FontWeight = FontWeights.Bold,
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 0, 0, 5)
            };
            doc.Blocks.Add(pTitulo);

            // Informações de Período
            Paragraph pInfo = new Paragraph(new Run($"Período: {dtInicio.SelectedDate?.ToString("dd/MM/yyyy") ?? "-"} até {dtFim.SelectedDate?.ToString("dd/MM/yyyy") ?? "-"}\nGerado em: {DateTime.Now:dd/MM/yyyy HH:mm}"))
            {
                FontSize = 10,
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 0, 0, 15)
            };
            doc.Blocks.Add(pInfo);

            // Tabela
            Table table = new Table { CellSpacing = 0, BorderBrush = Brushes.Black, BorderThickness = new Thickness(0.3) };
            table.Columns.Add(new TableColumn { Width = new GridLength(70) });  // Codigo
            table.Columns.Add(new TableColumn { Width = new GridLength(280) }); // Nome
            table.Columns.Add(new TableColumn { Width = new GridLength(50) });  // Qtd
            table.Columns.Add(new TableColumn { Width = new GridLength(90) });  // Venda
            table.Columns.Add(new TableColumn { Width = new GridLength(90) });  // Custo
            table.Columns.Add(new TableColumn { Width = new GridLength(90) });  // Lucro
            table.Columns.Add(new TableColumn { Width = new GridLength(60) });  // Margem

            TableRowGroup group = new TableRowGroup();
            
            // Header
            TableRow header = new TableRow { FontWeight = FontWeights.Bold, Background = Brushes.LightGray, FontSize = 10 };
            header.Cells.Add(new TableCell(new Paragraph(new Run("Código"))) { Padding = new Thickness(3) });
            header.Cells.Add(new TableCell(new Paragraph(new Run("Produto"))) { Padding = new Thickness(3) });
            header.Cells.Add(new TableCell(new Paragraph(new Run("Qtd"))) { Padding = new Thickness(3), TextAlignment = TextAlignment.Right });
            header.Cells.Add(new TableCell(new Paragraph(new Run("Venda"))) { Padding = new Thickness(3), TextAlignment = TextAlignment.Right });
            header.Cells.Add(new TableCell(new Paragraph(new Run("Custo"))) { Padding = new Thickness(3), TextAlignment = TextAlignment.Right });
            header.Cells.Add(new TableCell(new Paragraph(new Run("Lucro"))) { Padding = new Thickness(3), TextAlignment = TextAlignment.Right });
            header.Cells.Add(new TableCell(new Paragraph(new Run("%"))) { Padding = new Thickness(3), TextAlignment = TextAlignment.Right });
            group.Rows.Add(header);

            foreach (ProdutoRelatorio item in dados)
            {
                TableRow row = new TableRow { FontSize = 9 };
                row.Cells.Add(new TableCell(new Paragraph(new Run(item.Codigo))) { Padding = new Thickness(3) });
                row.Cells.Add(new TableCell(new Paragraph(new Run(item.Nome))) { Padding = new Thickness(3) });
                row.Cells.Add(new TableCell(new Paragraph(new Run(item.Quantidade.ToString("N2")))) { Padding = new Thickness(3), TextAlignment = TextAlignment.Right });
                row.Cells.Add(new TableCell(new Paragraph(new Run(item.ValorVenda.ToString("C2")))) { Padding = new Thickness(3), TextAlignment = TextAlignment.Right });
                row.Cells.Add(new TableCell(new Paragraph(new Run(item.ValorCustoTotal.ToString("C2")))) { Padding = new Thickness(3), TextAlignment = TextAlignment.Right });
                row.Cells.Add(new TableCell(new Paragraph(new Run(item.LucroTotal.ToString("C2")))) { Padding = new Thickness(3), TextAlignment = TextAlignment.Right });
                row.Cells.Add(new TableCell(new Paragraph(new Run(item.MargemLucro.ToString("N1") + "%"))) { Padding = new Thickness(3), TextAlignment = TextAlignment.Right });
                group.Rows.Add(row);
            }

            // Totais na tabela
            decimal totalV = dados.Sum(d => d.ValorVenda);
            decimal totalC = dados.Sum(d => d.ValorCustoTotal);
            decimal totalL = dados.Sum(d => d.LucroTotal);
            decimal margemM = totalC > 0 ? (totalL / totalC) * 100 : 0;

            TableRow footer = new TableRow { FontWeight = FontWeights.Bold, Background = Brushes.WhiteSmoke, FontSize = 10 };
            footer.Cells.Add(new TableCell(new Paragraph(new Run("TOTAIS"))) { ColumnSpan = 3, Padding = new Thickness(3) });
            footer.Cells.Add(new TableCell(new Paragraph(new Run(totalV.ToString("C2")))) { Padding = new Thickness(3), TextAlignment = TextAlignment.Right });
            footer.Cells.Add(new TableCell(new Paragraph(new Run(totalC.ToString("C2")))) { Padding = new Thickness(3), TextAlignment = TextAlignment.Right });
            footer.Cells.Add(new TableCell(new Paragraph(new Run(totalL.ToString("C2")))) { Padding = new Thickness(3), TextAlignment = TextAlignment.Right });
            footer.Cells.Add(new TableCell(new Paragraph(new Run(margemM.ToString("N1") + "%"))) { Padding = new Thickness(3), TextAlignment = TextAlignment.Right });
            group.Rows.Add(footer);

            table.RowGroups.Add(group);
            doc.Blocks.Add(table);

            return doc;
        }

        private void btnExportarPDF_Click(object sender, RoutedEventArgs e)
        {
            var dados = dgRelatorio.ItemsSource as List<ProdutoRelatorio>;
            if (dados == null || !dados.Any()) return;

            ExportacaoService.ExportarParaPDF(
                "Relatório de Vendas por Produto",
                new List<string> { "Código", "Produto", "Qtd", "Venda", "Custo", "Lucro", "%" },
                dados,
                item => new List<string> {
                    item.Codigo,
                    item.Nome,
                    item.Quantidade.ToString("N2"),
                    item.ValorVenda.ToString("C2"),
                    item.ValorCustoTotal.ToString("C2"),
                    item.LucroTotal.ToString("C2"),
                    item.MargemLucro.ToString("N1") + "%"
                }
            );
        }

        private void btnExportarExcel_Click(object sender, RoutedEventArgs e)
        {
            var dados = dgRelatorio.ItemsSource as List<ProdutoRelatorio>;
            if (dados == null || !dados.Any()) return;

            ExportacaoService.ExportarParaExcel(
                "Relatorio_Vendas_Produto",
                new List<string> { "Código", "Produto", "Quantidade", "Venda Total", "Custo Total", "Lucro Total", "Margem (%)" },
                dados,
                item => new List<object> {
                    item.Codigo,
                    item.Nome,
                    item.Quantidade,
                    item.ValorVenda,
                    item.ValorCustoTotal,
                    item.LucroTotal,
                    item.MargemLucro
                }
            );
        }

        private void btnImprimirHist_Click(object sender, RoutedEventArgs e)
        {
            if (_produtoSelecionado == null) return;
            var vendas = dgVendasHist.ItemsSource as List<VendaDetalheRelatorio>;
            var compras = dgComprasHist.ItemsSource as List<CompraDetalheRelatorio>;

            if ((vendas == null || !vendas.Any()) && (compras == null || !compras.Any()))
            {
                MessageBox.Show("Não há dados para imprimir.", "Aviso");
                return;
            }

            FlowDocument doc = CriarDocumentoHistorico(vendas, compras);
            PrintPreviewWindow preview = new PrintPreviewWindow(doc);
            preview.ShowDialog();
        }

        private FlowDocument CriarDocumentoHistorico(List<VendaDetalheRelatorio> vendas, List<CompraDetalheRelatorio> compras)
        { 
            FlowDocument doc = new FlowDocument { PagePadding = new Thickness(40), ColumnWidth = 800 };

            doc.Blocks.Add(new Paragraph(new Run("HISTÓRICO DE MOVIMENTAÇÃO POR PRODUTO"))
            {
                FontSize = 18, FontWeight = FontWeights.Bold, TextAlignment = TextAlignment.Center
            });

            doc.Blocks.Add(new Paragraph(new Run($"Produto: {_produtoSelecionado?.Nome}\nPeríodo: {dtInicioHist.SelectedDate?.ToShortDateString()} a {dtFimHist.SelectedDate?.ToShortDateString()}"))
            {
                FontSize = 12, TextAlignment = TextAlignment.Center, Margin = new Thickness(0, 0, 0, 20)
            });

            // Vendas
            doc.Blocks.Add(new Paragraph(new Run("VENDAS")) { FontSize = 14, FontWeight = FontWeights.Bold, Foreground = Brushes.DarkRed });
            Table tVendas = new Table { CellSpacing = 0, BorderBrush = Brushes.Black, BorderThickness = new Thickness(0.3) };
            tVendas.Columns.Add(new TableColumn { Width = new GridLength(120) });
            tVendas.Columns.Add(new TableColumn { Width = new GridLength(300) });
            tVendas.Columns.Add(new TableColumn { Width = new GridLength(80) });
            tVendas.Columns.Add(new TableColumn { Width = new GridLength(100) });
            tVendas.Columns.Add(new TableColumn { Width = new GridLength(100) });

            TableRowGroup gVendas = new TableRowGroup();
            TableRow hVendas = new TableRow { FontWeight = FontWeights.Bold, Background = Brushes.LightGray };
            hVendas.Cells.Add(new TableCell(new Paragraph(new Run("Data"))));
            hVendas.Cells.Add(new TableCell(new Paragraph(new Run("Cliente"))));
            hVendas.Cells.Add(new TableCell(new Paragraph(new Run("Qtd"))));
            hVendas.Cells.Add(new TableCell(new Paragraph(new Run("Vl. Unit"))));
            hVendas.Cells.Add(new TableCell(new Paragraph(new Run("Vl. Total"))));
            gVendas.Rows.Add(hVendas);

            if (vendas != null)
            {
                foreach (var v in vendas)
                {
                    TableRow row = new TableRow();
                    row.Cells.Add(new TableCell(new Paragraph(new Run(v.Data.ToString("dd/MM/yyyy HH:mm")))));
                    row.Cells.Add(new TableCell(new Paragraph(new Run(v.Cliente))));
                    row.Cells.Add(new TableCell(new Paragraph(new Run(v.Quantidade.ToString("N2")))));
                    row.Cells.Add(new TableCell(new Paragraph(new Run(v.ValorUnitario.ToString("C2")))));
                    row.Cells.Add(new TableCell(new Paragraph(new Run(v.ValorTotal.ToString("C2")))));
                    gVendas.Rows.Add(row);
                }
            }
            tVendas.RowGroups.Add(gVendas);
            doc.Blocks.Add(tVendas);

            // Compras
            doc.Blocks.Add(new Paragraph(new Run("COMPRAS")) { FontSize = 14, FontWeight = FontWeights.Bold, Foreground = Brushes.DarkBlue, Margin = new Thickness(0, 20, 0, 5) });
            Table tCompras = new Table { CellSpacing = 0, BorderBrush = Brushes.Black, BorderThickness = new Thickness(0.3) };
            tCompras.Columns.Add(new TableColumn { Width = new GridLength(120) });
            tCompras.Columns.Add(new TableColumn { Width = new GridLength(300) });
            tCompras.Columns.Add(new TableColumn { Width = new GridLength(80) });
            tCompras.Columns.Add(new TableColumn { Width = new GridLength(100) });
            tCompras.Columns.Add(new TableColumn { Width = new GridLength(100) });

            TableRowGroup gCompras = new TableRowGroup();
            TableRow hCompras = new TableRow { FontWeight = FontWeights.Bold, Background = Brushes.LightGray };
            hCompras.Cells.Add(new TableCell(new Paragraph(new Run("Data"))));
            hCompras.Cells.Add(new TableCell(new Paragraph(new Run("Fornecedor"))));
            hCompras.Cells.Add(new TableCell(new Paragraph(new Run("Qtd"))));
            hCompras.Cells.Add(new TableCell(new Paragraph(new Run("Vl. Unit"))));
            hCompras.Cells.Add(new TableCell(new Paragraph(new Run("Vl. Total"))));
            gCompras.Rows.Add(hCompras);

            if (compras != null)
            {
                foreach (var c in compras)
                {
                    TableRow row = new TableRow();
                    row.Cells.Add(new TableCell(new Paragraph(new Run(c.Data.ToString("dd/MM/yyyy HH:mm")))));
                    row.Cells.Add(new TableCell(new Paragraph(new Run(c.Fornecedor))));
                    row.Cells.Add(new TableCell(new Paragraph(new Run(c.Quantidade.ToString("N2")))));
                    row.Cells.Add(new TableCell(new Paragraph(new Run(c.ValorUnitario.ToString("C2")))));
                    row.Cells.Add(new TableCell(new Paragraph(new Run(c.ValorTotal.ToString("C2")))));
                    gCompras.Rows.Add(row);
                }
            }
            tCompras.RowGroups.Add(gCompras);
            doc.Blocks.Add(tCompras);

            return doc;
        }

        private void btnExportarPDFHist_Click(object sender, RoutedEventArgs e)
        {
            if (_produtoSelecionado == null) return;
            var vendas = dgVendasHist.ItemsSource as List<VendaDetalheRelatorio>;
            if (vendas == null || !vendas.Any())
            {
                MessageBox.Show("Não há vendas para exportar.", "Aviso");
                return;
            }

            ExportacaoService.ExportarParaPDF(
                $"Historico_Vendas_{_produtoSelecionado.Nome}",
                new List<string> { "Data", "Cliente", "Qtd", "Vl. Unit", "Vl. Total" },
                vendas,
                item => new List<string> {
                    item.Data.ToString("dd/MM/yyyy HH:mm"),
                    item.Cliente,
                    item.Quantidade.ToString("N2"),
                    item.ValorUnitario.ToString("C2"),
                    item.ValorTotal.ToString("C2")
                }
            );
        }

        private void btnExportarExcelHist_Click(object sender, RoutedEventArgs e)
        {
            if (_produtoSelecionado == null) return;
            var vendas = dgVendasHist.ItemsSource as List<VendaDetalheRelatorio>;
            if (vendas == null || !vendas.Any()) return;

            ExportacaoService.ExportarParaExcel(
                $"Historico_Vendas_{_produtoSelecionado.Nome}",
                new List<string> { "Data", "Cliente", "Quantidade", "Valor Unitario", "Valor Total" },
                vendas,
                item => new List<object> {
                    item.Data,
                    item.Cliente,
                    item.Quantidade,
                    item.ValorUnitario,
                    item.ValorTotal
                }
            );
        }

        private void btnFechar_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}
