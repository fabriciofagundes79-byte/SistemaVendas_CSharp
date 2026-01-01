using FirebirdSql.Data.FirebirdClient;

namespace SistemaVendas
{
    public class Database
    {
        private const string ConnectionString = 
            @"User=SYSDBA;" +
            @"Password=masterkey;" +
            @"Database=C:\Users\fabri\sistema_vendas\SistemaVendas_CSharp\Dados\SISTEMA_VENDAS.FDB;" +
            @"DataSource=localhost;" +
            @"Port=3050;" +
            @"Dialect=3;" +
            @"Charset=NONE;";

        private static bool _tabelasVerificadas = false;

        public static FbConnection GetConnection()
        {
            if (!_tabelasVerificadas)
            {
                VerificarTabelasSistema();
                _tabelasVerificadas = true;
            }
            return new FbConnection(ConnectionString);
        }

        private static void VerificarTabelasSistema()
        {
            try
            {
                using (var conn = new FbConnection(ConnectionString))
                {
                    conn.Open();

                    using (var cmd = new FbCommand(@"
                        SELECT COUNT(*) FROM RDB$RELATIONS 
                        WHERE RDB$RELATION_NAME = 'AUDITORIA'", conn))
                    {
                        int existe = Convert.ToInt32(cmd.ExecuteScalar());
                        if (existe == 0)
                        {
                            using (var cmdCriar = new FbCommand(@"
                                CREATE TABLE AUDITORIA (
                                    ID INTEGER NOT NULL PRIMARY KEY,
                                    USUARIO_ID INTEGER,
                                    USUARIO_NOME VARCHAR(100),
                                    ACAO VARCHAR(50),
                                    TABELA VARCHAR(50),
                                    REGISTRO_ID VARCHAR(50),
                                    DETALHES VARCHAR(500),
                                    DATA_HORA TIMESTAMP DEFAULT CURRENT_TIMESTAMP
                                )", conn))
                            {
                                cmdCriar.ExecuteNonQuery();
                            }

                            using (var cmdGen = new FbCommand("CREATE GENERATOR GEN_AUDITORIA_ID", conn))
                            {
                                cmdGen.ExecuteNonQuery();
                            }

                            using (var cmdTrig = new FbCommand(@"
                                CREATE TRIGGER TRG_AUDITORIA_ID FOR AUDITORIA
                                ACTIVE BEFORE INSERT POSITION 0
                                AS
                                BEGIN
                                    IF (NEW.ID IS NULL) THEN
                                        NEW.ID = GEN_ID(GEN_AUDITORIA_ID, 1);
                                END", conn))
                            {
                                cmdTrig.ExecuteNonQuery();
                            }
                        }
                    }

                    // Verificar tabela MOVIMENTACAO_ESTOQUE
                    using (var cmd = new FbCommand(@"
                        SELECT COUNT(*) FROM RDB$RELATIONS 
                        WHERE RDB$RELATION_NAME = 'MOVIMENTACAO_ESTOQUE'", conn))
                    {
                        int existe = Convert.ToInt32(cmd.ExecuteScalar());
                        if (existe == 0)
                        {
                            using (var cmdCriar = new FbCommand(@"
                                CREATE TABLE MOVIMENTACAO_ESTOQUE (
                                    ID INTEGER NOT NULL PRIMARY KEY,
                                    ID_PRODUTO INTEGER NOT NULL,
                                    TIPO VARCHAR(10) NOT NULL,
                                    QUANTIDADE DECIMAL(18,4) NOT NULL,
                                    DATA_MOVIMENTACAO TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
                                    USUARIO_ID INTEGER,
                                    MOTIVO VARCHAR(100),
                                    ID_REFERENCIA INTEGER,
                                    SALDO_ANTERIOR DECIMAL(18,4),
                                    SALDO_ATUAL DECIMAL(18,4)
                                )", conn))
                            {
                                cmdCriar.ExecuteNonQuery();
                            }

                            using (var cmdGen = new FbCommand("CREATE GENERATOR GEN_MOV_ESTOQUE_ID", conn))
                            {
                                cmdGen.ExecuteNonQuery();
                            }

                            using (var cmdTrig = new FbCommand(@"
                                CREATE TRIGGER TRG_MOV_ESTOQUE_ID FOR MOVIMENTACAO_ESTOQUE
                                ACTIVE BEFORE INSERT POSITION 0
                                AS
                                BEGIN
                                    IF (NEW.ID IS NULL) THEN
                                        NEW.ID = GEN_ID(GEN_MOV_ESTOQUE_ID, 1);
                                END", conn))
                            {
                                cmdTrig.ExecuteNonQuery();
                            }
                        }
                    }

                    // Verificar colunas novas na tabela NOTAS_FORNECEDOR
                    string[] colunas = { "GERAR_CONTAS_PAGAR", "ATUALIZAR_CUSTO", "TIPO_NOTA" };
                    foreach (var col in colunas)
                    {
                        using (var cmdCol = new FbCommand($@"
                            SELECT COUNT(*) FROM RDB$RELATION_FIELDS 
                            WHERE RDB$RELATION_NAME = 'NOTAS_FORNECEDOR' 
                            AND RDB$FIELD_NAME = '{col}'", conn))
                        {
                            if (Convert.ToInt32(cmdCol.ExecuteScalar()) == 0)
                            {
                                string tipoSql = col == "TIPO_NOTA" ? "VARCHAR(20) DEFAULT 'COMPRA'" : "SMALLINT DEFAULT 1";
                                using (var cmdAdd = new FbCommand($@"
                                    ALTER TABLE NOTAS_FORNECEDOR ADD {col} {tipoSql}", conn))
                                {
                                    cmdAdd.ExecuteNonQuery();
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Erro ao verificar/criar tabela de auditoria: " + ex.Message);
            }
        }
    }
}
