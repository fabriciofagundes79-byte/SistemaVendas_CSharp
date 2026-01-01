using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Xps.Packaging;
using System.Windows.Xps;

// Aliases para evitar ambiguidades com WinForms
using MessageBox = System.Windows.MessageBox;
using Brushes = System.Windows.Media.Brushes;
using Color = System.Windows.Media.Color;

namespace SistemaVendas
{
    public partial class RelatorioContasReceberWindow : Window
    {
        private ContasReceberDAL _dal = new ContasReceberDAL();
        private ClienteDAL _clienteDal = new ClienteDAL();
        private CreditosClienteDAL _creditoDal = new CreditosClienteDAL();
        private VendaDAL _vendaDal = new VendaDAL();
        private Cliente? _clienteSelecionado;

        public RelatorioContasReceberWindow()
        {
            InitializeComponent();
            dtInicio.SelectedDate = DateTime.Now.AddMonths(-1);
            dtFim.SelectedDate = DateTime.Now;
        }

        private void btnBuscarCliente_Click(object sender, RoutedEventArgs e)
        {
            BuscaClienteWindow busca = new BuscaClienteWindow();
            if (busca.ShowDialog() == true && busca.ClienteSelecionado != null)
            {
                _clienteSelecionado = busca.ClienteSelecionado;
                txtCliente.Text = _clienteSelecionado.Nome;
            }
        }

        private void btnLimparCliente_Click(object sender, RoutedEventArgs e)
        {
            _clienteSelecionado = null;
            txtCliente.Clear();
        }

        private void dgContas_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (dgContas.SelectedItem is ContaReceberRelatorioItem item && item.IdVenda.HasValue)
            {
                try
                {
                    var itens = _vendaDal.ListarItens(item.IdVenda.Value);
                    dgProdutos.ItemsSource = itens;
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Erro ao carregar itens da venda: " + ex.Message);
                }
            }
            else
            {
                dgProdutos.ItemsSource = null;
            }
        }

        private void btnFiltrar_Click(object sender, RoutedEventArgs e)
        {
            CarregarDados();
        }

