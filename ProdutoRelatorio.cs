using System;

namespace SistemaVendas
{
    public class ProdutoRelatorio
    {
        public int Id { get; set; }
        public string Codigo { get; set; } = string.Empty;
        public string Nome { get; set; } = string.Empty;
        public decimal Quantidade { get; set; }
        public decimal ValorVenda { get; set; }
        public decimal ValorCustoTotal { get; set; }
        public decimal LucroTotal => ValorVenda - ValorCustoTotal;
        public decimal MargemLucro => ValorCustoTotal > 0 ? (LucroTotal / ValorCustoTotal) * 100 : 0;
    }
}
