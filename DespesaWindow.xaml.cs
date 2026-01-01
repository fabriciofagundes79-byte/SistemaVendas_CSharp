using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using MessageBox = System.Windows.MessageBox;

namespace SistemaVendas
{
    public partial class DespesaWindow : Window
    {
        private DespesaDAL _dal = new DespesaDAL();

        public DespesaWindow()
        {
            InitializeComponent();
            CarregarDados();
        }

        private void CarregarDados()
        {
            string status = (cbStatus.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "TODAS";
            string pesquisa = txtPesquisa.Text;
            dgDespesas.ItemsSource = _dal.ListarTodas(status, pesquisa);
        }

        private void txtPesquisa_TextChanged(object sender, TextChangedEventArgs e)
        {
            CarregarDados();
        }

        private void btnFiltrar_Click(object sender, RoutedEventArgs e)
        {
            CarregarDados();
        }

        private void btnDashboard_Click(object sender, RoutedEventArgs e)
        {
            DashboardDespesasWindow dashboard = new DashboardDespesasWindow();
            dashboard.ShowDialog();
        }

        private void btnImprimir_Click(object sender, RoutedEventArgs e)
        {
            var dados = dgDespesas.ItemsSource as List<Despesa>;
            if (dados == null || !dados.Any())
            {
                MessageBox.Show("Não há dados para visualizar.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("RELATÓRIO DE DESPESAS");
            sb.AppendLine($"Filtro Status: {(cbStatus.SelectedItem as ComboBoxItem)?.Content}");
            if (!string.IsNullOrEmpty(txtPesquisa.Text)) sb.AppendLine($"Pesquisa: {txtPesquisa.Text}");
            sb.AppendLine($"Emissão: {DateTime.Now:dd/MM/yyyy HH:mm}");
            sb.AppendLine(new string('-', 120));
            sb.AppendLine(string.Format("{0,-5} | {1,-15} | {2,-30} | {3,-12} | {4,12} | {5,-10}", "ID", "Tipo", "Beneficiário", "Vencimento", "Valor", "Status"));
            sb.AppendLine(new string('-', 120));

            foreach (var item in dados)
            {
                sb.AppendLine(string.Format("{0,-5} | {1,-15} | {2,-30} | {3,-12:dd/MM/yyyy} | {4,12:C2} | {5,-10}",
                    item.Id,
                    item.NomeTipo.Length > 15 ? item.NomeTipo.Substring(0, 12) + "..." : item.NomeTipo,
                    item.Beneficiario.Length > 30 ? item.Beneficiario.Substring(0, 27) + "..." : item.Beneficiario,
                    item.DataVencimento,
                    item.Valor,
                    item.Status));
            }

            sb.AppendLine(new string('-', 120));
            sb.AppendLine($"Total de Registros: {dados.Count}");
            sb.AppendLine($"Soma Total: {dados.Sum(x => x.Valor):C2}");

            var preview = new PrintPreviewWindow(sb.ToString());
            preview.Owner = this;
            preview.ShowDialog();
        }

        private void btnExportarPDF_Click(object sender, RoutedEventArgs e)
        {
            var dados = dgDespesas.ItemsSource as List<Despesa>;
            if (dados == null || !dados.Any()) return;

            ExportacaoService.ExportarParaPDF(
                "Relatório de Despesas",
                new List<string> { "ID", "Tipo", "Beneficiário", "Vencimento", "Valor", "Status", "Pagamento" },
                dados,
                item => new List<string> {
                    item.Id.ToString(),
                    item.NomeTipo,
                    item.Beneficiario,
                    item.DataVencimento.ToString("dd/MM/yyyy"),
                    item.Valor.ToString("C2"),
                    item.Status,
                    item.DataPagamento?.ToString("dd/MM/yyyy") ?? "-"
                }
            );
        }

        private void btnExportarExcel_Click(object sender, RoutedEventArgs e)
        {
            var dados = dgDespesas.ItemsSource as List<Despesa>;
            if (dados == null || !dados.Any()) return;

            ExportacaoService.ExportarParaExcel(
                "Relatório de Despesas",
                new List<string> { "ID", "Tipo", "Beneficiário", "Vencimento", "Valor", "Status", "Pagamento", "Observação" },
                dados,
                item => new List<object> {
                    item.Id,
                    item.NomeTipo,
                    item.Beneficiario,
                    item.DataVencimento,
                    item.Valor,
                    item.Status,
                    item.DataPagamento?.ToString("dd/MM/yyyy") ?? "-",
                    item.Observacao ?? ""
                }
            );
        }

        private void btnNovo_Click(object sender, RoutedEventArgs e)
        {
            var win = new LancarDespesaWindow();
            if (win.ShowDialog() == true)
            {
                CarregarDados();
            }
        }

        private void btnAlterar_Click(object sender, RoutedEventArgs e)
        {
            if (dgDespesas.SelectedItem is Despesa selecionada)
            {
                var win = new LancarDespesaWindow(selecionada);
                if (win.ShowDialog() == true)
                {
                    CarregarDados();
                }
            }
            else
            {
                MessageBox.Show("Selecione uma despesa para alterar.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void btnExcluir_Click(object sender, RoutedEventArgs e)
        {
            if (dgDespesas.SelectedItem is Despesa selecionada)
            {
                if (MessageBox.Show($"Deseja realmente EXCLUIR permanentemente a despesa '{selecionada.Beneficiario}'?\nEsta ação também removerá os lançamentos vinculados no CAIXA.", 
                    "Confirmar Exclusão", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
                {
                    try
                    {
                        if (_dal.Excluir(selecionada.Id))
                        {
                            // Registrar Auditoria
                            AuditoriaService.Registrar("EXCLUSAO", "DESPESAS", selecionada.Id.ToString(), 
                                $"Despesa de {selecionada.Beneficiario} no valor de {selecionada.Valor:C2} excluída.");

                            // Remove do caixa também (usando padrões novos e antigos para garantir limpeza total)
                            CaixaDAL caixaDal = new CaixaDAL();
                            caixaDal.ExcluirPorObservacao($"DESP_ID_{selecionada.Id}");
                            caixaDal.ExcluirPorObservacao($"Ref. Despesa ID {selecionada.Id}");
                            
                            MessageBox.Show("Despesa e lançamentos de caixa excluídos com sucesso!", "Sucesso", MessageBoxButton.OK, MessageBoxImage.Information);
                            CarregarDados();
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Erro ao excluir despesa: " + ex.Message, "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
            else
            {
                MessageBox.Show("Selecione uma despesa para excluir.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void btnCancelar_Click(object sender, RoutedEventArgs e)
        {
            if (dgDespesas.SelectedItem is Despesa selecionada)
            {
                if (selecionada.Status == "CANCELADO")
                {
                    MessageBox.Show("Esta despesa já está cancelada.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (MessageBox.Show("Deseja realmente cancelar esta despesa?", "Confirmar", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                {
                    selecionada.Status = "CANCELADO";
                    if (_dal.Salvar(selecionada))
                    {
                        CarregarDados();
                    }
                }
            }
            else
            {
                MessageBox.Show("Selecione uma despesa para cancelar.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void btnFechar_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
