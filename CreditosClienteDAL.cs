using FirebirdSql.Data.FirebirdClient;
using System;
using System.Collections.Generic;

namespace SistemaVendas
{
    public class CreditosClienteDAL
    {
        public int Inserir(CreditoCliente c, FbTransaction transaction = null)
        {
            try
            {
                FbConnection conn = transaction?.Connection ?? Database.GetConnection();
                bool fecharConexao = transaction == null;
                try
                {
                    if (conn.State != System.Data.ConnectionState.Open) conn.Open();

                    string sql = @"INSERT INTO CREDITOS_CLIENTE (ID_CLIENTE, DATA_CREDITO, VALOR, SALDO_DISPONIVEL, 
                                                                 ORIGEM, FORMA_PAGAMENTO, OBSERVACAO, USUARIO_ID)
                                 VALUES (@id_cliente, @data, @valor, @saldo, @origem, @forma, @obs, @u_id)
                                 RETURNING ID";

                    using (var cmd = new FbCommand(sql, conn, transaction))
                    {
                        cmd.Parameters.AddWithValue("@id_cliente", c.IdCliente);
                        cmd.Parameters.AddWithValue("@data", c.DataCredito);
                        cmd.Parameters.AddWithValue("@valor", c.Valor);
                        cmd.Parameters.AddWithValue("@saldo", c.SaldoDisponivel);
                        cmd.Parameters.AddWithValue("@origem", c.Origem ?? "PAGAMENTO_ANTECIPADO");
                        cmd.Parameters.AddWithValue("@forma", c.FormaPagamento ?? "");
                        cmd.Parameters.AddWithValue("@obs", c.Observacao ?? "");
                        cmd.Parameters.AddWithValue("@u_id", Sessao.UsuarioId);

                        return Convert.ToInt32(cmd.ExecuteScalar());
                    }
                }
                finally
                {
                    if (fecharConexao) conn.Dispose();
                }
            }
            catch (Exception ex)
            {
                throw new Exception("Erro ao inserir crédito: " + ex.Message);
            }
        }

        public void ConsumirSaldoComHistorico(int idCliente, decimal valor, int idBaixa, FbTransaction transaction)
        {
            try
            {
                // Consome os créditos disponíveis por ordem de data (PEPS)
                string sqlBusca = "SELECT ID, SALDO_DISPONIVEL FROM CREDITOS_CLIENTE WHERE ID_CLIENTE = @id AND SALDO_DISPONIVEL > 0 ORDER BY DATA_CREDITO";
                var creditos = new List<(int id, decimal saldo)>();
                
                using (var cmd = new FbCommand(sqlBusca, transaction.Connection, transaction))
                {
                    cmd.Parameters.AddWithValue("@id", idCliente);
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            creditos.Add((reader.GetInt32(0), reader.GetDecimal(1)));
                        }
                    }
                }

                decimal restante = valor;
                foreach (var cred in creditos)
                {
                    if (restante <= 0) break;

                    decimal uso = Math.Min(restante, cred.saldo);
                    
                    // 1. Registrar Utilização
                    string sqlUtil = "INSERT INTO UTILIZACAO_CREDITOS (ID_CREDITO, ID_BAIXA, VALOR_UTILIZADO) VALUES (@id_cred, @id_baixa, @valor)";
                    using (var cmdUtil = new FbCommand(sqlUtil, transaction.Connection, transaction))
                    {
                        cmdUtil.Parameters.AddWithValue("@id_cred", cred.id);
                        cmdUtil.Parameters.AddWithValue("@id_baixa", idBaixa);
                        cmdUtil.Parameters.AddWithValue("@valor", uso);
                        cmdUtil.ExecuteNonQuery();
                    }

                    // 2. Atualizar Saldo
                    string sqlUpdate = "UPDATE CREDITOS_CLIENTE SET SALDO_DISPONIVEL = SALDO_DISPONIVEL - @uso WHERE ID = @id";
                    using (var cmd = new FbCommand(sqlUpdate, transaction.Connection, transaction))
                    {
                        cmd.Parameters.AddWithValue("@uso", uso);
                        cmd.Parameters.AddWithValue("@id", cred.id);
                        cmd.ExecuteNonQuery();
                    }
                    restante -= uso;
                }
            }
            catch (Exception ex)
            {
                throw new Exception("Erro ao consumir créditos com histórico: " + ex.Message);
            }
        }

        public decimal ObterSaldoCliente(int idCliente)
        {
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql = "SELECT SUM(SALDO_DISPONIVEL) FROM CREDITOS_CLIENTE WHERE ID_CLIENTE = @id AND SALDO_DISPONIVEL > 0";
                    using (var cmd = new FbCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@id", idCliente);
                        var result = cmd.ExecuteScalar();
                        return result != DBNull.Value ? Convert.ToDecimal(result) : 0;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Erro ao obter saldo de créditos: " + ex.Message);
                return 0;
            }
        }

        public List<CreditoCliente> ListarCreditosDisponiveis(int idCliente)
        {
            var lista = new List<CreditoCliente>();
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql = @"SELECT ID, DATA_CREDITO, VALOR, SALDO_DISPONIVEL, ORIGEM, FORMA_PAGAMENTO, OBSERVACAO 
                                 FROM CREDITOS_CLIENTE 
                                 WHERE ID_CLIENTE = @id AND SALDO_DISPONIVEL > 0
                                 ORDER BY DATA_CREDITO";
                    using (var cmd = new FbCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@id", idCliente);
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                lista.Add(new CreditoCliente
                                {
                                    Id = reader.GetInt32(0),
                                    DataCredito = reader.GetDateTime(1),
                                    Valor = reader.GetDecimal(2),
                                    SaldoDisponivel = reader.GetDecimal(3),
                                    Origem = reader.IsDBNull(4) ? "N/A" : reader.GetString(4),
                                    FormaPagamento = reader.IsDBNull(5) ? "" : reader.GetString(5),
                                    Observacao = reader.IsDBNull(6) ? "" : reader.GetString(6)
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Erro ao listar créditos: " + ex.Message);
            }
            return lista;
        }
    }
}
