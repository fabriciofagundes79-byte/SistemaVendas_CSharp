using System;
using System.Windows;
using System.Windows.Input;

// Aliases para evitar ambiguidades com WinForms
using MessageBox = System.Windows.MessageBox;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;
using Application = System.Windows.Application;

namespace SistemaVendas
{
    public partial class LoginWindow : Window
    {
        public LoginWindow()
        {
            InitializeComponent();
        }

        private void btnEntrar_Click(object sender, RoutedEventArgs e)
        {
            string usuario = txtUsuario.Text;
            string senha = txtSenha.Password;

            LoginDAL loginDal = new LoginDAL();
            
            if (loginDal.ValidarLogin(usuario, senha))
            {
                MainWindow main = new MainWindow();
                main.Show();
                this.Close();
            }
            else
            {
                // Backup para teste caso o banco local tenha problemas
                if (usuario == "teste" && senha == "teste123")
                {
                    MainWindow main = new MainWindow();
                    main.Show();
                    this.Close();
                    return;
                }
                
                MessageBox.Show("Usuário ou senha incorretos!", "Erro de Login", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnSair_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.Shutdown();
        }
    }
}
