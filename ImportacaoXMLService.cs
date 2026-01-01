using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using System.Globalization;

namespace SistemaVendas
{
    public class ImportacaoXMLService
    {
        private FornecedorDAL _fornecedorDal = new FornecedorDAL();
        private EntradaNotaDAL _entradaNotaDal = new EntradaNotaDAL();
        private ProdutoDAL _produtoDal = new ProdutoDAL();

        public (EntradaNota nota, List<ItemEntradaNota> itens, List<ContasPagar> parcelas) LerXml(string caminhoXml, decimal margemPadrao = 0)
        {
            try
            {
                XDocument doc = XDocument.Load(caminhoXml);
                XNamespace ns = "http://www.portalfiscal.inf.br/nfe";

                var infNFe = doc.Descendants(ns + "infNFe").FirstOrDefault();
                if (infNFe == null) throw new Exception("XML inválido: tag infNFe não encontrada.");

                var ide = infNFe.Element(ns + "ide");
                var emit = infNFe.Element(ns + "emit");
                var dest = infNFe.Element(ns + "dest");
                var total = infNFe.Element(ns + "total")?.Element(ns + "ICMSTot");
                var cobr = infNFe.Element(ns + "cobr");

                if (ide == null || emit == null || total == null)
                    throw new Exception("XML inválido: tags essenciais (ide, emit ou total) não encontradas.");

                // Dados da Nota
                string chaveAcesso = infNFe.Attribute("Id")?.Value?.Substring(3) ?? "";
                string serie = ide.Element(ns + "serie")?.Value ?? "";
                string numero = ide.Element(ns + "nNF")?.Value ?? "";
                
                string? dhEmiRaw = ide.Element(ns + "dhEmi")?.Value;
                DateTime dataEmissao = DateTime.Now;
                if (!string.IsNullOrEmpty(dhEmiRaw) && dhEmiRaw.Length >= 10)
                {
                    DateTime.TryParse(dhEmiRaw.Substring(0, 10), out dataEmissao);
                }
                
                decimal valorProdutos = ParseDecimal(total.Element(ns + "vProd")?.Value);
                decimal valorFrete = ParseDecimal(total.Element(ns + "vFrete")?.Value);
                decimal valorSeguro = ParseDecimal(total.Element(ns + "vSeg")?.Value);
                decimal outrasDespesas = ParseDecimal(total.Element(ns + "vOutro")?.Value);
                decimal valorDesconto = ParseDecimal(total.Element(ns + "vDesc")?.Value);
                decimal valorTotal = ParseDecimal(total.Element(ns + "vNF")?.Value);

                // Fornecedor
                string cnpj = emit.Element(ns + "CNPJ")?.Value ?? "";
                string razaoSocial = emit.Element(ns + "xNome")?.Value ?? "";
                string nomeFantasia = emit.Element(ns + "xFant")?.Value ?? razaoSocial;
                
                var fornecedor = _fornecedorDal.BuscarPorCNPJ(cnpj);
                int idFornecedor = 0;
                if (fornecedor == null)
                {
                    // Se não existe, cria um novo fornecedor básico
                    var novoForn = new Fornecedor
                    {
                        RazaoSocial = razaoSocial,
                        NomeFantasia = nomeFantasia,
                        CNPJ = cnpj,
                        IE = emit.Element(ns + "IE")?.Value ?? "",
                        Endereco = emit.Element(ns + "enderEmit")?.Element(ns + "xLgr")?.Value ?? "",
                        Numero = emit.Element(ns + "enderEmit")?.Element(ns + "nro")?.Value ?? "",
                        Bairro = emit.Element(ns + "enderEmit")?.Element(ns + "xBairro")?.Value ?? "",
                        Cidade = emit.Element(ns + "enderEmit")?.Element(ns + "xMun")?.Value ?? "",
                        UF = emit.Element(ns + "enderEmit")?.Element(ns + "UF")?.Value ?? "",
                        CEP = emit.Element(ns + "enderEmit")?.Element(ns + "CEP")?.Value ?? "",
                        Telefone = emit.Element(ns + "enderEmit")?.Element(ns + "fone")?.Value ?? "",
                        Ativo = true
                    };
                    _fornecedorDal.Salvar(novoForn);
                    idFornecedor = novoForn.Id;
                }
                else
                {
                    idFornecedor = fornecedor.Id;
                }

                var nota = new EntradaNota
                {
                    IdFornecedor = idFornecedor,
                    NomeFornecedor = razaoSocial,
                    ChaveAcesso = chaveAcesso,
                    Serie = serie,
                    Numero = numero,
                    DataEmissao = dataEmissao,
                    DataEntrada = DateTime.Now,
                    ValorProdutos = valorProdutos,
                    ValorFrete = valorFrete,
                    ValorSeguro = valorSeguro,
                    OutrasDespesas = outrasDespesas,
                    ValorDesconto = valorDesconto,
                    ValorTotal = valorTotal,
                    NaturezaOperacao = ide.Element(ns + "natOp")?.Value ?? "IMPORTAÇÃO XML",
                    XmlCompleto = doc.ToString(),
                    UsuarioId = Sessao.UsuarioId
                };

                // Parcelas do XML (Duplicatas)
                var parcelas = new List<ContasPagar>();
                if (cobr != null)
                {
                    var dups = cobr.Elements(ns + "dup");
                    int i = 1;
                    int totalDups = dups.Count();
                    foreach (var dup in dups)
                    {
                        string? vencRaw = dup.Element(ns + "dVenc")?.Value;
                        DateTime vencimento = DateTime.Now;
                        if (!string.IsNullOrEmpty(vencRaw)) DateTime.TryParse(vencRaw, out vencimento);

                        decimal vDup = ParseDecimal(dup.Element(ns + "vDup")?.Value);

                        parcelas.Add(new ContasPagar
                        {
                            IdFornecedor = idFornecedor,
                            DataLancamento = DateTime.Now,
                            DataVencimento = vencimento,
                            ValorOriginal = vDup,
                            Status = "PENDENTE",
                            FormaPagamento = "BOLETO",
                            Observacao = $"NF {numero}/{serie} (XML) - Parcela {i}/{totalDups}",
                            UsuarioId = Sessao.UsuarioId
                        });
                        i++;
                    }
                }

                // Itens
                var itens = new List<ItemEntradaNota>();
                var dets = infNFe.Elements(ns + "det");

                foreach (var det in dets)
                {
                    var prod = det.Element(ns + "prod");
                    if (prod == null) continue;

                    decimal qtd = ParseDecimal(prod.Element(ns + "qCom")?.Value);
                    decimal vUnit = ParseDecimal(prod.Element(ns + "vUnCom")?.Value);
                    decimal vTotal = ParseDecimal(prod.Element(ns + "vProd")?.Value);
                    decimal vDescItem = ParseDecimal(prod.Element(ns + "vDesc")?.Value);

                    // Rateio proporcional
                    decimal percentual = valorProdutos > 0 ? vTotal / valorProdutos : 0;
                    decimal freteRateado = valorFrete * percentual;
                    decimal outrasRateado = outrasDespesas * percentual;
                    decimal seguroRateado = valorSeguro * percentual;
                    decimal descontoRateado = valorDesconto * percentual;

                    decimal custoFinal = (vTotal + freteRateado + outrasRateado + seguroRateado - descontoRateado) / (qtd > 0 ? qtd : 1);

                    decimal margemItem = margemPadrao;
                    decimal margemCadastro = 0;
                    decimal precoVenda = 0;
                    int? sugestaoId = null;
                    string? sugestaoNome = null;

                    // Tentar buscar produto existente para pegar a margem dele (Busca Exata)
                    string cProd = prod.Element(ns + "cProd")?.Value ?? "";
                    string xProd = prod.Element(ns + "xProd")?.Value ?? "";

                    var prodExistente = _produtoDal.ObterPorCodigo(cProd);
                    if (prodExistente != null)
                    {
                        margemItem = prodExistente.MargemLucro;
                        margemCadastro = prodExistente.MargemLucro;
                    }
                    else
                    {
                        // Se não encontrou por código, busca por similaridade de nome
                        var similares = _produtoDal.BuscarPorSimilaridade(xProd);
                        if (similares.Count > 0)
                        {
                            sugestaoId = similares[0].Id;
                            sugestaoNome = similares[0].Nome;
                            // Se encontrar similar, sugere a margem dele também
                            margemItem = similares[0].MargemLucro;
                        }
                    }

                    if (margemItem > 0)
                    {
                        precoVenda = custoFinal * (1 + (margemItem / 100));
                    }

                    itens.Add(new ItemEntradaNota
                    {
                        CodigoProduto = cProd,
                        Descricao = xProd,
                        NCM = prod.Element(ns + "NCM")?.Value ?? "",
                        CFOP = prod.Element(ns + "CFOP")?.Value ?? "",
                        Unidade = prod.Element(ns + "uCom")?.Value ?? "",
                        Quantidade = qtd,
                        ValorUnitario = vUnit,
                        ValorTotal = vTotal,
                        ValorDesconto = vDescItem + (valorDesconto * percentual),
                        ValorFreteRateado = freteRateado,
                        ValorOutrasDespesas = outrasRateado + seguroRateado,
                        CustoFinal = Math.Round(custoFinal, 4),
                        MargemLucro = margemItem,
                        MargemCadastro = margemCadastro,
                        PrecoVenda = Math.Round(precoVenda, 2),
                        SugestaoId = sugestaoId,
                        SugestaoNome = sugestaoNome
                    });
                }

                return (nota, itens, parcelas);
            }
            catch (Exception ex)
            {
                throw new Exception($"Erro ao ler XML: {ex.Message}");
            }
        }

        private decimal ParseDecimal(string? value)
        {
            if (string.IsNullOrEmpty(value)) return 0;
            return decimal.Parse(value, CultureInfo.InvariantCulture);
        }

        public bool VerificarNotaExistente(string chaveAcesso)
        {
            return _entradaNotaDal.ObterPorChaveAcesso(chaveAcesso) != null;
        }
    }
}
