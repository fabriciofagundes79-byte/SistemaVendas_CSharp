using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Text;
using System.IO;
using Microsoft.Win32;

// Aliases para evitar ambiguidades com WinForms
using MessageBox = System.Windows.MessageBox;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;
using TextBox = System.Windows.Controls.TextBox;
using Button = System.Windows.Controls.Button;
using TabControl = System.Windows.Controls.TabControl;
using OpenFileDialog = Microsoft.Win32.OpenFileDialog;

namespace SistemaVendas
{
    public partial class EntradaNotasWindow : Window
    {
        private FornecedorDAL _fornecedorDal = new FornecedorDAL();
        private ProdutoDAL _produtoDal = new ProdutoDAL();
        private EntradaNotaDAL _notaDal = new EntradaNotaDAL();
        private ContasPagarDAL _contasPagarDal = new ContasPagarDAL();
        private ImportacaoXMLService _xmlService;
        
        private ObservableCollection<ItemEntradaNota> _itensNota = new ObservableCollection<ItemEntradaNota>();
        private ObservableCollection<ItemEntradaNota> _itensXml = new ObservableCollection<ItemEntradaNota>();
        private List<ContasPagar> _parcelasXml = new List<ContasPagar>();
        private EntradaNota? _notaXml;
        private Produto? _produtoSelecionado;
        private int? _idNotaEdicao;

        public EntradaNotasWindow()
        {
            InitializeComponent();
            _xmlService = new ImportacaoXMLService();
            CarregarFornecedores();
            LimparCampos();
            dgItens.ItemsSource = _itensNota;
            dgItensXml.ItemsSource = _itensXml;
            CarregarHistorico();
            dpPrimeiroVencimentoXml.SelectedDate = DateTime.Now.AddMonths(1);
        }

        private void CarregarFornecedores()
        {
            var fornecedores = _fornecedorDal.ListarTodos();
            cbFornecedor.ItemsSource = fornecedores;
            cbFornecedorHistorico.ItemsSource = fornecedores;
        }

        private void btnBuscarFornecedor_Click(object sender, RoutedEventArgs e)
        {
            var busca = new BuscaFornecedorWindow();
            if (busca.ShowDialog() == true && busca.FornecedorSelecionado != null)
            {
                cbFornecedor.SelectedValue = busca.FornecedorSelecionado.Id;
            }
        }

        private void btnBuscarFornecedorHistorico_Click(object sender, RoutedEventArgs e)
        {
            var busca = new BuscaFornecedorWindow();
            if (busca.ShowDialog() == true && busca.FornecedorSelecionado != null)
            {
                cbFornecedorHistorico.SelectedValue = busca.FornecedorSelecionado.Id;
            }
        }

        private void btnFiltrarHistorico_Click(object sender, RoutedEventArgs e)
        {
            CarregarHistorico();
        }

        private void btnLimparFiltroHistorico_Click(object sender, RoutedEventArgs e)
        {
            txtBuscaHistorico.Text = "";
            cbFornecedorHistorico.SelectedIndex = -1;
            CarregarHistorico();
        }

        private void btnImprimir_Click(object sender, RoutedEventArgs e)
        {
            var dados = dgHistorico.ItemsSource as List<EntradaNota>;
            if (dados == null || !dados.Any())
            {
                MessageBox.Show("Não há dados para imprimir.", "Aviso");
                return;
            }

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("HISTÓRICO DE ENTRADA DE NOTAS");
            sb.AppendLine($"Data: {DateTime.Now:dd/MM/yyyy HH:mm}");
            sb.AppendLine(new string('-', 80));
            sb.AppendLine(string.Format("{0,-12} {1,-30} {2,-10} {3,12} {4,10}", "DATA", "FORNECEDOR", "NÚMERO", "VALOR TOTAL", "STATUS"));
            sb.AppendLine(new string('-', 80));

            foreach (var item in dados)
            {
                string fornecedor = item.NomeFornecedor ?? "";
                if (fornecedor.Length > 27) fornecedor = fornecedor.Substring(0, 27) + "...";

                sb.AppendLine(string.Format("{0,-12} {1,-30} {2,-10} {3,12:C2} {4,10}",
                    item.DataEntrada.ToString("dd/MM/yyyy"),
                    fornecedor,
                    item.Numero ?? "",
                    item.ValorTotal,
                    item.Status ?? ""));
            }

            sb.AppendLine(new string('-', 80));
            sb.AppendLine($"Total de notas: {dados.Count}");
            sb.AppendLine($"Valor Total: {dados.Sum(x => x.ValorTotal):C2}");

            var preview = new PrintPreviewWindow(sb.ToString());
            preview.Owner = this;
            preview.Title = "Impressão de Histórico de Entradas";
            preview.ShowDialog();
        }

