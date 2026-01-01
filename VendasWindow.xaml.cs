using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using FirebirdSql.Data.FirebirdClient;
using System.Text;
using System.IO;
using Microsoft.Win32;

// Aliases para evitar ambiguidades com WinForms (habilitado no csproj)
using MessageBox = System.Windows.MessageBox;
using TextBox = System.Windows.Controls.TextBox;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;
using KeyEventHandler = System.Windows.Input.KeyEventHandler;

namespace SistemaVendas
{
    public partial class VendasWindow : Window
    {
        private Venda _vendaAtual = new Venda();
        private ObservableCollection<ItemVenda> _itensVenda = new ObservableCollection<ItemVenda>();
        private VendaDAL _vendaDal = new VendaDAL();
        private ProdutoDAL _produtoDal = new ProdutoDAL();
        private ContasReceberDAL _receberDal = new ContasReceberDAL();
        private CaixaDAL _caixaDal = new CaixaDAL();
        private Cliente? _clienteSelecionado;
        private List<ParcelaInfo> _parcelasGeradas = new List<ParcelaInfo>();
        private List<ItemVenda> _itensOriginais = new List<ItemVenda>();
        private bool _carregandoVenda = false;
        private decimal _qtdAntesEdicao = 0;

        public VendasWindow()
        {
            InitializeComponent();
            dgItens.ItemsSource = _itensVenda;
            lblOperador.Text = Sessao.UsuarioNome;
            NovaVenda();

            // Adiciona atalhos de teclado globais para a janela
            this.KeyDown += VendasWindow_KeyDown;
        }

        private void VendasWindow_KeyDown(object sender, KeyEventArgs e)
        {
            // Se estiver digitando em um campo de texto, ignora atalhos de letras simples
            if (e.OriginalSource is TextBox && e.Key == Key.V) return;

            switch (e.Key)
            {
                case Key.F2:
                    btnNovaVenda_Click(this, new RoutedEventArgs());
                    break;
                case Key.F3:
                    btnBuscarCliente_Click(this, new RoutedEventArgs());
                    break;
                case Key.F4:
                case Key.F8:
                    btnBuscarProduto_Click(this, new RoutedEventArgs());
                    break;
                case Key.F5:
                    btnFinalizar_Click(this, new RoutedEventArgs());
                    break;
                case Key.F6:
                    cbFormaPagamento.Focus();
                    cbFormaPagamento.IsDropDownOpen = true;
                    break;
                case Key.F7:
                    txtDesconto.Focus();
                    txtDesconto.SelectAll();
                    break;
                case Key.F10:
                    btnReimprimir_Click(this, new RoutedEventArgs());
                    break;
                case Key.V:
                    if (_clienteSelecionado != null)
                    {
                        ClientesWindow win = new ClientesWindow(_clienteSelecionado);
                        win.ShowDialog();
                    }
                    break;
                case Key.Escape:
                    if (MessageBox.Show("Deseja fechar a tela de vendas?", "Sair", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                    {
                        this.Close();
                    }
                    break;
            }
        }

        private void NovaVenda()
        {
            _carregandoVenda = true;
            try
            {
                _vendaAtual = new Venda();
                _itensVenda.Clear();
                _itensOriginais.Clear();
                _parcelasGeradas.Clear();
                _clienteSelecionado = null;
                txtCliente.Text = "CONSUMIDOR FINAL";
                dtVenda.SelectedDate = DateTime.Now;
                cbFormaPagamento.SelectedIndex = 4; // A PRAZO
                if (txtDesconto != null) txtDesconto.Text = "0,00";
                txtIdVenda.Text = "";
                txtStatus.Text = "ABERTA";
                
                // Limpar auditoria
                lblUsuarioCriacao.Text = "N/A";
                lblDataCriacao.Text = "N/A";
                lblUsuarioAlteracao.Text = "N/A";
                lblDataAlteracao.Text = "N/A";

                if (btnReimprimir != null) btnReimprimir.Visibility = Visibility.Collapsed;

                AtualizarTotal();
                txtCodProduto.Focus();
            }
            finally
            {
                _carregandoVenda = false;
            }
        }

        private void cbFormaPagamento_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_carregandoVenda) return;

            if (cbFormaPagamento.SelectedItem is ComboBoxItem item)
            {
                string forma = item.Content?.ToString() ?? "";
                
                // Restrição de Consumidor Final: Apenas permitido para À VISTA, PIX ou CARTÃO
                bool isAVista = forma.Contains("À VISTA") || forma.Contains("PIX") || forma.Contains("DÉBITO") || forma.Contains("CRÉDITO");
                
                // Removemos a mensagem e o retorno automático daqui para evitar incômodos ao abrir a tela ou trocar rapidamente.
                // A validação rigorosa será feita no botão FINALIZAR (F5).
                
                if (forma == "PARCELADO")
                {
                    if (!_itensVenda.Any())
                    {
                        MessageBox.Show("Adicione itens à venda antes de configurar o parcelamento.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                        cbFormaPagamento.SelectedIndex = 0; // Volta para À VISTA
                        return;
                    }

                    var win = new ParcelamentoWindow(_vendaAtual.ValorTotal);
                    if (win.ShowDialog() == true || win.Confirmado)
                    {
                        _parcelasGeradas = win.Parcelas.ToList();
                    }
                    else
                    {
                        cbFormaPagamento.SelectedIndex = 0; // Volta para À VISTA
                    }
                }
                else
                {
                    _parcelasGeradas.Clear();
                }
            }
        }

        private void AtualizarSequenciaItens()
        {
            for (int i = 0; i < _itensVenda.Count; i++)
            {
                _itensVenda[i].ItemNumero = i + 1;
            }
        }

        private void AtualizarTotal()
        {
            if (_itensVenda == null) return;

            // Soma os totais de cada item (que já estão arredondados para 2 casas)
            decimal subtotal = Math.Round(_itensVenda.Sum(i => i.ValorTotal), 2, MidpointRounding.AwayFromZero);
            decimal descontoTotal = 0;
            if (txtDesconto != null)
            {
                decimal.TryParse(txtDesconto.Text.Replace("R$", "").Trim(), out descontoTotal);
                descontoTotal = Math.Round(descontoTotal, 2, MidpointRounding.AwayFromZero);
            }

            decimal total = Math.Round(subtotal - descontoTotal, 2, MidpointRounding.AwayFromZero);
            if (total < 0)
            {
                total = 0;
                descontoTotal = subtotal;
            }

            // --- Lógica de Rateio do Desconto nos Itens ---
            if (subtotal > 0 && _itensVenda.Any())
            {
                decimal descontoRestante = descontoTotal;
                for (int i = 0; i < _itensVenda.Count; i++)
                {
                    var item = _itensVenda[i];
                    if (i == _itensVenda.Count - 1)
                    {
                        // Último item fica com a diferença para evitar erros de arredondamento
                        item.DescontoItem = Math.Round(descontoRestante, 2, MidpointRounding.AwayFromZero);
                    }
                    else
                    {
                        // Proporção do item no total
                        decimal proporcao = item.ValorTotal / subtotal;
                        decimal descontoItem = Math.Round(descontoTotal * proporcao, 2, MidpointRounding.AwayFromZero);
                        item.DescontoItem = descontoItem;
                        descontoRestante -= descontoItem;
                    }
                }
            }
            else
            {
                foreach (var item in _itensVenda) item.DescontoItem = 0;
            }
            // ----------------------------------------------

            if (_vendaAtual != null)
            {
                _vendaAtual.ValorTotal = total;
                _vendaAtual.DescontoTotal = descontoTotal;
            }
            
            if (lblSubtotal != null) lblSubtotal.Text = subtotal.ToString("C2");
            if (lblTotal != null) lblTotal.Text = total.ToString("C2");
        }

        private void txtDesconto_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_carregandoVenda) return;
            AtualizarTotal();
        }

