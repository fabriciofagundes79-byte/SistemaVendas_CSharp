using FirebirdSql.Data.FirebirdClient;
using System;

namespace SistemaVendas
{
    public class LimpezaDados
    {
        private static readonly string[] BancosParaLimpar = {
            @"C:\Users\fabri\sistema_vendas\SistemaVendas_CSharp\Dados\SISTEMA_VENDAS.FDB"
        };

        private static string GetConnectionString(string dbPath)
        {
            return $@"User=SYSDBA;Password=masterkey;Database={dbPath};DataSource=localhost;Port=3050;Dialect=3;Charset=NONE;";
        }

        public static void ResetarBanco()
        {
            int bancosLimpos = 0;
            int erros = 0;
            string detalhesErro = "";
            string logGlobal = "";

            foreach (var dbPath in BancosParaLimpar)
            {
                if (!System.IO.File.Exists(dbPath)) continue;

                logGlobal += $"\n--- BANCO: {dbPath} ---\n";

                try
                {
                    using (var conn = new FbConnection(GetConnectionString(dbPath)))
                    {
                        conn.Open();
                        using (var trans = conn.BeginTransaction())
                        {
                            try
                            {
                                // 1. Tabelas para LIMPAR (ORDEM RIGOROSA DE DEPENDÊNCIA)
                                string[] tabelas = {
                                    // 1. Itens e Movimentações (Filhos)
                                    "ITEM_VENDA", "ITENS_NOTA_FORNECEDOR", "ITEM_ORCAMENTO",
                                    "MOVIMENTACAO_ESTOQUE", "PRODUTOS_FORNECEDOR",
                                    "BAIXA_CONTAS_ITENS", "BAIXA_CONTAS_PAGAR_ITENS",
                                    "UTILIZACAO_CREDITOS",

                                    // 2. Documentos Principais (Pais)
                                    "BAIXA_CONTAS", "CONTAS_RECEBER",
                                    "BAIXA_CONTAS_PAGAR", "CONTAS_PAGAR",
                                    "VENDA", "NOTAS_FORNECEDOR", "ORCAMENTO",
                                    "CAIXA", "MOVIMENTACAO_CAIXA", "DESPESAS", "VALES_FUNCIONARIOS",
                                    "CREDITOS_CLIENTE",
                                    "AUDITORIA", "LOGS",
                                    
                                    // 3. Cadastros Base (Devem ser os ÚLTIMOS)
                                    "PRODUTOS", "FORNECEDORES", "FUNCIONARIOS", "TIPO_DESPESAS"
                                };

                                foreach (var t in tabelas)
                                {
                                    try {
                                        string sqlCheck = $"SELECT COUNT(*) FROM RDB$RELATIONS WHERE RDB$RELATION_NAME = '{t}'";
                                        using (var cmdCheck = new FbCommand(sqlCheck, conn, trans)) {
                                            if (Convert.ToInt32(cmdCheck.ExecuteScalar()) == 0) {
                                                // logGlobal += $"\n- {t}: (Ignorada - Tabela não existe)";
                                                continue;
                                            }
                                        }

                                        using (var cmdCount = new FbCommand($"SELECT COUNT(*) FROM {t}", conn, trans)) {
                                            int antes = Convert.ToInt32(cmdCount.ExecuteScalar());
                                            
                                            using (var cmdDel = new FbCommand($"DELETE FROM {t}", conn, trans))
                                                cmdDel.ExecuteNonQuery();
                                                
                                            logGlobal += $"\n- {t}: {antes} removidos";
                                        }
                                    } catch (Exception ex) {
                                        logGlobal += $"\n- {t}: ERRO ({ex.Message})";
                                    }
                                }

                                // 2. Resetar Generators das tabelas limpas
                                string[] generators = {
                                    "GEN_AUDITORIA_ID", "GEN_MOV_ESTOQUE_ID", "GEN_BAIXA_CONTAS_ID", "GEN_BAIXA_CONTAS_ITENS_ID",
                                    "SEQ_BAIXA_CONTAS_PAGAR", "SEQ_BAIXA_CONTAS_PAGAR_ITENS", "SEQ_CONTAS_PAGAR", "GEN_VENDAS_ID",
                                    "GEN_ITENS_VENDA_ID", "SEQ_NOTAS_FORNECEDOR", "SEQ_ITENS_NOTA_FORNECEDOR", "SEQ_CAIXA",
                                    "SEQ_DESPESAS", "SEQ_TIPO_DESPESAS", "GEN_VALES_ID", "SEQ_FORNECEDORES",
                                    "SEQ_PRODUTOS_FORNECEDOR", "SEQ_PRODUTOS", "GEN_FUNCIONARIOS_ID", "GEN_CREDITOS_CLIENTE_ID",
                                    "GEN_UTILIZACAO_CREDITOS_ID"
                                };

                                foreach (var gen in generators)
                                {
                                    try {
                                        using (var cmd = new FbCommand($"SET GENERATOR {gen} TO 0", conn, trans))
                                            cmd.ExecuteNonQuery();
                                    } catch { }
                                }

                                // 3. Sincronizar Generators das tabelas MANTIDAS (Clientes, Usuários, Grupos)
                                
                                // Clientes
                                SincronizarGenerator(conn, trans, "CLIENTES", "ID_CLIENTE", new[] { "GEN_CLIENTE_ID", "GEN_CLIENTES_ID", "CLIENTES_ID_GEN" });
                                
                                // Usuários
                                SincronizarGenerator(conn, trans, "USUARIOS", "ID_USUARIO", new[] { "GEN_USUARIOS_ID", "USUARIOS_ID_GEN" });
                                
                                // Grupos Produtos
                                SincronizarGenerator(conn, trans, "GRUPOS_PRODUTOS", "ID", new[] { "SEQ_GRUPOS_PRODUTOS", "GEN_GRUPOS_PRODUTOS_ID" });
                                
                                // Grupos Clientes
                                SincronizarGenerator(conn, trans, "GRUPOS_CLIENTES", "ID_GRUPO_CLIENTE", new[] { "SEQ_GRUPOS_CLIENTES", "GEN_GRUPOS_CLIENTES_ID" });

                                trans.Commit();
                                bancosLimpos++;
                            }
                            catch (Exception ex)
                            {
                                trans.Rollback();
                                erros++;
                                detalhesErro += $"\n{dbPath}: {ex.Message}";
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    erros++;
                    detalhesErro += $"\n{dbPath} (Conexão): {ex.Message}";
                }
            }

            System.Windows.MessageBox.Show(
                $"Resultado da Limpeza:\n- Bancos processados: {bancosLimpos}\n- Erros: {erros}\n\n" +
                "Permaneceram APENAS: Clientes, Usuários e Grupos.\n" +
                "Produtos e Fornecedores foram EXCLUÍDOS.\n\n" +
                "LOG DETALHADO:\n" + logGlobal + "\n" +
                (string.IsNullOrEmpty(detalhesErro) ? "" : "\nDetalhes dos Erros GERAIS:" + detalhesErro),
                "Limpeza de Banco de Dados", 
                System.Windows.MessageBoxButton.OK, 
                System.Windows.MessageBoxImage.Information);
        }

        private static void SincronizarGenerator(FbConnection conn, FbTransaction trans, string tabela, string campoId, string[] generators)
        {
            try {
                using (var cmdMax = new FbCommand($"SELECT MAX({campoId}) FROM {tabela}", conn, trans)) {
                    var res = cmdMax.ExecuteScalar();
                    int maxId = (res != null && res != DBNull.Value) ? Convert.ToInt32(res) : 0;
                    
                    foreach (var g in generators) {
                        try {
                            using (var cmdSet = new FbCommand($"SET GENERATOR {g} TO {maxId}", conn, trans))
                                cmdSet.ExecuteNonQuery();
                        } catch { }
                    }
                }
            } catch { }
        }
    }
}
