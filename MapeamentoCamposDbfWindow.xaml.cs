using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Linq;

namespace SistemaVendas
{
    public partial class MapeamentoCamposDbfWindow : Window
    {
        public Dictionary<string, string> Mapeamento { get; private set; } = new Dictionary<string, string>();
        private List<string> _colunasDbf;
        private Dictionary<string, string> _camposSistema = new Dictionary<string, string>
        {
            { "Id", "Código/ID do Cliente (Opcional)" },
            { "Nome", "Nome/Razão Social" },
            { "Apelido", "Apelido/Nome Fantasia" },
            { "Documento", "CPF/CNPJ" },
            { "RG", "RG/Inscrição Estadual" },
            { "Telefone", "Telefone" },
            { "Email", "E-mail" },
            { "Endereco", "Endereço" },
            { "Bairro", "Bairro" },
            { "Cidade", "Cidade" },
            { "Estado", "UF/Estado" },
            { "CEP", "CEP" },
            { "Prazo", "Prazo de Pagamento" },
            { "Revenda", "Cliente é Revenda?" },
            { "Juros", "Taxa de Juros" },
            { "Grupo", "ID do Grupo" }
        };

        public MapeamentoCamposDbfWindow(List<string> colunasDbf)
        {
            InitializeComponent();
            _colunasDbf = colunasDbf;
            GerarCampos();
        }

        private void GerarCampos()
        {
            foreach (var campo in _camposSistema)
            {
                var stack = new StackPanel { Margin = new Thickness(0, 0, 0, 15) };
                stack.Children.Add(new TextBlock { Text = campo.Value, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 5) });

                var combo = new ComboBox 
                { 
                    Height = 30, 
                    Name = "cb_" + campo.Key,
                    VerticalContentAlignment = VerticalAlignment.Center
                };
                
                combo.Items.Add("[NÃO IMPORTAR]");
                foreach (var col in _colunasDbf)
                {
                    combo.Items.Add(col);
                }

                // Tentar pré-selecionar baseado no nome
                string provavel = _colunasDbf.FirstOrDefault(c => 
                    c.ToUpper().Contains(campo.Key.ToUpper()) || 
                    campo.Value.ToUpper().Contains(c.ToUpper()));
                
                if (provavel != null)
                    combo.SelectedItem = provavel;
                else
                    combo.SelectedIndex = 0;

                stack.Children.Add(combo);
                pnlCampos.Children.Add(stack);
            }
        }

        private void btnImportar_Click(object sender, RoutedEventArgs e)
        {
            Mapeamento.Clear();
            foreach (var child in pnlCampos.Children)
            {
                if (child is StackPanel stack)
                {
                    var combo = stack.Children.OfType<ComboBox>().FirstOrDefault();
                    if (combo != null && combo.SelectedIndex > 0)
                    {
                        string campoSistema = combo.Name.Replace("cb_", "");
                        string colunaDbf = combo.SelectedItem.ToString()!;
                        Mapeamento.Add(campoSistema, colunaDbf);
                    }
                }
            }

            if (!Mapeamento.ContainsKey("Nome"))
            {
                MessageBox.Show("O campo 'Nome' é obrigatório!", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            DialogResult = true;
            Close();
        }

        private void btnCancelar_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
