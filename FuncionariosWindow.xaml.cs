using System;
using System.Windows;
using System.Windows.Controls;

// Aliases para evitar ambiguidades com WinForms
using MessageBox = System.Windows.MessageBox;

namespace SistemaVendas
{
    public partial class FuncionariosWindow : Window
    {
        private FuncionarioDAL _dal = new FuncionarioDAL();
        private Funcionario _funcionarioAtual = new Funcionario();

        public FuncionariosWindow()
        {
            InitializeComponent();
            LimparFormulario();
        }

        private void LimparFormulario()
        {
            _funcionarioAtual = new Funcionario();
            txtId.Text = "";
            txtNome.Text = "";
            txtCPF.Text = "";
            txtRG.Text = "";
            txtTelefone.Text = "";
            txtEmail.Text = "";
            txtEndereco.Text = "";
            txtCidade.Text = "";
            txtEstado.Text = "";
            txtCEP.Text = "";
            txtCargo.Text = "";
            txtSalario.Text = "0,00";
            dtAdmissao.SelectedDate = null;
            dtDemissao.SelectedDate = null;
            txtObservacoes.Text = "";
            chkAtivo.IsChecked = true;
        }

        private void PreencherFormulario(Funcionario f)
        {
            _funcionarioAtual = f;
            txtId.Text = f.Id.ToString();
            txtNome.Text = f.Nome;
            txtCPF.Text = f.CPF;
            txtRG.Text = f.RG;
            txtTelefone.Text = f.Telefone;
            txtEmail.Text = f.Email;
            txtEndereco.Text = f.Endereco;
            txtCidade.Text = f.Cidade;
            txtEstado.Text = f.Estado;
            txtCEP.Text = f.CEP;
            txtCargo.Text = f.Cargo;
            txtSalario.Text = f.Salario.ToString("N2");
            dtAdmissao.SelectedDate = f.DataAdmissao;
            dtDemissao.SelectedDate = f.DataDemissao;
            txtObservacoes.Text = f.Observacoes;
            chkAtivo.IsChecked = f.Ativo;
        }

        private void btnNovo_Click(object sender, RoutedEventArgs e)
        {
            LimparFormulario();
        }

        private void btnPesquisar_Click(object sender, RoutedEventArgs e)
        {
            BuscaFuncionarioWindow busca = new BuscaFuncionarioWindow();
            if (busca.ShowDialog() == true && busca.FuncionarioSelecionado != null)
            {
                var funcionario = _dal.ObterPorId(busca.FuncionarioSelecionado.Id);
                if (funcionario != null) PreencherFormulario(funcionario);
            }
        }

        private void txtCPF_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (lblValidaCPF == null) return;

            string doc = txtCPF.Text;
            if (string.IsNullOrWhiteSpace(doc))
            {
                lblValidaCPF.Visibility = Visibility.Collapsed;
                txtCPF.BorderBrush = System.Windows.Media.Brushes.Gray;
                return;
            }

            bool valido = ValidacaoUtils.ValidarCPF(doc);
            lblValidaCPF.Visibility = valido ? Visibility.Collapsed : Visibility.Visible;
            txtCPF.BorderBrush = valido ? System.Windows.Media.Brushes.Gray : System.Windows.Media.Brushes.Red;
        }

        private void btnSalvar_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtNome.Text))
            {
                MessageBox.Show("O nome do funcionário é obrigatório!", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Validação de CPF (Aviso)
            if (!ValidacaoUtils.ValidarCPF(txtCPF.Text))
            {
                if (MessageBox.Show("O CPF informado parece ser inválido. Deseja salvar assim mesmo?\n\n(Permitido para compatibilidade com dados legados.)", "Aviso de Validação", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.No)
                {
                    txtCPF.Focus();
                    return;
                }
            }

            try
            {
                _funcionarioAtual.Nome = txtNome.Text;
                _funcionarioAtual.CPF = txtCPF.Text;
                _funcionarioAtual.RG = txtRG.Text;
                _funcionarioAtual.Telefone = txtTelefone.Text;
                _funcionarioAtual.Email = txtEmail.Text;
                _funcionarioAtual.Endereco = txtEndereco.Text;
                _funcionarioAtual.Cidade = txtCidade.Text;
                _funcionarioAtual.Estado = txtEstado.Text;
                _funcionarioAtual.CEP = txtCEP.Text;
                _funcionarioAtual.Cargo = txtCargo.Text;
                
                decimal salario;
                if (decimal.TryParse(txtSalario.Text.Replace("R$", "").Trim(), out salario))
                    _funcionarioAtual.Salario = salario;
                
                _funcionarioAtual.DataAdmissao = dtAdmissao.SelectedDate;
                _funcionarioAtual.DataDemissao = dtDemissao.SelectedDate;
                _funcionarioAtual.Observacoes = txtObservacoes.Text;
                _funcionarioAtual.Ativo = chkAtivo.IsChecked ?? true;

                if (_dal.Salvar(_funcionarioAtual))
                {
                    MessageBox.Show("Funcionário salvo com sucesso!", "Sucesso", MessageBoxButton.OK, MessageBoxImage.Information);
                    var atualizado = _dal.ObterPorId(_funcionarioAtual.Id);
                    if (atualizado != null) PreencherFormulario(atualizado);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao salvar funcionário: " + ex.Message, "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnExcluir_Click(object sender, RoutedEventArgs e)
        {
            if (_funcionarioAtual.Id == 0) return;

            if (MessageBox.Show("Deseja realmente excluir este funcionário?", "Confirmar", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                if (_dal.Excluir(_funcionarioAtual.Id))
                {
                    MessageBox.Show("Funcionário excluído com sucesso!", "Sucesso", MessageBoxButton.OK, MessageBoxImage.Information);
                    LimparFormulario();
                }
            }
        }
    }
}