        private void btnExportarPDF_Click(object sender, RoutedEventArgs e)
        {
            if (dgHistorico.ItemsSource == null) return;
            ExportacaoService.ExportarParaPDF(dgHistorico, "Histórico de Entrada de Notas");
        }

        private void btnExportarExcel_Click(object sender, RoutedEventArgs e)
        {
            if (dgHistorico.ItemsSource == null) return;
            ExportacaoService.ExportarParaExcel(dgHistorico, "Histórico de Entrada de Notas");
        }

        private void txtBuscaHistorico_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                CarregarHistorico();
            }
        }

        private void LimparCampos()
        {
            _idNotaEdicao = null;
            btnGravar.Content = "💾 GRAVAR NOTA FISCAL";
            
            cbFornecedor.SelectedIndex = -1;
            txtNumero.Text = "";
            txtSerie.Text = "1";
            dpEmissao.SelectedDate = DateTime.Now;
            txtFrete.Text = "0,00";
            txtOutrasDespesas.Text = "0,00";
            txtDesconto.Text = "0,00";
            
            _itensNota.Clear();
            LimparCamposItem();
            
            cbFormaPagamento.SelectedIndex = 0;
            txtParcelas.Text = "1";
            dpPrimeiroVencimento.SelectedDate = DateTime.Now.AddMonths(1);
            
            cbTipoNota.SelectedIndex = 0;
            
            chkGerarContasPagar.IsChecked = true;
            chkAtualizarCusto.IsChecked = true;
            
            lblTotalNota.Text = "TOTAL NOTA: R$ 0,00";
        }

        private void LimparCamposItem()
        {
            txtBuscaProduto.Text = "";
            txtQtd.Text = "1,00";
            txtValorUnit.Text = "0,00";
            txtMargemItem.Text = "0,00";
            txtPrecoVendaItem.Text = "0,00";
            _produtoSelecionado = null;
        }

        private void CarregarHistorico()
        {
            int? idFornecedor = null;
            if (cbFornecedorHistorico.SelectedValue != null)
                idFornecedor = (int)cbFornecedorHistorico.SelectedValue;

            dgHistorico.ItemsSource = _notaDal.ListarTodas(idFornecedor, txtBuscaHistorico.Text.Trim());
        }

        private void txtBuscaProduto_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                string termo = txtBuscaProduto.Text.Trim();
                if (string.IsNullOrEmpty(termo)) return;

                var produtos = _produtoDal.Buscar(termo);
                if (produtos.Count == 1)
                {
                    SelecionarProduto(produtos[0]);
                }
                else if (produtos.Count > 1)
                {
                    // Aqui poderia abrir uma tela de busca, mas por enquanto vamos pegar o primeiro ou pedir mais detalhes
                    SelecionarProduto(produtos[0]);
                }
                else
                {
                    MessageBox.Show("Produto não encontrado!", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
        }

        private void SelecionarProduto(Produto p)
        {
            _produtoSelecionado = p;
            txtBuscaProduto.Text = p.Nome;
            txtValorUnit.Text = p.ValorCusto.ToString("N2");
            txtMargemItem.Text = p.MargemLucro.ToString("N2");
            txtPrecoVendaItem.Text = p.PrecoVenda.ToString("N2");
            txtQtd.Focus();
        }

        private void btnAdicionarItem_Click(object sender, RoutedEventArgs e)
        {
            if (_produtoSelecionado == null && string.IsNullOrEmpty(txtBuscaProduto.Text))
            {
                MessageBox.Show("Selecione um produto!", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Verificar se o produto já foi adicionado
            if (_produtoSelecionado != null && _itensNota.Any(i => i.IdProduto == _produtoSelecionado.Id))
            {
                MessageBox.Show("Este produto já foi adicionado à nota!", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Se não tem produto selecionado, tenta sugerir um similar antes de permitir adicionar como "novo"
            if (_produtoSelecionado == null)
            {
                var similares = _produtoDal.BuscarPorSimilaridade(txtBuscaProduto.Text.Trim());
                if (similares.Count == 1)
                {
                    var result = MessageBox.Show($"Encontramos um produto similar: '{similares[0].Nome}'.\n\nDeseja vincular a este produto ao invés de criar um novo?", "Produto Similar Encontrado", MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
                    
                    if (result == MessageBoxResult.Yes)
                    {
                        SelecionarProduto(similares[0]);
                        return;
                    }
                    else if (result == MessageBoxResult.Cancel)
                    {
                        return;
                    }
                }
                else if (similares.Count > 1)
                {
                    var result = MessageBox.Show($"Encontramos {similares.Count} produtos similares.\n\nDeseja abrir a busca para selecionar um produto existente?", "Múltiplos Produtos Similares", MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
                    
                    if (result == MessageBoxResult.Yes)
                    {
                        var winBusca = new BuscaProdutoWindow(true, txtBuscaProduto.Text.Trim());
                        if (winBusca.ShowDialog() == true && winBusca.ProdutoSelecionado != null)
                        {
                            SelecionarProduto(winBusca.ProdutoSelecionado);
                            return;
                        }
                    }
                    else if (result == MessageBoxResult.Cancel)
                    {
                        return;
                    }
                }
            }

            try
            {
                decimal qtd = 1;
                string txtQ = txtQtd.Text.Replace(",", ".");
                if (!decimal.TryParse(txtQ, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out qtd)) qtd = 1;

                decimal vlrUnit = 0;
                string txtV = txtValorUnit.Text.Replace("R$", "").Trim().Replace(",", ".");
                decimal.TryParse(txtV, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out vlrUnit);

                decimal margem = 0;
                string txtM = txtMargemItem.Text.Replace(",", ".");
                decimal.TryParse(txtM, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out margem);

                decimal precoVenda = 0;
                string txtP = txtPrecoVendaItem.Text.Replace("R$", "").Trim().Replace(",", ".");
                decimal.TryParse(txtP, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out precoVenda);

                var item = new ItemEntradaNota
                {
                    IdProduto = _produtoSelecionado?.Id,
                    CodigoProduto = _produtoSelecionado?.Codigo ?? "",
                    Descricao = _produtoSelecionado?.Nome ?? txtBuscaProduto.Text,
                    Quantidade = qtd,
                    ValorUnitario = vlrUnit,
                    ValorTotal = qtd * vlrUnit,
                    CustoFinal = vlrUnit, // Inicialmente igual, será recalculado no rateio
                    MargemLucro = margem,
                    MargemCadastro = _produtoSelecionado?.MargemLucro ?? 0,
                    PrecoVenda = precoVenda
                };

                _itensNota.Add(item);
                CalcularTotaisERateio();
                LimparCamposItem();
                txtBuscaProduto.Focus();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao adicionar item: " + ex.Message, "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnRemoverItem_Click(object sender, RoutedEventArgs e)
        {
            var item = (sender as Button)?.DataContext as ItemEntradaNota;
            if (item != null)
            {
                _itensNota.Remove(item);
                CalcularTotaisERateio();
            }
        }

        private void CalcularTotaisERateio()
        {
            decimal totalProdutos = _itensNota.Sum(i => i.ValorTotal);
            
            decimal frete = 0;
            decimal outras = 0;
            decimal desconto = 0;
            
            string txtF = txtFrete.Text.Replace(",", ".");
            decimal.TryParse(txtF, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out frete);
            
            string txtO = txtOutrasDespesas.Text.Replace(",", ".");
            decimal.TryParse(txtO, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out outras);
            
            string txtD = txtDesconto.Text.Replace(",", ".");
            decimal.TryParse(txtD, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out desconto);

            decimal totalNota = totalProdutos + frete + outras - desconto;
            lblTotalNota.Text = $"TOTAL NOTA: {totalNota:C2}";

            // Rateio de custos adicionais nos itens
            if (totalProdutos > 0)
            {
                foreach (var item in _itensNota)
                {
                    decimal percentual = item.ValorTotal / totalProdutos;
                    item.ValorFreteRateado = frete * percentual;
                    item.ValorOutrasDespesas = outras * percentual;
                    item.ValorDesconto = desconto * percentual;
                    
                    item.CustoFinal = (item.ValorTotal + item.ValorFreteRateado + item.ValorOutrasDespesas - item.ValorDesconto) / item.Quantidade;
                    
                    // Recalcular preço de venda se houver margem
                    if (item.MargemLucro > 0)
                    {
                        item.PrecoVenda = item.CustoFinal * (1 + (item.MargemLucro / 100));
                    }
                }
            }
            dgItens.Items.Refresh();
        }

        private List<ContasPagar> CriarListaParcelas(int idFornecedor, decimal totalNota, int numParcelas, DateTime dataPrimeiroVenc, string formaPagamento, string numeroNota, string serieNota, bool isXml = false)
        {
            var parcelas = new List<ContasPagar>();
            decimal valorParcela = Math.Round(totalNota / numParcelas, 2);
            decimal totalAcumulado = 0;

            for (int i = 1; i <= numParcelas; i++)
            {
                decimal valorFinalParcela = valorParcela;
                if (i == numParcelas)
                {
                    valorFinalParcela = totalNota - totalAcumulado;
                }
                totalAcumulado += valorFinalParcela;

                var cp = new ContasPagar
                {
                    IdFornecedor = idFornecedor,
                    DataLancamento = DateTime.Now,
                    DataVencimento = dataPrimeiroVenc.AddMonths(i - 1),
                    ValorOriginal = valorFinalParcela,
                    Status = "PENDENTE",
                    FormaPagamento = formaPagamento,
                    Observacao = $"NF {numeroNota}/{serieNota} {(isXml ? "(XML) " : "")}- Parcela {i}/{numParcelas}",
                    UsuarioId = Sessao.UsuarioId
                };
                parcelas.Add(cp);
            }
            return parcelas;
        }

        private void btnGravar_Click(object sender, RoutedEventArgs e)
        {
            if (cbFornecedor.SelectedValue == null)
            {
                MessageBox.Show("Selecione um fornecedor!", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (string.IsNullOrEmpty(txtNumero.Text))
            {
                MessageBox.Show("Informe o número da nota!", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (_itensNota.Count == 0)
            {
                MessageBox.Show("Adicione itens à nota!", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Verificar se todos os itens possuem produto vinculado
            if (_itensNota.Any(i => i.IdProduto == null))
            {
                MessageBox.Show("Existem itens sem produto vinculado! Selecione um produto da lista para cada item para que o estoque seja atualizado.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                string txtF = txtFrete.Text.Replace(",", ".");
                decimal.TryParse(txtF, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out decimal frete);
                
                string txtO = txtOutrasDespesas.Text.Replace(",", ".");
                decimal.TryParse(txtO, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out decimal outras);
                
                string txtD = txtDesconto.Text.Replace(",", ".");
                decimal.TryParse(txtD, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out decimal desconto);

                var nota = new EntradaNota
                {
                    Id = _idNotaEdicao ?? 0,
                    IdFornecedor = (int)cbFornecedor.SelectedValue,
                    Numero = txtNumero.Text,
                    Serie = txtSerie.Text,
                    DataEmissao = dpEmissao.SelectedDate ?? DateTime.Now,
                    DataEntrada = DateTime.Now,
                    ValorFrete = frete,
                    OutrasDespesas = outras,
                    ValorDesconto = desconto,
                    ValorProdutos = _itensNota.Sum(i => i.ValorTotal),
                    UsuarioId = Sessao.UsuarioId,
                    Status = "LANCADA",
                    GerarContasPagar = chkGerarContasPagar.IsChecked ?? true,
                    AtualizarCusto = chkAtualizarCusto.IsChecked ?? true,
                    TipoNota = (cbTipoNota.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "COMPRA"
                };
                nota.ValorTotal = nota.ValorProdutos + nota.ValorFrete + nota.OutrasDespesas - nota.ValorDesconto;
                
                if (!_idNotaEdicao.HasValue)
                {
                    nota.ChaveAcesso = $"MANUAL_{nota.Numero}_{nota.Serie}_{DateTime.Now:yyyyMMddHHmmss}";
                }

                // Preparar parcelas iniciais
                int numParcelas = 1;
                int.TryParse(txtParcelas.Text, out numParcelas);
                if (numParcelas <= 0) numParcelas = 1;
                DateTime dataVenc = dpPrimeiroVencimento.SelectedDate ?? DateTime.Now.AddMonths(1);
                string formaPagto = (cbFormaPagamento.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "BOLETO";
                
                var parcelas = CriarListaParcelas(nota.IdFornecedor, nota.ValorTotal, numParcelas, dataVenc, formaPagto, nota.Numero, nota.Serie);

                // Abrir tela de gerenciamento de parcelas
                if (nota.GerarContasPagar)
                {
                    var winParcelas = new GerenciarParcelasWindow(parcelas, nota.ValorTotal);
                    winParcelas.Owner = this;
                    if (winParcelas.ShowDialog() == true)
                    {
                        parcelas = winParcelas.Parcelas.ToList();
                    }
                    else
                    {
                        return; // Usuário cancelou
                    }
                }

                if (_idNotaEdicao.HasValue)
                {
                    _notaDal.AtualizarNotaCompleta(nota, _itensNota.ToList(), parcelas);
                }
                else
                {
                    _notaDal.InserirNotaCompleta(nota, _itensNota.ToList(), parcelas);
                }

                MessageBox.Show("Nota Fiscal de Entrada gravada com sucesso!\nEstoque atualizado e Contas a Pagar geradas.", "Sucesso", MessageBoxButton.OK, MessageBoxImage.Information);
                LimparCampos();
                CarregarHistorico();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao gravar nota fiscal: " + ex.Message, "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnEditarNota_Click(object sender, RoutedEventArgs e)
        {
            var nota = dgHistorico.SelectedItem as EntradaNota;
            if (nota != null)
            {
                EditarNota(nota);
            }
        }

        private void btnExcluirNota_Click(object sender, RoutedEventArgs e)
        {
            var nota = dgHistorico.SelectedItem as EntradaNota;
            if (nota != null)
            {
                if (MessageBox.Show($"Deseja realmente excluir a nota {nota.Numero}/{nota.Serie}?\nIsso estornará o estoque e excluirá o contas a pagar!", "Confirmação", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
                {
                    try
                    {
                        _notaDal.ExcluirNota(nota.Id);
                        MessageBox.Show("Nota excluída com sucesso!", "Sucesso", MessageBoxButton.OK, MessageBoxImage.Information);
                        CarregarHistorico();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Erro ao excluir nota: " + ex.Message, "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
        }

        private void dgHistorico_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            var nota = dgHistorico.SelectedItem as EntradaNota;
            if (nota != null)
            {
                EditarNota(nota);
            }
        }

        private void EditarNota(EntradaNota nota)
        {
            LimparCampos();
            _idNotaEdicao = nota.Id;
            btnGravar.Content = "💾 ATUALIZAR NOTA FISCAL";

            cbFornecedor.SelectedValue = nota.IdFornecedor;
            txtNumero.Text = nota.Numero;
            txtSerie.Text = nota.Serie;
            dpEmissao.SelectedDate = nota.DataEmissao;
            txtFrete.Text = nota.ValorFrete.ToString("N2");
            txtOutrasDespesas.Text = nota.OutrasDespesas.ToString("N2");
            txtDesconto.Text = nota.ValorDesconto.ToString("N2");
            
            chkGerarContasPagar.IsChecked = nota.GerarContasPagar;
            chkAtualizarCusto.IsChecked = nota.AtualizarCusto;

            // Carregar itens
            _itensNota.Clear();
            var itens = _notaDal.ListarItens(nota.Id);
            foreach (var item in itens)
            {
                _itensNota.Add(item);
            }
            CalcularTotaisERateio();

            // Carregar informações de parcelamento
            var parcelas = _contasPagarDal.ListarPorNota(nota.Id);
            if (parcelas.Count > 0)
            {
                txtParcelas.Text = parcelas.Count.ToString();
                dpPrimeiroVencimento.SelectedDate = parcelas.Min(p => p.DataVencimento);
                
                // Tentar selecionar a forma de pagamento correta no ComboBox
                string forma = parcelas[0].FormaPagamento;
                foreach (ComboBoxItem item in cbFormaPagamento.Items)
                {
                    if (item.Content.ToString() == forma)
                    {
                        cbFormaPagamento.SelectedItem = item;
                        break;
                    }
                }
            }

            // Mudar para a aba de entrada manual
            var tabControl = FindParent<TabControl>(dgHistorico);
            if (tabControl != null) tabControl.SelectedIndex = 0;

            CalcularTotaisERateio();
        }

        private T? FindParent<T>(DependencyObject child) where T : DependencyObject
        {
            DependencyObject parentObject = System.Windows.Media.VisualTreeHelper.GetParent(child);
            if (parentObject == null) return null;
            T? parent = parentObject as T;
            if (parent != null) return parent;
            else return FindParent<T>(parentObject);
        }

        private void GerarContasPagar(int idNota, int idFornecedor, decimal totalNota, int numParcelas, DateTime dataPrimeiroVenc, string formaPagamento, string numeroNota, string serieNota, bool isXml = false)
        {
            decimal valorParcela = Math.Round(totalNota / numParcelas, 2);
            decimal totalAcumulado = 0;

            for (int i = 1; i <= numParcelas; i++)
            {
                decimal valorFinalParcela = valorParcela;
                if (i == numParcelas)
                {
                    valorFinalParcela = totalNota - totalAcumulado;
                }
                totalAcumulado += valorFinalParcela;

                var cp = new ContasPagar
                {
                    IdNotaFornecedor = idNota,
                    IdFornecedor = idFornecedor,
                    DataLancamento = DateTime.Now,
                    DataVencimento = dataPrimeiroVenc.AddMonths(i - 1),
                    ValorOriginal = valorFinalParcela,
                    Status = "PENDENTE",
                    FormaPagamento = formaPagamento,
                    Observacao = $"NF {numeroNota}/{serieNota} {(isXml ? "(XML) " : "")}- Parcela {i}/{numParcelas}",
                    UsuarioId = Sessao.UsuarioId
                };

                _contasPagarDal.Inserir(cp);
            }
        }

        #region Importação XML

        private void btnSelecionarXml_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog openFileDialog = new OpenFileDialog();
            openFileDialog.Filter = "Arquivos XML (*.xml)|*.xml|Todos os arquivos (*.*)|*.*";
            if (openFileDialog.ShowDialog() == true)
            {
                try
                {
                    txtCaminhoXml.Text = openFileDialog.FileName;
                    decimal margemPadrao = 0;
                    decimal.TryParse(txtMargemPadraoXml.Text.Replace(".", ","), out margemPadrao);
                    
                    var resultado = _xmlService.LerXml(openFileDialog.FileName, margemPadrao);
                    
                    _notaXml = resultado.nota;
                    _itensXml.Clear();
                    foreach (var item in resultado.itens)
                    {
                        _itensXml.Add(item);
                    }
                    _parcelasXml = resultado.parcelas;

                    // Verificar se a nota já foi importada
                    var notaExistente = _notaDal.ObterPorChaveAcesso(_notaXml.ChaveAcesso);
                    if (notaExistente != null)
                    {
                        MessageBox.Show($"Esta nota já foi importada anteriormente!\nNúmero: {notaExistente.Numero} Série: {notaExistente.Serie}", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                        btnProcessarXml.Visibility = Visibility.Collapsed;
                    }
                    else
                    {
                        btnProcessarXml.Visibility = Visibility.Visible;
                    }

                    // Preencher Resumo
                    lblXmlFornecedor.Text = _notaXml.NomeFornecedor;
                    lblXmlNumero.Text = _notaXml.Numero;
                    lblXmlSerie.Text = _notaXml.Serie;
                    lblXmlTotal.Text = _notaXml.ValorTotal.ToString("C2");

                    // Preencher campos de custo do XML
                    txtFreteXml.Text = _notaXml.ValorFrete.ToString("N2");
                    txtOutrasDespesasXml.Text = _notaXml.OutrasDespesas.ToString("N2");
                    txtDescontoXml.Text = _notaXml.ValorDesconto.ToString("N2");
                    
                    borderResumoXml.Visibility = Visibility.Visible;
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Erro ao ler XML: " + ex.Message, "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void txtValorUnit_LostFocus(object sender, RoutedEventArgs e)
        {
            CalcularPrecoVendaManual();
        }

        private void txtMargemItem_LostFocus(object sender, RoutedEventArgs e)
        {
            CalcularPrecoVendaManual();
        }

        private void txtPrecoVendaItem_LostFocus(object sender, RoutedEventArgs e)
        {
            CalcularMargemManual();
        }

        private void CalcularPrecoVendaManual()
        {
            try
            {
                decimal custo = ParseDecimal(txtValorUnit.Text);
                decimal margem = ParseDecimal(txtMargemItem.Text);

                if (custo > 0)
                {
                    decimal preco = custo * (1 + (margem / 100));
                    txtPrecoVendaItem.Text = preco.ToString("N2");
                }
            }
            catch { }
        }

        private void CalcularMargemManual()
        {
            try
            {
                decimal custo = ParseDecimal(txtValorUnit.Text);
                decimal preco = ParseDecimal(txtPrecoVendaItem.Text);

                if (custo > 0 && preco > 0)
                {
                    decimal margem = ((preco / custo) - 1) * 100;
                    txtMargemItem.Text = margem.ToString("N2");
                }
            }
            catch { }
        }

        private decimal ParseDecimal(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return 0;
            string cleanText = text.Replace("R$", "").Trim().Replace(".", ""); // Remove pontos de milhar
            if (decimal.TryParse(cleanText, out decimal result)) return result;
            
            // Tenta com invariant culture se falhar (caso venha com ponto decimal)
            if (decimal.TryParse(cleanText.Replace(",", "."), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out result)) return result;
            
            return 0;
        }

        private void dgItensXml_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
        {
            if (e.EditAction == DataGridEditAction.Commit)
            {
                var item = e.Row.Item as ItemEntradaNota;
                if (item == null) return;

                // Forçar a atualização do binding antes do cálculo
                var el = e.EditingElement as TextBox;
                if (el == null) return;

                decimal valor;
                decimal.TryParse(el.Text.Replace("R$", "").Trim(), out valor);

                if (e.Column.Header.ToString() == "MARGEM %")
                {
                    item.MargemLucro = valor;
                    item.PrecoVenda = Math.Round(item.CustoFinal * (1 + (item.MargemLucro / 100)), 2);
                }
                else if (e.Column.Header.ToString() == "P. VENDA")
                {
                    item.PrecoVenda = valor;
                    if (item.CustoFinal > 0)
                    {
                        item.MargemLucro = Math.Round(((item.PrecoVenda / item.CustoFinal) - 1) * 100, 2);
                    }
                }
            }
        }

        private void btnVincularSugestao_Click(object sender, RoutedEventArgs e)
        {
            var item = (sender as Button)?.DataContext as ItemEntradaNota;
            if (item != null && item.SugestaoId.HasValue)
            {
                if (MessageBox.Show($"Deseja vincular o item do XML '{item.Descricao}' ao produto cadastrado '{item.SugestaoNome}'?", "Confirmar Vínculo", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                {
                    item.IdProduto = item.SugestaoId;
                    item.MargemCadastro = item.MargemLucro; // Mantém a margem sugerida ou do cadastro
                    // Limpa a sugestão pois agora está vinculado
                    item.SugestaoId = null;
                    item.SugestaoNome = null;
                    
                    dgItensXml.Items.Refresh();
                }
            }
        }

        private void btnProcessarXml_Click(object sender, RoutedEventArgs e)
        {
            if (_notaXml == null || _itensXml.Count == 0) return;

            if (MessageBox.Show("Confirma a importação desta nota fiscal?", "Confirmação", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.No)
                return;

            try
            {
                _notaXml.Status = "LANCADA";
                _notaXml.GerarContasPagar = chkGerarContasPagarXml.IsChecked ?? true;
                _notaXml.AtualizarCusto = chkAtualizarCustoXml.IsChecked ?? true;
                _notaXml.TipoNota = (cbTipoNotaXml.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "COMPRA";

                // Atualizar valores de frete, despesas e desconto do XML caso o usuário tenha alterado na tela
                _notaXml.ValorFrete = ParseDecimal(txtFreteXml.Text);
                _notaXml.OutrasDespesas = ParseDecimal(txtOutrasDespesasXml.Text);
                _notaXml.ValorDesconto = ParseDecimal(txtDescontoXml.Text);
                _notaXml.ValorTotal = _notaXml.ValorProdutos + _notaXml.ValorFrete + _notaXml.OutrasDespesas - _notaXml.ValorDesconto;

                // Vincular produtos antes de gravar a nota
                foreach (var item in _itensXml)
                { 
                    // Se o item já está vinculado (pela sugestão ou busca exata anterior), pula a busca
                    if (item.IdProduto.HasValue) continue;

                    // Tentar vincular o produto pelo código do fornecedor (Exato)
                    var prod = _produtoDal.ObterPorCodigo(item.CodigoProduto);
                    if (prod != null)
                    { 
                        item.IdProduto = prod.Id;
                        item.MargemCadastro = prod.MargemLucro;
                    }
                    else
                    { 
                        // Se não existe e não foi vinculado manualmente pela sugestão, cria o produto automaticamente
                        var novoProd = new Produto
                        {
                            Nome = item.Descricao,
                            Codigo = item.CodigoProduto,
                            ValorCusto = item.CustoFinal,
                            PrecoVenda = item.PrecoVenda,
                            MargemLucro = item.MargemLucro,
                            Quantidade = 0, // Começa com zero, o estoque será atualizado na gravação da nota
                            Ativo = true,
                            EstoqueMinimo = 0
                        };
                        _produtoDal.Salvar(novoProd);
                        item.IdProduto = novoProd.Id;
                    }
                }

                List<ContasPagar> parcelas;
                if (_parcelasXml != null && _parcelasXml.Count > 0)
                {
                    parcelas = _parcelasXml;
                }
                else
                {
                    int numParcelas = 1;
                    int.TryParse(txtParcelasXml.Text, out numParcelas);
                    if (numParcelas <= 0) numParcelas = 1;
                    DateTime dataVenc = dpPrimeiroVencimentoXml.SelectedDate ?? DateTime.Now.AddMonths(1);
                    string formaPagto = (cbFormaPagamentoXml.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "BOLETO";
                    parcelas = CriarListaParcelas(_notaXml.IdFornecedor, _notaXml.ValorTotal, numParcelas, dataVenc, formaPagto, _notaXml.Numero, _notaXml.Serie, true);
                }

                // Abrir tela de gerenciamento de parcelas
                if (_notaXml.GerarContasPagar)
                {
                    var winParcelas = new GerenciarParcelasWindow(parcelas, _notaXml.ValorTotal);
                    winParcelas.Owner = this;
                    if (winParcelas.ShowDialog() == true)
                    {
                        parcelas = winParcelas.Parcelas.ToList();
                    }
                    else
                    {
                        return; // Usuário cancelou
                    }
                }

                _notaDal.InserirNotaCompleta(_notaXml, _itensXml.ToList(), parcelas);

                MessageBox.Show("Nota Fiscal importada com sucesso!\nEstoque e Preços atualizados.", "Sucesso", MessageBoxButton.OK, MessageBoxImage.Information);
                
                // Limpar aba XML
                txtCaminhoXml.Text = "Nenhum arquivo selecionado";
                borderResumoXml.Visibility = Visibility.Collapsed;
                _itensXml.Clear();
                _notaXml = null;
                btnProcessarXml.Visibility = Visibility.Collapsed;

                CarregarHistorico();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao processar importação: " + ex.Message, "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void txtMargemPadraoXml_LostFocus(object sender, RoutedEventArgs e)
        {
            decimal margemPadrao = ParseDecimal(txtMargemPadraoXml.Text);
            if (margemPadrao <= 0) return;

            foreach (var item in _itensXml)
            {
                // A margem padrão só se aplica a produtos que NÃO estão no cadastro (IdProduto é null)
                if (item.IdProduto == null)
                {
                    item.MargemLucro = margemPadrao;
                    item.PrecoVenda = Math.Round(item.CustoFinal * (1 + (item.MargemLucro / 100)), 2);
                }
            }
        }

        #endregion
    }
}
