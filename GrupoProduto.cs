using System;

namespace SistemaVendas
{
    public class GrupoProduto
    {
        public int Id { get; set; }
        public string Nome { get; set; } = string.Empty;
        public string Descricao { get; set; } = string.Empty;
        public DateTime? DataCadastro { get; set; }
    }
}
