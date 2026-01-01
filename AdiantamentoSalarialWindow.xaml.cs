using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using MessageBox = System.Windows.MessageBox;

namespace SistemaVendas
{
    public partial class AdiantamentoSalarialWindow : Window
    {
        private AdiantamentoDAL _dal = new AdiantamentoDAL();
        private AdiantamentoSalarial _adiantamentoAtual = new AdiantamentoSalarial();
        private Funcionario _funcionarioSelecionado;

        public AdiantamentoSalarialWindow()
        {
            InitializeComponent();
            dtSolicitacao.SelectedDate = DateTime.Now;
            CarregarDados();
        }

        private void CarregarDados()
        {
            string status = null;
            if (cbFiltroStatus.SelectedItem is ComboBoxItem item && item.Content.ToString() != "TODOS")
            {
                status = item.Content.ToString();
            }

            dgAdiantamentos.ItemsSource = _dal.ListarTodos(status);
        }

        private void btnImprimir_Click(object sender, RoutedEventArgs e)
        {
            var dados = dgAdiantamentos.ItemsSource as List<AdiantamentoSalarial>;
            if (dados == null || !dados.Any())
            {
                MessageBox.Show("Não há dados para visualizar.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("RELATÓRIO DE ADIANTAMENTOS SALARIAIS (VALES)");
            sb.AppendLine($"Status: {(cbFiltroStatus.SelectedItem as ComboBoxItem)?.Content}");
            sb.AppendLine($"Emissão: {DateTime.Now:dd/MM/yyyy HH:mm}");
            sb.AppendLine(new string('-', 100));
            sb.AppendLine(string.Format("{0,-12} | {1,-40} | {2,12} | {3,-12}", "Data", "Funcionário", "Valor", "Status"));
            sb.AppendLine(new string('-', 100));

            foreach (var item in dados)
            {
                sb.AppendLine(string.Format("{0,-12:dd/MM/yyyy} | {1,-40} | {2,12:C2} | {3,-12}",
                    item.DataSolicitacao,
                    item.NomeFuncionario.Length > 40 ? item.NomeFuncionario.Substring(0, 37) + "..." : item.NomeFuncionario,
                    item.Valor,
                    item.Status));
            }

            sb.AppendLine(new string('-', 100));
            sb.AppendLine($"Total de Registros: {dados.Count}");
            sb.AppendLine($"Soma Total: {dados.Sum(x => x.Valor):C2}");

            var preview = new PrintPreviewWindow(sb.ToString());
            preview.Owner = this;
            preview.ShowDialog();
        }

        private void btnExportarPDF_Click(object sender, RoutedEventArgs e)
        {
            var dados = dgAdiantamentos.ItemsSource as List<AdiantamentoSalarial>;
            if (dados == null || !dados.Any()) return;

            ExportacaoService.ExportarParaPDF(
                "Relatório de Adiantamentos Salariais",
                new List<string> { "Data", "Funcionário", "Valor", "Status", "Observações" },
                dados,
                item => new List<string> {
                    item.DataSolicitacao.ToString("dd/MM/yyyy"),
                    item.NomeFuncionario,
                    item.Valor.ToString("C2"),
                    item.Status,
                    item.Observacoes ?? ""
                }
            );
        }

        private void btnExportarExcel_Click(object sender, RoutedEventArgs e)
        {
            var dados = dgAdiantamentos.ItemsSource as List<AdiantamentoSalarial>;
            if (dados == null || !dados.Any()) return;

            ExportacaoService.ExportarParaExcel(
                "Relatório de Adiantamentos Salariais",
                new List<string> { "Data", "Funcionário", "Valor", "Status", "Observações" },
                dados,
                item => new List<object> {
                    item.DataSolicitacao,
                    item.NomeFuncionario,
                    item.Valor,
                    item.Status,
                    item.Observacoes ?? ""
                }
            );
        }

        private void btnFechar_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void btnBuscarFuncionario_Click(object sender, RoutedEventArgs e)
        {
            var busca = new BuscaFuncionarioWindow();
            if (busca.ShowDialog() == true && busca.FuncionarioSelecionado != null)
            {
                _funcionarioSelecionado = busca.FuncionarioSelecionado;
                txtNomeFuncionario.Text = _funcionarioSelecionado.Nome;
                _adiantamentoAtual.FuncionarioId = _funcionarioSelecionado.Id;
            }
        }

        private void btnSalvar_Click(object sender, RoutedEventArgs e)
        {
            if (_funcionarioSelecionado == null)
            {
                MessageBox.Show("Selecione um funcionário.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!decimal.TryParse(txtValor.Text.Replace("R$", "").Trim(), out decimal valor) || valor <= 0)
            {
                MessageBox.Show("Informe um valor válido maior que zero.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            _adiantamentoAtual.Valor = valor;
            _adiantamentoAtual.DataSolicitacao = dtSolicitacao.SelectedDate ?? DateTime.Now;
            _adiantamentoAtual.Observacoes = txtObservacoes.Text;
            _adiantamentoAtual.UsuarioId = Sessao.UsuarioId;
            _adiantamentoAtual.Status = "PENDENTE";

            if (_dal.Salvar(_adiantamentoAtual))
            {
                MessageBox.Show("Adiantamento registrado com sucesso!", "Sucesso", MessageBoxButton.OK, MessageBoxImage.Information);
                LimparFormulario();
                CarregarDados();
            }
        }

        private void btnLimpar_Click(object sender, RoutedEventArgs e)
        {
            LimparFormulario();
        }

        private void LimparFormulario()
        {
            _adiantamentoAtual = new AdiantamentoSalarial();
            _funcionarioSelecionado = null;
            txtNomeFuncionario.Text = "";
            txtValor.Text = "0,00";
            dtSolicitacao.SelectedDate = DateTime.Now;
            txtObservacoes.Text = "";
        }

        private void cbFiltroStatus_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (IsLoaded) CarregarDados();
        }

        private void btnExcluir_Click(object sender, RoutedEventArgs e)
        {
            if (dgAdiantamentos.SelectedItem is AdiantamentoSalarial selecionado)
            {
                if (selecionado.Status == "PAGO")
                {
                    MessageBox.Show("Não é possível excluir um adiantamento que já foi pago.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (MessageBox.Show("Deseja realmente excluir este adiantamento?", "Confirmar", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                {
                    if (_dal.Excluir(selecionado.Id))
                    {
                        CarregarDados();
                    }
                }
            }
            else
            {
                MessageBox.Show("Selecione um adiantamento na lista.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void btnBaixar_Click(object sender, RoutedEventArgs e)
        {
            if (dgAdiantamentos.SelectedItem is AdiantamentoSalarial selecionado)
            {
                if (selecionado.Status != "PENDENTE")
                {
                    MessageBox.Show("Apenas adiantamentos PENDENTES podem ser baixados.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var baixa = new BaixaAdiantamentoWindow(selecionado);
                if (baixa.ShowDialog() == true)
                {
                    CarregarDados();
                }
            }
            else
            {
                MessageBox.Show("Selecione um adiantamento na lista.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
    }
}
