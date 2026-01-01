using System;

namespace SistemaVendas
{
    public class MovimentacaoEstoque
    {
        public int Id { get; set; }
        public int ProdutoId { get; set; }
        public string Tipo { get; set; } = string.Empty; // "ENTRADA" ou "SAIDA"
        public decimal Quantidade { get; set; }
        public DateTime DataMovimentacao { get; set; }
        public int? UsuarioId { get; set; }
        public string Motivo { get; set; } = string.Empty; // "VENDA", "COMPRA", "AJUSTE", "ESTORNO"
        public int? IdReferencia { get; set; } // ID da Venda ou Nota
        public decimal SaldoAnterior { get; set; }
        public decimal SaldoAtual { get; set; }
    }
}
