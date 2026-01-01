using System;
using System.Windows;
using System.Text;
using System.Linq;
using SistemaVendas;

// Aliases para evitar ambiguidades com WinForms
using MessageBox = System.Windows.MessageBox;

using System.Windows.Controls;
using System.Windows.Media;

namespace SistemaVendas
{
    public partial class LancamentoCaixaWindow : Window
    {
        private CaixaDAL _dal = new CaixaDAL();
        private MovimentacaoCaixa _lancamento;
        private string _tipo;

        public LancamentoCaixaWindow(string tipo, MovimentacaoCaixa lancamento = null)
        {
            InitializeComponent();
            _tipo = tipo;
            _lancamento = lancamento;

            lblTitulo.Text = $"NOVO LANÇAMENTO: {tipo}";
            lblTitulo.Foreground = tipo == "ENTRADA" ? System.Windows.Media.Brushes.Green : System.Windows.Media.Brushes.Red;

            if (_lancamento != null)
            {
                lblTitulo.Text = "Editar Lançamento";
                txtDescricao.Text = _lancamento.Descricao;
                txtValor.Text = _lancamento.Valor.ToString("N2");
                dtLancamento.SelectedDate = _lancamento.DataLancamento;
                txtObservacao.Text = _lancamento.Observacao;
                // Selecionar forma de pagamento no combo
                foreach (System.Windows.Controls.ComboBoxItem item in cbForma.Items)
                {
                    if (item.Content.ToString() == _lancamento.FormaPagamento)
                    {
                        cbForma.SelectedItem = item;
                        break;
                    }
                }
            }
            else
            {
                dtLancamento.SelectedDate = DateTime.Now;
            }
        }

        private void btnImprimir_Click(object sender, RoutedEventArgs e)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("RECIBO DE LANÇAMENTO DE CAIXA");
            sb.AppendLine(new string('-', 50));
            sb.AppendLine($"DESCRIÇÃO:      {txtDescricao.Text}");
            sb.AppendLine($"VALOR:          R$ {txtValor.Text}");
            sb.AppendLine($"DATA:           {dtLancamento.SelectedDate?.ToString("dd/MM/yyyy")}");
            sb.AppendLine($"FORMA PAGTO:    {(cbForma.SelectedItem as System.Windows.Controls.ComboBoxItem)?.Content}");
            sb.AppendLine($"OBSERVAÇÃO:     {txtObservacao.Text}");
            sb.AppendLine(new string('-', 50));
            sb.AppendLine("\n\n");
            sb.AppendLine(new string('_', 40));
            sb.AppendLine("Assinatura");
            sb.AppendLine($"Gerado em: {DateTime.Now:dd/MM/yyyy HH:mm}");

            var preview = new PrintPreviewWindow(sb.ToString());
            preview.Owner = this;
            preview.Title = "Recibo de Lançamento";
            preview.ShowDialog();
        }

        private void btnExportarPDF_Click(object sender, RoutedEventArgs e)
        {
            btnImprimir_Click(sender, e);
        }

        private void btnExportarExcel_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Exportação para Excel não disponível para lançamento individual.", "Informação", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void btnSalvar_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(txtDescricao.Text))
                {
                    MessageBox.Show("Informe a descrição.");
                    return;
                }

                if (!decimal.TryParse(txtValor.Text, out decimal valor) || valor <= 0)
                {
                    MessageBox.Show("Informe um valor válido.");
                    return;
                }

                var movimentacao = new MovimentacaoCaixa
                {
                    Tipo = _tipo,
                    Descricao = txtDescricao.Text,
                    DataLancamento = dtLancamento.SelectedDate ?? DateTime.Now,
                    Valor = valor,
                    FormaPagamento = (cbForma.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "DINHEIRO",
                    Observacao = txtObservacao.Text,
                    UsuarioId = Sessao.UsuarioId
                };

                _dal.Inserir(movimentacao);
                DialogResult = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao salvar lançamento: " + ex.Message);
            }
        }

        private void btnCancelar_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}