using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace SistemaVendas
{
    public partial class AuditoriaEstoqueWindow : Window
    {
        private ProdutoDAL _produtoDal = new ProdutoDAL();
        private List<AuditoriaEstoque> _dadosCompletos = new List<AuditoriaEstoque>();

        public AuditoriaEstoqueWindow()
        {
            InitializeComponent();
            CarregarDados();
        }

        private void CarregarDados()
        {
            try
            {
                _dadosCompletos = _produtoDal.ObterAuditoriaEstoque();
                Filtrar();
            }
            catch (System.Exception ex)
            {
                MessageBox.Show("Erro ao carregar auditoria: " + ex.Message, "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Filtrar()
        {
            if (chkSomenteDivergentes.IsChecked == true)
            {
                dgAuditoria.ItemsSource = _dadosCompletos.Where(x => x.Diferenca != 0).ToList();
            }
            else
            {
                dgAuditoria.ItemsSource = _dadosCompletos.ToList();
            }
        }

        private void btnRecarregar_Click(object sender, RoutedEventArgs e)
        {
            CarregarDados();
        }

        private void chkSomenteDivergentes_Changed(object sender, RoutedEventArgs e)
        {
            Filtrar();
        }

        private void btnFechar_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
