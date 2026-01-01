using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using DotNetDBF;
using System.Linq;

namespace SistemaVendas
{
    public class ImportacaoDBFService
    {
        private ClienteDAL _clienteDal = new ClienteDAL();

        public struct ProgressUpdate
        {
            public int Current;
            public int Total;
            public string Message;
        }

        public void ImportarClientes(string caminhoDbf, Dictionary<string, string>? mapeamentoPersonalizado = null, Action<ProgressUpdate>? onProgress = null)
        {
            if (!File.Exists(caminhoDbf))
                throw new FileNotFoundException("Arquivo DBF não encontrado.", caminhoDbf);

            // 1. Limpar a tabela antes de importar
            onProgress?.Invoke(new ProgressUpdate { Message = "Limpando tabela de clientes..." });
            _clienteDal.LimparTabela();

            // 2. Abrir o arquivo DBF
            using (Stream stream = File.Open(caminhoDbf, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
                var reader = new DBFReader(stream)
                {
                    CharEncoding = Encoding.GetEncoding(1252)
                };

                int totalRegistros = reader.RecordCount;
                onProgress?.Invoke(new ProgressUpdate { Current = 0, Total = totalRegistros, Message = "Iniciando importação..." });

                object[] record;
                int processados = 0;
                int falhas = 0;
                int maiorId = 0;
                var logsErros = new List<string>();
                string logPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "log_importacao_dbf.txt");

                // Mapeamento de campos
                var fields = reader.Fields;
                
                int idxId = GetIndex(fields, "Id", mapeamentoPersonalizado, "COD_CLI", "ID", "CODIGO", "ID_CLIENTE");
                int idxNome = GetIndex(fields, "Nome", mapeamentoPersonalizado, "NOM_CLI", "NOME", "NOME_CLIENTE", "RAZAO_SOCIAL");
                int idxApelido = GetIndex(fields, "Apelido", mapeamentoPersonalizado, "APELID_CLI", "APELIDO", "FANTASIA", "NOME_FANTASIA");
                int idxDoc = GetIndex(fields, "Documento", mapeamentoPersonalizado, "CPF", "CNPJ", "DOCUMENTO", "CPF_CNPJ");
                int idxTel = GetIndex(fields, "Telefone", mapeamentoPersonalizado, "TELEFONE", "TEL", "FONE", "CELULAR", "CLIFON1");
                int idxEmail = GetIndex(fields, "Email", mapeamentoPersonalizado, "EMAIL", "E-MAIL", "CONTATO_EMAIL");
                int idxEnd = GetIndex(fields, "Endereco", mapeamentoPersonalizado, "RUA", "ENDERECO", "LOGRADOURO", "RUA_COB");
                int idxBairro = GetIndex(fields, "Bairro", mapeamentoPersonalizado, "BAIRRO", "BAIRRO_COB");
                int idxCidade = GetIndex(fields, "Cidade", mapeamentoPersonalizado, "CIDADE", "CIDADE_COB");
                int idxUF = GetIndex(fields, "Estado", mapeamentoPersonalizado, "UF", "ESTADO", "UF_COB");
                int idxCEP = GetIndex(fields, "CEP", mapeamentoPersonalizado, "CEP", "CEP_COB");
                int idxRG = GetIndex(fields, "RG", mapeamentoPersonalizado, "RG", "IE", "INSCRICAO", "INSC_EST");
                int idxPrazo = GetIndex(fields, "Prazo", mapeamentoPersonalizado, "PRAZO", "PRAZO_PAGAMENTO");
                int idxRevenda = GetIndex(fields, "Revenda", mapeamentoPersonalizado, "REVENDA", "CLIENTE_REVENDA");
                int idxJuros = GetIndex(fields, "Juros", mapeamentoPersonalizado, "JUROS", "TAXA_JUROS");
                int idxGrupo = GetIndex(fields, "Grupo", mapeamentoPersonalizado, "GRUPO", "ID_GRUPO", "GRUPO_ID");

                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    
                    bool temMais = true;
                    while (temMais)
                    {
                        using (var trans = conn.BeginTransaction())
                        {
                            for (int i = 0; i < 100; i++)
                            {
                                record = reader.NextRecord();
                                if (record == null)
                                {
                                    temMais = false;
                                    break;
                                }

                                processados++;
                                try
                                {
                                    int idDbf = 0;
                                    var valId = GetValue(record, idxId);
                                    if (valId != null) int.TryParse(valId.ToString(), out idDbf);

                                    string valPrazo = GetValue(record, idxPrazo)?.ToString() ?? "";
                                    int prazo = 0;
                                    if (int.TryParse(valPrazo, out int p)) prazo = p;
                                    else if (valPrazo.ToUpper() == "SIM") prazo = 30;

                                    string valRevenda = GetValue(record, idxRevenda)?.ToString() ?? "";
                                    bool revenda = valRevenda.ToUpper() == "SIM" || valRevenda.ToUpper() == "S" || valRevenda == "1";

                                    string valJuros = GetValue(record, idxJuros)?.ToString() ?? "0";
                                    decimal.TryParse(valJuros, out decimal juros);

                                    int grupoId = 0;
                                    string valGrupo = GetValue(record, idxGrupo)?.ToString() ?? "";
                                    int.TryParse(valGrupo, out grupoId);

                                    var cliente = new Cliente
                                    {
                                        Id = idDbf,
                                        Nome = GetValue(record, idxNome)?.ToString()?.Trim() ?? "SEM NOME",
                                        Apelido = GetValue(record, idxApelido)?.ToString()?.Trim() ?? "",
                                        Documento = GetValue(record, idxDoc)?.ToString()?.Trim() ?? "",
                                        Telefone = GetValue(record, idxTel)?.ToString()?.Trim() ?? "",
                                        Email = GetValue(record, idxEmail)?.ToString()?.Trim() ?? "",
                                        Endereco = GetValue(record, idxEnd)?.ToString()?.Trim() ?? "",
                                        Bairro = GetValue(record, idxBairro)?.ToString()?.Trim() ?? "",
                                        Cidade = GetValue(record, idxCidade)?.ToString()?.Trim() ?? "",
                                        Estado = GetValue(record, idxUF)?.ToString()?.Trim() ?? "",
                                        CEP = GetValue(record, idxCEP)?.ToString()?.Trim() ?? "",
                                        RG = GetValue(record, idxRG)?.ToString()?.Trim() ?? "",
                                        PrazoPagamento = prazo,
                                        ClienteRevenda = revenda,
                                        TaxaJuros = juros,
                                        GrupoId = grupoId > 0 ? grupoId : (int?)null,
                                        Ativo = true,
                                        DataCadastro = DateTime.Now
                                    };

                                    _clienteDal.Salvar(cliente, idDbf > 0, conn, trans);
                                    if (cliente.Id > maiorId) maiorId = cliente.Id;
                                }
                                catch (Exception exRow)
                                {
                                    falhas++;
                                    string erro = $"Registro {processados}: {exRow.Message}";
                                    logsErros.Add(erro);
                                    File.AppendAllText(logPath, erro + Environment.NewLine);
                                }

                                if (processados % 10 == 0)
                                {
                                    onProgress?.Invoke(new ProgressUpdate 
                                    { 
                                        Current = processados, 
                                        Total = totalRegistros, 
                                        Message = $"Processando: {processados} (Falhas: {falhas})" 
                                    });
                                }
                            }
                            trans.Commit();
                        }
                    }
                }

                if (maiorId > 0)
                {
                    _clienteDal.AtualizarGenerator(maiorId);
                }

                if (falhas > 0)
                {
                    throw new Exception($"Importação concluída com {falhas} falhas. Veja o log em: {logPath}");
                }
            }
        }

