using FirebirdSql.Data.FirebirdClient;
using System;
using System.Collections.Generic;
using MessageBox = System.Windows.MessageBox;

namespace SistemaVendas
{
    public class GrupoProdutoDAL
    {
        public List<GrupoProduto> ListarTodos()
        {
            return Buscar("");
        }

        public List<GrupoProduto> Buscar(string termo)
        {
            var lista = new List<GrupoProduto>();
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql = "SELECT ID, NOME, DESCRICAO, DATA_CADASTRO FROM GRUPOS_PRODUTOS";
                    
                    if (!string.IsNullOrWhiteSpace(termo))
                    {
                        sql += " WHERE NOME LIKE @termo OR DESCRICAO LIKE @termo";
                    }

                    sql += " ORDER BY NOME";

                    using (var cmd = new FbCommand(sql, conn))
                    {
                        if (!string.IsNullOrWhiteSpace(termo))
                        {
                            cmd.Parameters.AddWithValue("@termo", "%" + termo + "%");
                        }

                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                lista.Add(new GrupoProduto
                                {
                                    Id = reader.GetInt32(0),
                                    Nome = reader.IsDBNull(1) ? "" : reader.GetString(1),
                                    Descricao = reader.IsDBNull(2) ? "" : reader.GetString(2),
                                    DataCadastro = reader.IsDBNull(3) ? null : (DateTime?)reader.GetDateTime(3)
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao buscar grupos de produtos: " + ex.Message);
            }
            return lista;
        }

        public bool Salvar(GrupoProduto g)
        {
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql;
                    if (g.Id > 0)
                    {
                        sql = "UPDATE GRUPOS_PRODUTOS SET NOME=@nome, DESCRICAO=@descricao WHERE ID=@id";
                    }
                    else
                    {
                        sql = "INSERT INTO GRUPOS_PRODUTOS (NOME, DESCRICAO, DATA_CADASTRO) VALUES (@nome, @descricao, @data_cad) RETURNING ID";
                    }

                    using (var cmd = new FbCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@nome", g.Nome ?? "");
                        cmd.Parameters.AddWithValue("@descricao", g.Descricao ?? "");

                        if (g.Id > 0)
                        {
                            cmd.Parameters.AddWithValue("@id", g.Id);
                            cmd.ExecuteNonQuery();
                        }
                        else
                        {
                            cmd.Parameters.AddWithValue("@data_cad", DateTime.Now);
                            g.Id = Convert.ToInt32(cmd.ExecuteScalar());
                        }
                    }
                    return true;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao salvar grupo de produtos: " + ex.Message);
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
                    string sql = "DELETE FROM GRUPOS_PRODUTOS WHERE ID = @id";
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
                MessageBox.Show("Erro ao excluir grupo de produtos: " + ex.Message);
                return false;
            }
        }
    }
}
