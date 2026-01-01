using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ClosedXML.Excel;

namespace SistemaVendas
{
    public class ImportacaoExcelService
    {
        private ClienteDAL _clienteDal = new ClienteDAL();

        public struct ProgressUpdate
        {
            public int Current;
            public int Total;
            public string Message;
        }

        public void ImportarClientes(string caminhoExcel, Dictionary<string, string>? mapeamentoPersonalizado = null, Action<ProgressUpdate>? onProgress = null)
        {
            if (!File.Exists(caminhoExcel))
                throw new FileNotFoundException("Arquivo Excel não encontrado.", caminhoExcel);

            // 1. Limpar a tabela antes de importar
            onProgress?.Invoke(new ProgressUpdate { Message = "Limpando tabela de clientes..." });
            _clienteDal.LimparTabela();

            // 2. Abrir o arquivo Excel
            using (var workbook = new XLWorkbook(caminhoExcel))
            {
                var worksheet = workbook.Worksheets.First();
                var rows = worksheet.RowsUsed().Skip(1).ToList(); // Materializa para saber o total real
                var headerRow = worksheet.Row(1);
                
                int totalRegistros = rows.Count;
                onProgress?.Invoke(new ProgressUpdate { Current = 0, Total = totalRegistros, Message = "Iniciando importação..." });

                int processados = 0;
                int falhas = 0;
                int maiorId = 0;
                var logsErros = new List<string>();
                string logPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "log_importacao_excel.txt");

                // Mapeamento de colunas (Nome da Coluna -> Índice 1-based)
                var colunas = new Dictionary<string, int>();
                foreach (var cell in headerRow.CellsUsed())
                {
                    string colName = cell.Value.ToString().Trim().ToUpper();
                    if (!string.IsNullOrEmpty(colName) && !colunas.ContainsKey(colName))
                        colunas[colName] = cell.Address.ColumnNumber;
                }

                int idxId = GetColumnIndex(colunas, "Id", mapeamentoPersonalizado, "COD_CLI", "ID", "CODIGO", "ID_CLIENTE");
                int idxNome = GetColumnIndex(colunas, "Nome", mapeamentoPersonalizado, "NOM_CLI", "NOME", "NOME_CLIENTE", "RAZAO_SOCIAL");
                int idxApelido = GetColumnIndex(colunas, "Apelido", mapeamentoPersonalizado, "APELID_CLI", "APELIDO", "FANTASIA", "NOME_FANTASIA");
                int idxDoc = GetColumnIndex(colunas, "Documento", mapeamentoPersonalizado, "CPF", "CNPJ", "DOCUMENTO", "CPF_CNPJ");
                int idxTel = GetColumnIndex(colunas, "Telefone", mapeamentoPersonalizado, "TELEFONE", "TEL", "FONE", "CELULAR", "CLIFON1");
                int idxEmail = GetColumnIndex(colunas, "Email", mapeamentoPersonalizado, "EMAIL", "E-MAIL", "CONTATO_EMAIL");
                int idxEnd = GetColumnIndex(colunas, "Endereco", mapeamentoPersonalizado, "RUA", "ENDERECO", "LOGRADOURO", "RUA_COB");
                int idxBairro = GetColumnIndex(colunas, "Bairro", mapeamentoPersonalizado, "BAIRRO", "BAIRRO_COB");
                int idxCidade = GetColumnIndex(colunas, "Cidade", mapeamentoPersonalizado, "CIDADE", "CIDADE_COB");
                int idxUF = GetColumnIndex(colunas, "Estado", mapeamentoPersonalizado, "UF", "ESTADO", "UF_COB");
                int idxCEP = GetColumnIndex(colunas, "CEP", mapeamentoPersonalizado, "CEP", "CEP_COB");
                int idxRG = GetColumnIndex(colunas, "RG", mapeamentoPersonalizado, "RG", "IE", "INSCRICAO", "INSC_EST");
                int idxPrazo = GetColumnIndex(colunas, "Prazo", mapeamentoPersonalizado, "PRAZO", "PRAZO_PAGAMENTO");
                int idxRevenda = GetColumnIndex(colunas, "Revenda", mapeamentoPersonalizado, "REVENDA", "CLIENTE_REVENDA");
                int idxJuros = GetColumnIndex(colunas, "Juros", mapeamentoPersonalizado, "JUROS", "TAXA_JUROS");
                int idxGrupo = GetColumnIndex(colunas, "Grupo", mapeamentoPersonalizado, "GRUPO", "ID_GRUPO", "GRUPO_ID");

                // Log do mapeamento para depuração
                File.AppendAllText(logPath, $"--- Início da Importação: {DateTime.Now} ---{Environment.NewLine}");
                File.AppendAllText(logPath, $"Colunas Mapeadas: {Environment.NewLine}");
                File.AppendAllText(logPath, $"Nome: {idxNome}, Doc: {idxDoc}, Email: {idxEmail}, Tel: {idxTel}, End: {idxEnd}{Environment.NewLine}");
                File.AppendAllText(logPath, $"---{Environment.NewLine}");

                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    
                    int batchSize = 100;
                    for (int i = 0; i < rows.Count; i += batchSize)
                    {
                        var batch = rows.Skip(i).Take(batchSize);
                        using (var trans = conn.BeginTransaction())
                        {
                            foreach (var row in batch)
                            {
                                processados++;
                                try
                                {
                                    int idExcel = 0;
                                    if (idxId > 0)
                                    {
                                        var valId = row.Cell(idxId).Value;
                                        if (!valId.IsBlank) int.TryParse(valId.ToString(), out idExcel);
                                    }

                                    string valPrazo = GetCellValue(row, idxPrazo) ?? "";
                                    int prazo = 0;
                                    if (int.TryParse(valPrazo, out int p)) prazo = p;
                                    else if (valPrazo.ToUpper() == "SIM") prazo = 30;

                                    string valRevenda = GetCellValue(row, idxRevenda) ?? "";
                                    bool revenda = valRevenda.ToUpper() == "SIM" || valRevenda.ToUpper() == "S" || valRevenda == "1";

                                    string valJuros = GetCellValue(row, idxJuros) ?? "0";
                                    decimal.TryParse(valJuros, out decimal juros);

                                    int grupoId = 0;
                                    string valGrupo = GetCellValue(row, idxGrupo) ?? "";
                                    int.TryParse(valGrupo, out grupoId);

                                    var cliente = new Cliente
                                    {
                                        Id = idExcel,
                                        Nome = GetCellValue(row, idxNome) ?? "SEM NOME",
                                        Apelido = GetCellValue(row, idxApelido) ?? "",
                                        Documento = GetCellValue(row, idxDoc) ?? "",
                                        Telefone = GetCellValue(row, idxTel) ?? "",
                                        Email = GetCellValue(row, idxEmail) ?? "",
                                        Endereco = GetCellValue(row, idxEnd) ?? "",
                                        Bairro = GetCellValue(row, idxBairro) ?? "",
                                        Cidade = GetCellValue(row, idxCidade) ?? "",
                                        Estado = GetCellValue(row, idxUF) ?? "",
                                        CEP = GetCellValue(row, idxCEP) ?? "",
                                        RG = GetCellValue(row, idxRG) ?? "",
                                        PrazoPagamento = prazo,
                                        ClienteRevenda = revenda,
                                        TaxaJuros = juros,
                                        GrupoId = grupoId > 0 ? grupoId : (int?)null,
                                        Ativo = true,
                                        DataCadastro = DateTime.Now
                                    };

                                    _clienteDal.Salvar(cliente, idExcel > 0, conn, trans);
                                    if (cliente.Id > maiorId) maiorId = cliente.Id;
                                }
                                catch (Exception exRow)
                                {
                                    falhas++;
                                    string erro = $"Linha {processados + 1}: {exRow.Message}";
                                    logsErros.Add(erro);
                                    File.AppendAllText(logPath, erro + Environment.NewLine);
                                }

                                if (processados % 10 == 0)
                                {
                                    onProgress?.Invoke(new ProgressUpdate 
                                    { 
                                        Current = processados, 
                                        Total = totalRegistros, 
                                        Message = $"Processando: {processados}/{totalRegistros} (Falhas: {falhas})" 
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

        public List<string> ObterColunas(string caminhoExcel)
        {
            using (var workbook = new XLWorkbook(caminhoExcel))
            {
                var worksheet = workbook.Worksheets.First();
                var headerRow = worksheet.Row(1);
                return headerRow.CellsUsed().Select(c => c.Value.ToString()).ToList();
            }
        }

        private int GetColumnIndex(Dictionary<string, int> colunas, string campoSistema, Dictionary<string, string>? mapeamento, params string[] defaults)
        {
            // 1. Mapeamento explícito (se fornecido)
            if (mapeamento != null && mapeamento.ContainsKey(campoSistema))
            {
                string colunaExcel = mapeamento[campoSistema];
                if (colunas.ContainsKey(colunaExcel.ToUpper()))
                    return colunas[colunaExcel.ToUpper()];
            }

            // 2. Busca exata pelos nomes padrões
            foreach (var d in defaults)
            {
                if (colunas.ContainsKey(d.ToUpper()))
                    return colunas[d.ToUpper()];
            }

            // 3. Busca por contém (mais flexível)
            foreach (var d in defaults)
            {
                var match = colunas.Keys.FirstOrDefault(k => k.Contains(d.ToUpper()));
                if (match != null) return colunas[match];
            }

            return -1;
        }

        private string? GetCellValue(IXLRow row, int index)
        {
            if (index <= 0) return null;
            var val = row.Cell(index).Value;
            return val.IsBlank ? null : val.ToString().Trim();
        }

        private string Truncar(string? valor, int tamanhoMaximo)
        {
            if (string.IsNullOrEmpty(valor)) return "";
            return valor.Length <= tamanhoMaximo ? valor : valor.Substring(0, tamanhoMaximo);
        }
    }
}
