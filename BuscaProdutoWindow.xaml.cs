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
    public partial class BuscaProdutoWindow : Window
    {
        public Produto? ProdutoSelecionado { get; private set; }
        private ProdutoDAL _dal = new ProdutoDAL();
        private bool _apenasAtivos;

        public BuscaProdutoWindow(bool apenasAtivos = true, string termoInicial = "")
        {
            InitializeComponent();
            _apenasAtivos = apenasAtivos;
            
            // Inicializa o checkbox baseado no filtro inicial
            chkMostrarInativos.IsChecked = !apenasAtivos;
            
            if (!string.IsNullOrEmpty(termoInicial))
            {
                txtBusca.Text = termoInicial;
            }

            CarregarProdutos();
            txtBusca.Focus();
        }

        private void CarregarProdutos()
        {
            var produtos = _dal.Buscar(txtBusca.Text);
            
            // O filtro agora considera o estado do checkbox se ele foi alterado, 
            // ou o valor inicial do construtor
            bool filtrarAtivos = !(chkMostrarInativos.IsChecked ?? false);

            if (filtrarAtivos)
            {
                dgProdutos.ItemsSource = produtos.Where(p => p.Ativo).ToList();
            }
            else
            {
                dgProdutos.ItemsSource = produtos.ToList();
            }
        }

        private void chkMostrarInativos_Changed(object sender, RoutedEventArgs e)
        {
            CarregarProdutos();
        }

        private void btnBuscar_Click(object sender, RoutedEventArgs e)
        {
            CarregarProdutos();
        }

        private void txtBusca_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                CarregarProdutos();
                dgProdutos.Focus();
                if (dgProdutos.Items.Count > 0)
                {
                    dgProdutos.SelectedIndex = 0;
                }
            }
            else if (e.Key == Key.Down)
            {
                dgProdutos.Focus();
            }
        }

        private void dgProdutos_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                SelecionarEFechar();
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
            if (dgProdutos.SelectedItem is Produto p)
            {
                ProdutosPage win = new ProdutosPage(p);
                win.ShowDialog();
            }
        }

        private void SelecionarEFechar()
        {
            if (dgProdutos.SelectedItem is Produto p)
            {
                ProdutoSelecionado = p;
                this.DialogResult = true;
                this.Close();
            }
        }

        private void btnSelecionar_Click(object sender, RoutedEventArgs e)
        {
            SelecionarEFechar();
        }

        private void dgProdutos_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            SelecionarEFechar();
        }

        private void btnCancelar_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private void btnImprimir_Click(object sender, RoutedEventArgs e)
        {
            var dados = dgProdutos.ItemsSource as List<Produto>;
            if (dados == null || !dados.Any())
            {
                MessageBox.Show("Não há dados para imprimir.", "Aviso");
                return;
            }

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("PESQUISA DE PRODUTOS");
            sb.AppendLine($"Filtro: {txtBusca.Text}");
            sb.AppendLine($"Data: {DateTime.Now:dd/MM/yyyy HH:mm}");
            sb.AppendLine(new string('-', 80));
            sb.AppendLine(string.Format("{0,-10} {1,-35} {2,12} {3,8}", "CÓDIGO", "NOME", "PREÇO", "ESTOQUE"));
            sb.AppendLine(new string('-', 80));

            foreach (var item in dados)
            {
                string nome = item.Nome ?? "";
                if (nome.Length > 32) nome = nome.Substring(0, 32) + "...";

                sb.AppendLine(string.Format("{0,-10} {1,-35} {2,12:C2} {3,8:N2}",
                    item.Codigo ?? "",
                    nome,
                    item.PrecoVenda,
                    item.Quantidade));
            }

            sb.AppendLine(new string('-', 80));
            sb.AppendLine($"Total de itens: {dados.Count}");

            var preview = new PrintPreviewWindow(sb.ToString());
            preview.Owner = this;
            preview.Title = "Impressão de Pesquisa de Produtos";
            preview.ShowDialog();
        }

        private void btnExportarPDF_Click(object sender, RoutedEventArgs e)
        {
            var dados = dgProdutos.ItemsSource as List<Produto>;
            if (dados == null || !dados.Any())
            {
                MessageBox.Show("Não há dados para exportar.", "Aviso");
                return;
            }

            ExportacaoService.ExportarParaPDF(
                "Pesquisa de Produtos",
                new List<string> { "CÓDIGO", "NOME", "PREÇO", "ESTOQUE", "ATIVO" },
                dados,
                item => new List<string> {
                    item.Codigo ?? "",
                    item.Nome ?? "",
                    item.PrecoVenda.ToString("C2"),
                    item.Quantidade.ToString("N2"),
                    item.Ativo ? "SIM" : "NÃO"
                }
            );
        }

        private void btnExportarExcel_Click(object sender, RoutedEventArgs e)
        {
            var dados = dgProdutos.ItemsSource as List<Produto>;
            if (dados == null || !dados.Any())
            {
                MessageBox.Show("Não há dados para exportar.", "Aviso");
                return;
            }

            ExportacaoService.ExportarParaExcel(
                "Pesquisa de Produtos",
                new List<string> { "CÓDIGO", "NOME", "PREÇO", "ESTOQUE", "ATIVO" },
                dados,
                item => new List<object> {
                    item.Codigo ?? "",
                    item.Nome ?? "",
                    item.PrecoVenda,
                    item.Quantidade,
                    item.Ativo ? "SIM" : "NÃO"
                }
            );
        }
    }
}