        private void txtDesconto_LostFocus(object sender, RoutedEventArgs e)
        {
            decimal desconto = 0;
            decimal.TryParse(txtDesconto.Text.Replace("R$", "").Trim(), out desconto);
            txtDesconto.Text = desconto.ToString("N2");
        }

        private void txtDesconto_GotFocus(object sender, RoutedEventArgs e)
        {
            txtDesconto.SelectAll();
        }

        private void btnBuscarCliente_Click(object sender, RoutedEventArgs e)
        {
            BuscaClienteWindow busca = new BuscaClienteWindow();
            if (busca.ShowDialog() == true && busca.ClienteSelecionado != null)
            {
                if (busca.ClienteSelecionado.Bloqueado)
                {
                    MessageBox.Show($"AVISO: O cliente {busca.ClienteSelecionado.Nome} está BLOQUEADO! A venda só poderá ser finalizada com autorização de um administrador.", 
                                    "Cliente Bloqueado", MessageBoxButton.OK, MessageBoxImage.Warning);
                }

                _clienteSelecionado = busca.ClienteSelecionado;
                txtCliente.Text = _clienteSelecionado.Nome;
                RecalcularPrecosItens();

                // Joga o foco no campo de produto após selecionar o cliente
                txtCodProduto.Focus();
            }
        }

        private void RecalcularPrecosItens()
        {
            if (!_itensVenda.Any()) return;

            foreach (var item in _itensVenda)
            {
                var produto = _produtoDal.ObterPorId(item.ProdutoId);
                if (produto != null)
                {
                    item.ValorUnitario = CalcularPrecoVenda(produto);
                    
                    // Se o custo estiver zerado (devido a erro de carregamento anterior), recupera do produto
                    if (item.ValorCusto == 0)
                    {
                        item.ValorCusto = produto.ValorCusto;
                    }
                    // O setter de ValorUnitario já chama RecalcularTotal() com arredondamento na classe ItemVenda
                }
            }
            SafeRefresh();
            AtualizarTotal();
        }

