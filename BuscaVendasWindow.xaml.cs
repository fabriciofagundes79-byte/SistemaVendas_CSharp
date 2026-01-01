using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using SistemaVendas;

// Aliases para evitar ambiguidades com WinForms
using MessageBox = System.Windows.MessageBox;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;

namespace SistemaVendas
{
    public partial class BuscaVendasWindow : Window
    {
        public Venda? VendaSelecionada { get; private set; }
        private VendaDAL _vendaDal = new VendaDAL();

        public BuscaVendasWindow()
        {
            InitializeComponent();
            CarregarVendas();
            txtBusca.Focus();
        }

        private void btnImprimir_Click(object sender, RoutedEventArgs e)
        {
            var dados = dgVendas.ItemsSource as List<Venda>;
            if (dados == null || !dados.Any())
            {
                MessageBox.Show("Não há dados para visualizar.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("LISTAGEM DE VENDAS");
            sb.AppendLine(new string('-', 100));
            sb.AppendLine($"{"ID",-6} {"DATA",-12} {"CLIENTE",-25} {"TOTAL",-12} {"STATUS",-12} {"PAGTO",-15}");
            sb.AppendLine(new string('-', 100));

            foreach (var v in dados)
            {
                string cliente = v.NomeCliente?.Length > 24 ? v.NomeCliente.Substring(0, 21) + "..." : v.NomeCliente ?? "";
                sb.AppendLine($"{v.Id,-6} {v.DataVenda:dd/MM/yyyy} {cliente,-25} {v.ValorTotal,12:C2} {v.Status,-12} {v.FormaPagamento,-15}");
            }

            sb.AppendLine(new string('-', 100));
            sb.AppendLine($"Gerado em: {DateTime.Now:dd/MM/yyyy HH:mm}");

            var preview = new PrintPreviewWindow(sb.ToString());
            preview.Owner = this;
            preview.Title = "Pré-visualização de Vendas";
            preview.ShowDialog();
        }

        private void btnExportarPDF_Click(object sender, RoutedEventArgs e)
        {
            var dados = dgVendas.ItemsSource as List<Venda>;
            if (dados == null || !dados.Any()) return;

            ExportacaoService.ExportarParaPDF(
                "Listagem de Vendas",
                new List<string> { "ID", "Data", "Cliente", "Total", "Status", "Pagamento" },
                dados,
                item => new List<string> {
                    item.Id.ToString(),
                    item.DataVenda.ToString("dd/MM/yyyy"),
                    item.NomeCliente ?? "",
                    item.ValorTotal.ToString("C2"),
                    item.Status ?? "",
                    item.FormaPagamento ?? ""
                }
            );
        }

        private void btnExportarExcel_Click(object sender, RoutedEventArgs e)
        {
            var dados = dgVendas.ItemsSource as List<Venda>;
            if (dados == null || !dados.Any()) return;

            ExportacaoService.ExportarParaExcel(
                "Listagem de Vendas",
                new List<string> { "ID", "Data", "Cliente", "Total", "Status", "Pagamento" },
                dados,
                item => new List<object> {
                    item.Id,
                    item.DataVenda,
                    item.NomeCliente ?? "",
                    item.ValorTotal,
                    item.Status ?? "",
                    item.FormaPagamento ?? ""
                }
            );
        }

        private void CarregarVendas(string termo = "")
        {
            dgVendas.ItemsSource = _vendaDal.Listar(termo);
        }

        private void btnBuscar_Click(object sender, RoutedEventArgs e)
        {
            CarregarVendas(txtBusca.Text);
        }

        private void txtBusca_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                CarregarVendas(txtBusca.Text);
            }
        }

        private void btnSelecionar_Click(object sender, RoutedEventArgs e)
        {
            ConfirmarSelecao();
        }

        private void dgVendas_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            ConfirmarSelecao();
        }

        private void ConfirmarSelecao()
        {
            if (dgVendas.SelectedItem is Venda venda)
            {
                VendaSelecionada = venda;
                DialogResult = true;
                Close();
            }
            else
            {
                MessageBox.Show("Selecione uma venda na lista.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void btnFechar_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
