using FirebirdSql.Data.FirebirdClient;
using System;

namespace SistemaVendas
{
    public class AuditoriaDAL
    {
        public static void Registrar(string acao, string tabela, string registroId, string detalhes, FbTransaction? trans = null)
        {
            try
            {
                FbConnection conn = trans?.Connection ?? Database.GetConnection();
                bool fecharConexao = trans == null;

                if (conn.State != System.Data.ConnectionState.Open) conn.Open();

                string sql = @"INSERT INTO AUDITORIA (
                                    USUARIO_ID, USUARIO_NOME, ACAO, TABELA, 
                                    REGISTRO_ID, DETALHES, DATA_HORA
                                ) VALUES (
                                    @usuario_id, @usuario_nome, @acao, @tabela, 
                                    @registro_id, @detalhes, CURRENT_TIMESTAMP
                                )";

                using (var cmd = new FbCommand(sql, conn, trans))
                {
                    cmd.Parameters.AddWithValue("@usuario_id", Sessao.UsuarioId);
                    cmd.Parameters.AddWithValue("@usuario_nome", Sessao.UsuarioNome);
                    cmd.Parameters.AddWithValue("@acao", acao.ToUpper());
                    cmd.Parameters.AddWithValue("@tabela", tabela.ToUpper());
                    cmd.Parameters.AddWithValue("@registro_id", registroId);
                    cmd.Parameters.AddWithValue("@detalhes", detalhes);

                    cmd.ExecuteNonQuery();
                }

                if (fecharConexao) conn.Dispose();
            }
            catch (Exception ex)
            {
                // Em auditoria, geralmente não travamos o processo principal se o log falhar,
                // mas para este sistema vamos registrar no console de debug.
                System.Diagnostics.Debug.WriteLine("Erro ao registrar auditoria: " + ex.Message);
            }
        }
    }
}
