using System;
using System.Collections.Generic;

namespace SistemaVendas
{
    public class EntradaNota
    {
        public int Id { get; set; }
        public int IdFornecedor { get; set; }
        public string ChaveAcesso { get; set; } = string.Empty;
        public string Serie { get; set; } = string.Empty;
        public string Numero { get; set; } = string.Empty;
        public DateTime DataEmissao { get; set; } = DateTime.Now;
        public DateTime DataEntrada { get; set; } = DateTime.Now;
        public decimal ValorProdutos { get; set; }
        public decimal ValorFrete { get; set; }
        public decimal ValorSeguro { get; set; }
        public decimal OutrasDespesas { get; set; }
        public decimal ValorDesconto { get; set; }
        public decimal ValorTotal { get; set; }
        public string? CFOP { get; set; }
        public string NaturezaOperacao { get; set; } = "ENTRADA MANUAL";
        public string? Protocolo { get; set; }
        public string? XmlCompleto { get; set; }
        public string Status { get; set; } = "LANCADA";
        public int UsuarioId { get; set; }
        public bool GerarContasPagar { get; set; } = true;
        public bool AtualizarCusto { get; set; } = true;
        public string TipoNota { get; set; } = "COMPRA"; // COMPRA ou BONIFICACAO

        // Navegação
        public List<ItemEntradaNota> Itens { get; set; } = new List<ItemEntradaNota>();
        public string? NomeFornecedor { get; set; }
    }
}
