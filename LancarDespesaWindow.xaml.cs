using System;
using System.Windows;
using System.Windows.Controls;
using MessageBox = System.Windows.MessageBox;

namespace SistemaVendas
{
    public partial class LancarDespesaWindow : Window
    {
        private TipoDespesaDAL _tipoDal = new TipoDespesaDAL();
        private DespesaDAL _despesaDal = new DespesaDAL();
        private CaixaDAL _caixaDal = new CaixaDAL();
        private Despesa _despesa;

        public LancarDespesaWindow(Despesa despesa = null)
        {
            InitializeComponent();
            _despesa = despesa ?? new Despesa();
            CarregarTipos();
            PreencherCampos();
        }

        private void CarregarTipos()
        {
            cbTipo.ItemsSource = _tipoDal.ListarTodos(true);
        }

        private void PreencherCampos()
        {
            if (_despesa.Id > 0)
            {
                Title = "Alterar Despesa";
                // Tenta encontrar o TextBlock de título se ele tiver nome, senão ignora ou busca por tipo
                // Como não tem nome no XAML, vamos apenas mudar o título da janela por enquanto
                
                cbTipo.SelectedValue = _despesa.IdTipo;
                txtBeneficiario.Text = _despesa.Beneficiario;
                dtVencimento.SelectedDate = _despesa.DataVencimento;
                txtValor.Text = _despesa.Valor.ToString("N2");
                txtObservacao.Text = _despesa.Observacao;
                chkPago.IsChecked = _despesa.Status == "PAGO";
                dtPagamento.SelectedDate = _despesa.DataPagamento ?? DateTime.Now;
                
                // Forma de pagamento
                foreach (ComboBoxItem item in cbForma.Items)
                {
                    if (item.Content.ToString() == _despesa.FormaPagamento)
                    {
                        cbForma.SelectedItem = item;
                        break;
                    }
                }
            }
            else
            {
                dtVencimento.SelectedDate = DateTime.Now;
                dtPagamento.SelectedDate = DateTime.Now;
            }
        }

        private void chkPago_Checked(object sender, RoutedEventArgs e)
        {
            if (panelPagamento != null) panelPagamento.Visibility = Visibility.Visible;
        }

        private void chkPago_Unchecked(object sender, RoutedEventArgs e)
        {
            if (panelPagamento != null) panelPagamento.Visibility = Visibility.Collapsed;
        }

        private void btnCancelar_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private void btnSalvar_Click(object sender, RoutedEventArgs e)
        {
            if (cbTipo.SelectedValue == null)
            {
                MessageBox.Show("Selecione o tipo de despesa.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(txtBeneficiario.Text))
            {
                MessageBox.Show("Informe o beneficiário ou descrição.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!decimal.TryParse(txtValor.Text, out decimal valor) || valor <= 0)
            {
                MessageBox.Show("Informe um valor válido maior que zero.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            _despesa.IdTipo = (int)cbTipo.SelectedValue;
            _despesa.Beneficiario = txtBeneficiario.Text.Trim().ToUpper();
            _despesa.DataVencimento = dtVencimento.SelectedDate ?? DateTime.Now;
            _despesa.Valor = valor;
            _despesa.Observacao = txtObservacao.Text.Trim();
            _despesa.UsuarioId = Sessao.UsuarioId;

            bool marcarComoPago = chkPago.IsChecked ?? false;
            if (marcarComoPago)
            {
                _despesa.Status = "PAGO";
                _despesa.ValorPago = valor;
                _despesa.DataPagamento = dtPagamento.SelectedDate ?? DateTime.Now;
                _despesa.FormaPagamento = (cbForma.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "DINHEIRO";
            }
            else
            {
                _despesa.Status = "PENDENTE";
                _despesa.ValorPago = 0;
                _despesa.DataPagamento = null;
                _despesa.FormaPagamento = "";
            }

            // Validar bloqueio de período retroativo
            if (_despesa.DataVencimento.Date < DateTime.Now.Date.AddDays(-30)) // Exemplo: bloqueia mais de 30 dias atrás
            {
                if (MessageBox.Show("Você está lançando/alterando uma despesa com data superior a 30 dias atrás. Deseja continuar?", 
                    "Aviso de Período", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.No)
                {
                    return;
                }
            }

            if (_despesaDal.Salvar(_despesa))
            {
                // Se foi marcado como pago, lança no caixa
                if (marcarComoPago)
                {
                    // Se for edição, remove lançamentos antigos do caixa relacionados a esta despesa
                    if (_despesa.Id > 0)
                    {
                        // Remove usando padrões antigos e novos para garantir limpeza
                        _caixaDal.ExcluirPorObservacao($"DESP_ID_{_despesa.Id}");
                        _caixaDal.ExcluirPorObservacao($"Ref. Despesa ID {_despesa.Id}");
                    }
                    LancarNoCaixa();
                }
                else if (_despesa.Id > 0)
                {
                    // Se desmarcou o "Pago", remove do caixa (usando ambos os padrões)
                    _caixaDal.ExcluirPorObservacao($"DESP_ID_{_despesa.Id}");
                    _caixaDal.ExcluirPorObservacao($"Ref. Despesa ID {_despesa.Id}");
                }

                MessageBox.Show("Despesa salva com sucesso!", "Sucesso", MessageBoxButton.OK, MessageBoxImage.Information);
                DialogResult = true;
                Close();
            }
        }

        private void LancarNoCaixa()
        {
            try
            {
                var mov = new MovimentacaoCaixa
                {
                    Tipo = "SAIDA",
                    Descricao = $"DESPESA: {_despesa.Beneficiario}",
                    DataLancamento = _despesa.DataPagamento ?? DateTime.Now,
                    Valor = _despesa.ValorPago,
                    FormaPagamento = _despesa.FormaPagamento,
                    Observacao = $"DESP_ID_{_despesa.Id} - {_despesa.Observacao}"
                };

                _caixaDal.Inserir(mov);

                // Contrapartida para formas eletrônicas (padrão do sistema)
                string forma = _despesa.FormaPagamento.ToUpper();
                if (forma.Contains("PIX") || forma.Contains("CARTÃO") || forma.Contains("TRANSFERÊNCIA") || forma.Contains("CARTAO") || forma.Contains("TRANSFERENCIA"))
                {
                    _caixaDal.Inserir(new MovimentacaoCaixa
                    {
                        Tipo = "ENTRADA",
                        Descricao = $"CONTRAPARTIDA {forma} - Despesa ID {_despesa.Id}",
                        DataLancamento = _despesa.DataPagamento ?? DateTime.Now,
                        Valor = _despesa.ValorPago,
                        FormaPagamento = "DINHEIRO",
                        Observacao = $"DESP_ID_{_despesa.Id} - Contrapartida"
                    });
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao lançar no caixa: " + ex.Message, "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
    }
}
