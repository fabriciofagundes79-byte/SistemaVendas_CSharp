using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace SistemaVendas
{
    public partial class GerenciarParcelasWindow : Window
    {
        public ObservableCollection<ContasPagar> Parcelas { get; set; }
        private decimal _totalNota;

        public GerenciarParcelasWindow(List<ContasPagar> parcelasIniciais, decimal totalNota)
        {
            InitializeComponent();
            _totalNota = totalNota;
            Parcelas = new ObservableCollection<ContasPagar>(parcelasIniciais);
            dgParcelas.ItemsSource = Parcelas;
            
            lblTotalNota.Text = _totalNota.ToString("C2");
            AtualizarTotais();

            Parcelas.CollectionChanged += (s, e) => AtualizarTotais();
        }

        private void AtualizarTotais()
        {
            decimal totalParcelado = Parcelas.Sum(p => p.ValorOriginal);
            decimal diferenca = _totalNota - totalParcelado;

            lblTotalParcelado.Text = totalParcelado.ToString("C2");
            lblDiferenca.Text = diferenca.ToString("C2");

            if (Math.Abs(diferenca) < 0.01m)
                lblDiferenca.Foreground = System.Windows.Media.Brushes.Green;
            else
                lblDiferenca.Foreground = System.Windows.Media.Brushes.Red;
        }

        private void btnRemoverParcela_Click(object sender, RoutedEventArgs e)
        {
            var parcela = (sender as Button)?.DataContext as ContasPagar;
            if (parcela != null)
            {
                Parcelas.Remove(parcela);
                AtualizarTotais();
            }
        }

        private void btnCancelar_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private void btnConfirmar_Click(object sender, RoutedEventArgs e)
        {
            decimal totalParcelado = Parcelas.Sum(p => p.ValorOriginal);
            if (Math.Abs(_totalNota - totalParcelado) > 0.01m)
            {
                MessageBox.Show($"O total das parcelas ({totalParcelado:C2}) deve ser igual ao total da nota ({_totalNota:C2}).\nDiferença: {(_totalNota - totalParcelado):C2}", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            DialogResult = true;
            Close();
        }

        // Evento disparado quando uma célula é editada
        private void dgParcelas_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
        {
            // O delay é necessário para que a propriedade seja atualizada no objeto antes de recalcular o total
            Dispatcher.BeginInvoke(new Action(() => AtualizarTotais()), System.Windows.Threading.DispatcherPriority.Background);
        }
    }
}
