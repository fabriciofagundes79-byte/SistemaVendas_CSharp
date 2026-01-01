using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Win32;
using System.Threading.Tasks;
using System.Windows.Media;

using System.Text;
using SistemaVendas;

// Aliases para evitar ambiguidades com WinForms
using MessageBox = System.Windows.MessageBox;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;
using TextBox = System.Windows.Controls.TextBox;

namespace SistemaVendas
{
    public partial class ClientesWindow : Window
    {
        private ClienteDAL _dal = new ClienteDAL();
        private UsuarioDAL _usuarioDal = new UsuarioDAL();
        private GrupoClienteDAL _grupoDal = new GrupoClienteDAL();
        private Cliente _clienteAtual = new Cliente();
        private string _cacheHistorico = "";

        public ClientesWindow()
        {
            InitializeComponent();
            CarregarGrupos();
            LimparFormulario();
            
            // Executa diagnóstico do schema ao abrir a janela
            _dal.DiagnosticarSchema();

            // Datas padrão: início e fim do mês atual
            var hoje = DateTime.Today;
            dtInicioHistorico.SelectedDate = new DateTime(hoje.Year, hoje.Month, 1);
            dtFimHistorico.SelectedDate = new DateTime(hoje.Year, hoje.Month, DateTime.DaysInMonth(hoje.Year, hoje.Month));
        }