        private decimal CalcularPrecoVenda(Produto p)
        {
            decimal preco;
            if (_clienteSelecionado != null && _clienteSelecionado.ClienteRevenda)
            {
                // Preço de revenda: Custo + Margem de Revenda do Cliente
                preco = p.ValorCusto * (1 + (_clienteSelecionado.MargemRevenda / 100));
            }
            else
            {
                // Preço normal do produto
                preco = p.Preco;
            }
            // Arredonda o preço unitário para 2 casas decimais antes de qualquer cálculo de total
            return Math.Round(preco, 2, MidpointRounding.AwayFromZero);
        }

        private void btnBuscarProduto_Click(object sender, RoutedEventArgs e)
        {
            BuscaProdutoWindow busca = new BuscaProdutoWindow();
            if (busca.ShowDialog() == true && busca.ProdutoSelecionado != null)
            {
                AdicionarProduto(busca.ProdutoSelecionado);
            }
        }

        private void txtCodProduto_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                string cod = txtCodProduto.Text.Trim();
                if (string.IsNullOrEmpty(cod))
                {
                    btnFinalizar.Focus();
                    return;
                }

                var produtos = _produtoDal.Buscar(cod).Where(p => p.Ativo).ToList();
                var produto = produtos.FirstOrDefault(p => p.Codigo == cod || p.Id.ToString() == cod);