        public List<string> ObterColunas(string caminhoDbf)
        {
            using (Stream stream = File.Open(caminhoDbf, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                var reader = new DBFReader(stream);
                return reader.Fields.Select(f => f.Name).ToList();
            }
        }

        private int GetIndex(DBFField[] fields, string campoSistema, Dictionary<string, string>? mapeamento, params string[] defaults)
        {
            // 1. Mapeamento explícito
            if (mapeamento != null && mapeamento.ContainsKey(campoSistema))
            {
                string colunaDbf = mapeamento[campoSistema];
                for (int i = 0; i < fields.Length; i++)
                {
                    if (fields[i].Name.Equals(colunaDbf, StringComparison.OrdinalIgnoreCase))
                        return i;
                }
            }

            // 2. Busca exata
            foreach (var d in defaults)
            {
                for (int i = 0; i < fields.Length; i++)
                {
                    if (fields[i].Name.Equals(d, StringComparison.OrdinalIgnoreCase))
                        return i;
                }
            }

            // 3. Busca por contém
            return FindFieldIndex(fields, defaults);
        }

        private int FindFieldIndex(DBFField[] fields, params string[] names)
        {
            for (int i = 0; i < fields.Length; i++)
            {
                string fieldName = fields[i].Name.ToUpper();
                if (names.Any(n => fieldName.Contains(n.ToUpper())))
                    return i;
            }
            return -1;
        }

        private object? GetValue(object[] record, int index)
        {
            if (index >= 0 && index < record.Length)
                return record[index];
            return null;
        }

        private string Truncar(string valor, int tamanhoMaximo)
        {
            if (string.IsNullOrEmpty(valor)) return "";
            return valor.Length <= tamanhoMaximo ? valor : valor.Substring(0, tamanhoMaximo);
        }
    }
}
