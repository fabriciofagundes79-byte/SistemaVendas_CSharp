using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;

// Aliases para evitar ambiguidades com WinForms
using MessageBox = System.Windows.MessageBox;
using PrintDialog = System.Windows.Controls.PrintDialog;

namespace SistemaVendas
{
    public partial class PrintPreviewWindow : Window
    {
        public PrintPreviewWindow(FlowDocument document)
        {
            try
            {
                InitializeComponent();
                docReader.Document = document;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro na inicialização da janela de impressão: " + ex.Message + "\n" + ex.InnerException?.Message, "Erro XAML", MessageBoxButton.OK, MessageBoxImage.Error);
                throw;
            }
        }

        public PrintPreviewWindow(string text)
        {
            InitializeComponent();
            var doc = new FlowDocument();
            var paragraph = new Paragraph(new Run(text));
            paragraph.FontFamily = new System.Windows.Media.FontFamily("Courier New");
            paragraph.FontSize = 12;
            doc.Blocks.Add(paragraph);
            docReader.Document = doc;
        }

        private void btnImprimir_Click(object sender, RoutedEventArgs e)
        {
            PrintDialog printDialog = new PrintDialog();
            if (printDialog.ShowDialog() == true)
            {
                printDialog.PrintDocument(((IDocumentPaginatorSource)docReader.Document).DocumentPaginator, "Relatório de Vendas");
            }
        }
    }
}
