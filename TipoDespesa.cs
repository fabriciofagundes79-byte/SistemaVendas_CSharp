using System;

namespace SistemaVendas
{
    public class TipoDespesa
    {
        public int Id { get; set; }
        public string Nome { get; set; } = string.Empty;
        public string Descricao { get; set; } = string.Empty;
        public bool Ativo { get; set; } = true;

        public override string ToString()
        {
            return Nome;
        }
    }
}
