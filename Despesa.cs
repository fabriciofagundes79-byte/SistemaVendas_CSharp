using System;

namespace SistemaVendas
{
    public class Despesa
    {
        public int Id { get; set; }
        public string Beneficiario { get; set; } = string.Empty;
        public DateTime DataLancamento { get; set; } = DateTime.Now;
        public DateTime DataVencimento { get; set; } = DateTime.Now;
        public decimal Valor { get; set; }
        public decimal ValorPago { get; set; }
        public DateTime? DataPagamento { get; set; }
        public string Status { get; set; } = "PENDENTE"; // PENDENTE, PAGO, CANCELADO
        public string FormaPagamento { get; set; } = string.Empty;
        public string Observacao { get; set; } = string.Empty;
        public int? UsuarioId { get; set; }
        public int IdTipo { get; set; }
        public decimal Desconto { get; set; }
        public decimal Juros { get; set; }

        // Propriedade auxiliar para exibição
        public string NomeTipo { get; set; } = string.Empty;
    }
}
