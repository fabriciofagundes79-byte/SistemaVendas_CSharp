using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Win32;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using QuestPDF.Previewer;
using ClosedXML.Excel;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows;

namespace SistemaVendas
{
    public static class ExportacaoService
    {
        static ExportacaoService()
        {
            // QuestPDF Community License
            QuestPDF.Settings.License = LicenseType.Community;
        }

        public static void ExportarParaPDF<T>(string titulo, List<string> colunas, List<T> dados, Func<T, List<string>> formatadorLinha)
        {
            var saveFileDialog = new SaveFileDialog
            {
                Filter = "PDF Files (*.pdf)|*.pdf",
                FileName = $"{titulo.Replace(" ", "_")}_{DateTime.Now:yyyyMMdd_HHmmss}.pdf"
            };

            if (saveFileDialog.ShowDialog() == true)
            {
                try
                {
                    Document.Create(container =>
                    {
                        container.Page(page =>
                        {
                            page.Size(PageSizes.A4);
                            page.Margin(1, Unit.Centimetre);
                            page.PageColor(Colors.White);
                            page.DefaultTextStyle(x => x.FontSize(10));

                            page.Header().Row(row =>
                            {
                                row.RelativeItem().Column(col =>
                                {
                                    col.Item().Text(titulo).FontSize(20).SemiBold().FontColor(Colors.Blue.Medium);
                                    col.Item().Text($"{DateTime.Now:dd/MM/yyyy HH:mm}").FontSize(9);
                                });
                            });

                            page.Content().PaddingVertical(10).Table(table =>
                            {
                                table.ColumnsDefinition(columns =>
                                {
                                    foreach (var _ in colunas)
                                        columns.RelativeColumn();
                                });

                                table.Header(header =>
                                {
                                    foreach (var col in colunas)
                                        header.Cell().Element(CellStyle).Text(col).SemiBold();

                                    IContainer CellStyle(IContainer container) => container.DefaultTextStyle(x => x.SemiBold()).PaddingVertical(5).BorderBottom(1).BorderColor(Colors.Black);
                                });

                                foreach (var item in dados)
                                {
                                    var linha = formatadorLinha(item);
                                    foreach (var celula in linha)
                                    {
                                        table.Cell().Element(CellStyle).Text(celula);
                                    }

                                    IContainer CellStyle(IContainer container) => container.PaddingVertical(2).BorderBottom(1).BorderColor(Colors.Grey.Lighten2);
                                }
                            });

                            page.Footer().AlignCenter().Text(x =>
                            {
                                x.Span("Página ");
                                x.CurrentPageNumber();
                            });
                        });
                    }).GeneratePdf(saveFileDialog.FileName);

                    MessageBox.Show("PDF gerado com sucesso!", "Sucesso", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Erro ao gerar PDF: {ex.Message}", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        /// <summary>
        /// Exporta dados de um DataGrid para PDF
        /// </summary>
        public static void ExportarParaPDF(DataGrid dataGrid, string titulo)
        {
            if (dataGrid.ItemsSource == null) return;

            var colunas = new List<string>();
            var propriedades = new List<string>();

            foreach (var col in dataGrid.Columns)
            {
                if (col is DataGridTextColumn textCol && textCol.Binding is Binding binding)
                {
                    colunas.Add(textCol.Header.ToString());
                    propriedades.Add(binding.Path.Path);
                }
            }

            var items = dataGrid.ItemsSource.Cast<object>().ToList();
            
            ExportarParaPDF(titulo, colunas, items, item =>
            {
                var linha = new List<string>();
                foreach (var prop in propriedades)
                {
                    var pInfo = item.GetType().GetProperty(prop);
                    var valor = pInfo?.GetValue(item);

                    // Formatação básica
                    if (valor is decimal d) linha.Add(d.ToString("N2"));
                    else if (valor is DateTime dt) linha.Add(dt.ToString("dd/MM/yyyy"));
                    else linha.Add(valor?.ToString() ?? "");
                }
                return linha;
            });
        }

        public static void ExportarParaExcel<T>(string titulo, List<string> colunas, List<T> dados, Func<T, List<object>> formatadorLinha)
        {
            var saveFileDialog = new SaveFileDialog
            {
                Filter = "Excel Files (*.xlsx)|*.xlsx",
                FileName = $"{titulo.Replace(" ", "_")}_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx"
            };

            if (saveFileDialog.ShowDialog() == true)
            {
                try
                {
                    using (var workbook = new XLWorkbook())
                    {
                        var worksheet = workbook.Worksheets.Add(titulo.Length > 30 ? titulo.Substring(0, 30) : titulo);

                        // Cabeçalho
                        for (int i = 0; i < colunas.Count; i++)
                        {
                            worksheet.Cell(1, i + 1).Value = colunas[i];
                            worksheet.Cell(1, i + 1).Style.Font.Bold = true;
                            worksheet.Cell(1, i + 1).Style.Fill.BackgroundColor = XLColor.LightGray;
                        }

                        // Dados
                        for (int i = 0; i < dados.Count; i++)
                        {
                            var linha = formatadorLinha(dados[i]);
                            for (int j = 0; j < linha.Count; j++)
                            {
                                worksheet.Cell(i + 2, j + 1).Value = linha[j]?.ToString() ?? "";
                            }
                        }

                        worksheet.Columns().AdjustToContents();
                        workbook.SaveAs(saveFileDialog.FileName);
                    }

                    MessageBox.Show("Excel gerado com sucesso!", "Sucesso", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Erro ao gerar Excel: {ex.Message}", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        /// <summary>
        /// Exporta dados de um DataGrid para Excel
        /// </summary>
        public static void ExportarParaExcel(DataGrid dataGrid, string titulo)
        {
            if (dataGrid.ItemsSource == null) return;

            var colunas = new List<string>();
            var propriedades = new List<string>();

            foreach (var col in dataGrid.Columns)
            {
                if (col is DataGridTextColumn textCol && textCol.Binding is Binding binding)
                {
                    colunas.Add(textCol.Header.ToString());
                    propriedades.Add(binding.Path.Path);
                }
            }

            var items = dataGrid.ItemsSource.Cast<object>().ToList();

            ExportarParaExcel(titulo, colunas, items, item =>
            {
                var linha = new List<object>();
                foreach (var prop in propriedades)
                {
                    var pInfo = item.GetType().GetProperty(prop);
                    var valor = pInfo?.GetValue(item);
                    linha.Add(valor);
                }
                return linha;
            });
        }
    }
}