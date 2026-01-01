using System;

namespace SistemaVendas
{
    public class AuditoriaEstoque
    {
        public int ProdutoId { get; set; }
        public string Nome { get; set; } = string.Empty;
        public string Codigo { get; set; } = string.Empty;
        public decimal EstoqueAtual { get; set; }
        public decimal TotalVendido { get; set; }
        public decimal TotalComprado { get; set; }
        public decimal EstoqueCalculado => TotalComprado - TotalVendido;
        public decimal Diferenca => EstoqueAtual - EstoqueCalculado;
        public string Status => Diferenca == 0 ? "OK" : (Diferenca > 0 ? "EXCESSO" : "FALTA");
    }
}
