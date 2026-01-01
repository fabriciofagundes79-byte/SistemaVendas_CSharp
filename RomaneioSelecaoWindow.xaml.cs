using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;

namespace SistemaVendas
{
    public partial class RomaneioSelecaoWindow : Window
    {
        private VendaDAL _vendaDal = new VendaDAL();
        private RelatoriosDAL _relatoriosDal = new RelatoriosDAL();
        private ObservableCollection<VendaSelecaoWrapper> _vendas = new ObservableCollection<VendaSelecaoWrapper>();

        public RomaneioSelecaoWindow()
        {
            InitializeComponent();
            dtInicio.SelectedDate = DateTime.Now;
            dtFim.SelectedDate = DateTime.Now;
            dgVendas.ItemsSource = _vendas;
            CarregarVendas();
        }

        private void CarregarVendas()
        {
            DateTime inicio = dtInicio.SelectedDate ?? DateTime.Now;
            DateTime fim = dtFim.SelectedDate ?? DateTime.Now;
            string cliente = txtCliente.Text;

            var lista = _vendaDal.Listar(inicio, fim, cliente);
            _vendas.Clear();
            foreach (var v in lista.Where(x => x.Status != "CANCELADA"))
            {
                var wrapper = new VendaSelecaoWrapper(v);
                wrapper.PropertyChanged += Wrapper_PropertyChanged;
                _vendas.Add(wrapper);
            }
            AtualizarContagem();
        }

        private void Wrapper_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(VendaSelecaoWrapper.IsSelected))
            {
                AtualizarContagem();
            }
        }

        private void AtualizarContagem()
        {
            int selecionadas = _vendas.Count(v => v.IsSelected);
            txtContagem.Text = $"{selecionadas} venda(s) selecionada(s)";
        }

        private void btnFiltrar_Click(object sender, RoutedEventArgs e)
        {
            CarregarVendas();
        }

        private void chkSelectAll_Checked(object sender, RoutedEventArgs e)
        {
            foreach (var v in _vendas) v.IsSelected = true;
        }

        private void chkSelectAll_Unchecked(object sender, RoutedEventArgs e)
        {
            foreach (var v in _vendas) v.IsSelected = false;
        }

        private void btnGerarRomaneio_Click(object sender, RoutedEventArgs e)
        {
            var selecionadas = _vendas.Where(v => v.IsSelected).Select(v => v.Venda.Id).ToList();
            if (!selecionadas.Any())
            {
                MessageBox.Show("Selecione ao menos uma venda para gerar o romaneio.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var itensRomaneio = _relatoriosDal.GetRomaneio(selecionadas);
            if (!itensRomaneio.Any())
            {
                MessageBox.Show("Não foram encontrados itens para as vendas selecionadas.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            ExibirRomaneio(itensRomaneio);
        }

        private void ExibirRomaneio(List<RomaneioItem> itens)
        {
            FlowDocument doc = new FlowDocument();
            // Configuração para impressora térmica 80mm (aprox. 302 units de largura total)
            doc.PageWidth = 285; 
            doc.PagePadding = new Thickness(10, 5, 10, 5);
            doc.FontFamily = new System.Windows.Media.FontFamily("Courier New"); // Fonte monoespaçada comum em térmicas
            doc.FontSize = 10;
            doc.ColumnWidth = 285;

            // Título reduzido para térmica
            Paragraph titulo = new Paragraph(new Run("ROMANEIO DE CARGA"))
            {
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 0, 0, 2)
            };
            doc.Blocks.Add(titulo);

            Paragraph subtitulo = new Paragraph(new Run("CONSOLIDADO DE PRODUTOS"))
            {
                FontSize = 10,
                FontWeight = FontWeights.Bold,
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 0, 0, 10)
            };
            doc.Blocks.Add(subtitulo);

            // Info compacta
            Paragraph info = new Paragraph();
            info.Inlines.Add(new Run($"EMISSÃO: {DateTime.Now:dd/MM/yyyy HH:mm}\n"));
            info.Inlines.Add(new Run($"VENDAS: {string.Join(",", _vendas.Where(v => v.IsSelected).Select(v => v.Venda.Id))}\n"));
            info.Inlines.Add(new Run(new string('-', 30) + "\n")); // Linha separadora
            info.Margin = new Thickness(0, 0, 0, 5);
            doc.Blocks.Add(info);

            // Tabela ajustada para 80mm
            Table table = new Table();
            table.CellSpacing = 0;
            
            // Colunas: Código (50), Produto (175), Qtd (40) = 265 total
            table.Columns.Add(new TableColumn { Width = new GridLength(50) });
            table.Columns.Add(new TableColumn { Width = new GridLength(175) });
            table.Columns.Add(new TableColumn { Width = new GridLength(40) });

            TableRowGroup headerGroup = new TableRowGroup();
            TableRow headerRow = new TableRow();
            headerRow.Cells.Add(new TableCell(new Paragraph(new Run("COD")) { FontWeight = FontWeights.Bold }));
            headerRow.Cells.Add(new TableCell(new Paragraph(new Run("PRODUTO")) { FontWeight = FontWeights.Bold }));
            headerRow.Cells.Add(new TableCell(new Paragraph(new Run("QTD")) { FontWeight = FontWeights.Bold, TextAlignment = TextAlignment.Right }));
            headerGroup.Rows.Add(headerRow);
            table.RowGroups.Add(headerGroup);

            TableRowGroup bodyGroup = new TableRowGroup();
            foreach (var item in itens)
            {
                TableRow row = new TableRow();
                row.Cells.Add(new TableCell(new Paragraph(new Run(item.Codigo))));
                row.Cells.Add(new TableCell(new Paragraph(new Run(item.Nome))));
                row.Cells.Add(new TableCell(new Paragraph(new Run(item.Quantidade.ToString("N0"))) { TextAlignment = TextAlignment.Right }));
                bodyGroup.Rows.Add(row);
            }
            table.RowGroups.Add(bodyGroup);
            doc.Blocks.Add(table);

            // Rodapé compacto
            Paragraph footer = new Paragraph();
            footer.Inlines.Add(new Run(new string('-', 30) + "\n"));
            footer.Inlines.Add(new Run($"ITENS: {itens.Count}\n"));
            footer.Inlines.Add(new Bold(new Run($"TOTAL UNID: {itens.Sum(i => i.Quantidade):N0}")));
            footer.FontSize = 11;
            footer.Margin = new Thickness(0, 10, 0, 0);
            footer.TextAlignment = TextAlignment.Right;
            doc.Blocks.Add(footer);

            PrintPreviewWindow preview = new PrintPreviewWindow(doc);
            preview.ShowDialog();
        }

        private void btnFechar_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }

    public class VendaSelecaoWrapper : INotifyPropertyChanged
    {
        private bool _isSelected;
        public Venda Venda { get; }

        public VendaSelecaoWrapper(Venda venda)
        {
            Venda = venda;
        }

        public bool IsSelected
        {
            get => _isSelected;
            set
            {
                if (_isSelected != value)
                {
                    _isSelected = value;
                    OnPropertyChanged(nameof(IsSelected));
                }
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
