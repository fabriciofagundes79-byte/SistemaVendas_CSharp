using FirebirdSql.Data.FirebirdClient;
using System;
using System.Collections.Generic;
using MessageBox = System.Windows.MessageBox;

namespace SistemaVendas
{
    public class GrupoClienteDAL
    {
        public List<GrupoCliente> ListarTodos()
        {
            return Buscar("");
        }

        public List<GrupoCliente> Buscar(string termo)
        {
            var lista = new List<GrupoCliente>();
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql = "SELECT ID_GRUPO_CLIENTE, NOME_GRUPO, DESCRICAO FROM GRUPOS_CLIENTES";
                    
                    if (!string.IsNullOrWhiteSpace(termo))
                    {
                        sql += " WHERE NOME_GRUPO LIKE @termo OR DESCRICAO LIKE @termo";
                    }
                    
                    sql += " ORDER BY NOME_GRUPO";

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
                                lista.Add(new GrupoCliente
                                {
                                    Id = reader.GetInt32(0),
                                    Nome = reader.IsDBNull(1) ? "" : reader.GetString(1),
                                    Descricao = reader.IsDBNull(2) ? "" : reader.GetString(2)
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao buscar grupos de clientes: " + ex.Message);
            }
            return lista;
        }

        public bool Salvar(GrupoCliente g)
        {
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql;
                    if (g.Id > 0)
                    {
                        sql = "UPDATE GRUPOS_CLIENTES SET NOME_GRUPO=@nome, DESCRICAO=@descricao WHERE ID_GRUPO_CLIENTE=@id";
                    }
                    else
                    {
                        sql = "INSERT INTO GRUPOS_CLIENTES (NOME_GRUPO, DESCRICAO) VALUES (@nome, @descricao) RETURNING ID_GRUPO_CLIENTE";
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
                            g.Id = Convert.ToInt32(cmd.ExecuteScalar());
                        }
                    }
                    return true;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao salvar grupo de clientes: " + ex.Message);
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
                    string sql = "DELETE FROM GRUPOS_CLIENTES WHERE ID_GRUPO_CLIENTE = @id";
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
                MessageBox.Show("Erro ao excluir grupo de clientes: " + ex.Message);
                return false;
            }
        }
    }
}
