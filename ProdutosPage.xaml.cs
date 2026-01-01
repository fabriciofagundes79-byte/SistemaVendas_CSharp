using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

using System.Text;
using SistemaVendas;

// Aliases para evitar ambiguidades com WinForms
using MessageBox = System.Windows.MessageBox;
using TextBox = System.Windows.Controls.TextBox;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;

namespace SistemaVendas
{
    public partial class ProdutosPage : Window
    {
        private ProdutoDAL _dal = new ProdutoDAL();
        private UsuarioDAL _usuarioDal = new UsuarioDAL();
        private GrupoProdutoDAL _grupoDal = new GrupoProdutoDAL();
        private Produto _produtoAtual = new Produto();

        public ProdutosPage()
        {
            InitializeComponent();
            CarregarGrupos();
            LimparFormulario();

            // Datas padrão para o histórico
            var hoje = DateTime.Today;
            dtInicioHistorico.SelectedDate = hoje.AddMonths(-3); // Últimos 3 meses por padrão
            dtFimHistorico.SelectedDate = hoje;
        }

        public ProdutosPage(Produto p) : this()
        {
            if (p != null)
            {
                var detalhado = _dal.ObterPorId(p.Id);
                if (detalhado != null) PreencherFormulario(detalhado);
            }
        }

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                this.Close();
            }
        }

        private void CarregarGrupos()
        {
            cbGrupo.ItemsSource = _grupoDal.ListarTodos();
        }

        private void LimparFormulario()
        {
            _produtoAtual = new Produto();
            txtId.Text = "";
            txtCodigo.Text = "";
            txtNome.Text = "";
            txtFornecedor.Text = "";
            cbGrupo.SelectedIndex = -1;
            txtCusto.Text = "0,00";
            txtPreco.Text = "0,00";
            txtMargem.Text = "0,00";
            txtQuantidade.Text = "0";
            txtEstoqueMinimo.Text = "0";
            chkAtivo.IsChecked = true;
            dgHistoricoCompras.ItemsSource = null;

            // Limpar Auditoria
            lblDataCriacao.Text = "-";
            lblUsuarioCriacao.Text = "-";
            lblDataAlteracao.Text = "-";
            lblUsuarioAlteracao.Text = "-";
        }

        private void PreencherFormulario(Produto p)
        {
            _produtoAtual = p;
            txtId.Text = p.Id.ToString();
            txtCodigo.Text = p.Codigo;
            txtNome.Text = p.Nome;
            txtFornecedor.Text = p.Fornecedor;
            cbGrupo.SelectedValue = p.GrupoId;
            txtCusto.Text = p.ValorCusto.ToString("N2");
            txtPreco.Text = p.Preco.ToString("N2");
            txtMargem.Text = p.Margem.ToString("N2");
            txtQuantidade.Text = p.Quantidade.ToString();
            txtEstoqueMinimo.Text = p.EstoqueMinimo.ToString();
            chkAtivo.IsChecked = p.Ativo;

            // Carregar histórico de compras
            CarregarHistorico();

            // Preencher Auditoria
            lblDataCriacao.Text = p.DataCadastro?.ToString("dd/MM/yyyy HH:mm") ?? "-";
            lblUsuarioCriacao.Text = _usuarioDal.ObterNomePorId(p.UsuarioCadastroId);
            lblDataAlteracao.Text = p.DataAtualizacao?.ToString("dd/MM/yyyy HH:mm") ?? "-";
            lblUsuarioAlteracao.Text = _usuarioDal.ObterNomePorId(p.UsuarioAtualizacaoId);
        }

        private void CarregarHistorico()
        {
            if (_produtoAtual != null && _produtoAtual.Id > 0)
            {
                dgHistoricoCompras.ItemsSource = _dal.ListarHistoricoCompras(
                    _produtoAtual.Id, 
                    dtInicioHistorico.SelectedDate, 
                    dtFimHistorico.SelectedDate);
            }
        }

        private void btnFiltrarHistorico_Click(object sender, RoutedEventArgs e)
        {
            CarregarHistorico();
        }

        private void btnImprimirHistorico_Click(object sender, RoutedEventArgs e)
        {
            var historico = dgHistoricoCompras.ItemsSource as List<CompraHistorico>;
            if (historico == null || !historico.Any())
            {
                MessageBox.Show("Não há dados para imprimir.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("HISTÓRICO DE COMPRAS DO PRODUTO");
            sb.AppendLine($"PRODUTO: {txtNome.Text} (Cód: {txtCodigo.Text})");
            sb.AppendLine($"PERÍODO: {dtInicioHistorico.SelectedDate?.ToString("dd/MM/yyyy") ?? "Início"} até {dtFimHistorico.SelectedDate?.ToString("dd/MM/yyyy") ?? "Fim"}");
            sb.AppendLine(new string('-', 80));
            sb.AppendLine(string.Format("{0,-12} {1,-30} {2,8} {3,12} {4,12}", "DATA", "FORNECEDOR", "QTD", "VLR UNIT", "CUSTO FINAL"));
            sb.AppendLine(new string('-', 80));

            foreach (var item in historico)
            {
                string fornecedor = item.Fornecedor ?? "";
                if (fornecedor.Length > 28) fornecedor = fornecedor.Substring(0, 25) + "...";

                sb.AppendLine(string.Format("{0,-12:dd/MM/yyyy} {1,-30} {2,8:N0} {3,12:C2} {4,12:C2}",
                    item.Data,
                    fornecedor,
                    item.Quantidade,
                    item.ValorUnitario,
                    item.CustoFinal));
            }

            sb.AppendLine(new string('-', 80));
            sb.AppendLine($"TOTAL DE COMPRAS: {historico.Count}");
            sb.AppendLine($"SOMA QUANTIDADES: {historico.Sum(x => x.Quantidade):N0}");
            sb.AppendLine($"INVESTIMENTO TOTAL: {historico.Sum(x => x.CustoFinal * x.Quantidade):C2}");

            var preview = new PrintPreviewWindow(sb.ToString());
            preview.Owner = this;
            preview.Title = "Preview do Histórico de Compras";
            preview.ShowDialog();
        }

        private void btnExportarPDFHistorico_Click(object sender, RoutedEventArgs e)
        {
            var historico = dgHistoricoCompras.ItemsSource as List<CompraHistorico>;
            if (historico == null || !historico.Any())
            {
                MessageBox.Show("Não há dados para exportar.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            ExportacaoService.ExportarParaPDF(dgHistoricoCompras, $"Historico_Compras_Prod_{txtCodigo.Text}");
        }

        private void btnExportarExcelHistorico_Click(object sender, RoutedEventArgs e)
        {
            var historico = dgHistoricoCompras.ItemsSource as List<CompraHistorico>;
            if (historico == null || !historico.Any())
            {
                MessageBox.Show("Não há dados para exportar.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            ExportacaoService.ExportarParaExcel(dgHistoricoCompras, $"Historico_Compras_Prod_{txtCodigo.Text}");
        }

        private void btnNovo_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            LimparFormulario();
        }

        private void btnSalvar_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            try
            {
                _produtoAtual.Codigo = txtCodigo.Text;
                _produtoAtual.Nome = txtNome.Text;
                _produtoAtual.Fornecedor = txtFornecedor.Text;
                _produtoAtual.GrupoId = (int?)cbGrupo.SelectedValue;
                _produtoAtual.ValorCusto = decimal.Parse(txtCusto.Text.Replace("R$", "").Trim());
                _produtoAtual.Preco = decimal.Parse(txtPreco.Text.Replace("R$", "").Trim());
                _produtoAtual.Margem = decimal.Parse(txtMargem.Text.Replace("%", "").Trim());
                
                int.TryParse(txtQuantidade.Text, out int qtd);
                _produtoAtual.Quantidade = qtd;
                
                int.TryParse(txtEstoqueMinimo.Text, out int estMin);
                _produtoAtual.EstoqueMinimo = estMin;
                
                _produtoAtual.Ativo = chkAtivo.IsChecked ?? true;

                if (_dal.Salvar(_produtoAtual))
                {
                    MessageBox.Show("Produto salvo com sucesso!", "Sucesso", MessageBoxButton.OK, MessageBoxImage.Information);
                    
                    // Se era novo, precisamos pegar o ID gerado ou buscar o registro atualizado
                    // Para simplificar, vamos recarregar o registro se tivermos o ID
                    if (_produtoAtual.Id > 0)
                    {
                        var pAtualizado = _dal.ObterPorId(_produtoAtual.Id);
                        if (pAtualizado != null) PreencherFormulario(pAtualizado);
                    }
                    else
                    {
                        // Se for novo e não temos o ID ainda (o Salvar do DAL não retorna o ID gerado no momento)
                        // Poderíamos buscar pelo código, ou apenas limpar o form
                        LimparFormulario();
                    }
                }
            }
            catch (System.Exception ex)
            {
                MessageBox.Show("Erro ao salvar: " + ex.Message, "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnExcluir_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            if (_produtoAtual.Id == 0) return;

            if (MessageBox.Show("Deseja realmente excluir este produto?", "Confirmar", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                if (_dal.Excluir(_produtoAtual.Id))
                {
                    MessageBox.Show("Produto excluído!");
                    LimparFormulario();
                }
            }
        }

        private void btnPesquisar_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            var consulta = new BuscaProdutoWindow(false); // false para mostrar todos (ativos e inativos)
            if (consulta.ShowDialog() == true && consulta.ProdutoSelecionado != null)
            {
                var detalhado = _dal.ObterPorId(consulta.ProdutoSelecionado.Id);
                if (detalhado != null) PreencherFormulario(detalhado);
            }
        }

        private void btnSincronizar_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            if (MessageBox.Show("Deseja sincronizar o gerador de IDs dos produtos? Isso resolve erros de chave primária duplicada ao salvar novos registros.", "Sincronizar Banco", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                _dal.SincronizarGenerator();
            }
        }
    }
}
