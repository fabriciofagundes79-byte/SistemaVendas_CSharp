using System;
using System.Collections.Generic;
using FirebirdSql.Data.FirebirdClient;

namespace SistemaVendas
{
    public class ContasPagarDAL
    {
        public int Inserir(ContasPagar cp)
        {
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql = @"
                        INSERT INTO CONTAS_PAGAR (
                            ID_NOTA_FORNECEDOR, ID_FORNECEDOR, DATA_LANCAMENTO,
                            DATA_VENCIMENTO, VALOR_ORIGINAL, STATUS,
                            FORMA_PAGAMENTO, OBSERVACAO, USUARIO_ID
                        ) VALUES (@id_nota, @id_forn, @data_lan, @data_ven, @valor, @status, @forma, @obs, @usuario)
                        RETURNING ID";

                    using (var cmd = new FbCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@id_nota", (object?)cp.IdNotaFornecedor ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@id_forn", cp.IdFornecedor);
                        cmd.Parameters.AddWithValue("@data_lan", cp.DataLancamento);
                        cmd.Parameters.AddWithValue("@data_ven", cp.DataVencimento);
                        cmd.Parameters.AddWithValue("@valor", cp.ValorOriginal);
                        cmd.Parameters.AddWithValue("@status", cp.Status);
                        cmd.Parameters.AddWithValue("@forma", cp.FormaPagamento);
                        cmd.Parameters.AddWithValue("@obs", (object?)cp.Observacao ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@usuario", cp.UsuarioId);

                        return Convert.ToInt32(cmd.ExecuteScalar());
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"Erro ao inserir conta a pagar: {ex.Message}");
            }
        }

        public void ExcluirPorNota(int idNota, FbTransaction? trans = null)
        {
            try
            {
                FbConnection conn = trans?.Connection ?? Database.GetConnection();
                bool fecharConexao = trans == null;
                try
                {
                    if (conn.State != System.Data.ConnectionState.Open) conn.Open();

                    string sql = "DELETE FROM CONTAS_PAGAR WHERE ID_NOTA_FORNECEDOR = @id_nota";
                    using (var cmd = new FbCommand(sql, conn, trans))
                    {
                        cmd.Parameters.AddWithValue("@id_nota", idNota);
                        cmd.ExecuteNonQuery();
                    }
                }
                finally
                {
                    if (fecharConexao) conn.Dispose();
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"Erro ao excluir contas da nota: {ex.Message}");
            }
        }

