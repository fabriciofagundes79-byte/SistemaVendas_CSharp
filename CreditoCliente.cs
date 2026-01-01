using System;

namespace SistemaVendas
{
    public class CreditoCliente
    {
        public int Id { get; set; }
        public int IdCliente { get; set; }
        public DateTime DataCredito { get; set; }
        public decimal Valor { get; set; }
        public decimal SaldoDisponivel { get; set; }
        public string? Origem { get; set; }
        public string? FormaPagamento { get; set; }
        public string? Observacao { get; set; }
    }
}