                if (produto != null)
                {
                    AdicionarProduto(produto);
                }
                else
                {
                    MessageBox.Show("Produto não encontrado!", "Busca", MessageBoxButton.OK, MessageBoxImage.Information);
                    txtCodProduto.Focus();
                    txtCodProduto.SelectAll();
                }
            }
        }

        private bool ValidarEstoque(int produtoId, decimal novaQuantidade, string nomeProduto)
        {
            var produto = _produtoDal.ObterPorId(produtoId);
            if (produto == null) return true;

            // Se for edição, precisamos considerar o que já estava "fora" do estoque nesta venda
            decimal qtdOriginal = _itensOriginais.FirstOrDefault(i => i.ProdutoId == produtoId)?.Quantidade ?? 0;

            if (novaQuantidade > (produto.Quantidade + qtdOriginal))
            {
                MessageBox.Show($"Estoque insuficiente para o produto {nomeProduto}!\n\n" +
                                $"Disponível no banco: {produto.Quantidade}\n" +
                                $"Já nesta venda: {qtdOriginal}\n" +
                                $"Total disponível: {produto.Quantidade + qtdOriginal}\n" +
                                $"Solicitado: {novaQuantidade}",
                                "Estoque Baixo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
            return true;
        }

        private void AdicionarProduto(Produto p)
        {
            if (p == null) return;

            decimal qtd = 1; // Quantidade padrão ao adicionar
            
            // Validação de estoque imediata
            var itemExistente = _itensVenda.FirstOrDefault(i => i.ProdutoId == p.Id);
            decimal qtdNoCarrinho = itemExistente?.Quantidade ?? 0;
            
            if (!ValidarEstoque(p.Id, qtd + qtdNoCarrinho, p.Nome))
            {
                txtCodProduto.Focus();
                txtCodProduto.SelectAll();
                return;
            }

            decimal precoVenda = CalcularPrecoVenda(p);

            if (itemExistente != null)
            {
                // Removido o incremento automático de quantidade (itemExistente.Quantidade += qtd;)
                // para apenas focar no campo conforme solicitado pelo usuário.
                
                itemExistente.ValorUnitario = precoVenda;
                // Garante que o custo seja mantido ou atualizado se estiver zerado
                if (itemExistente.ValorCusto == 0)
                {
                    itemExistente.ValorCusto = p.ValorCusto;
                }
                SafeRefresh();
            }
            else
            {
                _itensVenda.Add(new ItemVenda
                {
                    ProdutoId = p.Id,
                    CodProduto = p.Codigo,
                    Descricao = p.Nome,
                    Quantidade = qtd,
                    ValorUnitario = precoVenda,
                    ValorCusto = p.ValorCusto
                    // ValorTotal é recalculado automaticamente no setter da classe ItemVenda
                });
            }

            txtCodProduto.Clear();
            txtCodProduto.Focus();
            AtualizarSequenciaItens();
            SafeRefresh();
            AtualizarTotal();

            // Focar na célula de quantidade do item recém adicionado/atualizado
            FocarQuantidadeItem(itemExistente ?? _itensVenda.LastOrDefault());
        }

        private void FocarQuantidadeItem(ItemVenda? item)
        {
            if (item == null) return;

            dgItens.UpdateLayout();
            dgItens.ScrollIntoView(item);
            dgItens.SelectedItem = item;

            // Busca a coluna "QTD" de forma robusta pelo Header
            var colQtd = dgItens.Columns.FirstOrDefault(c => c.Header?.ToString() == "QTD");
            if (colQtd != null)
            {
                var cellInfo = new DataGridCellInfo(item, colQtd);
                dgItens.CurrentCell = cellInfo;
                dgItens.BeginEdit();
            }
        }

        private void SafeRefresh()
        {
            try
            {
                // Garante que não há transação de edição ativa no DataGrid antes do Refresh
                if (dgItens != null)
                {
                    dgItens.CommitEdit(DataGridEditingUnit.Row, true);
                    dgItens.Items.Refresh();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Erro ao dar Refresh no DataGrid de Itens: " + ex.Message);
                // Se falhar o refresh por estar em edição, tentamos apenas atualizar o layout
                dgItens?.UpdateLayout();
            }
        }

        private void btnRemoverItem_Click(object sender, RoutedEventArgs e)
        {
            if (dgItens.SelectedItem is ItemVenda item)
            {
                _itensVenda.Remove(item);
                AtualizarSequenciaItens();
                SafeRefresh();
                AtualizarTotal();
            }
        }

        private void dgItens_BeginningEdit(object sender, DataGridBeginningEditEventArgs e)
        {
            if (e.Column.Header.ToString()?.ToUpper() == "QTD")
            {
                var item = e.Row.Item as ItemVenda;
                if (item != null)
                {
                    _qtdAntesEdicao = item.Quantidade;
                }
            }
        }

        private void dgItens_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
        {
            if (e.EditAction == DataGridEditAction.Commit && e.Column.Header.ToString()?.ToUpper() == "QTD")
            {
                var item = e.Row.Item as ItemVenda;
                if (item == null) return;

                // Obtém o valor que está sendo digitado
                var el = e.EditingElement as TextBox;
                if (el == null) return;

                decimal novaQtd;
                string txtRaw = el.Text;
                // Se o texto contém vírgula mas não ponto, ou se a vírgula vem depois do ponto, tratamos como decimal brasileiro
                string txtParaParsing = txtRaw;
                if (txtRaw.Contains(",") && !txtRaw.Contains("."))
                {
                    txtParaParsing = txtRaw.Replace(",", ".");
                }

                if (decimal.TryParse(txtParaParsing, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out novaQtd))
                {
                    if (novaQtd <= 0)
                    {
                        MessageBox.Show("A quantidade deve ser maior que zero.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                        e.Cancel = true;
                        el.Text = _qtdAntesEdicao.ToString("N2");
                        item.Quantidade = _qtdAntesEdicao;
                        return;
                    }

                    if (!ValidarEstoque(item.ProdutoId, novaQtd, item.Descricao))
                    {
                        e.Cancel = true; 
                        // Força o rollback do valor na UI e no objeto
                        el.Text = _qtdAntesEdicao.ToString("N2");
                        item.Quantidade = _qtdAntesEdicao;
                        return;
                    }
                }
            }

            // Aguarda o binding atualizar o objeto antes de recalcular o total da venda
            Dispatcher.BeginInvoke(new Action(() => {
                AtualizarTotal();
            }), System.Windows.Threading.DispatcherPriority.Background);
        }

        private void btnBuscarVenda_Click(object sender, RoutedEventArgs e)
        {
            var busca = new BuscaVendasWindow();
            busca.Owner = this;
            if (busca.ShowDialog() == true && busca.VendaSelecionada != null)
            {
                CarregarVenda(busca.VendaSelecionada.Id);
            }
        }

        private void CarregarVenda(int id)
        {
            _carregandoVenda = true;
            try
            {
                var venda = _vendaDal.ObterPorId(id);
                if (venda == null) return;

                // Verificar se a venda tem parcelas pagas
                if (_receberDal.TemParcelasPagas(id))
                {
                    MessageBox.Show("Esta venda possui parcelas PAGAS e não pode ser editada!\n\nEstorne os pagamentos em Contas a Receber para liberar a edição.", 
                                    "Venda Bloqueada", MessageBoxButton.OK, MessageBoxImage.Warning);
                    // Mesmo bloqueada, podemos carregar para visualização, mas vamos desativar botões de ação
                    btnFinalizar.IsEnabled = false;
                    dgItens.IsReadOnly = true;
                }
                else
                {
                    btnFinalizar.IsEnabled = true;
                    dgItens.IsReadOnly = false;
                }

                _vendaAtual = venda;
                txtIdVenda.Text = venda.Id.ToString();
                txtStatus.Text = venda.Status;
                txtDesconto.Text = venda.DescontoTotal.ToString("N2");

                // Carregar Forma de Pagamento no ComboBox
                foreach (ComboBoxItem item in cbFormaPagamento.Items)
                {
                    if (item.Content.ToString() == venda.FormaPagamento)
                    {
                        cbFormaPagamento.SelectedItem = item;
                        break;
                    }
                }

                // Se for parcelado, carregar as parcelas existentes para edição
                if (venda.FormaPagamento == "PARCELADO")
                {
                    var parcelas = _receberDal.BuscarPorVenda(id);
                    _parcelasGeradas = parcelas.Select(p => new ParcelaInfo
                    {
                        Numero = parcelas.IndexOf(p) + 1,
                        DataVencimento = p.DataVencimento,
                        Valor = p.ValorOriginal
                    }).ToList();
                }
                else
                {
                    _parcelasGeradas.Clear();
                }

                // Carregar Cliente
                if (venda.CodCliente.HasValue)
                {
                    _clienteSelecionado = new ClienteDAL().ObterPorId(venda.CodCliente.Value);
                    txtCliente.Text = _clienteSelecionado?.Nome ?? "CLIENTE NÃO ENCONTRADO";

                    if (_clienteSelecionado != null && _clienteSelecionado.Bloqueado)
                    {
                        MessageBox.Show($"ALERTA: O cliente desta venda ({_clienteSelecionado.Nome}) está BLOQUEADO!", 
                                        "Cliente Bloqueado", MessageBoxButton.OK, MessageBoxImage.Warning);
                        // Opcionalmente podemos bloquear a edição da venda se o cliente for bloqueado
                        // btnFinalizar.IsEnabled = false;
                    }
                }

                // Carregar Itens
                _itensVenda.Clear();
                var itens = _vendaDal.ListarItens(id);
                _itensOriginais = new List<ItemVenda>(itens);
                foreach (var item in itens)
                {
                    _itensVenda.Add(item);
                }

                AtualizarSequenciaItens();
                
                // Agora que os itens e o desconto estão carregados, forçamos a atualização total da UI
                AtualizarTotal();
                
                SafeRefresh();

                // Atualizar Auditoria na Tela
                lblUsuarioCriacao.Text = venda.NomeUsuarioCadastro;
                lblDataCriacao.Text = venda.DataCadastro?.ToString("dd/MM/yyyy HH:mm") ?? "N/A";
                lblUsuarioAlteracao.Text = venda.NomeUsuarioAtualizacao;
                lblDataAlteracao.Text = venda.DataAtualizacao?.ToString("dd/MM/yyyy HH:mm") ?? "N/A";

                if (btnReimprimir != null) btnReimprimir.Visibility = Visibility.Visible;

                txtCodProduto.Focus();
            }
            finally
            {
                _carregandoVenda = false;
            }
        }

        private void btnFinalizar_Click(object sender, RoutedEventArgs e)
        {
            if (!_itensVenda.Any())
            {
                MessageBox.Show("Adicione pelo menos um item à venda!", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string formaPagamento = (cbFormaPagamento.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "À VISTA";
            if ((formaPagamento == "A PRAZO" || formaPagamento == "PARCELADO") && _clienteSelecionado == null)
            {
                MessageBox.Show("Para vendas a prazo ou parceladas, é obrigatório selecionar um cliente!", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Bloqueio de Cliente Bloqueado ou em Atraso
            if (_clienteSelecionado != null)
            {
                bool emAtraso = (formaPagamento == "A PRAZO" || formaPagamento == "PARCELADO") && _receberDal.TemParcelasEmAtraso(_clienteSelecionado.Id);
                bool bloqueado = _clienteSelecionado.Bloqueado;

                if (bloqueado || emAtraso)
                {
                    string motivo = bloqueado ? "BLOQUEADO" : "EM ATRASO";
                    string msg = $"O cliente {_clienteSelecionado.Nome} está {motivo}.\n\n" +
                                 "Apenas um ADMINISTRADOR pode liberar esta venda. Deseja solicitar liberação?";

                    if (MessageBox.Show(msg, "Venda Bloqueada", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
                    {
                        if (Sessao.UsuarioPerfil == "ADMINISTRADOR")
                        {
                            if (MessageBox.Show("Você é um ADMINISTRADOR. Deseja liberar a venda?", "Liberação Admin", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.No)
                            {
                                return;
                            }
                        }
                        else
                        {
                            var auth = new AutorizacaoWindow { Owner = this };
                            if (auth.ShowDialog() == true && auth.Autorizado)
                            {
                                // Liberado pelo admin
                            }
                            else
                            {
                                return;
                            }
                        }
                    }
                    else
                    {
                        return;
                    }
                }
            }

            // Validação de Limite de Crédito
            if (_clienteSelecionado != null && _clienteSelecionado.UsaLimiteCredito && formaPagamento != "À VISTA")
            {
                decimal saldoDevedor = _receberDal.ObterSaldoDevedor(_clienteSelecionado.Id);
                decimal totalVenda = _vendaAtual.ValorTotal;

                if (saldoDevedor + totalVenda > _clienteSelecionado.LimiteCredito)
                {
                    string msg = $"Limite de crédito excedido!\n\n" +
                                 $"Limite: {_clienteSelecionado.LimiteCredito:C2}\n" +
                                 $"Saldo Devedor Atual: {saldoDevedor:C2}\n" +
                                 $"Total desta Venda: {totalVenda:C2}\n" +
                                 $"Disponível: {(_clienteSelecionado.LimiteCredito - saldoDevedor):C2}\n\n" +
                                 $"Deseja prosseguir mesmo assim?";
                    
                    if (MessageBox.Show(msg, "Limite Excedido", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.No)
                    {
                        return;
                    }
                }
            }

            // --- Validação Final de Estoque (Double Check) ---
            foreach (var item in _itensVenda)
            {
                if (!ValidarEstoque(item.ProdutoId, item.Quantidade, item.Descricao))
                {
                    return;
                }
            }
            // --------------------------------------------------------------------
            
            // Mensagem de "Gravando..." (Opcional, mas útil para feedback imediato)
            var aguarde = new Window
            {
                Title = "Gravando Venda",
                Width = 250,
                Height = 100,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = this,
                WindowStyle = WindowStyle.None,
                ResizeMode = ResizeMode.NoResize,
                Content = new Grid
                {
                    Children = {
                        new TextBlock { 
                            Text = "Gravando venda, aguarde...", 
                            HorizontalAlignment = System.Windows.HorizontalAlignment.Center, 
                            VerticalAlignment = System.Windows.VerticalAlignment.Center,
                            FontSize = 16,
                            FontWeight = System.Windows.FontWeights.Bold
                        }
                    }
                }
            };

            using (var conn = Database.GetConnection())
            {
                conn.Open();
                using (var trans = conn.BeginTransaction())
                {
                    try
                    {
                        // Mostrar janela de aguarde de forma assíncrona simples
                        aguarde.Show();
                        
                        _vendaAtual.CodCliente = _clienteSelecionado?.Id;
                        _vendaAtual.NomeCliente = _clienteSelecionado?.Nome ?? "CONSUMIDOR FINAL";
                        _vendaAtual.DataVenda = dtVenda.SelectedDate ?? DateTime.Now;
                        _vendaAtual.FormaPagamento = (cbFormaPagamento.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "À VISTA";
                        _vendaAtual.Status = "FINALIZADA";

                        // --- Lógica de Estorno para Edição ---
                        if (_vendaAtual.Id > 0)
                        {
                            // 1. Estornar estoque dos itens antigos com Log
                            var itensAntigos = _vendaDal.ListarItens(_vendaAtual.Id);
                            foreach (var item in itensAntigos)
                            {
                                _produtoDal.EstornarEstoqueAtomico(item.ProdutoId, item.Quantidade, "ESTORNO VENDA", _vendaAtual.Id, trans);
                            }

                            // 2. Excluir contas a receber antigas
                            _receberDal.ExcluirPorVenda(_vendaAtual.Id, trans);

                            // 3. Excluir itens da venda antigos
                            string sqlDelItens = "DELETE FROM ITEM_VENDA WHERE ID_VENDA = @id_venda";
                            using (var cmdDel = new FbCommand(sqlDelItens, conn, trans))
                            {
                                cmdDel.Parameters.AddWithValue("@id_venda", _vendaAtual.Id);
                                cmdDel.ExecuteNonQuery();
                            }
                        }
                        // -------------------------------------

                        int vendaId = _vendaDal.Salvar(_vendaAtual, trans);

                        foreach (var item in _itensVenda)
                        {
                            item.IdVenda = vendaId;
                            _vendaDal.SalvarItem(item, trans);

                            // Baixa de estoque atômica com Log de Movimentação
                            _produtoDal.BaixarEstoqueAtomico(item.ProdutoId, item.Quantidade, "VENDA", vendaId, trans);
                        }

                        // Lógica Financeira (igual ao Python)
                        if (_vendaAtual.FormaPagamento.Contains("À VISTA"))
                        {
                            // Lança no Caixa
                            _caixaDal.Inserir(new MovimentacaoCaixa
                            {
                                Tipo = "ENTRADA",
                                Descricao = $"VENDA #{vendaId} - {_vendaAtual.NomeCliente}",
                                DataLancamento = DateTime.Now,
                                Valor = _vendaAtual.ValorTotal,
                                FormaPagamento = _vendaAtual.FormaPagamento.Replace("À VISTA - ", ""),
                                Observacao = $"VENDA #{vendaId}"
                            }, trans);

                            // Contrapartida para formas eletrônicas
                            string forma = _vendaAtual.FormaPagamento.ToUpper();
                            if (forma.Contains("PIX") || forma.Contains("CARTÃO") || forma.Contains("DÉBITO") || forma.Contains("CRÉDITO") || forma.Contains("TRANSFERÊNCIA") || forma.Contains("CARTAO") || forma.Contains("DEBITO") || forma.Contains("CREDITO") || forma.Contains("TRANSFERENCIA"))
                            {
                                _caixaDal.Inserir(new MovimentacaoCaixa
                                {
                                    Tipo = "SAIDA",
                                    Descricao = $"CONTRAPARTIDA {forma} - VENDA #{vendaId}",
                                    Valor = _vendaAtual.ValorTotal,
                                    FormaPagamento = "DINHEIRO",
                                    DataLancamento = DateTime.Now,
                                    Observacao = $"Contrapartida de venda eletrônica ({forma})",
                                }, trans);
                            }
                        }
                        else if (_vendaAtual.FormaPagamento == "PARCELADO")
                        {
                            // Lança no Contas a Receber
                            var parcelas = _parcelasGeradas.Select(p => new ContaReceber
                            {
                                IdVenda = vendaId,
                                CodCliente = _vendaAtual.CodCliente,
                                DataLancamento = DateTime.Now,
                                DataVencimento = p.DataVencimento,
                                ValorOriginal = p.Valor,
                                Status = "PENDENTE",
                                FormaPagamento = "PARCELADO",
                                Observacao = $"VENDA #{vendaId} - Parcela {p.Numero}/{_parcelasGeradas.Count}"
                            }).ToList();

                            foreach (var p in parcelas)
                            {
                                _receberDal.Inserir(p, trans);
                            }
                        }
                        else if (_vendaAtual.FormaPagamento == "A PRAZO")
                        {
                            // Lança no Contas a Receber (Parcela Única por padrão)
                            int diasPrazo = _clienteSelecionado?.PrazoPagamento ?? 30;
                            if (diasPrazo <= 0) diasPrazo = 30; // Fallback se não preenchido

                            _receberDal.Inserir(new ContaReceber
                            {
                                IdVenda = vendaId,
                                CodCliente = _vendaAtual.CodCliente,
                                DataLancamento = DateTime.Now,
                                DataVencimento = DateTime.Now.AddDays(diasPrazo),
                                ValorOriginal = _vendaAtual.ValorTotal,
                                Status = "PENDENTE",
                                FormaPagamento = _vendaAtual.FormaPagamento,
                                Observacao = $"VENDA #{vendaId} - A PRAZO ({diasPrazo} dias)"
                            }, trans);
                        }

                        trans.Commit();
                        aguarde.Close();

                        // Atualizar o objeto original após o commit para refletir as mudanças
                        _itensOriginais = new List<ItemVenda>(_itensVenda);

                        string msgSucesso = $"Venda #{vendaId} realizada com sucesso!\n\n" +
                                            $"Total: {_vendaAtual.ValorTotal:C2}\n" +
                                            $"Forma: {_vendaAtual.FormaPagamento}\n\n";

                        if (_vendaAtual.FormaPagamento.Contains("À VISTA"))
                        {
                            msgSucesso += "✅ Lançamento realizado no CAIXA.";
                        }
                        else
                        {
                            msgSucesso += "📅 Lançamento realizado no CONTAS A RECEBER.";
                        }

                        MessageBox.Show(msgSucesso, "Venda Finalizada", MessageBoxButton.OK, MessageBoxImage.Information);
                        
                        if (MessageBox.Show("Deseja imprimir o comprovante de venda?", "Impressão", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                        {
                            var service = new ImpressaoService(_vendaAtual, _itensVenda.ToList());
                            // Agora com preview
                            service.Imprimir(mostrarPreview: true);
                        }

                        NovaVenda();
                    }
                    catch (Exception ex)
                    {
                        trans.Rollback();
                        aguarde.Close();
                        MessageBox.Show("Erro ao finalizar venda: " + ex.Message, "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
        }

        private void btnExcluirVenda_Click(object sender, RoutedEventArgs e)
        {
            if (_vendaAtual.Id > 0)
            {
                if (MessageBox.Show($"Deseja realmente EXCLUIR a venda #{_vendaAtual.Id}?\n\nIsso irá estornar o estoque e remover os lançamentos financeiros.", 
                                    "Confirmar Exclusão", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
                {
                    try
                    {
                        _vendaDal.Excluir(_vendaAtual.Id);
                        MessageBox.Show("Venda excluída com sucesso!", "Sucesso", MessageBoxButton.OK, MessageBoxImage.Information);
                        NovaVenda();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(ex.Message, "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
            else
            {
                MessageBox.Show("Não há uma venda carregada para exclusão.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void btnNovaVenda_Click(object sender, RoutedEventArgs e)
        {
            if (_itensVenda.Any() && string.IsNullOrEmpty(txtIdVenda.Text))
            {
                if (MessageBox.Show("Deseja cancelar a venda atual e iniciar uma nova?", "Confirmar", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.No)
                {
                    return;
                }
            }
            NovaVenda();
        }

        private void btnImprimir_Click(object sender, RoutedEventArgs e)
        {
            if (!_itensVenda.Any())
            {
                MessageBox.Show("Não há itens para imprimir.", "Aviso");
                return;
            }

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("LISTA DE ITENS DA VENDA");
            if (!string.IsNullOrEmpty(txtIdVenda.Text))
                sb.AppendLine($"VENDA Nº: {txtIdVenda.Text}");
            sb.AppendLine($"CLIENTE: {txtCliente.Text}");
            sb.AppendLine($"DATA: {DateTime.Now:dd/MM/yyyy HH:mm}");
            sb.AppendLine(new string('-', 60));
            sb.AppendLine(string.Format("{0,-4} {1,-10} {2,-25} {3,8} {4,10}", "#", "COD", "PRODUTO", "QTD", "TOTAL"));
            sb.AppendLine(new string('-', 60));

            foreach (var item in _itensVenda)
            {
                string desc = item.Descricao ?? "";
                if (desc.Length > 22) desc = desc.Substring(0, 22) + "...";

                sb.AppendLine(string.Format("{0,-4} {1,-10} {2,-25} {3,8:N2} {4,10:C2}",
                    item.ItemNumero,
                    item.CodProduto,
                    desc,
                    item.Quantidade,
                    item.ValorTotal));
            }

            sb.AppendLine(new string('-', 60));
            sb.AppendLine($"SUBTOTAL: {lblSubtotal.Text}");
            sb.AppendLine($"DESCONTO: R$ {txtDesconto.Text}");
            sb.AppendLine($"TOTAL:    {lblTotal.Text}");

            var preview = new PrintPreviewWindow(sb.ToString());
            preview.Owner = this;
            preview.Title = "Impressão de Itens da Venda";
            preview.ShowDialog();
        }

        private void btnExportarPDF_Click(object sender, RoutedEventArgs e)
        {
            var dados = _itensVenda.ToList();
            if (dados == null || !dados.Any())
            {
                MessageBox.Show("Não há itens para exportar.", "Aviso");
                return;
            }

            ExportacaoService.ExportarParaPDF(
                "Itens da Venda",
                new List<string> { "#", "Cód. Prod.", "Descrição", "Qtd", "Vlr. Unit.", "Total" },
                dados,
                item => new List<string> {
                    item.ItemNumero.ToString(),
                    item.CodProduto ?? "",
                    item.Descricao ?? "",
                    item.Quantidade.ToString("N2"),
                    item.ValorUnitario.ToString("C2"),
                    item.ValorTotal.ToString("C2")
                }
            );
        }

        private void btnExportarExcel_Click(object sender, RoutedEventArgs e)
        {
            var dados = _itensVenda.ToList();
            if (dados == null || !dados.Any())
            {
                MessageBox.Show("Não há itens para exportar.", "Aviso");
                return;
            }

            ExportacaoService.ExportarParaExcel(
                "Itens da Venda",
                new List<string> { "#", "Cód. Prod.", "Descrição", "Qtd", "Vlr. Unit.", "Total" },
                dados,
                item => new List<object> {
                    item.ItemNumero,
                    item.CodProduto ?? "",
                    item.Descricao ?? "",
                    item.Quantidade,
                    item.ValorUnitario,
                    item.ValorTotal
                }
            );
        }

        private void btnCancelarVenda_Click(object sender, RoutedEventArgs e)
        {
            if (_vendaAtual.Id > 0)
            {
                if (MessageBox.Show("Esta venda já foi salva no sistema. Deseja realmente EXCLUÍ-LA? \n\nIsso irá estornar o estoque e remover os lançamentos financeiros.", "Confirmar Exclusão", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
                {
                    try
                    {
                        _vendaDal.Excluir(_vendaAtual.Id);
                        MessageBox.Show("Venda excluída com sucesso!", "Sucesso", MessageBoxButton.OK, MessageBoxImage.Information);
                        NovaVenda();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(ex.Message, "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
            else if (_itensVenda.Any())
            {
                if (MessageBox.Show("Deseja cancelar a venda atual?", "Confirmar", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                {
                    NovaVenda();
                }
            }
            else
            {
                NovaVenda();
            }
        }

        private void btnReimprimir_Click(object sender, RoutedEventArgs e)
        {
            if (_vendaAtual != null && _vendaAtual.Id > 0)
            {
                // Como _itensVenda pode estar vazio se apenas carregamos a venda da busca,
                // vamos garantir que temos os itens atuais da venda salvos no banco.
                var itensParaImpressao = _vendaDal.ListarItens(_vendaAtual.Id);
                
                if (itensParaImpressao != null && itensParaImpressao.Any())
                {
                    var service = new ImpressaoService(_vendaAtual, itensParaImpressao);
                    // Agora com preview
                    service.Imprimir(mostrarPreview: true);
                }
                else
                {
                    MessageBox.Show("Não foi possível encontrar itens para esta venda.", "Erro de Impressão", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            else
            {
                MessageBox.Show("Não há uma venda finalizada carregada para reimpressão.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            if (_itensVenda.Any())
            {
                var result = MessageBox.Show("Existe uma venda em aberto. Deseja realmente sair?\n\nAs alterações não salvas serão perdidas.", "Venda em Aberto", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                if (result == MessageBoxResult.No)
                {
                    e.Cancel = true;
                }
            }
        }
    }
}
