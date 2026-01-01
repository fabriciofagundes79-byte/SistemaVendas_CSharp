using FirebirdSql.Data.FirebirdClient;
using System;
using System.Collections.Generic;

namespace SistemaVendas
{
    public class DashboardDAL
    {
        public DashboardInfo ObterDados()
        {
            var info = new DashboardInfo();
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();

                    // 1. Vendas de Hoje
                    try 
                    {
                        // Filtro de data mais resiliente que funciona com TIMESTAMP e DATE sem CAST no campo
                        string sqlVendas = "SELECT SUM(VALOR_TOTAL) FROM VENDA WHERE DATA_VENDA >= CURRENT_DATE AND (CAST(STATUS AS VARCHAR(20)) = 'FINALIZADA' OR CAST(STATUS AS VARCHAR(20)) = '1' OR CAST(STATUS AS VARCHAR(20)) = 'S')";
                        using (var cmd = new FbCommand(sqlVendas, conn))
                        {
                            var result = cmd.ExecuteScalar();
                            info.VendasHoje = result != DBNull.Value ? Convert.ToDecimal(result) : 0;
                        }
                    }
                    catch (Exception ex) { System.Diagnostics.Debug.WriteLine("Erro VendasHoje: " + ex.Message); }

                    // 2. Contas a Receber (Pendente)
                    try
                    {
                        string sqlReceber = "SELECT SUM(VALOR_ORIGINAL) FROM CONTAS_RECEBER WHERE CAST(STATUS AS VARCHAR(20)) = 'PENDENTE' OR CAST(STATUS AS VARCHAR(20)) = '1' OR CAST(STATUS AS VARCHAR(20)) = 'S'";
                        using (var cmd = new FbCommand(sqlReceber, conn))
                        {
                            var result = cmd.ExecuteScalar();
                            info.ContasReceber = result != DBNull.Value ? Convert.ToDecimal(result) : 0;
                        }
                    }
                    catch (Exception ex) { System.Diagnostics.Debug.WriteLine("Erro ContasReceber: " + ex.Message); }

                    // 3. Total de Clientes
                    try
                    {
                        string sqlClientes = "SELECT COUNT(*) FROM CLIENTES WHERE ATIVO = 1";
                        using (var cmd = new FbCommand(sqlClientes, conn))
                        {
                            var result = cmd.ExecuteScalar();
                            info.TotalClientes = result != DBNull.Value ? Convert.ToInt32(result) : 0;
                        }
                    }
                    catch (Exception ex) { System.Diagnostics.Debug.WriteLine("Erro TotalClientes: " + ex.Message); }

                    // 4. Produtos com Estoque Baixo
                    try
                    {
                        info.ProdutosEstoqueBaixo = new List<Produto>();
                        string sqlEstoque = @"SELECT ID, NOME, CODIGO, QUANTIDADE, ESTOQUE_MINIMO 
                                            FROM PRODUTOS 
                                            WHERE QUANTIDADE <= ESTOQUE_MINIMO AND ATIVO = 1
                                            ORDER BY QUANTIDADE ASC";
                        using (var cmd = new FbCommand(sqlEstoque, conn))
                        {
                            using (var reader = cmd.ExecuteReader())
                            {
                                while (reader.Read())
                                {
                                    info.ProdutosEstoqueBaixo.Add(new Produto
                                    {
                                        Id = reader.GetInt32(0),
                                        Nome = reader.GetString(1),
                                        Codigo = reader.IsDBNull(2) ? "" : reader.GetString(2),
                                        Quantidade = Convert.ToInt32(reader.GetValue(3)),
                                        EstoqueMinimo = Convert.ToInt32(reader.GetValue(4))
                                    });
                                }
                            }
                        }
                    }
                    catch (Exception ex) { System.Diagnostics.Debug.WriteLine("Erro EstoqueBaixo: " + ex.Message); }
                }
            }
            catch (Exception ex)
            {
                // Adicionado log mais detalhado para identificar qual parte do dashboard falha
                System.Diagnostics.Debug.WriteLine("Erro no DashboardDAL: " + ex.Message);
                throw new Exception("Erro ao carregar dados do dashboard: " + ex.Message);
            }
            return info;
        }
    }

    public class DashboardInfo
    {
        public decimal VendasHoje { get; set; }
        public decimal ContasReceber { get; set; }
        public int TotalClientes { get; set; }
        public List<Produto> ProdutosEstoqueBaixo { get; set; } = new List<Produto>();
    }
}
