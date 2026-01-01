using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

// Aliases para evitar ambiguidades com WinForms
using MessageBox = System.Windows.MessageBox;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;
using TextBox = System.Windows.Controls.TextBox;

namespace SistemaVendas
{
    public partial class BuscaClienteWindow : Window
    {
        public Cliente? ClienteSelecionado { get; private set; }
        private ClienteDAL _dal = new ClienteDAL();

        public BuscaClienteWindow()
        {
            InitializeComponent();
            txtBusca.Focus();
            CarregarClientes();
        }

        private void CarregarClientes(string termo = "")
        {
            dgClientes.ItemsSource = _dal.Buscar(termo);
        }

        private void btnBuscar_Click(object sender, RoutedEventArgs e)
        {
            CarregarClientes(txtBusca.Text);
        }

        private void txtBusca_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                CarregarClientes(txtBusca.Text);
                dgClientes.Focus();
                if (dgClientes.Items.Count > 0)
                {
                    dgClientes.SelectedIndex = 0;
                }
            }
            else if (e.Key == Key.Down)
            {
                dgClientes.Focus();
            }
        }

        private void dgClientes_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                Selecionar();
                e.Handled = true;
            }
            else if (e.Key == Key.V)
            {
                Visualizar();
                e.Handled = true;
            }
        }

        private void Visualizar()
        {
            if (dgClientes.SelectedItem is Cliente cliente)
            {
                ClientesWindow win = new ClientesWindow(cliente);
                win.ShowDialog();
            }
        }

        private void Selecionar()
        {
            if (dgClientes.SelectedItem is Cliente cliente)
            {
                ClienteSelecionado = cliente;
                DialogResult = true;
                Close();
            }
        }

        private void btnSelecionar_Click(object sender, RoutedEventArgs e)
        {
            Selecionar();
        }

        private void dgClientes_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            Selecionar();
        }

        private void btnCancelar_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private void btnImprimir_Click(object sender, RoutedEventArgs e)
        {
            var dados = dgClientes.ItemsSource as List<Cliente>;
            if (dados == null || !dados.Any())
            {
                MessageBox.Show("Não há dados para imprimir.", "Aviso");
                return;
            }

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("PESQUISA DE CLIENTES");
            sb.AppendLine($"Filtro: {txtBusca.Text}");
            sb.AppendLine($"Data: {DateTime.Now:dd/MM/yyyy HH:mm}");
            sb.AppendLine(new string('-', 80));
            sb.AppendLine(string.Format("{0,-30} {1,-15} {2,-20} {3,-10}", "NOME", "DOCUMENTO", "CIDADE", "STATUS"));
            sb.AppendLine(new string('-', 80));

            foreach (var item in dados)
            {
                string nome = item.Nome ?? "";
                if (nome.Length > 27) nome = nome.Substring(0, 27) + "...";

                string cidade = item.Cidade ?? "";
                if (cidade.Length > 17) cidade = cidade.Substring(0, 17) + "...";

                sb.AppendLine(string.Format("{0,-30} {1,-15} {2,-20} {3,-10}",
                    nome,
                    item.Documento ?? "",
                    cidade,
                    item.Bloqueado ? "BLOQUEADO" : "ATIVO"));
            }

            sb.AppendLine(new string('-', 80));
            sb.AppendLine($"Total de itens: {dados.Count}");

            var preview = new PrintPreviewWindow(sb.ToString());
            preview.Owner = this;
            preview.Title = "Impressão de Pesquisa de Clientes";
            preview.ShowDialog();
        }

        private void btnExportarPDF_Click(object sender, RoutedEventArgs e)
        {
            var dados = dgClientes.ItemsSource as List<Cliente>;
            if (dados == null || !dados.Any())
            {
                MessageBox.Show("Não há dados para exportar.", "Aviso");
                return;
            }

            ExportacaoService.ExportarParaPDF<Cliente>(
                "Pesquisa de Clientes",
                new List<string> { "NOME", "DOCUMENTO", "CIDADE", "TELEFONE", "STATUS" },
                dados,
                (Cliente item) => new List<string> {
                    item.Nome ?? "",
                    item.Documento ?? "",
                    item.Cidade ?? "",
                    item.Telefone ?? "",
                    item.Bloqueado ? "BLOQUEADO" : "ATIVO"
                }
            );
        }

        private void btnExportarExcel_Click(object sender, RoutedEventArgs e)
        {
            var dados = dgClientes.ItemsSource as List<Cliente>;
            if (dados == null || !dados.Any())
            {
                MessageBox.Show("Não há dados para exportar.", "Aviso");
                return;
            }

            ExportacaoService.ExportarParaExcel<Cliente>(
                "Pesquisa de Clientes",
                new List<string> { "NOME", "DOCUMENTO", "CIDADE", "TELEFONE", "STATUS" },
                dados,
                (Cliente item) => new List<object> {
                    item.Nome ?? "",
                    item.Documento ?? "",
                    item.Cidade ?? "",
                    item.Telefone ?? "",
                    item.Bloqueado ? "BLOQUEADO" : "ATIVO"
                }
            );
        }
    }
}