        public bool TemContasPagas(int idNota)
        {
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql = "SELECT COUNT(*) FROM CONTAS_PAGAR WHERE ID_NOTA_FORNECEDOR = @id_nota AND STATUS = 'PAGO'";
                    using (var cmd = new FbCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@id_nota", idNota);
                        return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
                    }
                }
            }
            catch { return false; }
        }

        public List<ContasPagar> ListarPorNota(int idNota)
        {
            var lista = new List<ContasPagar>();
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql = "SELECT * FROM CONTAS_PAGAR WHERE ID_NOTA_FORNECEDOR = @id_nota ORDER BY DATA_VENCIMENTO";
                    using (var cmd = new FbCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@id_nota", idNota);
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                lista.Add(new ContasPagar
                                {
                                    Id = reader.GetInt32(reader.GetOrdinal("ID")),
                                    IdNotaFornecedor = reader.GetInt32(reader.GetOrdinal("ID_NOTA_FORNECEDOR")),
                                    IdFornecedor = reader.GetInt32(reader.GetOrdinal("ID_FORNECEDOR")),
                                    DataLancamento = reader.GetDateTime(reader.GetOrdinal("DATA_LANCAMENTO")),
                                    DataVencimento = reader.GetDateTime(reader.GetOrdinal("DATA_VENCIMENTO")),
                                    ValorOriginal = reader.GetDecimal(reader.GetOrdinal("VALOR_ORIGINAL")),
                                    Status = reader.GetString(reader.GetOrdinal("STATUS")),
                                    FormaPagamento = reader.IsDBNull(reader.GetOrdinal("FORMA_PAGAMENTO")) ? "" : reader.GetString(reader.GetOrdinal("FORMA_PAGAMENTO")),
                                    Observacao = reader.IsDBNull(reader.GetOrdinal("OBSERVACAO")) ? "" : reader.GetString(reader.GetOrdinal("OBSERVACAO")),
                                    UsuarioId = reader.GetInt32(reader.GetOrdinal("USUARIO_ID"))
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"Erro ao listar contas da nota: {ex.Message}");
            }
            return lista;
        }

        public void BaixarConta(int id, decimal valorPago, string status, DateTime dataPagamento, string formaPagamento, string observacao)
        {
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql = @"UPDATE CONTAS_PAGAR 
                                 SET VALOR_PAGO = COALESCE(VALOR_PAGO, 0) + @valorPago,
                                     STATUS = @status,
                                     DATA_PAGAMENTO = @dataPagamento,
                                     FORMA_PAGAMENTO = @formaPagamento,
                                     OBSERVACAO = @observacao
                                 WHERE ID = @id";

                    using (var cmd = new FbCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        cmd.Parameters.AddWithValue("@valorPago", valorPago);
                        cmd.Parameters.AddWithValue("@status", status);
                        cmd.Parameters.AddWithValue("@dataPagamento", dataPagamento);
                        cmd.Parameters.AddWithValue("@formaPagamento", formaPagamento);
                        cmd.Parameters.AddWithValue("@observacao", observacao ?? "");

                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception("Erro ao baixar conta a pagar: " + ex.Message);
            }
        }

        public List<ContasPagar> ListarPorFiltros(int? fornecedorId, string status, DateTime? dataIni, DateTime? dataFim)
        {
            var lista = new List<ContasPagar>();
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql = @"SELECT cp.*, f.RAZAO_SOCIAL as NOME_FORNECEDOR
                                 FROM CONTAS_PAGAR cp
                                 LEFT JOIN FORNECEDORES f ON f.ID = cp.ID_FORNECEDOR
                                 WHERE 1=1 ";

                    if (fornecedorId.HasValue) sql += " AND cp.ID_FORNECEDOR = @fornId ";
                    if (!string.IsNullOrEmpty(status) && status != "TODAS") sql += " AND cp.STATUS = @status ";
                    if (dataIni.HasValue) sql += " AND cp.DATA_VENCIMENTO >= @dataIni ";
                    if (dataFim.HasValue) sql += " AND cp.DATA_VENCIMENTO <= @dataFim ";

                    sql += " ORDER BY cp.DATA_VENCIMENTO";

                    using (var cmd = new FbCommand(sql, conn))
                    {
                        if (fornecedorId.HasValue) cmd.Parameters.AddWithValue("@fornId", fornecedorId.Value);
                        if (!string.IsNullOrEmpty(status) && status != "TODAS") cmd.Parameters.AddWithValue("@status", status);
                        if (dataIni.HasValue) cmd.Parameters.AddWithValue("@dataIni", dataIni.Value.Date);
                        if (dataFim.HasValue) cmd.Parameters.AddWithValue("@dataFim", dataFim.Value.Date);

                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                lista.Add(new ContasPagar
                                {
                                    Id = reader.GetInt32(reader.GetOrdinal("ID")),
                                    IdNotaFornecedor = reader.IsDBNull(reader.GetOrdinal("ID_NOTA_FORNECEDOR")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("ID_NOTA_FORNECEDOR")),
                                    IdFornecedor = reader.GetInt32(reader.GetOrdinal("ID_FORNECEDOR")),
                                    NomeFornecedor = reader.IsDBNull(reader.GetOrdinal("NOME_FORNECEDOR")) ? "" : reader.GetString(reader.GetOrdinal("NOME_FORNECEDOR")),
                                    DataLancamento = reader.GetDateTime(reader.GetOrdinal("DATA_LANCAMENTO")),
                                    DataVencimento = reader.GetDateTime(reader.GetOrdinal("DATA_VENCIMENTO")),
                                    DataPagamento = reader.IsDBNull(reader.GetOrdinal("DATA_PAGAMENTO")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("DATA_PAGAMENTO")),
                                    ValorOriginal = reader.GetDecimal(reader.GetOrdinal("VALOR_ORIGINAL")),
                                    ValorPago = reader.IsDBNull(reader.GetOrdinal("VALOR_PAGO")) ? 0 : reader.GetDecimal(reader.GetOrdinal("VALOR_PAGO")),
                                    Status = reader.GetString(reader.GetOrdinal("STATUS")),
                                    FormaPagamento = reader.IsDBNull(reader.GetOrdinal("FORMA_PAGAMENTO")) ? "" : reader.GetString(reader.GetOrdinal("FORMA_PAGAMENTO")),
                                    Observacao = reader.IsDBNull(reader.GetOrdinal("OBSERVACAO")) ? "" : reader.GetString(reader.GetOrdinal("OBSERVACAO"))
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"Erro ao listar contas a pagar: {ex.Message}");
            }
            return lista;
        }
    }
}
