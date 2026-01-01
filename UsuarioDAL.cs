using FirebirdSql.Data.FirebirdClient;
using System;
using System.Collections.Generic;

// Alias para evitar ambiguidade com System.Windows.Forms
using MessageBox = System.Windows.MessageBox;

namespace SistemaVendas
{
    public class UsuarioDAL
    {
        public string ObterNomePorId(int? id)
        {
            if (id == null || id == 0) return "-";
            
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql = "SELECT NOME FROM USUARIOS WHERE ID_USUARIO = @id";
                    
                    using (var cmd = new FbCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        var result = cmd.ExecuteScalar();
                        return result?.ToString() ?? $"USUÁRIO {id}";
                    }
                }
            }
            catch
            {
                return $"USUÁRIO {id}";
            }
        }

        public List<Usuario> ListarTodos()
        {
            var lista = new List<Usuario>();
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql = "SELECT ID_USUARIO, LOGIN, NOME, PERFIL, ATIVO FROM USUARIOS ORDER BY NOME";
                    using (var cmd = new FbCommand(sql, conn))
                    {
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                lista.Add(new Usuario
                                {
                                    Id = reader.GetInt32(0),
                                    Login = reader.IsDBNull(1) ? "" : reader.GetString(1),
                                    Nome = reader.IsDBNull(2) ? "" : reader.GetString(2),
                                    Perfil = reader.IsDBNull(3) ? "" : reader.GetString(3),
                                    Ativo = reader.IsDBNull(4) || Convert.ToInt32(reader.GetValue(4)) == 1
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show("Erro ao listar usuários: " + ex.Message);
            }
            return lista;
        }

        public Usuario? ObterPorId(int id)
        {
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql = "SELECT ID_USUARIO, LOGIN, SENHA, NOME, PERFIL, ATIVO FROM USUARIOS WHERE ID_USUARIO = @id";
                    using (var cmd = new FbCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                return new Usuario
                                {
                                    Id = reader.GetInt32(0),
                                    Login = reader.IsDBNull(1) ? "" : reader.GetString(1),
                                    Senha = reader.IsDBNull(2) ? "" : reader.GetString(2),
                                    Nome = reader.IsDBNull(3) ? "" : reader.GetString(3),
                                    Perfil = reader.IsDBNull(4) ? "" : reader.GetString(4),
                                    Ativo = reader.IsDBNull(5) || Convert.ToInt32(reader.GetValue(5)) == 1
                                };
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show("Erro ao obter usuário: " + ex.Message);
            }
            return null;
        }

        public bool Salvar(Usuario u)
        {
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql;
                    if (u.Id > 0)
                    {
                        sql = "UPDATE USUARIOS SET LOGIN=@login, SENHA=@senha, NOME=@nome, PERFIL=@perfil, ATIVO=@ativo WHERE ID_USUARIO=@id";
                    }
                    else
                    {
                        sql = "INSERT INTO USUARIOS (LOGIN, SENHA, NOME, PERFIL, ATIVO) VALUES (@login, @senha, @nome, @perfil, @ativo) RETURNING ID_USUARIO";
                    }

                    using (var cmd = new FbCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@login", u.Login ?? "");
                        cmd.Parameters.AddWithValue("@senha", u.Senha ?? "");
                        cmd.Parameters.AddWithValue("@nome", u.Nome ?? "");
                        cmd.Parameters.AddWithValue("@perfil", u.Perfil ?? "");
                        cmd.Parameters.AddWithValue("@ativo", u.Ativo ? 1 : 0);

                        if (u.Id > 0)
                        {
                            cmd.Parameters.AddWithValue("@id", u.Id);
                            cmd.ExecuteNonQuery();
                        }
                        else
                        {
                            u.Id = Convert.ToInt32(cmd.ExecuteScalar());
                        }
                    }
                    return true;
                }
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show("Erro ao salvar usuário: " + ex.Message);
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
                    string sql = "DELETE FROM USUARIOS WHERE ID_USUARIO = @id";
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
                System.Windows.MessageBox.Show("Erro ao excluir usuário: " + ex.Message);
                return false;
            }
        }
    }
}
