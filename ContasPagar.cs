using System;

namespace SistemaVendas
{
    public class ContasPagar
    {
        public int Id { get; set; }
        public int? IdNotaFornecedor { get; set; }
        public int IdFornecedor { get; set; }
        public DateTime DataLancamento { get; set; } = DateTime.Now;
        public DateTime DataVencimento { get; set; }
        public DateTime? DataPagamento { get; set; }
        public decimal ValorOriginal { get; set; }
        public decimal ValorPago { get; set; }
        public decimal Juros { get; set; }
        public decimal Desconto { get; set; }
        public string Status { get; set; } = "PENDENTE"; // PENDENTE, PAGO, CANCELADO
        public string FormaPagamento { get; set; } = "BOLETO";
        public string? Observacao { get; set; }
        public int UsuarioId { get; set; }

        // Navegação
        public string? NomeFornecedor { get; set; }

        // Propriedade calculada para saldo devedor
        public decimal SaldoDevedor => ValorOriginal - ValorPago;
    }
}
