using System;

namespace SistemaVendas
{
    public class CurvaABCProduto
    {
        public int ProdutoId { get; set; }
        public string Nome { get; set; }
        public decimal ValorVenda { get; set; }
        public decimal Percentual { get; set; }
        public decimal PercentualAcumulado { get; set; }
        public string Classificacao { get; set; } // A, B ou C
    }

    public class ClienteInativo
    {
        public int Id { get; set; }
        public string Nome { get; set; }
        public string Telefone { get; set; }
        public DateTime? UltimaCompra { get; set; }
        public int DiasInativo { get; set; }
        public decimal TotalGasto { get; set; }
    }

    public class FluxoCaixaRelatorio
    {
        public DateTime Data { get; set; }
        public decimal Entradas { get; set; }
        public decimal Saidas { get; set; }
        public decimal Saldo { get; set; }
        public decimal Acumulado { get; set; }
    }

    public class GiroEstoqueRelatorio
    {
        public int ProdutoId { get; set; }
        public string Nome { get; set; } = string.Empty;
        public decimal EstoqueAtual { get; set; }
        public decimal VendidoNoPeriodo { get; set; }
        public decimal MediaVendaDiaria { get; set; }
        public int PrevisaoEsgotamentoDias { get; set; }

        public string PrevisaoFormatada
        {
            get
            {
                if (MediaVendaDiaria <= 0)
                    return "Sem movimento";
                
                if (PrevisaoEsgotamentoDias >= 999)
                    return "Indefinido";

                return $"{PrevisaoEsgotamentoDias} dias";
            }
        }
    }

    public class RankingClienteLucro
    {
        public int ClienteId { get; set; }
        public string Nome { get; set; } = string.Empty;
        public decimal ValorVenda { get; set; }
        public decimal ValorCusto { get; set; }
        public decimal Lucro { get; set; }
        public decimal Margem { get; set; }
    }

    public class InventarioProdutoRelatorio
    {
        public int ProdutoId { get; set; }
        public string Codigo { get; set; } = string.Empty;
        public string Nome { get; set; } = string.Empty;
        public decimal Quantidade { get; set; }
        public decimal ValorCusto { get; set; }
        public decimal ValorVenda { get; set; }
        public decimal TotalCusto => Quantidade * ValorCusto;
        public decimal TotalVenda => Quantidade * ValorVenda;
        public decimal LucroEstimado => TotalVenda - TotalCusto;
        public decimal MargemEstimada => TotalCusto > 0 ? (LucroEstimado / TotalCusto) * 100 : 0;
    }

    public class VendaDetalheRelatorio
    {
        public DateTime Data { get; set; }
        public string Cliente { get; set; } = string.Empty;
        public decimal Quantidade { get; set; }
        public decimal ValorUnitario { get; set; }
        public decimal ValorTotal => Quantidade * ValorUnitario;
    }

    public class CompraDetalheRelatorio
    {
        public DateTime Data { get; set; }
        public string Fornecedor { get; set; } = string.Empty;
        public decimal Quantidade { get; set; }
        public decimal ValorUnitario { get; set; }
        public decimal ValorTotal => Quantidade * ValorUnitario;
    }

    public class RomaneioItem
    {
        public string Codigo { get; set; } = string.Empty;
        public string Nome { get; set; } = string.Empty;
        public decimal Quantidade { get; set; }
    }
}
