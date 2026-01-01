using System;

namespace SistemaVendas
{
    public class CompraHistorico
    {
        public DateTime Data { get; set; }
        public string Fornecedor { get; set; } = string.Empty;
        public int Quantidade { get; set; }
        public decimal ValorUnitario { get; set; }
        public decimal CustoFinal { get; set; }
        public string Nota { get; set; } = string.Empty;
    }
}