        private void btnEnviarEmail_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var contas = dgContas.ItemsSource as List<ContaReceberRelatorioItem>;
                if (contas == null || !contas.Any())
                {
                    MessageBox.Show("Não há dados para enviar.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                string emailDestino = "";
                if (_clienteSelecionado != null && !string.IsNullOrEmpty(_clienteSelecionado.Email))
                {
                    emailDestino = _clienteSelecionado.Email;
                }

                FlowDocument doc = CriarDocumentoRelatorio(contas);
                
                string tempXps = Path.Combine(Path.GetTempPath(), $"RelatorioContasReceber_{DateTime.Now:yyyyMMddHHmmss}.xps");
                
                using (XpsDocument xpsDoc = new XpsDocument(tempXps, FileAccess.Write))
                {
                    XpsDocumentWriter writer = XpsDocument.CreateXpsDocumentWriter(xpsDoc);
                    writer.Write(((IDocumentPaginatorSource)doc).DocumentPaginator);
                }

                EmailService emailService = new EmailService();
                string corpo = $"Olá,<br><br>Segue em anexo o relatório de contas a receber gerado em {DateTime.Now:dd/MM/yyyy HH:mm}.<br><br>Atenciosamente,<br>Sistema de Vendas";
                
                if (emailService.EnviarRelatorio(emailDestino, "Relatório de Contas a Receber", corpo, tempXps))
                {
                    MessageBox.Show("Relatório enviado com sucesso!", "Sucesso", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                
                if (File.Exists(tempXps)) File.Delete(tempXps);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao enviar e-mail: " + ex.Message, "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private FlowDocument CriarDocumentoRelatorio(List<ContaReceberRelatorioItem> contas)
        {
            FlowDocument doc = new FlowDocument();
            doc.PagePadding = new Thickness(40);
            doc.PageWidth = 850;
            doc.ColumnGap = 0;
            doc.ColumnWidth = 850;

            Paragraph title = new Paragraph(new Run("RELATÓRIO DE CONTAS A RECEBER"));
            title.FontSize = 22;
            title.FontWeight = FontWeights.Bold;
            title.TextAlignment = TextAlignment.Center;
            title.Margin = new Thickness(0, 0, 0, 5);
            doc.Blocks.Add(title);

            Paragraph headerInfo = new Paragraph();
            headerInfo.Inlines.Add(new Run($"Data de Emissão: {DateTime.Now:dd/MM/yyyy HH:mm}\n"));
            headerInfo.Inlines.Add(new Run($"Filtros: Cliente: {(_clienteSelecionado?.Nome ?? "TODOS")} | Período: {(dtInicio.SelectedDate?.ToString("dd/MM/yyyy") ?? "Início")} até {(dtFim.SelectedDate?.ToString("dd/MM/yyyy") ?? "Fim")}"));
            headerInfo.FontSize = 11;
            headerInfo.Foreground = Brushes.DimGray;
            headerInfo.TextAlignment = TextAlignment.Center;
            doc.Blocks.Add(headerInfo);

            doc.Blocks.Add(new BlockUIContainer(new Separator { Margin = new Thickness(0, 5, 0, 15), Height = 1, Background = Brushes.Black }));

            var clientes = contas.GroupBy(c => c.NomeCliente).OrderBy(g => g.Key);

            decimal totalGeralAberto = 0;
            decimal totalGeralPago = 0;
            decimal totalGeralJuros = 0;

            foreach (var grupo in clientes)
            {
                Section clienteSection = new Section();
                Paragraph clienteHeader = new Paragraph(new Run($"CLIENTE: {grupo.Key.ToUpper()}"));
                clienteHeader.FontSize = 13;
                clienteHeader.FontWeight = FontWeights.Bold;
                clienteHeader.Background = new SolidColorBrush(Color.FromRgb(245, 245, 245));
                clienteHeader.Padding = new Thickness(8, 4, 8, 4);
                clienteHeader.Margin = new Thickness(0, 15, 0, 5);
                clienteSection.Blocks.Add(clienteHeader);

                decimal subTotalAberto = 0;
                decimal subTotalPago = 0;
                decimal subTotalJuros = 0;

                var vendas = grupo.GroupBy(c => c.IdVenda);

                foreach (var vendaGrupo in vendas)
                {
                    if (vendaGrupo.Key.HasValue)
                    {
                        Paragraph vendaTitle = new Paragraph(new Run($"VENDA #{vendaGrupo.Key}"));
                        vendaTitle.FontSize = 11;
                        vendaTitle.FontWeight = FontWeights.Bold;
                        vendaTitle.Margin = new Thickness(0, 10, 0, 5);
                        vendaTitle.Foreground = Brushes.MidnightBlue;
                        clienteSection.Blocks.Add(vendaTitle);

                        var produtos = _vendaDal.ListarItens(vendaGrupo.Key.Value);
                        if (produtos.Any())
                        {
                            Paragraph prodLabel = new Paragraph(new Run("PRODUTOS:")) { FontSize = 10, FontWeight = FontWeights.SemiBold, Margin = new Thickness(5, 5, 0, 2) };
                            clienteSection.Blocks.Add(prodLabel);

                            Table tableProd = new Table { CellSpacing = 0, BorderBrush = Brushes.Silver, BorderThickness = new Thickness(0.5), Margin = new Thickness(5, 0, 0, 10) };
                            tableProd.Columns.Add(new TableColumn { Width = new GridLength(40) });
                            tableProd.Columns.Add(new TableColumn { Width = new GridLength(350) });
                            tableProd.Columns.Add(new TableColumn { Width = new GridLength(60) });
                            tableProd.Columns.Add(new TableColumn { Width = new GridLength(90) });
                            tableProd.Columns.Add(new TableColumn { Width = new GridLength(90) });

                            TableRowGroup groupProd = new TableRowGroup();
                            TableRow headerRow = new TableRow { Background = Brushes.WhiteSmoke, FontWeight = FontWeights.Bold, FontSize = 10 };
                            headerRow.Cells.Add(new TableCell(new Paragraph(new Run("ID"))) { Padding = new Thickness(3) });
                            headerRow.Cells.Add(new TableCell(new Paragraph(new Run("Produto"))) { Padding = new Thickness(3) });
                            headerRow.Cells.Add(new TableCell(new Paragraph(new Run("Qtd"))) { Padding = new Thickness(3), TextAlignment = TextAlignment.Right });
                            headerRow.Cells.Add(new TableCell(new Paragraph(new Run("Unit"))) { Padding = new Thickness(3), TextAlignment = TextAlignment.Right });
                            headerRow.Cells.Add(new TableCell(new Paragraph(new Run("Total"))) { Padding = new Thickness(3), TextAlignment = TextAlignment.Right });
                            groupProd.Rows.Add(headerRow);

                            foreach (var p in produtos)
                            {
                                TableRow row = new TableRow { FontSize = 10 };
                                row.Cells.Add(new TableCell(new Paragraph(new Run(p.ProdutoId.ToString()))) { Padding = new Thickness(3) });
                                row.Cells.Add(new TableCell(new Paragraph(new Run(p.Descricao))) { Padding = new Thickness(3) });
                                row.Cells.Add(new TableCell(new Paragraph(new Run(p.Quantidade.ToString("N2")))) { Padding = new Thickness(3), TextAlignment = TextAlignment.Right });
                                row.Cells.Add(new TableCell(new Paragraph(new Run(p.ValorUnitario.ToString("C2")))) { Padding = new Thickness(3), TextAlignment = TextAlignment.Right });
                                row.Cells.Add(new TableCell(new Paragraph(new Run(p.ValorTotal.ToString("C2")))) { Padding = new Thickness(3), TextAlignment = TextAlignment.Right });
                                groupProd.Rows.Add(row);
                            }
                            tableProd.RowGroups.Add(groupProd);
                            clienteSection.Blocks.Add(tableProd);
                        }

                        Paragraph parcelasTitle = new Paragraph(new Run("PARCELAS:")) { FontSize = 10, FontWeight = FontWeights.SemiBold, Margin = new Thickness(5, 5, 0, 2) };
                        clienteSection.Blocks.Add(parcelasTitle);

                        Table tableParcelas = new Table { CellSpacing = 0, Margin = new Thickness(5, 0, 0, 10), BorderBrush = Brushes.Silver, BorderThickness = new Thickness(0.5) };
                        tableParcelas.Columns.Add(new TableColumn { Width = new GridLength(100) });
                        tableParcelas.Columns.Add(new TableColumn { Width = new GridLength(120) });
                        tableParcelas.Columns.Add(new TableColumn { Width = new GridLength(120) });
                        tableParcelas.Columns.Add(new TableColumn { Width = new GridLength(150) });

                        TableRowGroup groupParc = new TableRowGroup();
                        TableRow headerParc = new TableRow { Background = Brushes.WhiteSmoke, FontWeight = FontWeights.Bold, FontSize = 10 };
                        headerParc.Cells.Add(new TableCell(new Paragraph(new Run("Vencimento"))) { Padding = new Thickness(3) });
                        headerParc.Cells.Add(new TableCell(new Paragraph(new Run("Valor"))) { Padding = new Thickness(3), TextAlignment = TextAlignment.Right });
                        headerParc.Cells.Add(new TableCell(new Paragraph(new Run("Juros"))) { Padding = new Thickness(3), TextAlignment = TextAlignment.Right });
                        headerParc.Cells.Add(new TableCell(new Paragraph(new Run("Status"))) { Padding = new Thickness(3) });
                        groupParc.Rows.Add(headerParc);

                        foreach (var c in vendaGrupo)
                        {
                            TableRow row = new TableRow { FontSize = 10 };
                            row.Cells.Add(new TableCell(new Paragraph(new Run(c.DataVencimento.ToString("dd/MM/yyyy")))) { Padding = new Thickness(3) });
                            row.Cells.Add(new TableCell(new Paragraph(new Run(c.ValorOriginal.ToString("C2")))) { Padding = new Thickness(3), TextAlignment = TextAlignment.Right });
                            row.Cells.Add(new TableCell(new Paragraph(new Run(c.Juros.ToString("C2")))) { Padding = new Thickness(3), TextAlignment = TextAlignment.Right });
                            row.Cells.Add(new TableCell(new Paragraph(new Run(c.Status))) { Padding = new Thickness(3) });
                            groupParc.Rows.Add(row);

                            subTotalAberto += (c.Status != "PAGO" ? c.ValorOriginal : 0);
                            subTotalPago += (c.Status == "PAGO" ? c.ValorOriginal : 0);
                            subTotalJuros += c.Juros;
                        }
                        tableParcelas.RowGroups.Add(groupParc);
                        clienteSection.Blocks.Add(tableParcelas);
                    }
                    else
                    {
                        Paragraph avulsaTitle = new Paragraph(new Run("CONTAS AVULSAS (SEM VENDA)")) { FontSize = 11, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 10, 0, 5), Foreground = Brushes.DarkRed };
                        clienteSection.Blocks.Add(avulsaTitle);

                        Table tableAvulsa = new Table { CellSpacing = 0, Margin = new Thickness(5, 0, 0, 10), BorderBrush = Brushes.Silver, BorderThickness = new Thickness(0.5) };
                        tableAvulsa.Columns.Add(new TableColumn { Width = new GridLength(100) });
                        tableAvulsa.Columns.Add(new TableColumn { Width = new GridLength(120) });
                        tableAvulsa.Columns.Add(new TableColumn { Width = new GridLength(120) });
                        tableAvulsa.Columns.Add(new TableColumn { Width = new GridLength(150) });

                        TableRowGroup groupAvulsa = new TableRowGroup();
                        TableRow headerAvulsa = new TableRow { Background = Brushes.WhiteSmoke, FontWeight = FontWeights.Bold, FontSize = 10 };
                        headerAvulsa.Cells.Add(new TableCell(new Paragraph(new Run("Vencimento"))) { Padding = new Thickness(3) });
                        headerAvulsa.Cells.Add(new TableCell(new Paragraph(new Run("Valor"))) { Padding = new Thickness(3), TextAlignment = TextAlignment.Right });
                        headerAvulsa.Cells.Add(new TableCell(new Paragraph(new Run("Juros"))) { Padding = new Thickness(3), TextAlignment = TextAlignment.Right });
                        headerAvulsa.Cells.Add(new TableCell(new Paragraph(new Run("Status"))) { Padding = new Thickness(3) });
                        groupAvulsa.Rows.Add(headerAvulsa);

                        foreach (var c in vendaGrupo)
                        {
                            TableRow row = new TableRow { FontSize = 10 };
                            row.Cells.Add(new TableCell(new Paragraph(new Run(c.DataVencimento.ToString("dd/MM/yyyy")))) { Padding = new Thickness(3) });
                            row.Cells.Add(new TableCell(new Paragraph(new Run(c.ValorOriginal.ToString("C2")))) { Padding = new Thickness(3), TextAlignment = TextAlignment.Right });
                            row.Cells.Add(new TableCell(new Paragraph(new Run(c.Juros.ToString("C2")))) { Padding = new Thickness(3), TextAlignment = TextAlignment.Right });
                            row.Cells.Add(new TableCell(new Paragraph(new Run(c.Status))) { Padding = new Thickness(3) });
                            groupAvulsa.Rows.Add(row);

                            subTotalAberto += (c.Status != "PAGO" ? c.ValorOriginal : 0);
                            subTotalPago += (c.Status == "PAGO" ? c.ValorOriginal : 0);
                            subTotalJuros += c.Juros;
                        }
                        tableAvulsa.RowGroups.Add(groupAvulsa);
                        clienteSection.Blocks.Add(tableAvulsa);
                    }
                }

                Paragraph subtotal = new Paragraph();
                subtotal.TextAlignment = TextAlignment.Right;
                subtotal.Margin = new Thickness(0, 5, 0, 5);
                subtotal.Inlines.Add(new Run($"SUBTOTAL DO CLIENTE: {grupo.Key.ToUpper()}\n") { FontSize = 9, Foreground = Brushes.Gray });
                subtotal.Inlines.Add(new Run($"Pago: {subTotalPago:C2} | Aberto: {subTotalAberto:C2} | Juros: {subTotalJuros:C2}\n") { FontSize = 10 });
                subtotal.Inlines.Add(new Run($"TOTAL A RECEBER: {(subTotalAberto + subTotalJuros):C2}") { FontWeight = FontWeights.Bold, FontSize = 12 });
                clienteSection.Blocks.Add(subtotal);
                
                doc.Blocks.Add(clienteSection);
                doc.Blocks.Add(new BlockUIContainer(new Separator { Margin = new Thickness(0, 5, 0, 5), Background = Brushes.LightGray, Height = 0.5 }));

                totalGeralAberto += subTotalAberto;
                totalGeralPago += subTotalPago;
                totalGeralJuros += subTotalJuros;
            }

            Section resumoSection = new Section();
            resumoSection.Margin = new Thickness(0, 20, 0, 0);
            Paragraph resumoTitle = new Paragraph(new Run("RESUMO FINANCEIRO GERAL"));
            resumoTitle.FontSize = 16;
            resumoTitle.FontWeight = FontWeights.Bold;
            resumoTitle.Margin = new Thickness(0, 0, 0, 10);
            resumoTitle.TextAlignment = TextAlignment.Center;
            resumoSection.Blocks.Add(resumoTitle);

            decimal totalCreditosRel = 0;
            if (!string.IsNullOrEmpty(lblTotalCreditos.Text))
            {
                decimal.TryParse(lblTotalCreditos.Text, System.Globalization.NumberStyles.Currency, null, out totalCreditosRel);
            }
            decimal saldoLiquido = (totalGeralAberto + totalGeralJuros) - totalCreditosRel;

            Table tableResumo = new Table { CellSpacing = 2, Margin = new Thickness(50, 0, 0, 0) };
            tableResumo.Columns.Add(new TableColumn { Width = new GridLength(250) });
            tableResumo.Columns.Add(new TableColumn { Width = new GridLength(150) });

            TableRowGroup groupResumo = new TableRowGroup();
            TableRow rowAberto = new TableRow { FontSize = 11 };
            rowAberto.Cells.Add(new TableCell(new Paragraph(new Run("Total em Aberto:"))));
            rowAberto.Cells.Add(new TableCell(new Paragraph(new Run(totalGeralAberto.ToString("C2")))) { TextAlignment = TextAlignment.Right });
            groupResumo.Rows.Add(rowAberto);

            TableRow rowJuros = new TableRow { FontSize = 11 };
            rowJuros.Cells.Add(new TableCell(new Paragraph(new Run("Total de Juros:"))));
            rowJuros.Cells.Add(new TableCell(new Paragraph(new Run(totalGeralJuros.ToString("C2")))) { TextAlignment = TextAlignment.Right });
            groupResumo.Rows.Add(rowJuros);

            TableRow rowCreditos = new TableRow { FontSize = 11 };
            rowCreditos.Cells.Add(new TableCell(new Paragraph(new Run("Total de Créditos (Subtrair):"))));
            rowCreditos.Cells.Add(new TableCell(new Paragraph(new Run(totalCreditosRel.ToString("C2")))) { TextAlignment = TextAlignment.Right });
            groupResumo.Rows.Add(rowCreditos);

            TableRow rowFinal = new TableRow { FontWeight = FontWeights.Bold, Background = Brushes.GhostWhite };
            rowFinal.Cells.Add(new TableCell(new Paragraph(new Run("SALDO LÍQUIDO A RECEBER:"))) { FontSize = 14 });
            rowFinal.Cells.Add(new TableCell(new Paragraph(new Run(saldoLiquido.ToString("C2"))) { FontSize = 14, Foreground = Brushes.DarkGreen }) { TextAlignment = TextAlignment.Right });
            groupResumo.Rows.Add(rowFinal);

            tableResumo.RowGroups.Add(groupResumo);
            resumoSection.Blocks.Add(tableResumo);
            doc.Blocks.Add(resumoSection);

            return doc;
        }

        private void btnImprimir_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var contas = dgContas.ItemsSource as List<ContaReceberRelatorioItem>;
                if (contas == null || !contas.Any())
                {
                    MessageBox.Show("Não há dados para imprimir.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                FlowDocument doc = CriarDocumentoRelatorio(contas);

                PrintPreviewWindow preview = new PrintPreviewWindow(doc);
                preview.Owner = this;
                preview.ShowDialog();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao gerar relatório: " + ex.Message, "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnExportarPDF_Click(object sender, RoutedEventArgs e)
        {
            var dados = dgContas.ItemsSource as List<ContaReceberRelatorioItem>;
            if (dados == null || !dados.Any()) return;

            ExportacaoService.ExportarParaPDF(
                "Relatório de Contas a Receber",
                new List<string> { "ID", "Venda", "Cliente", "Vencimento", "Valor Original", "Juros", "Status" },
                dados,
                item => new List<string> {
                    item.Id.ToString(),
                    item.IdVenda?.ToString() ?? "-",
                    item.NomeCliente,
                    item.DataVencimento.ToString("dd/MM/yyyy"),
                    item.ValorOriginal.ToString("C2"),
                    item.Juros.ToString("C2"),
                    item.Status
                }
            );
        }

        private void btnExportarExcel_Click(object sender, RoutedEventArgs e)
        {
            var dados = dgContas.ItemsSource as List<ContaReceberRelatorioItem>;
            if (dados == null || !dados.Any()) return;

            ExportacaoService.ExportarParaExcel(
                "Relatório de Contas a Receber",
                new List<string> { "ID", "Venda", "Cliente", "Vencimento", "Valor Original", "Juros", "Status" },
                dados,
                item => new List<object> {
                    item.Id,
                    item.IdVenda ?? 0,
                    item.NomeCliente,
                    item.DataVencimento,
                    item.ValorOriginal,
                    item.Juros,
                    item.Status
                }
            );
        }

        private void btnFechar_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void CarregarDados()
        {
            try
            {
                string status = (cbStatus.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "TODAS";
                var contas = _dal.ListarPorFiltros(_clienteSelecionado?.Id, status, dtInicio.SelectedDate, dtFim.SelectedDate);

                if (contas == null || !contas.Any())
                {
                    dgContas.ItemsSource = null;
                    lblTotalPago.Text = "R$ 0,00";
                    lblTotalAberto.Text = "R$ 0,00";
                    lblTotalJuros.Text = "R$ 0,00";
                    lblTotalCreditos.Text = "R$ 0,00";
                    lblSaldoLiquido.Text = "R$ 0,00";
                    return;
                }

                // Processar juros conforme lógica Python
                var hoje = DateTime.Today;
                var listaProcessada = new List<ContaReceberRelatorioItem>();
                decimal totalCreditos = 0;

                // Se houver cliente selecionado, buscar créditos dele
                if (_clienteSelecionado != null)
                {
                    totalCreditos = _creditoDal.ObterSaldoCliente(_clienteSelecionado.Id);
                }
                else
                {
                    // Se não houver cliente selecionado, somar créditos de todos os clientes que aparecem no relatório
                    var idsClientes = contas.Where(c => c.CodCliente.HasValue).Select(c => c.CodCliente.Value).Distinct();
                    foreach (var id in idsClientes)
                    {
                        totalCreditos += _creditoDal.ObterSaldoCliente(id);
                    }
                }

                foreach (var c in contas)
                {
                    decimal taxaJuros = 0;
                    if (c.CodCliente.HasValue)
                    {
                        var cli = _clienteDal.ObterPorId(c.CodCliente.Value);
                        taxaJuros = cli?.TaxaJuros ?? 0;
                    }

                    decimal jurosCalculados = 0;
                    if (c.Status != "PAGO" && taxaJuros > 0 && hoje > c.DataVencimento)
                    {
                        int diasAtraso = (hoje - c.DataVencimento).Days;
                        // Lógica Python: valor * (taxa / 100) * (dias / 30)
                        jurosCalculados = c.ValorOriginal * (taxaJuros / 100m) * (diasAtraso / 30m);
                    }

                    listaProcessada.Add(new ContaReceberRelatorioItem(c)
                    {
                        Juros = jurosCalculados
                    });
                }

                dgContas.ItemsSource = listaProcessada;

                // Calcular totais
                decimal totalPago = contas.Where(c => c.Status == "PAGO").Sum(c => c.ValorPago);
                decimal totalAberto = contas.Where(c => c.Status != "PAGO").Sum(c => c.ValorOriginal);
                decimal totalJuros = listaProcessada.Sum(i => i.Juros);

                lblTotalPago.Text = totalPago.ToString("C2");
                lblTotalAberto.Text = totalAberto.ToString("C2");
                lblTotalJuros.Text = totalJuros.ToString("C2");
                lblTotalCreditos.Text = totalCreditos.ToString("C2");
                
                // Saldo Líquido = (Aberto + Juros) - Créditos
                decimal saldoLiquido = (totalAberto + totalJuros) - totalCreditos;
                if (saldoLiquido < 0) saldoLiquido = 0;
                
                lblSaldoLiquido.Text = saldoLiquido.ToString("C2");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao carregar dados: " + ex.Message, "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    public class ContaReceberRelatorioItem
    {
        public int Id { get; set; }
        public int? IdVenda { get; set; }
        public string NomeCliente { get; set; }
        public DateTime DataVencimento { get; set; }
        public decimal ValorOriginal { get; set; }
        public decimal Juros { get; set; }
        public decimal ValorTotalComJuros => ValorOriginal + Juros;
        public string Status { get; set; }
        public string Observacao { get; set; }

        public ContaReceberRelatorioItem(ContaReceber c)
        {
            Id = c.Id;
            IdVenda = c.IdVenda;
            NomeCliente = c.NomeCliente;
            DataVencimento = c.DataVencimento;
            ValorOriginal = c.ValorOriginal;
            Status = c.Status;
            Observacao = c.Observacao;
        }
    }
}