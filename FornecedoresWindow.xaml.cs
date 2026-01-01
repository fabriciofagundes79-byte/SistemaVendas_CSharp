using System;
using System.Windows;
using System.Windows.Controls;

// Aliases para evitar ambiguidades com WinForms
using MessageBox = System.Windows.MessageBox;

namespace SistemaVendas
{
    public partial class FornecedoresWindow : Window
    {
        private FornecedorDAL _dal = new FornecedorDAL();
        private UsuarioDAL _usuarioDal = new UsuarioDAL();
        private Fornecedor _fornecedorAtual = new Fornecedor();

        public FornecedoresWindow()
        {
            InitializeComponent();
            LimparFormulario();
        }

        private void LimparFormulario()
        {
            _fornecedorAtual = new Fornecedor();
            txtId.Text = "";
            txtRazaoSocial.Text = "";
            txtNomeFantasia.Text = "";
            txtCNPJ.Text = "";
            txtIE.Text = "";
            txtTelefone.Text = "";
            txtEmail.Text = "";
            txtEndereco.Text = "";
            txtNumero.Text = "";
            txtComplemento.Text = "";
            txtBairro.Text = "";
            txtCidade.Text = "";
            txtUF.Text = "";
            txtCEP.Text = "";
            chkAtivo.IsChecked = true;

            lblDataCriacao.Text = "-";
            lblUsuarioCriacao.Text = "-";
            lblDataAlteracao.Text = "-";
            lblUsuarioAlteracao.Text = "-";
        }

        private void PreencherFormulario(Fornecedor f)
        {
            _fornecedorAtual = f;
            txtId.Text = f.Id.ToString();
            txtRazaoSocial.Text = f.RazaoSocial;
            txtNomeFantasia.Text = f.NomeFantasia;
            txtCNPJ.Text = f.CNPJ;
            txtIE.Text = f.IE;
            txtTelefone.Text = f.Telefone;
            txtEmail.Text = f.Email;
            txtEndereco.Text = f.Endereco;
            txtNumero.Text = f.Numero;
            txtComplemento.Text = f.Complemento;
            txtBairro.Text = f.Bairro;
            txtCidade.Text = f.Cidade;
            txtUF.Text = f.UF;
            txtCEP.Text = f.CEP;
            chkAtivo.IsChecked = f.Ativo;

            lblDataCriacao.Text = f.DataCadastro?.ToString("dd/MM/yyyy HH:mm") ?? "-";
            lblUsuarioCriacao.Text = _usuarioDal.ObterNomePorId(f.UsuarioCadastroId);
            lblDataAlteracao.Text = f.DataAtualizacao?.ToString("dd/MM/yyyy HH:mm") ?? "-";
            lblUsuarioAlteracao.Text = _usuarioDal.ObterNomePorId(f.UsuarioAtualizacaoId);
        }

        private void btnNovo_Click(object sender, RoutedEventArgs e)
        {
            LimparFormulario();
        }

        private void btnPesquisar_Click(object sender, RoutedEventArgs e)
        {
            BuscaFornecedorWindow busca = new BuscaFornecedorWindow();
            if (busca.ShowDialog() == true && busca.FornecedorSelecionado != null)
            {
                var fornecedor = _dal.ObterPorId(busca.FornecedorSelecionado.Id);
                if (fornecedor != null) PreencherFormulario(fornecedor);
            }
        }

        private void txtCNPJ_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (lblValidaCNPJ == null) return;

            string doc = txtCNPJ.Text;
            if (string.IsNullOrWhiteSpace(doc))
            {
                lblValidaCNPJ.Visibility = Visibility.Collapsed;
                txtCNPJ.BorderBrush = System.Windows.Media.Brushes.Gray;
                return;
            }

            bool valido = ValidacaoUtils.ValidarCNPJ(doc);
            lblValidaCNPJ.Visibility = valido ? Visibility.Collapsed : Visibility.Visible;
            txtCNPJ.BorderBrush = valido ? System.Windows.Media.Brushes.Gray : System.Windows.Media.Brushes.Red;
        }

        private void btnSalvar_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtRazaoSocial.Text))
            {
                MessageBox.Show("A Razão Social é obrigatória!", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Validação de CNPJ (Aviso)
            if (!ValidacaoUtils.ValidarCNPJ(txtCNPJ.Text))
            {
                if (MessageBox.Show("O CNPJ informado parece ser inválido. Deseja salvar assim mesmo?\n\n(Permitido para compatibilidade com dados legados.)", "Aviso de Validação", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.No)
                {
                    txtCNPJ.Focus();
                    return;
                }
            }

            try
            {
                _fornecedorAtual.RazaoSocial = txtRazaoSocial.Text;
                _fornecedorAtual.NomeFantasia = txtNomeFantasia.Text;
                _fornecedorAtual.CNPJ = txtCNPJ.Text;
                _fornecedorAtual.IE = txtIE.Text;
                _fornecedorAtual.Telefone = txtTelefone.Text;
                _fornecedorAtual.Email = txtEmail.Text;
                _fornecedorAtual.Endereco = txtEndereco.Text;
                _fornecedorAtual.Numero = txtNumero.Text;
                _fornecedorAtual.Complemento = txtComplemento.Text;
                _fornecedorAtual.Bairro = txtBairro.Text;
                _fornecedorAtual.Cidade = txtCidade.Text;
                _fornecedorAtual.UF = txtUF.Text;
                _fornecedorAtual.CEP = txtCEP.Text;
                _fornecedorAtual.Ativo = chkAtivo.IsChecked ?? true;

                if (_dal.Salvar(_fornecedorAtual))
                {
                    MessageBox.Show("Fornecedor salvo com sucesso!", "Sucesso", MessageBoxButton.OK, MessageBoxImage.Information);
                    var atualizado = _dal.ObterPorId(_fornecedorAtual.Id);
                    if (atualizado != null) PreencherFormulario(atualizado);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao salvar fornecedor: " + ex.Message, "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnExcluir_Click(object sender, RoutedEventArgs e)
        {
            if (_fornecedorAtual.Id == 0) return;

            if (MessageBox.Show("Deseja realmente excluir este fornecedor?", "Confirmar", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                if (_dal.Excluir(_fornecedorAtual.Id))
                {
                    MessageBox.Show("Fornecedor excluído com sucesso!", "Sucesso", MessageBoxButton.OK, MessageBoxImage.Information);
                    LimparFormulario();
                }
            }
        }
    }
}
