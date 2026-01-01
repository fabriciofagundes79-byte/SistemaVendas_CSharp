namespace SistemaVendas
{
    public class Produto
    {
        public int Id { get; set; }
        public string Nome { get; set; } = string.Empty;
        public string Codigo { get; set; } = string.Empty;
        public decimal Quantidade { get; set; }
        public string Fornecedor { get; set; } = string.Empty;
        public decimal ValorCusto { get; set; }
        public decimal MargemLucro { get; set; }
        public decimal PrecoVenda { get; set; }

        public decimal Preco 
        { 
            get => PrecoVenda; 
            set => PrecoVenda = value; 
        }
        public decimal Margem 
        { 
            get => MargemLucro; 
            set => MargemLucro = value; 
        }

        public int? GrupoId { get; set; }
        public decimal EstoqueMinimo { get; set; }
        public DateTime? UltimaMovimentacao { get; set; }
        public bool Ativo { get; set; } = true;

        // Auditoria
        public int? UsuarioCadastroId { get; set; }
        public DateTime? DataCadastro { get; set; }
        public int? UsuarioAtualizacaoId { get; set; }
        public DateTime? DataAtualizacao { get; set; }
    }
}
