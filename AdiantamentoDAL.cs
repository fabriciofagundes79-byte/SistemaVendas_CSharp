using FirebirdSql.Data.FirebirdClient;
using System;
using System.Collections.Generic;

// Alias para evitar ambiguidade com System.Windows.Forms
using MessageBox = System.Windows.MessageBox;

namespace SistemaVendas
{
    public class AdiantamentoDAL
    {
        public List<AdiantamentoSalarial> ListarTodos(string status = null, int? funcionarioId = null)
        {
            var lista = new List<AdiantamentoSalarial>();
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql = @"
                        SELECT v.*, f.NOME as NOME_FUNCIONARIO
                        FROM VALES_FUNCIONARIOS v
                        INNER JOIN FUNCIONARIOS f ON v.ID_FUNCIONARIO = f.ID_FUNCIONARIO
                        WHERE 1=1";

                    if (!string.IsNullOrEmpty(status))
                    {
                        sql += " AND v.STATUS = @status";
                    }

                    if (funcionarioId.HasValue)
                    {
                        sql += " AND v.ID_FUNCIONARIO = @func_id";
                    }

                    sql += " ORDER BY v.DATA_SOLICITACAO DESC, v.ID_VALE DESC";

                    using (var cmd = new FbCommand(sql, conn))
                    {
                        if (!string.IsNullOrEmpty(status))
                            cmd.Parameters.AddWithValue("@status", status);
                        
                        if (funcionarioId.HasValue)
                            cmd.Parameters.AddWithValue("@func_id", funcionarioId.Value);

                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                lista.Add(MapReader(reader));
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao listar adiantamentos: " + ex.Message);
            }
            return lista;
        }

        public bool Salvar(AdiantamentoSalarial a)
        {
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql;
                    if (a.Id > 0)
                    {
                        sql = @"UPDATE VALES_FUNCIONARIOS SET 
                                ID_FUNCIONARIO=@func_id, VALOR=@valor, DATA_SOLICITACAO=@data_sol,
                                STATUS=@status, OBSERVACOES=@obs, USUARIO_ID=@user_id,
                                DATA_PAGAMENTO=@data_pag
                                WHERE ID_VALE=@id";
                    }
                    else
                    {
                        sql = @"INSERT INTO VALES_FUNCIONARIOS (
                                ID_FUNCIONARIO, VALOR, DATA_SOLICITACAO, STATUS, 
                                OBSERVACOES, USUARIO_ID
                                ) VALUES (@func_id, @valor, @data_sol, @status, 
                                @obs, @user_id) RETURNING ID_VALE";
                    }

                    using (var cmd = new FbCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@func_id", a.FuncionarioId);
                        cmd.Parameters.AddWithValue("@valor", a.Valor);
                        cmd.Parameters.AddWithValue("@data_sol", a.DataSolicitacao);
                        cmd.Parameters.AddWithValue("@status", a.Status);
                        cmd.Parameters.AddWithValue("@obs", (object)a.Observacoes ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@user_id", (object)a.UsuarioId ?? DBNull.Value);

                        if (a.Id > 0)
                        {
                            cmd.Parameters.AddWithValue("@data_pag", (object)a.DataPagamento ?? DBNull.Value);
                            cmd.Parameters.AddWithValue("@id", a.Id);
                            cmd.ExecuteNonQuery();
                        }
                        else
                        {
                            a.Id = Convert.ToInt32(cmd.ExecuteScalar());
                        }
                    }
                    return true;
                }
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show("Erro ao salvar adiantamento: " + ex.Message);
                return false;
            }
        }

        public bool Baixar(int valeId, DateTime dataPagamento)
        {
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql = "UPDATE VALES_FUNCIONARIOS SET STATUS = 'PAGO', DATA_PAGAMENTO = @data WHERE ID_VALE = @id";
                    using (var cmd = new FbCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@data", dataPagamento);
                        cmd.Parameters.AddWithValue("@id", valeId);
                        cmd.ExecuteNonQuery();
                    }
                    return true;
                }
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show("Erro ao baixar adiantamento: " + ex.Message);
                return false;
            }
        }

        public bool Excluir(int id)
        {
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql = "DELETE FROM VALES_FUNCIONARIOS WHERE ID_VALE = @id";
                    using (var cmd = new FbCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        cmd.ExecuteNonQuery();
                    }
                    return true;
                }
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show("Erro ao excluir adiantamento: " + ex.Message);
                return false;
            }
        }

        private AdiantamentoSalarial MapReader(FbDataReader reader)
        {
            return new AdiantamentoSalarial
            {
                Id = Convert.ToInt32(reader["ID_VALE"]),
                FuncionarioId = Convert.ToInt32(reader["ID_FUNCIONARIO"]),
                NomeFuncionario = reader["NOME_FUNCIONARIO"].ToString() ?? "",
                Valor = Convert.ToDecimal(reader["VALOR"]),
                DataSolicitacao = Convert.ToDateTime(reader["DATA_SOLICITACAO"]),
                DataPagamento = reader["DATA_PAGAMENTO"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["DATA_PAGAMENTO"]),
                Status = reader["STATUS"].ToString() ?? "PENDENTE",
                Observacoes = reader["OBSERVACOES"].ToString(),
                UsuarioId = reader["USUARIO_ID"] == DBNull.Value ? (int?)null : Convert.ToInt32(reader["USUARIO_ID"])
            };
        }
    }
}
