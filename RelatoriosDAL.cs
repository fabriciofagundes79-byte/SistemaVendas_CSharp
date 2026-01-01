using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using FirebirdSql.Data.FirebirdClient;

using System.Windows;

namespace SistemaVendas
{
    public class RelatoriosDAL
    {
        public List<CurvaABCProduto> GetCurvaABC(DateTime inicio, DateTime fim)
        {
            List<CurvaABCProduto> lista = new List<CurvaABCProduto>();
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql = @"
                        SELECT 
                            p.ID, 
                            p.NOME, 
                            SUM(iv.VALOR_TOTAL) as TOTAL_VENDA
                        FROM ITEM_VENDA iv
                        JOIN PRODUTOS p ON iv.COD_PRODUTO = p.ID
                        JOIN VENDA v ON iv.ID_VENDA = v.ID
                        WHERE v.DATA_VENDA BETWEEN @inicio AND @fim
                        GROUP BY p.ID, p.NOME
                        ORDER BY TOTAL_VENDA DESC";

                    using (var cmd = new FbCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@inicio", inicio.Date);
                        cmd.Parameters.AddWithValue("@fim", fim.Date.AddDays(1).AddSeconds(-1));
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                lista.Add(new CurvaABCProduto
                                {
                                    ProdutoId = reader.GetInt32(0),
                                    Nome = reader.GetString(1),
                                    ValorVenda = reader.GetDecimal(2)
                                });
                            }
                        }
                    }
                }

                decimal totalGeral = lista.Sum(x => x.ValorVenda);
                decimal acumulado = 0;

                foreach (var item in lista)
                {
                    item.Percentual = totalGeral > 0 ? (item.ValorVenda / totalGeral) * 100 : 0;
                    acumulado += item.Percentual;
                    item.PercentualAcumulado = acumulado;

                    if (acumulado <= 80) item.Classificacao = "A";
                    else if (acumulado <= 95) item.Classificacao = "B";
                    else item.Classificacao = "C";
                }
            }
            catch (Exception ex) 
            { 
                MessageBox.Show("Erro Curva ABC: " + ex.Message); 
            }
            return lista;
        }

        public List<ClienteInativo> GetClientesInativos(int diasMinimos)
        {
            List<ClienteInativo> lista = new List<ClienteInativo>();
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql = @"
                        SELECT 
                            c.ID_CLIENTE, 
                            c.NOME, 
                            c.TELEFONE, 
                            MAX(v.DATA_VENDA) as ULTIMA_COMPRA,
                            DATEDIFF(day, COALESCE(MAX(v.DATA_VENDA), CAST('2000-01-01' AS DATE)), CURRENT_DATE) as DIAS_INATIVO,
                            COALESCE(SUM(v.VALOR_TOTAL), 0) as TOTAL_GASTO
                        FROM CLIENTES c
                        LEFT JOIN VENDA v ON c.ID_CLIENTE = v.COD_CLIENTE
                        WHERE c.ATIVO = 1
                        GROUP BY c.ID_CLIENTE, c.NOME, c.TELEFONE
                        HAVING DATEDIFF(day, COALESCE(MAX(v.DATA_VENDA), CAST('2000-01-01' AS DATE)), CURRENT_DATE) >= @dias
                        ORDER BY DIAS_INATIVO DESC";

                    using (var cmd = new FbCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@dias", diasMinimos);
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                lista.Add(new ClienteInativo
                                {
                                    Id = reader.GetInt32(0),
                                    Nome = reader.GetString(1),
                                    Telefone = reader.IsDBNull(2) ? "" : reader.GetString(2),
                                    UltimaCompra = reader.IsDBNull(3) ? (DateTime?)null : reader.GetDateTime(3),
                                    DiasInativo = reader.IsDBNull(4) ? 999 : reader.GetInt32(4),
                                    TotalGasto = reader.GetDecimal(5)
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex) 
            { 
                MessageBox.Show("Erro Clientes Inativos: " + ex.Message); 
            }
            return lista;
        }

        public List<FluxoCaixaRelatorio> GetFluxoCaixa(DateTime inicio, DateTime fim)
        {
            List<FluxoCaixaRelatorio> lista = new List<FluxoCaixaRelatorio>();
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql = @"
                        SELECT DATA, SUM(ENTRADA) as ENTRADAS, SUM(SAIDA) as SAIDAS
                        FROM (
                            SELECT CAST(DATA_PAGAMENTO AS DATE) as DATA, COALESCE(VALOR_PAGO, 0) as ENTRADA, 0 as SAIDA 
                            FROM CONTAS_RECEBER WHERE STATUS = 'PAGO' AND DATA_PAGAMENTO BETWEEN @inicio AND @fim
                            UNION ALL
                            SELECT CAST(DATA_PAGAMENTO AS DATE) as DATA, 0 as ENTRADA, COALESCE(VALOR_PAGO, 0) as SAIDA 
                            FROM CONTAS_PAGAR WHERE STATUS = 'PAGO' AND DATA_PAGAMENTO BETWEEN @inicio AND @fim
                        )
                        GROUP BY DATA ORDER BY DATA";

                    using (var cmd = new FbCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@inicio", inicio.Date);
                        cmd.Parameters.AddWithValue("@fim", fim.Date.AddDays(1).AddSeconds(-1));
                        using (var reader = cmd.ExecuteReader())
                        {
                            decimal acumulado = 0;
                            while (reader.Read())
                            {
                                decimal e = reader.GetDecimal(1);
                                decimal s = reader.GetDecimal(2);
                                decimal saldo = e - s;
                                acumulado += saldo;
                                
                                lista.Add(new FluxoCaixaRelatorio
                                {
                                    Data = reader.GetDateTime(0),
                                    Entradas = e,
                                    Saidas = s,
                                    Saldo = saldo,
                                    Acumulado = acumulado
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex) 
            { 
                MessageBox.Show("Erro Fluxo Caixa: " + ex.Message); 
            }
            return lista;
        }

        public List<GiroEstoqueRelatorio> GetGiroEstoque(DateTime inicio, DateTime fim)
        {
            List<GiroEstoqueRelatorio> lista = new List<GiroEstoqueRelatorio>();
            int dias = (fim - inicio).Days;
            if (dias <= 0) dias = 1;

            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql = @"
                        SELECT 
                            p.ID, 
                            p.NOME, 
                            p.QUANTIDADE,
                            COALESCE(SUM(iv.QUANTIDADE), 0) as VENDIDO
                        FROM PRODUTOS p
                        LEFT JOIN ITEM_VENDA iv ON p.ID = iv.COD_PRODUTO
                        LEFT JOIN VENDA v ON iv.ID_VENDA = v.ID AND v.DATA_VENDA BETWEEN @inicio AND @fim
                        GROUP BY p.ID, p.NOME, p.QUANTIDADE
                        ORDER BY VENDIDO DESC";

                    using (var cmd = new FbCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@inicio", inicio.Date);
                        cmd.Parameters.AddWithValue("@fim", fim.Date.AddDays(1).AddSeconds(-1));
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                decimal vendido = reader.GetDecimal(3);
                                decimal media = vendido / dias;
                                decimal estoque = reader.GetDecimal(2);
                                
                                // Cálculo da previsão com mais precisão antes de converter para int
                                int previsao = 999;
                                if (media > 0)
                                {
                                    decimal diasParaEsgotar = estoque / media;
                                    // Usamos Ceiling para ser conservador na previsão de esgotamento
                                    previsao = (int)Math.Ceiling(diasParaEsgotar);
                                    if (previsao > 999) previsao = 999;
                                }

                                lista.Add(new GiroEstoqueRelatorio
                                {
                                    ProdutoId = reader.GetInt32(0),
                                    Nome = reader.GetString(1),
                                    EstoqueAtual = estoque,
                                    VendidoNoPeriodo = vendido,
                                    MediaVendaDiaria = media,
                                    PrevisaoEsgotamentoDias = previsao
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex) 
            { 
                MessageBox.Show("Erro Giro Estoque: " + ex.Message); 
            }
            return lista;
        }

        public List<RankingClienteLucro> GetRankingClientesLucro(DateTime inicio, DateTime fim)
        {
            List<RankingClienteLucro> lista = new List<RankingClienteLucro>();
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql = @"
                        SELECT 
                            c.ID_CLIENTE, 
                            c.NOME,
                            SUM(iv.VALOR_TOTAL) as TOTAL_VENDA,
                            SUM(iv.QUANTIDADE * iv.VALOR_CUSTO) as TOTAL_CUSTO
                        FROM ITEM_VENDA iv
                        JOIN VENDA v ON iv.ID_VENDA = v.ID
                        JOIN CLIENTES c ON v.COD_CLIENTE = c.ID_CLIENTE
                        WHERE v.DATA_VENDA BETWEEN @inicio AND @fim
                        GROUP BY c.ID_CLIENTE, c.NOME
                        ORDER BY (SUM(iv.VALOR_TOTAL) - SUM(iv.QUANTIDADE * iv.VALOR_CUSTO)) DESC";

                    using (var cmd = new FbCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@inicio", inicio.Date);
                        cmd.Parameters.AddWithValue("@fim", fim.Date.AddDays(1).AddSeconds(-1));
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                decimal venda = reader.GetDecimal(2);
                                decimal custo = reader.GetDecimal(3);
                                decimal lucro = venda - custo;
                                decimal margem = venda > 0 ? (lucro / venda) * 100 : 0;

                                lista.Add(new RankingClienteLucro
                                {
                                    ClienteId = reader.GetInt32(0),
                                    Nome = reader.GetString(1),
                                    ValorVenda = venda,
                                    ValorCusto = custo,
                                    Lucro = lucro,
                                    Margem = margem
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex) 
            { 
                MessageBox.Show("Erro Ranking Clientes: " + ex.Message); 
            }
            return lista;
        }

        public List<VendaDetalheRelatorio> GetVendasDetalheProduto(int produtoId, DateTime inicio, DateTime fim)
        {
            List<VendaDetalheRelatorio> lista = new List<VendaDetalheRelatorio>();
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql = @"
                        SELECT 
                            v.DATA_VENDA, 
                            c.NOME as CLIENTE,
                            iv.QUANTIDADE,
                            iv.PRECO_UNIT
                        FROM ITEM_VENDA iv
                        JOIN VENDA v ON iv.ID_VENDA = v.ID
                        LEFT JOIN CLIENTES c ON v.COD_CLIENTE = c.ID_CLIENTE
                        WHERE iv.COD_PRODUTO = @produtoId
                        AND v.DATA_VENDA BETWEEN @inicio AND @fim
                        AND v.STATUS <> 'CANCELADA'
                        ORDER BY v.DATA_VENDA DESC";

                    using (var cmd = new FbCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@produtoId", produtoId);
                        cmd.Parameters.AddWithValue("@inicio", inicio.Date);
                        cmd.Parameters.AddWithValue("@fim", fim.Date.AddDays(1).AddSeconds(-1));
                        
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                lista.Add(new VendaDetalheRelatorio
                                {
                                    Data = reader.GetDateTime(0),
                                    Cliente = reader.IsDBNull(1) ? "CONSUMIDOR" : reader.GetString(1),
                                    Quantidade = reader.GetDecimal(2),
                                    ValorUnitario = reader.GetDecimal(3)
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex) { MessageBox.Show("Erro Detalhe Vendas: " + ex.Message); }
            return lista;
        }

        public List<CompraDetalheRelatorio> GetComprasDetalheProduto(int produtoId, DateTime inicio, DateTime fim)
        {
            List<CompraDetalheRelatorio> lista = new List<CompraDetalheRelatorio>();
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql = @"
                        SELECT 
                            n.DATA_ENTRADA, 
                            f.RAZAO_SOCIAL as FORNECEDOR,
                            ino.QUANTIDADE,
                            ino.VALOR_UNITARIO
                        FROM ITENS_NOTA_FORNECEDOR ino
                        JOIN NOTAS_FORNECEDOR n ON ino.ID_NOTA = n.ID
                        LEFT JOIN FORNECEDORES f ON n.ID_FORNECEDOR = f.ID
                        WHERE ino.ID_PRODUTO = @produtoId
                        AND n.DATA_ENTRADA BETWEEN @inicio AND @fim
                        AND n.STATUS <> 'CANCELADA'
                        ORDER BY n.DATA_ENTRADA DESC";

                    using (var cmd = new FbCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@produtoId", produtoId);
                        cmd.Parameters.AddWithValue("@inicio", inicio.Date);
                        cmd.Parameters.AddWithValue("@fim", fim.Date.AddDays(1).AddSeconds(-1));
                        
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                lista.Add(new CompraDetalheRelatorio
                                {
                                    Data = reader.GetDateTime(0),
                                    Fornecedor = reader.IsDBNull(1) ? "NÃO INFORMADO" : reader.GetString(1),
                                    Quantidade = reader.GetDecimal(2),
                                    ValorUnitario = reader.GetDecimal(3)
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex) { MessageBox.Show("Erro Detalhe Compras: " + ex.Message); }
            return lista;
        }

        public List<RomaneioItem> GetRomaneio(List<int> vendaIds)
        {
            List<RomaneioItem> lista = new List<RomaneioItem>();
            if (vendaIds == null || !vendaIds.Any()) return lista;

            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string ids = string.Join(",", vendaIds);
                    string sql = $@"
                        SELECT 
                            p.CODIGO, 
                            p.NOME, 
                            SUM(iv.QUANTIDADE) as TOTAL_QTD
                        FROM ITEM_VENDA iv
                        JOIN PRODUTOS p ON iv.COD_PRODUTO = p.ID
                        WHERE iv.ID_VENDA IN ({ids})
                        AND iv.STATUS_ITEM <> 'CANCELADO'
                        GROUP BY p.CODIGO, p.NOME
                        ORDER BY p.NOME";

                    using (var cmd = new FbCommand(sql, conn))
                    {
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                lista.Add(new RomaneioItem
                                {
                                    Codigo = reader.IsDBNull(0) ? "" : reader.GetString(0),
                                    Nome = reader.IsDBNull(1) ? "" : reader.GetString(1),
                                    Quantidade = reader.GetDecimal(2)
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao gerar romaneio: " + ex.Message);
            }
            return lista;
        }

        public List<InventarioProdutoRelatorio> GetInventarioProdutos()
        {
            List<InventarioProdutoRelatorio> lista = new List<InventarioProdutoRelatorio>();
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql = @"
                        SELECT 
                            ID, 
                            CODIGO, 
                            NOME, 
                            QUANTIDADE, 
                            VALOR_CUSTO, 
                            PRECO
                        FROM PRODUTOS
                        WHERE ATIVO = 1
                        ORDER BY NOME";

                    using (var cmd = new FbCommand(sql, conn))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            lista.Add(new InventarioProdutoRelatorio
                            {
                                ProdutoId = reader.GetInt32(0),
                                Codigo = reader.IsDBNull(1) ? "" : reader.GetString(1),
                                Nome = reader.IsDBNull(2) ? "" : reader.GetString(2),
                                Quantidade = reader.IsDBNull(3) ? 0 : reader.GetDecimal(3),
                                ValorCusto = reader.IsDBNull(4) ? 0 : reader.GetDecimal(4),
                                ValorVenda = reader.IsDBNull(5) ? 0 : reader.GetDecimal(5)
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao gerar relatório de inventário: " + ex.Message);
            }
            return lista;
        }
    }
}
