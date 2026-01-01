using System.ComponentModel;

namespace SistemaVendas
{
    public class ItemEntradaNota : INotifyPropertyChanged
    {
        private decimal _margemLucro;
        private decimal _precoVenda;

        public int Id { get; set; }
        public int IdNota { get; set; }
        public int? IdProduto { get; set; }
        public string CodigoProduto { get; set; } = string.Empty;
        public string Descricao { get; set; } = string.Empty;
        public string? NCM { get; set; }
        public string? CFOP { get; set; }
        public string? Unidade { get; set; }
        public decimal Quantidade { get; set; }
        public decimal ValorUnitario { get; set; }
        public decimal ValorTotal { get; set; }
        public decimal ValorDesconto { get; set; }
        public decimal ValorFreteRateado { get; set; }
        public decimal ValorOutrasDespesas { get; set; }
        public decimal CustoFinal { get; set; }

        public decimal MargemLucro
        {
            get => _margemLucro;
            set
            {
                _margemLucro = value;
                OnPropertyChanged(nameof(MargemLucro));
            }
        }

        public decimal PrecoVenda
        {
            get => _precoVenda;
            set
            {
                _precoVenda = value;
                OnPropertyChanged(nameof(PrecoVenda));
            }
        }

        public decimal MargemCadastro { get; set; }
        
        // Propriedades para sugestão de vínculo
        public int? SugestaoId { get; set; }
        public string? SugestaoNome { get; set; }
        public bool TemSugestao => SugestaoId.HasValue;

        // Propriedade auxiliar para UI
        public string? NomeProduto { get; set; }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
