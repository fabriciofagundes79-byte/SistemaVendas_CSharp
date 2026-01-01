using System;
using System.Windows;
using System.Windows.Controls;
using System.Text;
using System.Linq;
using SistemaVendas;
using MessageBox = System.Windows.MessageBox;

namespace SistemaVendas
{
    public partial class BaixaAdiantamentoWindow : Window
    {
        private AdiantamentoSalarial _adiantamento;
        private AdiantamentoDAL _dal = new AdiantamentoDAL();
        private CaixaDAL _caixaDal = new CaixaDAL();

        public BaixaAdiantamentoWindow(AdiantamentoSalarial adiantamento)
        {
            InitializeComponent();
            _adiantamento = adiantamento;
            
            lblInfo.Text = $"Funcionário: {adiantamento.NomeFuncionario}";
            lblValor.Text = $"Valor: {adiantamento.Valor:C2}";
            dtPagamento.SelectedDate = DateTime.Now;
        }

        private void btnImprimir_Click(object sender, RoutedEventArgs e)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("COMPROVANTE DE BAIXA DE ADIANTAMENTO");
            sb.AppendLine(new string('-', 50));
            sb.AppendLine($"ID ADIANTAMENTO: {_adiantamento.Id}");
            sb.AppendLine($"FUNCIONÁRIO:     {_adiantamento.NomeFuncionario}");
            sb.AppendLine($"VALOR:           {_adiantamento.Valor:C2}");
            sb.AppendLine($"DATA PAGAMENTO:  {dtPagamento.SelectedDate?.ToString("dd/MM/yyyy")}");
            sb.AppendLine($"FORMA PAGTO:     {(cbForma.SelectedItem as System.Windows.Controls.ComboBoxItem)?.Content}");
            sb.AppendLine(new string('-', 50));
            sb.AppendLine("\n\n");
            sb.AppendLine(new string('_', 40));
            sb.AppendLine("Assinatura do Funcionário");
            sb.AppendLine($"Data: {DateTime.Now:dd/MM/yyyy HH:mm}");

            var preview = new PrintPreviewWindow(sb.ToString());
            preview.Owner = this;
            preview.Title = "Recibo de Baixa de Adiantamento";
            preview.ShowDialog();
        }

        private void btnExportarPDF_Click(object sender, RoutedEventArgs e)
        {
            // Como é um registro único, vamos criar um PDF formatado via ExportacaoService ou similar
            // Para manter o padrão de exportação de grids, mas aqui não temos grid.
            // Vou usar o PrintPreviewWindow que já atende o preview e o usuário pode imprimir para PDF.
            btnImprimir_Click(sender, e);
        }

        private void btnExportarExcel_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Exportação para Excel não disponível para este formato de recibo único.", "Informação", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void btnConfirmar_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                DateTime dataPagamento = dtPagamento.SelectedDate ?? DateTime.Now;
                string forma = (cbForma.SelectedItem as System.Windows.Controls.ComboBoxItem)?.Content.ToString() ?? "DINHEIRO";

                // 1. Baixar o adiantamento
                if (_dal.Baixar(_adiantamento.Id, dataPagamento))
                {
                    // 2. Lançar Saída no Caixa
                    _caixaDal.Inserir(new MovimentacaoCaixa
                    {
                        Tipo = "SAIDA",
                        Descricao = $"ADIANTAMENTO SALARIAL - {_adiantamento.NomeFuncionario}",
                        DataLancamento = dataPagamento,
                        Valor = _adiantamento.Valor,
                        FormaPagamento = forma,
                        Observacao = $"Ref. Vale/Adiantamento ID {_adiantamento.Id}"
                    });

                    // 3. Contrapartida para formas eletrônicas
                    string formaUpper = forma.ToUpper();
                    if (formaUpper.Contains("PIX") || formaUpper.Contains("CARTÃO") || formaUpper.Contains("TRANSFERÊNCIA") || formaUpper.Contains("CARTAO") || formaUpper.Contains("TRANSFERENCIA"))
                    {
                        _caixaDal.Inserir(new MovimentacaoCaixa
                        {
                            Tipo = "ENTRADA",
                            Descricao = $"CONTRAPARTIDA {formaUpper} - Adiantamento ID {_adiantamento.Id}",
                            DataLancamento = dataPagamento,
                            Valor = _adiantamento.Valor,
                            FormaPagamento = "DINHEIRO",
                            Observacao = $"Contrapartida de pagamento eletrônico ({formaUpper})"
                        });
                    }

                    MessageBox.Show("Baixa realizada com sucesso!", "Sucesso", MessageBoxButton.OK, MessageBoxImage.Information);
                    DialogResult = true;
                    Close();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao realizar baixa: " + ex.Message, "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