        public ClientesWindow(Cliente cliente) : this()
        {
            if (cliente != null)
            {
                var detalhado = _dal.ObterPorId(cliente.Id);
                if (detalhado != null) PreencherFormulario(detalhado);
            }
        }

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                this.Close();
            }
        }

        private void CarregarGrupos()
        {
            cbGrupo.ItemsSource = _grupoDal.ListarTodos();
        }

        private void LimparFormulario()
        {
            _clienteAtual = new Cliente();
            txtId.Text = "";
            txtNome.Text = "";
            txtApelido.Text = "";
            cbGrupo.SelectedIndex = -1;
            txtDocumento.Text = "";
            txtRG.Text = "";
            txtTelefone.Text = "";
            txtEmail.Text = "";
            txtEndereco.Text = "";
            txtBairro.Text = "";
            txtCidade.Text = "";
            txtEstado.Text = "";
            txtCEP.Text = "";
            txtLimite.Text = "0,00";
            txtPrazo.Text = "0";
            chkUsaLimite.IsChecked = false;
            chkAtivo.IsChecked = true;
            chkBloqueado.IsChecked = false;
            txtTaxaJuros.Text = "0,00";
            chkClienteRevenda.IsChecked = false;
            txtMargemRevenda.Text = "0,00";

            lblDataCriacao.Text = "-";
            lblUsuarioCriacao.Text = "-";
            lblDataAlteracao.Text = "-";
            lblUsuarioAlteracao.Text = "-";

            lblDataPrimeiraCompra.Text = "-";
            lblValorPrimeiraCompra.Text = "R$ 0,00";
            lblDataUltimaCompra.Text = "-";
            lblValorUltimaCompra.Text = "R$ 0,00";
            lblMaiorCompra.Text = "R$ 0,00";
            
            _cacheHistorico = "";
            if (dgProdutosComprados != null)
                dgProdutosComprados.ItemsSource = null;
        }

        private void PreencherFormulario(Cliente c)
        {
            _clienteAtual = c;
            _cacheHistorico = ""; // Reseta o controle para carregar sob demanda
            txtId.Text = c.Id.ToString();
            txtNome.Text = c.Nome;
            txtApelido.Text = c.Apelido;
            cbGrupo.SelectedValue = c.GrupoId;
            txtDocumento.Text = c.Documento;
            txtRG.Text = c.RG;
            txtTelefone.Text = c.Telefone;
            txtEmail.Text = c.Email;
            txtEndereco.Text = c.Endereco;
            txtBairro.Text = c.Bairro;
            txtCidade.Text = c.Cidade;
            txtEstado.Text = c.Estado;
            txtCEP.Text = c.CEP;
            txtLimite.Text = c.LimiteCredito.ToString("N2");
            txtPrazo.Text = c.PrazoPagamento.ToString();
            chkUsaLimite.IsChecked = c.UsaLimiteCredito;
            chkAtivo.IsChecked = c.Ativo;
            chkBloqueado.IsChecked = c.Bloqueado;
            txtTaxaJuros.Text = c.TaxaJuros.ToString("N2");
            chkClienteRevenda.IsChecked = c.ClienteRevenda;
            txtMargemRevenda.Text = c.MargemRevenda.ToString("N2");

            lblDataCriacao.Text = c.DataCadastro?.ToString("dd/MM/yyyy HH:mm") ?? "-";
            lblUsuarioCriacao.Text = _usuarioDal.ObterNomePorId(c.UsuarioCadastroId);
            lblDataAlteracao.Text = c.DataAtualizacao?.ToString("dd/MM/yyyy HH:mm") ?? "-";
            lblUsuarioAlteracao.Text = _usuarioDal.ObterNomePorId(c.UsuarioAtualizacaoId);

            lblDataPrimeiraCompra.Text = c.DataPrimeiraCompra?.ToString("dd/MM/yyyy") ?? "-";
            lblValorPrimeiraCompra.Text = c.ValorPrimeiraCompra.ToString("C2");
            lblDataUltimaCompra.Text = c.DataUltimaCompra?.ToString("dd/MM/yyyy") ?? "-";
            lblValorUltimaCompra.Text = c.ValorUltimaCompra.ToString("C2");
            lblMaiorCompra.Text = c.MaiorCompra.ToString("C2");
            
            if (dgProdutosComprados != null)
                dgProdutosComprados.ItemsSource = null;

            // Se estiver na aba de histórico, carrega imediatamente
            if (tcPrincipal.SelectedItem == tiHistorico)
            {
                CarregarHistorico();
            }
        }

        private void btnNovo_Click(object sender, RoutedEventArgs e)
        {
            LimparFormulario();
        }

        private void btnPesquisar_Click(object sender, RoutedEventArgs e)
        {
            var consulta = new BuscaClienteWindow();
            if (consulta.ShowDialog() == true && consulta.ClienteSelecionado != null)
            {
                var detalhado = _dal.ObterPorId(consulta.ClienteSelecionado.Id);
                if (detalhado != null) PreencherFormulario(detalhado);
            }
        }

        private void btnSincronizar_Click(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show("Deseja sincronizar o contador de IDs com o banco de dados?\nIsso corrige erros de 'Chave Primária Duplicada'.", "Confirmar", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                _dal.SincronizarGenerator(true);
                
                // Exibir diagnóstico completo para Firebird 4
                var info = _dal.DiagnosticarSchemaCompleto();
                MessageBox.Show(info, "Diagnóstico Firebird 4");
            }
        }

        private void tcPrincipal_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (e.Source is TabControl && tcPrincipal.SelectedItem == tiHistorico)
            {
                CarregarHistorico();
            }
        }

        private async void CarregarHistorico()
        {
            if (_clienteAtual == null || _clienteAtual.Id <= 0) return;
            
            DateTime? inicio = dtInicioHistorico.SelectedDate;
            DateTime? fim = dtFimHistorico.SelectedDate;

            // Chave de cache agora inclui as datas para permitir re-filtragem
            string cacheKey = $"{_clienteAtual.Id}_{inicio?.Ticks}_{fim?.Ticks}";
            if (_cacheHistorico == cacheKey) return;

            int idParaCarregar = _clienteAtual.Id;

            try
            {
                Mouse.OverrideCursor = Cursors.Wait;

                await Task.Run(() =>
                {
                    _dal.AtualizarHistoricoCliente(idParaCarregar);
                });

                var clienteAtualizado = _dal.ObterPorId(idParaCarregar);
                var produtos = _dal.ObterProdutosComprados(idParaCarregar, inicio, fim);

                if (clienteAtualizado != null && _clienteAtual.Id == idParaCarregar)
                {
                    lblDataPrimeiraCompra.Text = clienteAtualizado.DataPrimeiraCompra?.ToString("dd/MM/yyyy") ?? "-";
                    lblValorPrimeiraCompra.Text = clienteAtualizado.ValorPrimeiraCompra.ToString("C2");
                    lblDataUltimaCompra.Text = clienteAtualizado.DataUltimaCompra?.ToString("dd/MM/yyyy") ?? "-";
                    lblValorUltimaCompra.Text = clienteAtualizado.ValorUltimaCompra.ToString("C2");
                    lblMaiorCompra.Text = clienteAtualizado.MaiorCompra.ToString("C2");
                    
                    dgProdutosComprados.ItemsSource = produtos;
                    _cacheHistorico = cacheKey;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Erro ao carregar histórico: " + ex.Message);
            }
            finally
            {
                Mouse.OverrideCursor = null;
            }
        }

        private void btnFiltrarHistorico_Click(object sender, RoutedEventArgs e)
        {
            _cacheHistorico = ""; // Força recarregamento
            CarregarHistorico();
        }

        private void txtDocumento_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (lblValidaDocumento == null) return;

            string doc = txtDocumento.Text;
            if (string.IsNullOrWhiteSpace(doc))
            {
                lblValidaDocumento.Visibility = Visibility.Collapsed;
                txtDocumento.BorderBrush = System.Windows.Media.Brushes.Gray;
                return;
            }

            bool valido = ValidacaoUtils.ValidarDocumento(doc);
            lblValidaDocumento.Visibility = valido ? Visibility.Collapsed : Visibility.Visible;
            txtDocumento.BorderBrush = valido ? System.Windows.Media.Brushes.Gray : System.Windows.Media.Brushes.Red;
        }

        private void btnSalvar_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtNome.Text))
            {
                MessageBox.Show("O nome do cliente é obrigatório!", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Validação de Documento (Apenas aviso, para permitir legados)
            if (!ValidacaoUtils.ValidarDocumento(txtDocumento.Text))
            {
                if (MessageBox.Show("O documento (CPF/CNPJ) informado parece ser inválido. Deseja salvar assim mesmo?\n\n(Isso é permitido para manter compatibilidade com dados importados, mas não é recomendado para novos cadastros.)", "Aviso de Validação", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.No)
                {
                    txtDocumento.Focus();
                    return;
                }
            }

            try
            {
                _clienteAtual.Nome = txtNome.Text;
                _clienteAtual.Apelido = txtApelido.Text;
                _clienteAtual.GrupoId = (int?)cbGrupo.SelectedValue;
                _clienteAtual.Documento = txtDocumento.Text;
                _clienteAtual.RG = txtRG.Text;
                _clienteAtual.Telefone = txtTelefone.Text;
                _clienteAtual.Email = txtEmail.Text;
                _clienteAtual.Endereco = txtEndereco.Text;
                _clienteAtual.Bairro = txtBairro.Text;
                _clienteAtual.Cidade = txtCidade.Text;
                _clienteAtual.Estado = txtEstado.Text;
                _clienteAtual.CEP = txtCEP.Text;
                _clienteAtual.LimiteCredito = decimal.Parse(txtLimite.Text.Replace("R$", "").Trim());
                _clienteAtual.PrazoPagamento = int.TryParse(txtPrazo.Text, out int prazo) ? prazo : 0;
                _clienteAtual.UsaLimiteCredito = chkUsaLimite.IsChecked ?? false;
                _clienteAtual.Ativo = chkAtivo.IsChecked ?? true;
                _clienteAtual.Bloqueado = chkBloqueado.IsChecked ?? false;
                _clienteAtual.TaxaJuros = decimal.Parse(txtTaxaJuros.Text.Replace("%", "").Trim());
                _clienteAtual.ClienteRevenda = chkClienteRevenda.IsChecked ?? false;
                _clienteAtual.MargemRevenda = decimal.Parse(txtMargemRevenda.Text.Replace("%", "").Trim());

                if (_dal.Salvar(_clienteAtual))
                {
                    MessageBox.Show("Cliente salvo com sucesso!", "Sucesso", MessageBoxButton.OK, MessageBoxImage.Information);
                    var atualizado = _dal.ObterPorId(_clienteAtual.Id);
                    if (atualizado != null) PreencherFormulario(atualizado);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao salvar cliente: " + ex.Message, "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnExcluir_Click(object sender, RoutedEventArgs e)
        {
            if (_clienteAtual.Id == 0) return;

            if (MessageBox.Show("Deseja realmente excluir este cliente?", "Confirmar", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                if (_dal.Excluir(_clienteAtual.Id))
                {
                    MessageBox.Show("Cliente excluído com sucesso!", "Sucesso", MessageBoxButton.OK, MessageBoxImage.Information);
                    LimparFormulario();
                }
            }
        }

        private async void btnImportarDbf_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog openFileDialog = new OpenFileDialog();
            openFileDialog.Filter = "Arquivos DBF (*.dbf)|*.dbf";
            if (openFileDialog.ShowDialog() == true)
            {
                if (MessageBox.Show("Isso irá APAGAR todos os clientes atuais e resetar a numeração. Deseja continuar?", "Aviso Importante", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.No)
                    return;

                try
                {
                    var service = new ImportacaoDBFService();
                    var colunas = service.ObterColunas(openFileDialog.FileName);

                    var mapeamentoWin = new MapeamentoCamposDbfWindow(colunas);
                    mapeamentoWin.Owner = this;
                    
                    if (mapeamentoWin.ShowDialog() != true)
                        return;

                    btnImportarDbf.IsEnabled = false;
                    btnImportarExcel.IsEnabled = false;
                    pbImportacao.Visibility = Visibility.Visible;
                    lblStatusImportacao.Visibility = Visibility.Visible;
                    
                    await Task.Run(() => 
                    {
                        service.ImportarClientes(openFileDialog.FileName, mapeamentoWin.Mapeamento, (progress) => 
                        {
                            Dispatcher.Invoke(() => 
                            {
                                if (progress.Total > 0)
                                {
                                    pbImportacao.Maximum = progress.Total;
                                    pbImportacao.Value = progress.Current;
                                }
                                lblStatusImportacao.Text = progress.Message;
                            });
                        });
                    });

                    MessageBox.Show("Importação concluída com sucesso!", "Sucesso", MessageBoxButton.OK, MessageBoxImage.Information);
                    LimparFormulario();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Erro durante a importação: " + ex.Message, "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
                }
                finally
                {
                    btnImportarDbf.IsEnabled = true;
                    btnImportarExcel.IsEnabled = true;
                    pbImportacao.Visibility = Visibility.Collapsed;
                    lblStatusImportacao.Visibility = Visibility.Collapsed;
                }
            }
        }

        private async void btnImportarExcel_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog openFileDialog = new OpenFileDialog();
            openFileDialog.Filter = "Arquivos Excel (*.xlsx)|*.xlsx";
            if (openFileDialog.ShowDialog() == true)
            {
                if (MessageBox.Show("Isso irá APAGAR todos os clientes atuais e resetar a numeração. Deseja continuar?", "Aviso Importante", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.No)
                    return;

                try
                {
                    var service = new ImportacaoExcelService();
                    var colunas = service.ObterColunas(openFileDialog.FileName);

                    var mapeamentoWin = new MapeamentoCamposDbfWindow(colunas);
                    mapeamentoWin.Owner = this;
                    
                    if (mapeamentoWin.ShowDialog() != true)
                        return;

                    btnImportarDbf.IsEnabled = false;
                    btnImportarExcel.IsEnabled = false;
                    pbImportacao.Visibility = Visibility.Visible;
                    lblStatusImportacao.Visibility = Visibility.Visible;
                    
                    await Task.Run(() => 
                    {
                        service.ImportarClientes(openFileDialog.FileName, mapeamentoWin.Mapeamento, (progress) => 
                        {
                            Dispatcher.Invoke(() => 
                            {
                                if (progress.Total > 0)
                                {
                                    pbImportacao.Maximum = progress.Total;
                                    pbImportacao.Value = progress.Current;
                                }
                                lblStatusImportacao.Text = progress.Message;
                            });
                        });
                    });

                    MessageBox.Show("Importação concluída com sucesso!", "Sucesso", MessageBoxButton.OK, MessageBoxImage.Information);
                    LimparFormulario();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Erro durante a importação: " + ex.Message, "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
                }
                finally
                {
                    btnImportarDbf.IsEnabled = true;
                    btnImportarExcel.IsEnabled = true;
                    pbImportacao.Visibility = Visibility.Collapsed;
                    lblStatusImportacao.Visibility = Visibility.Collapsed;
                }
            }
        }

        private void btnImprimirHistorico_Click(object sender, RoutedEventArgs e)
        {
            var produtos = dgProdutosComprados.ItemsSource as List<ProdutoHistoricoCliente>;
            if (produtos == null || !produtos.Any())
            {
                MessageBox.Show("Não há dados para imprimir.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("HISTÓRICO DE COMPRAS DO CLIENTE");
            sb.AppendLine($"CLIENTE: {txtNome.Text}");
            sb.AppendLine($"PERÍODO: {dtInicioHistorico.SelectedDate?.ToString("dd/MM/yyyy") ?? "Início"} até {dtFimHistorico.SelectedDate?.ToString("dd/MM/yyyy") ?? "Fim"}");
            sb.AppendLine(new string('-', 80));
            sb.AppendLine(string.Format("{0,-40} {1,10} {2,12} {3,15}", "PRODUTO", "QTD", "ULT.PRECO", "TOTAL GASTO"));
            sb.AppendLine(new string('-', 80));

            foreach (var item in produtos)
            {
                string nome = item.NomeProduto ?? "";
                if (nome.Length > 38) nome = nome.Substring(0, 35) + "...";

                sb.AppendLine(string.Format("{0,-40} {1,10:N2} {2,12:C2} {3,15:C2}",
                    nome,
                    item.QuantidadeTotal,
                    item.UltimoPreco,
                    item.ValorTotalGasto));
            }

            sb.AppendLine(new string('-', 80));
            sb.AppendLine($"TOTAL DE ITENS: {produtos.Count}");
            sb.AppendLine($"VALOR TOTAL GASTO NO PERÍODO: {produtos.Sum(x => x.ValorTotalGasto):C2}");

            var preview = new PrintPreviewWindow(sb.ToString());
            preview.Owner = this;
            preview.Title = "Preview do Histórico de Compras";
            preview.ShowDialog();
        }

        private void btnExportarPDFHistorico_Click(object sender, RoutedEventArgs e)
        {
            var produtos = dgProdutosComprados.ItemsSource as List<ProdutoHistoricoCliente>;
            if (produtos == null || !produtos.Any())
            {
                MessageBox.Show("Não há dados para exportar.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            ExportacaoService.ExportarParaPDF(dgProdutosComprados, $"Historico_Compras_{txtNome.Text.Replace(" ", "_")}");
        }

        private void btnExportarExcelHistorico_Click(object sender, RoutedEventArgs e)
        {
            var produtos = dgProdutosComprados.ItemsSource as List<ProdutoHistoricoCliente>;
            if (produtos == null || !produtos.Any())
            {
                MessageBox.Show("Não há dados para exportar.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            ExportacaoService.ExportarParaExcel(dgProdutosComprados, $"Historico_Compras_{txtNome.Text.Replace(" ", "_")}");
        }
    }
}