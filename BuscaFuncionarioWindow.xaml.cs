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
    public partial class BuscaFuncionarioWindow : Window
    {
        private FuncionarioDAL _dal = new FuncionarioDAL();
        private List<Funcionario> _todosFuncionarios = new List<Funcionario>();
        public Funcionario? FuncionarioSelecionado { get; private set; }

        public BuscaFuncionarioWindow()
        {
            InitializeComponent();
            CarregarFuncionarios();
        }

        private void CarregarFuncionarios()
        {
            _todosFuncionarios = _dal.ListarTodos();
            dgFuncionarios.ItemsSource = _todosFuncionarios;
        }

        private void txtFiltro_TextChanged(object sender, TextChangedEventArgs e)
        {
            string filtro = txtFiltro.Text.ToLower();
            dgFuncionarios.ItemsSource = _todosFuncionarios.Where(f => 
                f.Nome.ToLower().Contains(filtro) || 
                f.CPF.Contains(filtro)
            ).ToList();
        }

        private void btnSelecionar_Click(object sender, RoutedEventArgs e)
        {
            Selecionar();
        }

        private void dgFuncionarios_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            Selecionar();
        }

        private void Selecionar()
        {
            if (dgFuncionarios.SelectedItem is Funcionario funcionario)
            {
                FuncionarioSelecionado = funcionario;
                DialogResult = true;
                Close();
            }
        }

        private void btnImprimir_Click(object sender, RoutedEventArgs e)
        {
            var dados = dgFuncionarios.ItemsSource as List<Funcionario>;
            if (dados == null || !dados.Any())
            {
                MessageBox.Show("Não há dados para imprimir.", "Aviso");
                return;
            }

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("PESQUISA DE FUNCIONÁRIOS");
            sb.AppendLine($"Data: {DateTime.Now:dd/MM/yyyy HH:mm}");
            sb.AppendLine(new string('-', 60));
            sb.AppendLine(string.Format("{0,-30} {1,-15} {2,-15}", "NOME", "CPF", "CARGO"));
            sb.AppendLine(new string('-', 60));

            foreach (var item in dados)
            {
                string nome = item.Nome ?? "";
                if (nome.Length > 27) nome = nome.Substring(0, 27) + "...";

                sb.AppendLine(string.Format("{0,-30} {1,-15} {2,-15}",
                    nome,
                    item.CPF ?? "",
                    item.Cargo ?? ""));
            }

            sb.AppendLine(new string('-', 60));
            sb.AppendLine($"Total de itens: {dados.Count}");

            var preview = new PrintPreviewWindow(sb.ToString());
            preview.Owner = this;
            preview.Title = "Impressão de Pesquisa de Funcionários";
            preview.ShowDialog();
        }

        private void btnExportarPDF_Click(object sender, RoutedEventArgs e)
        {
            var dados = dgFuncionarios.ItemsSource as List<Funcionario>;
            if (dados == null || !dados.Any()) return;

            ExportacaoService.ExportarParaPDF(
                "Listagem de Funcionários",
                new List<string> { "Nome", "CPF", "Cargo", "Telefone", "Salário" },
                dados,
                item => new List<string> {
                    item.Nome ?? "",
                    item.CPF ?? "",
                    item.Cargo ?? "",
                    item.Telefone ?? "",
                    item.Salario.ToString("C2")
                }
            );
        }

        private void btnExportarExcel_Click(object sender, RoutedEventArgs e)
        {
            var dados = dgFuncionarios.ItemsSource as List<Funcionario>;
            if (dados == null || !dados.Any()) return;

            ExportacaoService.ExportarParaExcel(
                "Listagem de Funcionários",
                new List<string> { "Nome", "CPF", "Cargo", "Telefone", "Salário" },
                dados,
                item => new List<object> {
                    item.Nome ?? "",
                    item.CPF ?? "",
                    item.Cargo ?? "",
                    item.Telefone ?? "",
                    item.Salario
                }
            );
        }
        private void btnFechar_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
