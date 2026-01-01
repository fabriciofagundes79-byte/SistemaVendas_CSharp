using FirebirdSql.Data.FirebirdClient;
using System;

namespace SistemaVendas
{
    public class AuditoriaService
    {
        public static void Registrar(string acao, string tabela, string registroId, string detalhes)
        {
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql = @"INSERT INTO AUDITORIA (USUARIO_ID, USUARIO_NOME, ACAO, TABELA, REGISTRO_ID, DETALHES)
                                    VALUES (@user_id, @user_nome, @acao, @tabela, @reg_id, @detalhes)";
                    
                    using (var cmd = new FbCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@user_id", Sessao.UsuarioId);
                        cmd.Parameters.AddWithValue("@user_nome", Sessao.UsuarioNome ?? "SISTEMA");
                        cmd.Parameters.AddWithValue("@acao", acao);
                        cmd.Parameters.AddWithValue("@tabela", tabela);
                        cmd.Parameters.AddWithValue("@reg_id", registroId);
                        cmd.Parameters.AddWithValue("@detalhes", detalhes);
                        
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Erro ao registrar auditoria: " + ex.Message);
            }
        }
    }
}
