using System;

namespace SistemaVendas
{
    public class AdiantamentoSalarial
    {
        public int Id { get; set; }
        public int FuncionarioId { get; set; }
        public string NomeFuncionario { get; set; } = string.Empty;
        public decimal Valor { get; set; }
        public DateTime DataSolicitacao { get; set; } = DateTime.Now;
        public DateTime? DataPagamento { get; set; }
        public string Status { get; set; } = "PENDENTE"; // PENDENTE, PAGO, CANCELADO
        public string? Observacoes { get; set; }
        public int? UsuarioId { get; set; }

        // Propriedade auxiliar para exibição
        public string StatusFormatado => Status.ToUpper();
    }
}
