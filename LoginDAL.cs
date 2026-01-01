using FirebirdSql.Data.FirebirdClient;
using System;
using MessageBox = System.Windows.MessageBox;

namespace SistemaVendas
{
    public class LoginDAL
    {
        public bool ValidarLogin(string usuario, string senha)
        {
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    // Ajuste o nome da tabela e colunas conforme seu banco
                    string sql = "SELECT ID_USUARIO, NOME, PERFIL FROM USUARIOS WHERE LOGIN = @usuario AND SENHA = @senha AND ATIVO = 1";
                    
                    using (var cmd = new FbCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@usuario", usuario);
                        cmd.Parameters.AddWithValue("@senha", senha);
                        
                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                Sessao.UsuarioId = reader.GetInt32(0);
                                Sessao.UsuarioNome = reader.GetString(1);
                                Sessao.UsuarioPerfil = reader.IsDBNull(2) ? "" : reader.GetString(2);
                                return true;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao conectar ao banco: " + ex.Message);
            }
            return false;
        }
    }
}
