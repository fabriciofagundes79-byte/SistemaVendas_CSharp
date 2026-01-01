using FirebirdSql.Data.FirebirdClient;
using System;
using System.Collections.Generic;

// Alias para evitar ambiguidade com System.Windows.Forms
using MessageBox = System.Windows.MessageBox;

namespace SistemaVendas
{
    public class TipoDespesaDAL
    {
        public List<TipoDespesa> ListarTodos(bool apenasAtivos = true)
        {
            var lista = new List<TipoDespesa>();
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql = "SELECT ID, NOME, DESCRICAO, ATIVO FROM TIPO_DESPESAS";
                    if (apenasAtivos) sql += " WHERE ATIVO = 1";
                    sql += " ORDER BY NOME";

                    using (var cmd = new FbCommand(sql, conn))
                    {
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                lista.Add(new TipoDespesa
                                {
                                    Id = reader.GetInt32(0),
                                    Nome = reader.GetString(1),
                                    Descricao = reader.IsDBNull(2) ? "" : reader.GetString(2),
                                    Ativo = !reader.IsDBNull(3) && Convert.ToInt32(reader.GetValue(3)) == 1
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao listar tipos de despesas: " + ex.Message);
            }
            return lista;
        }

        public bool Salvar(TipoDespesa t)
        {
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql;
                    if (t.Id > 0)
                    {
                        sql = "UPDATE TIPO_DESPESAS SET NOME = @nome, DESCRICAO = @desc, ATIVO = @ativo WHERE ID = @id";
                    }
                    else
                    {
                        sql = "INSERT INTO TIPO_DESPESAS (NOME, DESCRICAO, ATIVO) VALUES (@nome, @desc, @ativo) RETURNING ID";
                    }

                    using (var cmd = new FbCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@nome", t.Nome);
                        cmd.Parameters.AddWithValue("@desc", (object)t.Descricao ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@ativo", t.Ativo ? 1 : 0);

                        if (t.Id > 0)
                        {
                            cmd.Parameters.AddWithValue("@id", t.Id);
                            cmd.ExecuteNonQuery();
                        }
                        else
                        {
                            t.Id = Convert.ToInt32(cmd.ExecuteScalar());
                        }
                    }
                    return true;
                }
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show("Erro ao salvar tipo de despesa: " + ex.Message);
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
                    string sql = "UPDATE TIPO_DESPESAS SET ATIVO = 0 WHERE ID = @id";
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
                MessageBox.Show("Erro ao excluir tipo de despesa: " + ex.Message);
                return false;
            }
        }
    }
}
