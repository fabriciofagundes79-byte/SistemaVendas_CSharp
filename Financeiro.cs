using System;

namespace SistemaVendas
{
    public class ContaReceber
    {
        public bool IsSelected { get; set; }
        public int Id { get; set; }
        public int? IdVenda { get; set; }
        public int? CodCliente { get; set; }
        public int IdCliente => CodCliente ?? 0; // Alias para compatibilidade
        public string NomeCliente { get; set; } = string.Empty;
        public DateTime DataLancamento { get; set; } = DateTime.Now;
        public DateTime DataVencimento { get; set; }
        public DateTime? DataPagamento { get; set; }
        public decimal ValorOriginal { get; set; }
        public decimal ValorPago { get; set; }
        public decimal Desconto { get; set; }
        public decimal Juros { get; set; }
        public decimal Multa { get; set; }
        public string Status { get; set; } = "PENDENTE";
        public string FormaPagamento { get; set; } = string.Empty;
        public string Observacao { get; set; } = string.Empty;
        public int? IdBaixa { get; set; }

        // Propriedade calculada para saldo devedor
        public decimal SaldoDevedor => ValorOriginal - ValorPago;
    }

    public class MovimentacaoCaixa
    {
        public int Id { get; set; }
        public int? IdBaixa { get; set; }
        public string Tipo { get; set; } = "ENTRADA"; // ENTRADA ou SAIDA
        public string Descricao { get; set; } = string.Empty;
        public DateTime DataLancamento { get; set; } = DateTime.Now;
        public decimal Valor { get; set; }
        public string FormaPagamento { get; set; } = string.Empty;
        public string Observacao { get; set; } = string.Empty;
        public int? UsuarioId { get; set; }
    }

    public class BaixaConta
    {
        public int Id { get; set; }
        public int IdCliente { get; set; }
        public string NomeCliente { get; set; } = string.Empty;
        public DateTime DataBaixa { get; set; }
        public decimal ValorPago { get; set; }
        public string TipoBaixa { get; set; } = string.Empty; // TOTAL, PARCIAL, LOTE
        public string FormaPagamento { get; set; } = string.Empty;
        public decimal Desconto { get; set; }
        public decimal Juros { get; set; }
        public string Observacao { get; set; } = string.Empty;
    }

    public class BaixaContaItem
    {
        public int Id { get; set; }
        public int IdBaixa { get; set; }
        public int IdContaReceber { get; set; }
        public decimal ValorConta { get; set; }
        public decimal ValorPago { get; set; }
        public decimal SaldoAposBaixa { get; set; }
        public decimal DescontoItem { get; set; }
        public decimal JurosItem { get; set; }
        public DateTime DataVencimento { get; set; } // Para exibição
    }
}
