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
    public partial class BuscaFornecedorWindow : Window
    {
        public Fornecedor? FornecedorSelecionado { get; private set; }
        private FornecedorDAL _dal = new FornecedorDAL();

        public BuscaFornecedorWindow()
        {
            InitializeComponent();
            CarregarFornecedores();
            txtBusca.Focus();
        }

        private void CarregarFornecedores()
        {
            dgFornecedores.ItemsSource = _dal.Buscar(txtBusca.Text);
        }

        private void btnBuscar_Click(object sender, RoutedEventArgs e)
        {
            CarregarFornecedores();
        }

        private void txtBusca_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                CarregarFornecedores();
                dgFornecedores.Focus();
                if (dgFornecedores.Items.Count > 0)
                {
                    dgFornecedores.SelectedIndex = 0;
                }
            }
            else if (e.Key == Key.Down)
            {
                dgFornecedores.Focus();
            }
        }

        private void dgFornecedores_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                Selecionar();
                e.Handled = true;
            }
        }

        private void btnSelecionar_Click(object sender, RoutedEventArgs e)
        {
            Selecionar();
        }

        private void dgFornecedores_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            Selecionar();
        }

        private void Selecionar()
        {
            if (dgFornecedores.SelectedItem is Fornecedor f)
            {
                FornecedorSelecionado = f;
                DialogResult = true;
                Close();
            }
            else
            {
                MessageBox.Show("Selecione um fornecedor na lista.");
            }
        }

        private void btnCancelar_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private void btnImprimir_Click(object sender, RoutedEventArgs e)
        {
            var dados = dgFornecedores.ItemsSource as List<Fornecedor>;
            if (dados == null || !dados.Any())
            {
                MessageBox.Show("Não há dados para imprimir.", "Aviso");
                return;
            }

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("PESQUISA DE FORNECEDORES");
            sb.AppendLine($"Data: {DateTime.Now:dd/MM/yyyy HH:mm}");
            sb.AppendLine(new string('-', 60));
            sb.AppendLine(string.Format("{0,-30} {1,-15}", "RAZÃO SOCIAL", "CNPJ"));
            sb.AppendLine(new string('-', 60));

            foreach (var item in dados)
            {
                string razao = item.RazaoSocial ?? "";
                if (razao.Length > 27) razao = razao.Substring(0, 27) + "...";

                sb.AppendLine(string.Format("{0,-30} {1,-15}",
                    razao,
                    item.CNPJ ?? ""));
            }

            sb.AppendLine(new string('-', 60));
            sb.AppendLine($"Total de itens: {dados.Count}");

            var preview = new PrintPreviewWindow(sb.ToString());
            preview.Owner = this;
            preview.Title = "Impressão de Pesquisa de Fornecedores";
            preview.ShowDialog();
        }

        private void btnExportarPDF_Click(object sender, RoutedEventArgs e)
        {
            var dados = dgFornecedores.ItemsSource as List<Fornecedor>;
            if (dados == null || !dados.Any()) return;

            ExportacaoService.ExportarParaPDF(
                "Listagem de Fornecedores",
                new List<string> { "Razão Social", "Nome Fantasia", "CNPJ", "Telefone", "Cidade" },
                dados,
                item => new List<string> {
                    item.RazaoSocial ?? "",
                    item.NomeFantasia ?? "",
                    item.CNPJ ?? "",
                    item.Telefone ?? "",
                    item.Cidade ?? ""
                }
            );
        }

        private void btnExportarExcel_Click(object sender, RoutedEventArgs e)
        {
            var dados = dgFornecedores.ItemsSource as List<Fornecedor>;
            if (dados == null || !dados.Any()) return;

            ExportacaoService.ExportarParaExcel(
                "Listagem de Fornecedores",
                new List<string> { "Razão Social", "Nome Fantasia", "CNPJ", "Telefone", "Cidade" },
                dados,
                item => new List<object> {
                    item.RazaoSocial ?? "",
                    item.NomeFantasia ?? "",
                    item.CNPJ ?? "",
                    item.Telefone ?? "",
                    item.Cidade ?? ""
                }
            );
        }
    }
}
