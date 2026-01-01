using FirebirdSql.Data.FirebirdClient;
using System;
using System.Collections.Generic;

// Alias para evitar ambiguidade com System.Windows.Forms
using MessageBox = System.Windows.MessageBox;

namespace SistemaVendas
{
    public class DespesaDAL
    {
        public int ContarVencidas()
        {
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql = "SELECT COUNT(*) FROM DESPESAS WHERE STATUS = 'PENDENTE' AND DATA_VENCIMENTO < @hoje";
                    using (var cmd = new FbCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@hoje", DateTime.Now.Date);
                        return Convert.ToInt32(cmd.ExecuteScalar());
                    }
                }
            }
            catch { return 0; }
        }

        public Dictionary<string, decimal> GetTotaisPorTipo(DateTime inicio, DateTime fim)
        {
            var totais = new Dictionary<string, decimal>();
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql = @"
                        SELECT T.NOME AS TIPO, SUM(D.VALOR) AS TOTAL
                        FROM DESPESAS D
                        JOIN TIPO_DESPESAS T ON D.ID_TIPO = T.ID
                        WHERE D.DATA_VENCIMENTO BETWEEN @inicio AND @fim
                        GROUP BY T.NOME";

                    using (var cmd = new FbCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@inicio", inicio);
                        cmd.Parameters.AddWithValue("@fim", fim);

                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                totais.Add(reader["TIPO"].ToString(), Convert.ToDecimal(reader["TOTAL"]));
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao obter totais por tipo: " + ex.Message);
            }
            return totais;
        }

        public List<Despesa> ListarTodas(string filtroStatus = null, string termoPesquisa = null)
        {
            var lista = new List<Despesa>();
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql = @"
                        SELECT D.*, T.NOME AS TIPO_NOME 
                        FROM DESPESAS D
                        LEFT JOIN TIPO_DESPESAS T ON D.ID_TIPO = T.ID
                        WHERE 1=1";

                    if (!string.IsNullOrEmpty(filtroStatus) && filtroStatus != "TODAS")
                    {
                        sql += " AND D.STATUS = @status";
                    }

                    if (!string.IsNullOrEmpty(termoPesquisa))
                    {
                        sql += " AND (UPPER(D.BENEFICIARIO) LIKE @termo OR UPPER(D.OBSERVACAO) LIKE @termo)";
                    }

                    sql += " ORDER BY D.DATA_VENCIMENTO DESC, D.ID DESC";

                    using (var cmd = new FbCommand(sql, conn))
                    {
                        if (!string.IsNullOrEmpty(filtroStatus) && filtroStatus != "TODAS")
                        {
                            cmd.Parameters.AddWithValue("@status", filtroStatus);
                        }

                        if (!string.IsNullOrEmpty(termoPesquisa))
                        {
                            cmd.Parameters.AddWithValue("@termo", "%" + termoPesquisa.ToUpper() + "%");
                        }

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
                System.Windows.MessageBox.Show("Erro ao listar despesas: " + ex.Message);
            }
            return lista;
        }

        public bool Salvar(Despesa d)
        {
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql;
                    if (d.Id > 0)
                    {
                        sql = @"UPDATE DESPESAS SET 
                                BENEFICIARIO=@ben, DATA_LANCAMENTO=@data_lan, DATA_VENCIMENTO=@data_ven,
                                VALOR=@valor, VALOR_PAGO=@valor_pago, DATA_PAGAMENTO=@data_pag,
                                STATUS=@status, FORMA_PAGAMENTO=@forma, OBSERVACAO=@obs,
                                USUARIO_ID=@user_id, ID_TIPO=@id_tipo, DESCONTO=@desc, JUROS=@juros
                                WHERE ID=@id";
                    }
                    else
                    {
                        sql = @"INSERT INTO DESPESAS (
                                BENEFICIARIO, DATA_LANCAMENTO, DATA_VENCIMENTO,
                                VALOR, VALOR_PAGO, DATA_PAGAMENTO, STATUS, 
                                FORMA_PAGAMENTO, OBSERVACAO, USUARIO_ID, ID_TIPO,
                                DESCONTO, JUROS
                                ) VALUES (@ben, @data_lan, @data_ven, @valor, @valor_pago, @data_pag,
                                @status, @forma, @obs, @user_id, @id_tipo, @desc, @juros)
                                RETURNING ID";
                    }

                    using (var cmd = new FbCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@ben", d.Beneficiario);
                        cmd.Parameters.AddWithValue("@data_lan", d.DataLancamento);
                        cmd.Parameters.AddWithValue("@data_ven", d.DataVencimento);
                        cmd.Parameters.AddWithValue("@valor", d.Valor);
                        cmd.Parameters.AddWithValue("@valor_pago", d.ValorPago);
                        cmd.Parameters.AddWithValue("@data_pag", (object)d.DataPagamento ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@status", d.Status);
                        cmd.Parameters.AddWithValue("@forma", (object)d.FormaPagamento ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@obs", (object)d.Observacao ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@user_id", (object)d.UsuarioId ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@id_tipo", d.IdTipo);
                        cmd.Parameters.AddWithValue("@desc", d.Desconto);
                        cmd.Parameters.AddWithValue("@juros", d.Juros);

                        if (d.Id > 0)
                        {
                            cmd.Parameters.AddWithValue("@id", d.Id);
                            cmd.ExecuteNonQuery();
                        }
                        else
                        {
                            d.Id = Convert.ToInt32(cmd.ExecuteScalar());
                        }
                    }
                    return true;
                }
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show("Erro ao salvar despesa: " + ex.Message);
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
                    string sql = "DELETE FROM DESPESAS WHERE ID = @id";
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
                MessageBox.Show("Erro ao excluir despesa: " + ex.Message);
                return false;
            }
        }

        private Despesa MapReader(FbDataReader reader)
        {
            var d = new Despesa
            {
                Id = Convert.ToInt32(reader["ID"]),
                Beneficiario = reader["BENEFICIARIO"].ToString() ?? "",
                DataLancamento = Convert.ToDateTime(reader["DATA_LANCAMENTO"]),
                DataVencimento = Convert.ToDateTime(reader["DATA_VENCIMENTO"]),
                Valor = Convert.ToDecimal(reader["VALOR"]),
                ValorPago = reader["VALOR_PAGO"] == DBNull.Value ? 0 : Convert.ToDecimal(reader["VALOR_PAGO"]),
                DataPagamento = reader["DATA_PAGAMENTO"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["DATA_PAGAMENTO"]),
                Status = reader["STATUS"].ToString() ?? "PENDENTE",
                FormaPagamento = reader["FORMA_PAGAMENTO"].ToString() ?? "",
                Observacao = reader["OBSERVACAO"].ToString() ?? "",
                UsuarioId = reader["USUARIO_ID"] == DBNull.Value ? (int?)null : Convert.ToInt32(reader["USUARIO_ID"]),
                IdTipo = Convert.ToInt32(reader["ID_TIPO"]),
                Desconto = reader["DESCONTO"] == DBNull.Value ? 0 : Convert.ToDecimal(reader["DESCONTO"]),
                Juros = reader["JUROS"] == DBNull.Value ? 0 : Convert.ToDecimal(reader["JUROS"]),
                NomeTipo = reader["TIPO_NOME"].ToString() ?? ""
            };
            return d;
        }
    }
}
