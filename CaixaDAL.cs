using FirebirdSql.Data.FirebirdClient;
using System;
using System.Collections.Generic;

namespace SistemaVendas
{
    public class CaixaDAL
    {
        public void Inserir(MovimentacaoCaixa m, FbTransaction transaction = null)
        {
            try
            {
                FbConnection conn = transaction?.Connection ?? Database.GetConnection();
                bool fecharConexao = transaction == null;
                try
                {
                    if (conn.State != System.Data.ConnectionState.Open) conn.Open();

                    string sql = @"INSERT INTO CAIXA (
                                    TIPO, DESCRICAO, DATA_LANCAMENTO, VALOR,
                                    FORMA_PAGAMENTO, OBSERVACAO, USUARIO_ID, ID_BAIXA
                                ) VALUES (@tipo, @descricao, @data_lancamento, @valor,
                                    @forma_pagamento, @observacao, @usuario_id, @id_baixa)";

                    using (var cmd = new FbCommand(sql, conn, transaction))
                    {
                        cmd.Parameters.AddWithValue("@tipo", m.Tipo);
                        cmd.Parameters.AddWithValue("@descricao", m.Descricao);
                        cmd.Parameters.AddWithValue("@data_lancamento", m.DataLancamento);
                        cmd.Parameters.AddWithValue("@valor", m.Valor);
                        cmd.Parameters.AddWithValue("@forma_pagamento", m.FormaPagamento);
                        cmd.Parameters.AddWithValue("@observacao", m.Observacao ?? "");
                        cmd.Parameters.AddWithValue("@usuario_id", Sessao.UsuarioId);
                        cmd.Parameters.AddWithValue("@id_baixa", (object)m.IdBaixa ?? DBNull.Value);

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
                throw new Exception("Erro ao inserir lançamento de caixa: " + ex.Message);
            }
        }

        public List<MovimentacaoCaixa> ListarPorPeriodo(DateTime inicio, DateTime fim)
        {
            var lista = new List<MovimentacaoCaixa>();
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql = @"SELECT * FROM CAIXA 
                                    WHERE DATA_LANCAMENTO BETWEEN @inicio AND @fim 
                                    ORDER BY DATA_LANCAMENTO ASC, ID ASC";

                    using (var cmd = new FbCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@inicio", inicio.Date);
                        cmd.Parameters.AddWithValue("@fim", fim.Date);

                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                lista.Add(new MovimentacaoCaixa
                                {
                                    Id = Convert.ToInt32(reader["ID"]),
                                    Tipo = reader["TIPO"].ToString(),
                                    Descricao = reader["DESCRICAO"].ToString(),
                                    DataLancamento = Convert.ToDateTime(reader["DATA_LANCAMENTO"]),
                                    Valor = Convert.ToDecimal(reader["VALOR"]),
                                    FormaPagamento = reader["FORMA_PAGAMENTO"].ToString(),
                                    Observacao = reader["OBSERVACAO"].ToString(),
                                    UsuarioId = reader["USUARIO_ID"] != DBNull.Value ? Convert.ToInt32(reader["USUARIO_ID"]) : (int?)null
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception("Erro ao listar movimentação de caixa: " + ex.Message);
            }
            return lista;
        }

        public void Excluir(int id)
        {
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql = "DELETE FROM CAIXA WHERE ID = @id";
                    using (var cmd = new FbCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception("Erro ao excluir lançamento de caixa: " + ex.Message);
            }
        }

        public void ExcluirPorObservacao(string termo)
        {
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    // Usando UPPER para garantir que a busca case-insensitive funcione em todos os ambientes
                    string sql = "DELETE FROM CAIXA WHERE UPPER(OBSERVACAO) LIKE @termo";
                    using (var cmd = new FbCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@termo", "%" + termo.ToUpper() + "%");
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception("Erro ao excluir lançamentos de caixa por observação: " + ex.Message);
            }
        }
    }
}
