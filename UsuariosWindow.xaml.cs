using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

// Aliases para evitar ambiguidades com WinForms
using MessageBox = System.Windows.MessageBox;
using TextBox = System.Windows.Controls.TextBox;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;

namespace SistemaVendas
{
    public partial class UsuariosWindow : Window
    {
        private UsuarioDAL _dal = new UsuarioDAL();
        private Usuario _usuarioAtual = new Usuario();

        public UsuariosWindow()
        {
            InitializeComponent();
            LimparFormulario();
        }

        private void LimparFormulario()
        {
            _usuarioAtual = new Usuario();
            txtId.Text = "";
            txtLogin.Text = "";
            txtNome.Text = "";
            txtSenha.Password = "";
            cbPerfil.SelectedIndex = -1;
            chkAtivo.IsChecked = true;
        }

        private void PreencherFormulario(Usuario u)
        {
            _usuarioAtual = u;
            txtId.Text = u.Id.ToString();
            txtLogin.Text = u.Login;
            txtNome.Text = u.Nome;
            txtSenha.Password = u.Senha;
            
            // Selecionar perfil no ComboBox
            foreach (ComboBoxItem item in cbPerfil.Items)
            {
                if (item.Content.ToString() == u.Perfil)
                {
                    cbPerfil.SelectedItem = item;
                    break;
                }
            }
            
            chkAtivo.IsChecked = u.Ativo;
        }

        private void btnNovo_Click(object sender, RoutedEventArgs e)
        {
            LimparFormulario();
        }

        private void btnPesquisar_Click(object sender, RoutedEventArgs e)
        {
            BuscaUsuarioWindow busca = new BuscaUsuarioWindow();
            if (busca.ShowDialog() == true && busca.UsuarioSelecionado != null)
            {
                var usuario = _dal.ObterPorId(busca.UsuarioSelecionado.Id);
                if (usuario != null) PreencherFormulario(usuario);
            }
        }

        private void btnSalvar_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtLogin.Text) || string.IsNullOrWhiteSpace(txtNome.Text))
            {
                MessageBox.Show("Login e Nome são obrigatórios!", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                _usuarioAtual.Login = txtLogin.Text;
                _usuarioAtual.Nome = txtNome.Text;
                _usuarioAtual.Senha = txtSenha.Password;
                _usuarioAtual.Perfil = (cbPerfil.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "";
                _usuarioAtual.Ativo = chkAtivo.IsChecked ?? true;

                if (_dal.Salvar(_usuarioAtual))
                {
                    MessageBox.Show("Usuário salvo com sucesso!", "Sucesso", MessageBoxButton.OK, MessageBoxImage.Information);
                    var atualizado = _dal.ObterPorId(_usuarioAtual.Id);
                    if (atualizado != null) PreencherFormulario(atualizado);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao salvar usuário: " + ex.Message, "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnExcluir_Click(object sender, RoutedEventArgs e)
        {
            if (_usuarioAtual.Id == 0) return;

            if (MessageBox.Show("Deseja realmente excluir este usuário?", "Confirmar", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                if (_dal.Excluir(_usuarioAtual.Id))
                {
                    MessageBox.Show("Usuário excluído com sucesso!", "Sucesso", MessageBoxButton.OK, MessageBoxImage.Information);
                    LimparFormulario();
                }
            }
        }
    }
}
