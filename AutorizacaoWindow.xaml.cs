using System;
using System.Windows;
using FirebirdSql.Data.FirebirdClient;

// Aliases para evitar ambiguidades com WinForms
using MessageBox = System.Windows.MessageBox;

namespace SistemaVendas
{
    public partial class AutorizacaoWindow : Window
    {
        public bool Autorizado { get; private set; } = false;

        public AutorizacaoWindow()
        {
            InitializeComponent();
            txtUsuario.Focus();
        }

        private void btnConfirmar_Click(object sender, RoutedEventArgs e)
        {
            string usuario = txtUsuario.Text;
            string senha = txtSenha.Password;

            if (string.IsNullOrEmpty(usuario) || string.IsNullOrEmpty(senha))
            {
                MessageBox.Show("Informe o usuário e a senha!", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql = "SELECT PERFIL FROM USUARIOS WHERE LOGIN = @usuario AND SENHA = @senha AND ATIVO = 1";
                    using (var cmd = new FbCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@usuario", usuario);
                        cmd.Parameters.AddWithValue("@senha", senha);
                        
                        var perfil = cmd.ExecuteScalar()?.ToString();
                        
                        if (perfil == "ADMINISTRADOR")
                        {
                            Autorizado = true;
                            DialogResult = true;
                            Close();
                        }
                        else if (perfil != null)
                        {
                            MessageBox.Show("Usuário não possui perfil de ADMINISTRADOR!", "Acesso Negado", MessageBoxButton.OK, MessageBoxImage.Stop);
                        }
                        else
                        {
                            MessageBox.Show("Usuário ou senha incorretos!", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao validar autorização: " + ex.Message, "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnCancelar_Click(object sender, RoutedEventArgs e)
        {
            Autorizado = false;
            DialogResult = false;
            Close();
        }
    }
}
