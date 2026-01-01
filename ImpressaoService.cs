using System;
using System.Drawing;
using System.Drawing.Printing;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using MessageBox = System.Windows.MessageBox;
using MessageBoxButton = System.Windows.MessageBoxButton;
using MessageBoxImage = System.Windows.MessageBoxImage;

namespace SistemaVendas
{
    public class ImpressaoService
    {
        private Venda _venda;
        private List<ItemVenda> _itens;
        private System.Drawing.Font _fontNormal = new System.Drawing.Font(new System.Drawing.FontFamily("Courier New"), 9);
        private System.Drawing.Font _fontNegrito = new System.Drawing.Font(new System.Drawing.FontFamily("Courier New"), 9, System.Drawing.FontStyle.Bold);
        private System.Drawing.Font _fontTitulo = new System.Drawing.Font(new System.Drawing.FontFamily("Courier New"), 12, System.Drawing.FontStyle.Bold);
        private System.Drawing.Font _fontPequena = new System.Drawing.Font(new System.Drawing.FontFamily("Courier New"), 7);

        public ImpressaoService(Venda venda, List<ItemVenda> itens)
        {
            _venda = venda;
            _itens = itens;
        }

        public void Imprimir(bool mostrarPreview = false)
        {
            try
            {
                PrintDocument pd = new PrintDocument();
                pd.PrintPage += Pd_PrintPage;
                
                // Configuração para 80mm (aprox. 315 centésimos de polegada)
                pd.DefaultPageSettings.PaperSize = new PaperSize("Custom", 315, 0); // Altura 0 significa contínua
                
                if (mostrarPreview)
                {
                    // PrintPreviewDialog removido para eliminar dependência do WinForms
                    // Por enquanto, apenas imprime diretamente
                    pd.Print();
                }
                else
                {
                    // Por simplicidade e agilidade no PDV, imprime na impressora padrão
                    pd.Print();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao imprimir: " + ex.Message, "Erro de Impressão", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Pd_PrintPage(object sender, PrintPageEventArgs e)
        {
            Graphics g = e.Graphics!;
            float y = 10;
            float width = e.PageSettings.PrintableArea.Width;
            float margin = 10;
            float usableWidth = width - (margin * 2);

            // Cabeçalho
            g.DrawString("MINHA EMPRESA", _fontTitulo, System.Drawing.Brushes.Black, new RectangleF(margin, y, usableWidth, 20), new StringFormat { Alignment = StringAlignment.Center });
            y += 25;
            g.DrawString("CUPOM NÃO FISCAL", _fontNegrito, System.Drawing.Brushes.Black, new RectangleF(margin, y, usableWidth, 15), new StringFormat { Alignment = StringAlignment.Center });
            y += 20;

            g.DrawString(new string('-', 40), _fontNormal, System.Drawing.Brushes.Black, margin, y);
            y += 15;

            // Dados da Venda
            g.DrawString($"VENDA: {_venda.Id}", _fontNegrito, System.Drawing.Brushes.Black, margin, y);
            g.DrawString(DateTime.Now.ToString("dd/MM/yyyy HH:mm"), _fontNormal, System.Drawing.Brushes.Black, usableWidth - 100, y);
            y += 15;
            
            string nomeCliente = "CONSUMIDOR FINAL";
            if (_venda.CodCliente.HasValue)
            {
                var cliente = new ClienteDAL().ObterPorId(_venda.CodCliente.Value);
                if (cliente != null) nomeCliente = cliente.Nome;
            }
            g.DrawString($"CLIENTE: {nomeCliente}", _fontNormal, System.Drawing.Brushes.Black, margin, y);
            y += 20;

            g.DrawString(new string('-', 40), _fontNormal, System.Drawing.Brushes.Black, margin, y);
            y += 15;

            // Cabeçalho Itens
            g.DrawString("PRODUTO", _fontNegrito, System.Drawing.Brushes.Black, margin, y);
            y += 15;
            g.DrawString("QTD", _fontNegrito, System.Drawing.Brushes.Black, margin, y);
            g.DrawString("UN", _fontNegrito, System.Drawing.Brushes.Black, margin + 60, y);
            g.DrawString("TOTAL", _fontNegrito, System.Drawing.Brushes.Black, usableWidth - 40, y, new StringFormat { Alignment = StringAlignment.Far });
            y += 15;
            g.DrawString(new string('-', 40), _fontNormal, System.Drawing.Brushes.Black, margin, y);
            y += 15;

            // Itens
            foreach (var item in _itens)
            {
                string desc = item.Descricao;
                if (desc.Length > 35) desc = desc.Substring(0, 32) + "...";
                
                g.DrawString(desc, _fontNormal, System.Drawing.Brushes.Black, margin, y);
                y += 15;
                g.DrawString($"{item.Quantidade:N2}", _fontNormal, System.Drawing.Brushes.Black, margin, y);
                g.DrawString($"{item.ValorUnitario:C2}", _fontNormal, System.Drawing.Brushes.Black, margin + 60, y);
                g.DrawString($"{item.ValorTotal:C2}", _fontNormal, System.Drawing.Brushes.Black, usableWidth, y, new StringFormat { Alignment = StringAlignment.Far });
                y += 18;
            }

            g.DrawString(new string('-', 40), _fontNormal, System.Drawing.Brushes.Black, margin, y);
            y += 10;

            // Totais
            decimal subtotal = _itens.Sum(i => i.ValorTotal);
            g.DrawString("SUBTOTAL:", _fontNormal, System.Drawing.Brushes.Black, margin, y);
            g.DrawString(subtotal.ToString("C2"), _fontNormal, System.Drawing.Brushes.Black, usableWidth, y, new StringFormat { Alignment = StringAlignment.Far });
            y += 15;

            if (_venda.DescontoTotal > 0)
            {
                g.DrawString("DESCONTO:", _fontNormal, System.Drawing.Brushes.Black, margin, y);
                g.DrawString(_venda.DescontoTotal.ToString("C2"), _fontNormal, System.Drawing.Brushes.Black, usableWidth, y, new StringFormat { Alignment = StringAlignment.Far });
                y += 15;
            }

            g.DrawString("TOTAL:", _fontTitulo, System.Drawing.Brushes.Black, margin, y);
            g.DrawString(_venda.ValorTotal.ToString("C2"), _fontTitulo, System.Drawing.Brushes.Black, usableWidth, y, new StringFormat { Alignment = StringAlignment.Far });
            y += 30;

            // Forma de Pagamento
            g.DrawString($"FORMA PGTO: {_venda.FormaPagamento}", _fontNegrito, System.Drawing.Brushes.Black, margin, y);
            y += 20;

            // Rodapé
            g.DrawString("Obrigado pela preferência!", _fontNormal, System.Drawing.Brushes.Black, new RectangleF(margin, y, usableWidth, 15), new StringFormat { Alignment = StringAlignment.Center });
            y += 15;
            g.DrawString("www.meusistema.com.br", _fontPequena, System.Drawing.Brushes.Black, new RectangleF(margin, y, usableWidth, 10), new StringFormat { Alignment = StringAlignment.Center });
            
            e.HasMorePages = false;
        }
    }
}
