using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

// Aliases para evitar ambiguidades com WinForms
using MessageBox = System.Windows.MessageBox;
using TextBox = System.Windows.Controls.TextBox;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;

namespace SistemaVendas
{
    public partial class ParcelamentoWindow : Window
    {
        public decimal ValorTotal { get; set; }
        public ObservableCollection<ParcelaInfo> Parcelas { get; set; } = new ObservableCollection<ParcelaInfo>();
        public bool Confirmado { get; private set; }

        public ParcelamentoWindow(decimal valorTotal)
        {
            InitializeComponent();
            ValorTotal = valorTotal;
            lblValorTotal.Text = valorTotal.ToString("C2");
            dpPrimeiroVencimento.SelectedDate = DateTime.Now.AddDays(30);
            dgParcelas.ItemsSource = Parcelas;
        }

        private void btnGerar_Click(object sender, RoutedEventArgs e)
        {
            if (cbParcelas.SelectedItem is ComboBoxItem item && int.TryParse(item.Content?.ToString(), out int numParcelas))
            {
                int intervalo = 30;
                int.TryParse(txtIntervalo.Text, out intervalo);
                DateTime dataBase = dpPrimeiroVencimento.SelectedDate ?? DateTime.Now.AddDays(30);

                Parcelas.Clear();
                decimal valorParcela = Math.Round(ValorTotal / numParcelas, 2);
                decimal totalAcumulado = 0;

                for (int i = 1; i <= numParcelas; i++)
                {
                    decimal valorFinal = valorParcela;
                    
                    // Ajuste da última parcela para evitar erro de centavos
                    if (i == numParcelas)
                    {
                        valorFinal = ValorTotal - totalAcumulado;
                    }
                    
                    Parcelas.Add(new ParcelaInfo
                    {
                        Numero = i,
                        DataVencimento = dataBase.AddDays((i - 1) * intervalo),
                        Valor = valorFinal
                    });

                    totalAcumulado += valorFinal;
                }
            }
        }

        private void btnConfirmar_Click(object sender, RoutedEventArgs e)
        {
            if (Parcelas.Count == 0)
            {
                MessageBox.Show("Gere as parcelas antes de confirmar.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            decimal totalGerado = Parcelas.Sum(p => p.Valor);
            if (Math.Abs(totalGerado - ValorTotal) > 0.01m)
            {
                MessageBox.Show("A soma das parcelas não confere com o valor total da venda.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            Confirmado = true;
            Close();
        }

        private void btnCancelar_Click(object sender, RoutedEventArgs e)
        {
            Confirmado = false;
            Close();
        }

        private void btnFechar_Click(object sender, RoutedEventArgs e)
        {
            Confirmado = false;
            Close();
        }

        private void btnImprimir_Click(object sender, RoutedEventArgs e)
        {
            if (Parcelas == null || !Parcelas.Any())
            {
                MessageBox.Show("Não há parcelas para imprimir.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("PLANO DE PARCELAMENTO");
            sb.AppendLine($"Valor Total: {ValorTotal:C2}");
            sb.AppendLine($"Data: {DateTime.Now:dd/MM/yyyy HH:mm}");
            sb.AppendLine(new string('-', 40));
            sb.AppendLine(string.Format("{0,-10} {1,-15} {2,10}", "PARCELA", "VENCIMENTO", "VALOR"));
            sb.AppendLine(new string('-', 40));

            foreach (var p in Parcelas)
            {
                sb.AppendLine(string.Format("{0,-10} {1,-15:dd/MM/yyyy} {2,10:C2}",
                    p.Numero,
                    p.DataVencimento,
                    p.Valor));
            }

            sb.AppendLine(new string('-', 40));
            sb.AppendLine($"Total: {Parcelas.Sum(x => x.Valor):C2}");

            var preview = new PrintPreviewWindow(sb.ToString());
            preview.Owner = this;
            preview.ShowDialog();
        }

        private void btnExportarPDF_Click(object sender, RoutedEventArgs e)
        {
            if (Parcelas == null || !Parcelas.Any()) return;

            ExportacaoService.ExportarParaPDF(
                "Plano de Parcelamento",
                new List<string> { "Parcela", "Vencimento", "Valor" },
                Parcelas.ToList(),
                item => new List<string> {
                    item.Numero.ToString(),
                    item.DataVencimento.ToString("dd/MM/yyyy"),
                    item.Valor.ToString("C2")
                }
            );
        }

        private void btnExportarExcel_Click(object sender, RoutedEventArgs e)
        {
            if (Parcelas == null || !Parcelas.Any()) return;

            ExportacaoService.ExportarParaExcel(
                "Plano de Parcelamento",
                new List<string> { "Parcela", "Vencimento", "Valor" },
                Parcelas.ToList(),
                item => new List<object> {
                    item.Numero,
                    item.DataVencimento,
                    item.Valor
                }
            );
        }
    }

    public class ParcelaInfo
    {
        public int Numero { get; set; }
        public DateTime DataVencimento { get; set; }
        public decimal Valor { get; set; }
    }
}
