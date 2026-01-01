using System;
using System.Windows;
using System.Windows.Controls;
using MessageBox = System.Windows.MessageBox;

namespace SistemaVendas
{
    public partial class TipoDespesaWindow : Window
    {
        private TipoDespesaDAL _dal = new TipoDespesaDAL();
        private TipoDespesa _tipoAtual = new TipoDespesa();

        public TipoDespesaWindow()
        {
            InitializeComponent();
            CarregarTipos();
        }

        private void CarregarTipos()
        {
            lstTipos.ItemsSource = _dal.ListarTodos(false);
        }

        private void lstTipos_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (lstTipos.SelectedItem is TipoDespesa selecionado)
            {
                _tipoAtual = selecionado;
                txtId.Text = _tipoAtual.Id.ToString();
                txtNome.Text = _tipoAtual.Nome;
                txtDescricao.Text = _tipoAtual.Descricao;
                chkAtivo.IsChecked = _tipoAtual.Ativo;
            }
        }

        private void btnNovo_Click(object sender, RoutedEventArgs e)
        {
            _tipoAtual = new TipoDespesa();
            txtId.Text = "";
            txtNome.Text = "";
            txtDescricao.Text = "";
            chkAtivo.IsChecked = true;
            lstTipos.SelectedItem = null;
            txtNome.Focus();
        }

        private void btnSalvar_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtNome.Text))
            {
                MessageBox.Show("Informe o nome do tipo de despesa.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            _tipoAtual.Nome = txtNome.Text.Trim().ToUpper();
            _tipoAtual.Descricao = txtDescricao.Text.Trim();
            _tipoAtual.Ativo = chkAtivo.IsChecked ?? true;

            if (_dal.Salvar(_tipoAtual))
            {
                MessageBox.Show("Tipo de despesa salvo com sucesso!", "Sucesso", MessageBoxButton.OK, MessageBoxImage.Information);
                CarregarTipos();
                btnNovo_Click(null, null);
            }
        }

        private void btnExcluir_Click(object sender, RoutedEventArgs e)
        {
            if (_tipoAtual.Id > 0)
            {
                if (MessageBox.Show("Deseja realmente inativar este tipo de despesa?", "Confirmar", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                {
                    if (_dal.Excluir(_tipoAtual.Id))
                    {
                        CarregarTipos();
                        btnNovo_Click(null, null);
                    }
                }
            }
        }
    }
}
