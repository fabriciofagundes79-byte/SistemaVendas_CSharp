using System;

namespace SistemaVendas
{
    public class Cliente
    {
        public int Id { get; set; }
        public string Nome { get; set; } = string.Empty;
        public string Apelido { get; set; } = string.Empty;
        public string Documento { get; set; } = string.Empty;
        public string Telefone { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Cidade { get; set; } = string.Empty;
        public string RG { get; set; } = string.Empty;
        public string Endereco { get; set; } = string.Empty;
        public string Bairro { get; set; } = string.Empty;
        public string Estado { get; set; } = string.Empty;
        public string CEP { get; set; } = string.Empty;
        public int? GrupoId { get; set; }
        public DateTime? DataCadastro { get; set; } = DateTime.Now;
        public decimal LimiteCredito { get; set; }
        public bool UsaLimiteCredito { get; set; }
        public int? UsuarioCadastroId { get; set; }
        public int? UsuarioAtualizacaoId { get; set; }
        public DateTime? DataAtualizacao { get; set; }

        public bool Ativo { get; set; } = true;
        public bool Bloqueado { get; set; }
        public int PrazoPagamento { get; set; }
        public decimal TaxaJuros { get; set; }
        public bool ClienteRevenda { get; set; }
        public decimal MargemRevenda { get; set; }
        
        // Campos de histórico (leitura)
        public DateTime? DataPrimeiraCompra { get; set; }
        public DateTime? DataUltimaCompra { get; set; }
        public decimal ValorPrimeiraCompra { get; set; }
        public decimal ValorUltimaCompra { get; set; }
        public decimal MaiorCompra { get; set; }
    }

    public class ProdutoHistoricoCliente
    {
        public int ProdutoId { get; set; }
        public string NomeProduto { get; set; } = string.Empty;
        public decimal QuantidadeTotal { get; set; }
        public decimal UltimoPreco { get; set; }
        public decimal ValorTotalGasto { get; set; }
        public DateTime DataUltimaCompra { get; set; }
    }
}
