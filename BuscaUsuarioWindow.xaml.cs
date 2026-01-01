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

namespace SistemaVendas
{
    public partial class BuscaUsuarioWindow : Window
    {
        private UsuarioDAL _dal = new UsuarioDAL();
        private List<Usuario> _todasUsuarios = new List<Usuario>();
        public Usuario? UsuarioSelecionado { get; private set; }

        public BuscaUsuarioWindow()
        {
            InitializeComponent();
            CarregarUsuarios();
        }

        private void CarregarUsuarios()
        {
            _todasUsuarios = _dal.ListarTodos();
            dgUsuarios.ItemsSource = _todasUsuarios;
        }

        private void txtFiltro_TextChanged(object sender, TextChangedEventArgs e)
        {
            string filtro = txtFiltro.Text.ToLower();
            dgUsuarios.ItemsSource = _todasUsuarios.Where(u => 
                u.Nome.ToLower().Contains(filtro) || 
                u.Login.ToLower().Contains(filtro)
            ).ToList();
        }

        private void btnSelecionar_Click(object sender, RoutedEventArgs e)
        {
            Selecionar();
        }

        private void dgUsuarios_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            Selecionar();
        }

        private void Selecionar()
        {
            if (dgUsuarios.SelectedItem is Usuario usuario)
            {
                UsuarioSelecionado = usuario;
                DialogResult = true;
                Close();
            }
        }

        private void btnImprimir_Click(object sender, RoutedEventArgs e)
        {
            var dados = dgUsuarios.ItemsSource as List<Usuario>;
            if (dados == null || !dados.Any())
            {
                MessageBox.Show("Não há dados para imprimir.", "Aviso");
                return;
            }

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("PESQUISA DE USUÁRIOS");
            sb.AppendLine($"Data: {DateTime.Now:dd/MM/yyyy HH:mm}");
            sb.AppendLine(new string('-', 60));
            sb.AppendLine(string.Format("{0,-15} {1,-30} {2,-10}", "LOGIN", "NOME", "PERFIL"));
            sb.AppendLine(new string('-', 60));

            foreach (var item in dados)
            {
                string nome = item.Nome ?? "";
                if (nome.Length > 27) nome = nome.Substring(0, 27) + "...";

                sb.AppendLine(string.Format("{0,-15} {1,-30} {2,-10}",
                    item.Login ?? "",
                    nome,
                    item.Perfil ?? ""));
            }

            sb.AppendLine(new string('-', 60));
            sb.AppendLine($"Total de itens: {dados.Count}");

            var preview = new PrintPreviewWindow(sb.ToString());
            preview.Owner = this;
            preview.Title = "Impressão de Pesquisa de Usuários";
            preview.ShowDialog();
        }

        private void btnExportarPDF_Click(object sender, RoutedEventArgs e)
        {
            var dados = dgUsuarios.ItemsSource as List<Usuario>;
            if (dados == null || !dados.Any()) return;

            ExportacaoService.ExportarParaPDF<Usuario>(
                "Listagem de Usuários",
                new List<string> { "Login", "Nome", "Perfil", "Status" },
                dados,
                (Usuario item) => new List<string> {
                    item.Login ?? "",
                    item.Nome ?? "",
                    item.Perfil ?? "",
                    item.Ativo ? "Ativo" : "Inativo"
                }
            );
        }

        private void btnExportarExcel_Click(object sender, RoutedEventArgs e)
        {
            var dados = dgUsuarios.ItemsSource as List<Usuario>;
            if (dados == null || !dados.Any()) return;

            ExportacaoService.ExportarParaExcel<Usuario>(
                "Listagem de Usuários",
                new List<string> { "Login", "Nome", "Perfil", "Status" },
                dados,
                (Usuario item) => new List<object> {
                    item.Login ?? "",
                    item.Nome ?? "",
                    item.Perfil ?? "",
                    item.Ativo ? "Ativo" : "Inativo"
                }
            );
        }
    }
}
