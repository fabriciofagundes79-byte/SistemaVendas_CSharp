using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

// Aliases para evitar ambiguidades com WinForms
using MessageBox = System.Windows.MessageBox;

namespace SistemaVendas
{
    public partial class GrupoClientesWindow : Window
    {
        private GrupoClienteDAL _dal = new GrupoClienteDAL();
        private GrupoCliente _grupoAtual = new GrupoCliente();

        public GrupoClientesWindow()
        {
            InitializeComponent();
            LimparFormulario();
        }

        public GrupoClientesWindow(GrupoCliente grupo) : this()
        {
            PreencherFormulario(grupo);
        }

        private void Window_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key == System.Windows.Input.Key.Escape)
            {
                this.Close();
            }
        }

        private void btnPesquisar_Click(object sender, RoutedEventArgs e)
        {
            BuscaGrupoClientesWindow busca = new BuscaGrupoClientesWindow();
            if (busca.ShowDialog() == true && busca.GrupoSelecionado != null)
            {
                PreencherFormulario(busca.GrupoSelecionado);
            }
        }

        private void LimparFormulario()
        {
            _grupoAtual = new GrupoCliente();
            txtId.Text = "";
            txtNome.Text = "";
            txtDescricao.Text = "";
        }

        private void PreencherFormulario(GrupoCliente g)
        {
            _grupoAtual = g;
            txtId.Text = g.Id.ToString();
            txtNome.Text = g.Nome;
            txtDescricao.Text = g.Descricao;
        }

        private void btnNovo_Click(object sender, RoutedEventArgs e)
        {
            LimparFormulario();
        }

        private void btnSalvar_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtNome.Text))
            {
                MessageBox.Show("O nome do grupo é obrigatório!", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                _grupoAtual.Nome = txtNome.Text;
                _grupoAtual.Descricao = txtDescricao.Text;

                if (_dal.Salvar(_grupoAtual))
                {
                    MessageBox.Show("Grupo salvo com sucesso!", "Sucesso", MessageBoxButton.OK, MessageBoxImage.Information);
                    LimparFormulario();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao salvar grupo: " + ex.Message, "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnExcluir_Click(object sender, RoutedEventArgs e)
        {
            if (_grupoAtual.Id == 0) return;

            if (MessageBox.Show("Deseja realmente excluir este grupo?", "Confirmar", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                if (_dal.Excluir(_grupoAtual.Id))
                {
                    MessageBox.Show("Grupo excluído com sucesso!", "Sucesso", MessageBoxButton.OK, MessageBoxImage.Information);
                    LimparFormulario();
                }
            }
        }
    }
}
