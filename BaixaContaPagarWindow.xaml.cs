using System;
using System.Windows;
using System.Windows.Controls;

// Aliases para evitar ambiguidades com WinForms
using MessageBox = System.Windows.MessageBox;

namespace SistemaVendas
{
    public partial class BaixaContaPagarWindow : Window
    {
        private ContasPagar _conta;
        private ContasPagarDAL _dal = new ContasPagarDAL();
        private CaixaDAL _caixaDal = new CaixaDAL();

        public BaixaContaPagarWindow(ContasPagar conta)
        {
            InitializeComponent();
            _conta = conta;
            lblFornecedor.Text = $"Fornecedor: {conta.NomeFornecedor}";
            lblValorOriginal.Text = $"Valor Original: {conta.ValorOriginal:C2}";
            txtValorPago.Text = conta.SaldoDevedor.ToString("N2");
            dtPagamento.SelectedDate = DateTime.Now;
        }

        private void btnConfirmar_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!decimal.TryParse(txtValorPago.Text, out decimal valorPago) || valorPago <= 0)
                {
                    MessageBox.Show("Informe um valor válido.");
                    return;
                }

                if (valorPago > _conta.SaldoDevedor)
                {
                    if (MessageBox.Show("O valor informado é maior que o saldo devedor. Deseja prosseguir?", "Aviso", MessageBoxButton.YesNo) == MessageBoxResult.No)
                        return;
                }

                string status = (valorPago >= _conta.SaldoDevedor) ? "PAGO" : "PARCIAL";
                DateTime dataPagto = dtPagamento.SelectedDate ?? DateTime.Now;
                string forma = (cbForma.SelectedItem as ComboBoxItem)?.Content.ToString();
                string obs = txtObservacao.Text;

                // 1. Baixar na tabela de Contas a Pagar
                _dal.BaixarConta(_conta.Id, valorPago, status, dataPagto, forma, obs);

                // 2. Lançar Saída no Caixa
                _caixaDal.Inserir(new MovimentacaoCaixa
                {
                    Tipo = "SAIDA",
                    Descricao = $"PAGTO ID {_conta.Id} - {_conta.NomeFornecedor}",
                    DataLancamento = dataPagto,
                    Valor = valorPago,
                    FormaPagamento = forma,
                    Observacao = $"Ref. Conta Pagar {_conta.Id} - {obs}"
                });

                // Contrapartida para formas eletrônicas
                string formaUpper = forma.ToUpper();
                if (formaUpper.Contains("PIX") || formaUpper.Contains("CARTÃO") || formaUpper.Contains("TRANSFERÊNCIA") || formaUpper.Contains("CARTAO") || formaUpper.Contains("TRANSFERENCIA"))
                {
                    _caixaDal.Inserir(new MovimentacaoCaixa
                    {
                        Tipo = "ENTRADA",
                        Descricao = $"CONTRAPARTIDA {formaUpper} - Pagto ID {_conta.Id}",
                        DataLancamento = dataPagto,
                        Valor = valorPago,
                        FormaPagamento = "DINHEIRO",
                        Observacao = $"Contrapartida de pagamento eletrônico ({formaUpper})"
                    });
                }

                MessageBox.Show("Baixa realizada com sucesso!");
                DialogResult = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao realizar baixa: " + ex.Message);
            }
        }

        private void btnCancelar_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}