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
    public partial class BuscaGrupoClientesWindow : Window
    {
        public GrupoCliente? GrupoSelecionado { get; private set; }
        private GrupoClienteDAL _dal = new GrupoClienteDAL();

        public BuscaGrupoClientesWindow()
        {
            InitializeComponent();
            txtBusca.Focus();
            CarregarGrupos();
        }

        private void CarregarGrupos(string termo = "")
        {
            dgGrupos.ItemsSource = _dal.Buscar(termo);
        }

        private void btnBuscar_Click(object sender, RoutedEventArgs e)
        {
            CarregarGrupos(txtBusca.Text);
        }

        private void txtBusca_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                CarregarGrupos(txtBusca.Text);
                dgGrupos.Focus();
                if (dgGrupos.Items.Count > 0)
                {
                    dgGrupos.SelectedIndex = 0;
                }
            }
            else if (e.Key == Key.Down)
            {
                dgGrupos.Focus();
            }
        }

        private void dgGrupos_PreviewKeyDown(object sender, KeyEventArgs e)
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
            if (dgGrupos.SelectedItem is GrupoCliente grupo)
            {
                GrupoClientesWindow win = new GrupoClientesWindow(grupo);
                win.ShowDialog();
                // Após visualizar/editar, recarrega a lista para refletir possíveis mudanças
                CarregarGrupos(txtBusca.Text);
            }
        }

        private void Selecionar()
        {
            if (dgGrupos.SelectedItem is GrupoCliente grupo)
            {
                GrupoSelecionado = grupo;
                DialogResult = true;
                Close();
            }
        }

        private void btnSelecionar_Click(object sender, RoutedEventArgs e)
        {
            Selecionar();
        }

        private void dgGrupos_MouseDoubleClick(object sender, MouseButtonEventArgs e)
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
            var dados = dgGrupos.ItemsSource as List<GrupoCliente>;
            if (dados == null || !dados.Any())
            {
                MessageBox.Show("Não há dados para imprimir.", "Aviso");
                return;
            }

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("PESQUISA DE GRUPOS DE CLIENTES");
            sb.AppendLine($"Data: {DateTime.Now:dd/MM/yyyy HH:mm}");
            sb.AppendLine(new string('-', 60));
            sb.AppendLine(string.Format("{0,-10} {1,-50}", "ID", "NOME DO GRUPO"));
            sb.AppendLine(new string('-', 60));

            foreach (var item in dados)
            {
                string nome = item.Nome ?? "";
                if (nome.Length > 47) nome = nome.Substring(0, 47) + "...";

                sb.AppendLine(string.Format("{0,-10} {1,-50}",
                    item.Id,
                    nome));
            }

            sb.AppendLine(new string('-', 60));
            sb.AppendLine($"Total de itens: {dados.Count}");

            var preview = new PrintPreviewWindow(sb.ToString());
            preview.Owner = this;
            preview.Title = "Impressão de Pesquisa de Grupos de Clientes";
            preview.ShowDialog();
        }

        private void btnExportarPDF_Click(object sender, RoutedEventArgs e)
        {
            var dados = dgGrupos.ItemsSource as List<GrupoCliente>;
            if (dados == null || !dados.Any()) return;

            ExportacaoService.ExportarParaPDF(
                "Listagem de Grupos de Clientes",
                new List<string> { "ID", "Nome", "Descrição" },
                dados,
                item => new List<string> {
                    item.Id.ToString(),
                    item.Nome ?? "",
                    item.Descricao ?? ""
                }
            );
        }

        private void btnExportarExcel_Click(object sender, RoutedEventArgs e)
        {
            var dados = dgGrupos.ItemsSource as List<GrupoCliente>;
            if (dados == null || !dados.Any()) return;

            ExportacaoService.ExportarParaExcel(
                "Listagem de Grupos de Clientes",
                new List<string> { "ID", "Nome", "Descrição" },
                dados,
                item => new List<object> {
                    item.Id,
                    item.Nome ?? "",
                    item.Descricao ?? ""
                }
            );
        }

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                DialogResult = false;
                Close();
            }
        }
    }
}
