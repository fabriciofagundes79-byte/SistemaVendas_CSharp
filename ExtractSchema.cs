using System;
using FirebirdSql.Data.FirebirdClient;
using System.Text;

class SchemaExtractor
{
    static void Run()
    {
        string connectionString = 
            @"User=SYSDBA;" +
            @"Password=masterkey;" +
            @"Database=C:\Users\fabri\sistema_vendas\SistemaVendas_CSharp\Dados\SISTEMA_VENDAS.FDB;" +
            @"DataSource=localhost;" +
            @"Port=3050;" +
            @"Dialect=3;" +
            @"Charset=NONE;";

        try
        {
            using (var conn = new FbConnection(connectionString))
            {
                conn.Open();
                Console.WriteLine("Conectado ao Firebird!");

                string sql = @"
                    SELECT 
                        R.RDB$FIELD_NAME AS FIELD_NAME,
                        F.RDB$FIELD_LENGTH AS FIELD_SIZE,
                        CASE F.RDB$FIELD_TYPE
                            WHEN 7 THEN 'SMALLINT'
                            WHEN 8 THEN 'INTEGER'
                            WHEN 10 THEN 'FLOAT'
                            WHEN 12 THEN 'DATE'
                            WHEN 13 THEN 'TIME'
                            WHEN 14 THEN 'CHAR'
                            WHEN 16 THEN 'BIGINT'
                            WHEN 27 THEN 'DOUBLE'
                            WHEN 35 THEN 'TIMESTAMP'
                            WHEN 37 THEN 'VARCHAR'
                            WHEN 261 THEN 'BLOB'
                            ELSE 'UNKNOWN'
                        END AS FIELD_TYPE
                    FROM RDB$RELATION_FIELDS R
                    JOIN RDB$FIELDS F ON R.RDB$FIELD_SOURCE = F.RDB$FIELD_NAME
                    WHERE R.RDB$RELATION_NAME = 'CLIENTES'
                    ORDER BY R.RDB$FIELD_POSITION";

                using (var cmd = new FbCommand(sql, conn))
                using (var reader = cmd.ExecuteReader())
                {
                    Console.WriteLine("SCHEMA DA TABELA CLIENTES:");
                    while (reader.Read())
                    {
                        string name = reader["FIELD_NAME"].ToString()?.Trim() ?? "";
                        string type = reader["FIELD_TYPE"].ToString()?.Trim() ?? "";
                        string size = reader["FIELD_SIZE"].ToString()?.Trim() ?? "";
                        Console.WriteLine($"- {name}: {type}({size})");
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine("Erro: " + ex.Message);
        }
    }
}
