using System;

namespace SistemaVendas
{
    public class Venda
    {
        public int Id { get; set; }
        public int? CodCliente { get; set; }
        public string NomeCliente { get; set; } = string.Empty;
        public DateTime DataVenda { get; set; } = DateTime.Now;
        public DateTime? DataVencimento { get; set; }
        public string TipoVenda { get; set; } = "VENDA";
        public string FormaPagamento { get; set; } = "À VISTA";
        public string Status { get; set; } = "ABERTA";
        public decimal ValorTotal { get; set; }
        public decimal DescontoTotal { get; set; }
        public decimal JurosTotal { get; set; }
        public int APrazoFinanciado { get; set; }
        public string Observacao { get; set; } = string.Empty;
        public int? UsuarioId { get; set; }
        public string NomeUsuarioCadastro { get; set; } = string.Empty;
        public int? CodEmpresa { get; set; } = 1;
        public DateTime? DataCadastro { get; set; }
        public DateTime? DataAtualizacao { get; set; }
        public int? UsuarioAtualizacaoId { get; set; }
        public string NomeUsuarioAtualizacao { get; set; } = string.Empty;
        public string ResumoItens { get; set; } = string.Empty;
    }

    public class ItemVenda : System.ComponentModel.INotifyPropertyChanged
    {
        private decimal _quantidade;
        private decimal _valorTotal;
        private decimal _valorUnitario;
        private decimal _descontoItem;

        public int Id { get; set; }
        public int IdVenda { get; set; }
        public int ProdutoId { get; set; }
        public string CodProduto { get; set; } = string.Empty;
        public string Descricao { get; set; } = string.Empty;
        public decimal ValorCusto { get; set; }
        public string StatusItem { get; set; } = "ATIVO";
        public int ItemNumero { get; set; }

        public decimal DescontoItem
        {
            get => _descontoItem;
            set
            {
                if (_descontoItem != value)
                {
                    _descontoItem = value;
                    OnPropertyChanged(nameof(DescontoItem));
                    OnPropertyChanged(nameof(ValorLiquido));
                }
            }
        }

        public decimal ValorLiquido => Math.Round(ValorTotal - DescontoItem, 2, MidpointRounding.AwayFromZero);

        public decimal Quantidade
        {
            get => _quantidade;
            set
            {
                if (_quantidade != value)
                {
                    _quantidade = value;
                    RecalcularTotal();
                    OnPropertyChanged(nameof(Quantidade));
                    OnPropertyChanged(nameof(ValorLiquido));
                }
            }
        }

        public decimal ValorUnitario
        {
            get => _valorUnitario;
            set
            {
                if (_valorUnitario != value)
                {
                    _valorUnitario = value;
                    RecalcularTotal();
                    OnPropertyChanged(nameof(ValorUnitario));
                    OnPropertyChanged(nameof(ValorLiquido));
                }
            }
        }

        public decimal ValorTotal
        {
            get => _valorTotal;
            set
            {
                if (_valorTotal != value)
                {
                    _valorTotal = value;
                    OnPropertyChanged(nameof(ValorTotal));
                    OnPropertyChanged(nameof(ValorLiquido));
                }
            }
        }

        private void RecalcularTotal()
        {
            ValorTotal = Math.Round(Quantidade * ValorUnitario, 2, MidpointRounding.AwayFromZero);
        }

        public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;
        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(propertyName));
        }
    }
}
