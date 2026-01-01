using FirebirdSql.Data.FirebirdClient;
using System;
using System.Collections.Generic;

// Alias para evitar ambiguidade com System.Windows.Forms
using MessageBox = System.Windows.MessageBox;

namespace SistemaVendas
{
    public class VendaDAL
    {
        public int Salvar(Venda v, FbTransaction? trans = null)
        {
            try
            {
                FbConnection conn = trans?.Connection ?? Database.GetConnection();
                bool fecharConexao = trans == null;

                try
                {
                    if (conn.State != System.Data.ConnectionState.Open) conn.Open();
                    string sql;
                    if (v.Id == 0)
                    {
                        sql = @"INSERT INTO VENDA (
                                    COD_CLIENTE, DATA_VENDA, DATA_VENCIMENTO, TIPO_VENDA, 
                                    FORMA_PAGAMENTO, STATUS, VALOR_TOTAL, DESCONTO_TOTAL, 
                                    JUROS_TOTAL, A_PRAZO_FINANCIADO, OBSERVACAO, USUARIO_ID, 
                                    COD_EMPRESA, DATA_CADASTRO
                                ) VALUES (@cod_cliente, @data_venda, @data_vencimento, @tipo_venda, 
                                    @forma_pagamento, @status, @valor_total, @desconto_total, 
                                    @juros_total, @a_prazo_financiado, @observacao, @usuario_id, 
                                    @cod_empresa, CURRENT_TIMESTAMP) RETURNING ID";
                    }
                    else
                    {
                        sql = @"UPDATE VENDA SET 
                                    COD_CLIENTE=@cod_cliente, DATA_VENDA=@data_venda, 
                                    DATA_VENCIMENTO=@data_vencimento, TIPO_VENDA=@tipo_venda, 
                                    FORMA_PAGAMENTO=@forma_pagamento, STATUS=@status, 
                                    VALOR_TOTAL=@valor_total, DESCONTO_TOTAL=@desconto_total, 
                                    JUROS_TOTAL=@juros_total, A_PRAZO_FINANCIADO=@a_prazo_financiado, 
                                    OBSERVACAO=@observacao, USUARIO_ATUALIZACAO_ID=@usuario_id, 
                                    COD_EMPRESA=@cod_empresa, DATA_ATUALIZACAO=CURRENT_TIMESTAMP 
                                WHERE ID=@id";
                    }

                    using (var cmd = new FbCommand(sql, conn, trans))
                    {
                        cmd.Parameters.AddWithValue("@cod_cliente", (object?)v.CodCliente ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@data_venda", v.DataVenda);
                        cmd.Parameters.AddWithValue("@data_vencimento", (object?)v.DataVencimento ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@tipo_venda", v.TipoVenda ?? "VENDA");
                        cmd.Parameters.AddWithValue("@forma_pagamento", v.FormaPagamento);
                        cmd.Parameters.AddWithValue("@status", v.Status);
                        cmd.Parameters.AddWithValue("@valor_total", v.ValorTotal);
                        cmd.Parameters.AddWithValue("@desconto_total", v.DescontoTotal);
                        cmd.Parameters.AddWithValue("@juros_total", v.JurosTotal);
                        cmd.Parameters.AddWithValue("@a_prazo_financiado", v.APrazoFinanciado);
                        cmd.Parameters.AddWithValue("@observacao", v.Observacao ?? "");
                        cmd.Parameters.AddWithValue("@usuario_id", Sessao.UsuarioId);
                        cmd.Parameters.AddWithValue("@cod_empresa", v.CodEmpresa ?? 1);

                        if (v.Id > 0)
                        {
                            cmd.Parameters.AddWithValue("@id", v.Id);
                            cmd.ExecuteNonQuery();
                            
                            AuditoriaDAL.Registrar("ALTERAÇÃO", "VENDA", v.Id.ToString(), $"Venda alterada. Valor Total: {v.ValorTotal:C2}, Cliente: {v.NomeCliente}", trans);
                            
                            // Atualizar histórico do cliente
                            if (v.CodCliente.HasValue)
                            {
                                new ClienteDAL().AtualizarHistoricoCliente(v.CodCliente.Value, trans);
                            }

                            return v.Id;
                        }
                        else
                        {
                            v.Id = Convert.ToInt32(cmd.ExecuteScalar());
                            
                            AuditoriaDAL.Registrar("INSERÇÃO", "VENDA", v.Id.ToString(), $"Nova venda realizada. Valor Total: {v.ValorTotal:C2}, Cliente: {v.NomeCliente}", trans);
                            
                            // Atualizar histórico do cliente
                            if (v.CodCliente.HasValue)
                            {
                                new ClienteDAL().AtualizarHistoricoCliente(v.CodCliente.Value, trans);
                            }

                            return v.Id;
                        }
                    }
                }
                finally
                {
                    if (fecharConexao) conn.Dispose();
                }
            }
            catch (Exception ex)
            {
                throw new Exception("Erro ao salvar venda: " + ex.Message);
            }
        }

        public void SalvarItem(ItemVenda item, FbTransaction? trans = null)
        {
            try
            {
                FbConnection conn = trans?.Connection ?? Database.GetConnection();
                bool fecharConexao = trans == null;

                try
                {
                    if (conn.State != System.Data.ConnectionState.Open) conn.Open();
                    string sql = @"INSERT INTO ITEM_VENDA (
                                    ID_VENDA, COD_PRODUTO, QUANTIDADE, PRECO_UNIT, 
                                    VALOR_CUSTO, DESCONTO_ITEM, VALOR_TOTAL, 
                                    STATUS_ITEM, DATA_CADASTRO
                                ) VALUES (@id_venda, @cod_produto, @quantidade, @preco_unit, 
                                    @valor_custo, @desconto_item, @valor_total, 
                                    @status_item, CURRENT_TIMESTAMP)";

                    using (var cmd = new FbCommand(sql, conn, trans))
                    {
                        cmd.Parameters.AddWithValue("@id_venda", item.IdVenda);
                        cmd.Parameters.AddWithValue("@cod_produto", item.ProdutoId);
                        cmd.Parameters.AddWithValue("@quantidade", item.Quantidade);
                        cmd.Parameters.AddWithValue("@preco_unit", item.ValorUnitario);
                        cmd.Parameters.AddWithValue("@valor_custo", item.ValorCusto);
                        cmd.Parameters.AddWithValue("@desconto_item", item.DescontoItem);
                        cmd.Parameters.AddWithValue("@valor_total", item.ValorLiquido);
                        cmd.Parameters.AddWithValue("@status_item", item.StatusItem ?? "ATIVO");

                        cmd.ExecuteNonQuery();
                    }
                }
                finally
                {
                    if (fecharConexao) conn.Dispose();
                }
            }
            catch (Exception ex)
            {
                throw new Exception("Erro ao salvar item da venda: " + ex.Message);
            }
        }

        public void LimparItens(int vendaId)
        {
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql = "DELETE FROM ITEM_VENDA WHERE ID_VENDA = @id_venda";
                    using (var cmd = new FbCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@id_venda", vendaId);
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception("Erro ao limpar itens da venda: " + ex.Message);
            }
        }

        public List<ItemVenda> ListarItens(int vendaId)
        {
            var lista = new List<ItemVenda>();
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql = @"SELECT i.ID, i.ID_VENDA, i.COD_PRODUTO, p.NOME, p.CODIGO, 
                                         i.QUANTIDADE, i.PRECO_UNIT, i.VALOR_TOTAL, i.VALOR_CUSTO,
                                         i.DESCONTO_ITEM, i.STATUS_ITEM
                                  FROM ITEM_VENDA i
                                  LEFT JOIN PRODUTOS p ON i.COD_PRODUTO = p.ID
                                  WHERE i.ID_VENDA = @vendaId";

                    using (var cmd = new FbCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@vendaId", vendaId);
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                var item = new ItemVenda
                                {
                                    Id = reader.GetInt32(0),
                                    IdVenda = reader.GetInt32(1),
                                    ProdutoId = reader.GetInt32(2),
                                    Descricao = reader.IsDBNull(3) ? "" : reader.GetString(3),
                                    CodProduto = reader.IsDBNull(4) ? "" : reader.GetString(4),
                                    Quantidade = reader.GetDecimal(5),
                                    ValorUnitario = reader.GetDecimal(6),
                                    ValorCusto = reader.IsDBNull(8) ? 0 : reader.GetDecimal(8),
                                    DescontoItem = reader.IsDBNull(9) ? 0 : reader.GetDecimal(9),
                                    StatusItem = reader.IsDBNull(10) ? "ATIVO" : reader.GetString(10)
                                };
                                
                                // O ValorTotal no objeto C# deve ser o valor BRUTO (Qtd * Preco) 
                                // para que a lógica de rateio e interface funcione corretamente.
                                // Se no banco o VALOR_TOTAL está salvo como líquido, reconstruímos o bruto aqui.
                                decimal valorNoBanco = reader.GetDecimal(7);
                                item.ValorTotal = Math.Round(item.Quantidade * item.ValorUnitario, 2, MidpointRounding.AwayFromZero);
                                
                                lista.Add(item);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao listar itens da venda: " + ex.Message);
            }
            return lista;
        }

        public List<Venda> Listar(string termo = "")
        {
            var lista = new List<Venda>();
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql = @"SELECT v.ID, v.COD_CLIENTE, c.NOME as NOME_CLIENTE, v.DATA_VENDA, 
                                         v.FORMA_PAGAMENTO, v.STATUS, v.VALOR_TOTAL,
                                         (SELECT LIST(p.NOME, ', ') FROM ITEM_VENDA i JOIN PRODUTOS p ON i.COD_PRODUTO = p.ID WHERE i.ID_VENDA = v.ID) as ITENS_RESUMO
                                  FROM VENDA v
                                  LEFT JOIN CLIENTES c ON v.COD_CLIENTE = c.ID_CLIENTE ";
                    
                    if (!string.IsNullOrEmpty(termo))
                    {
                        sql += "WHERE CAST(v.ID AS VARCHAR(10)) = @termo OR c.NOME LIKE @termo_like ";

                        // Tentar buscar por data
                        if (DateTime.TryParse(termo, out DateTime dataFiltro))
                        {
                            sql += "OR CAST(v.DATA_VENDA AS DATE) = @data_filtro ";
                        }

                        // Tentar buscar por valor
                        string termoLimpo = termo.Replace("R$", "").Replace(" ", "");
                        
                        // Se houver vírgula, tratamos como padrão brasileiro (1.500,00 -> 1500.00)
                        if (termoLimpo.Contains(","))
                        {
                            termoLimpo = termoLimpo.Replace(".", "").Replace(",", ".");
                        }

                        if (decimal.TryParse(termoLimpo, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out decimal valorFiltro))
                        {
                            sql += "OR v.VALOR_TOTAL = @valor_filtro ";
                        }
                    }
                    
                    sql += "ORDER BY v.DATA_VENDA DESC, v.ID DESC";

                    using (var cmd = new FbCommand(sql, conn))
                    {
                        if (!string.IsNullOrEmpty(termo))
                        {
                            cmd.Parameters.AddWithValue("@termo", termo);
                            cmd.Parameters.AddWithValue("@termo_like", "%" + termo + "%");

                            if (DateTime.TryParse(termo, out DateTime dataFiltro))
                            {
                                cmd.Parameters.AddWithValue("@data_filtro", dataFiltro.Date);
                            }

                            string termoLimpo = termo.Replace("R$", "").Replace(" ", "");
                            if (termoLimpo.Contains(","))
                            {
                                termoLimpo = termoLimpo.Replace(".", "").Replace(",", ".");
                            }

                            if (decimal.TryParse(termoLimpo, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out decimal valorFiltro))
                            {
                                cmd.Parameters.AddWithValue("@valor_filtro", valorFiltro);
                            }
                        }

                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                lista.Add(new Venda
                                {
                                    Id = reader.GetInt32(0),
                                    CodCliente = reader.IsDBNull(1) ? (int?)null : reader.GetInt32(1),
                                    NomeCliente = reader.IsDBNull(2) ? "CLIENTE NÃO INFORMADO" : reader.GetString(2),
                                    DataVenda = reader.GetDateTime(3),
                                    FormaPagamento = reader.IsDBNull(4) ? "" : reader.GetString(4),
                                    Status = reader.IsDBNull(5) ? "ABERTA" : reader.GetString(5),
                                    ValorTotal = reader.IsDBNull(6) ? 0 : reader.GetDecimal(6),
                                    ResumoItens = reader.IsDBNull(7) ? "" : reader.GetString(7)
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show("Erro ao listar vendas: " + ex.Message);
            }
            return lista;
        }

        public List<Venda> Listar(DateTime inicio, DateTime fim, string cliente = "")
        {
            var lista = new List<Venda>();
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql = @"SELECT v.ID, v.COD_CLIENTE, c.NOME as NOME_CLIENTE, v.DATA_VENDA, 
                                         v.FORMA_PAGAMENTO, v.STATUS, v.VALOR_TOTAL,
                                         (SELECT LIST(p.NOME, ', ') FROM ITEM_VENDA i JOIN PRODUTOS p ON i.COD_PRODUTO = p.ID WHERE i.ID_VENDA = v.ID) as ITENS_RESUMO
                                  FROM VENDA v
                                  LEFT JOIN CLIENTES c ON v.COD_CLIENTE = c.ID_CLIENTE 
                                  WHERE v.DATA_VENDA BETWEEN @inicio AND @fim ";
                    
                    if (!string.IsNullOrEmpty(cliente))
                    {
                        sql += "AND (c.NOME LIKE @cliente OR CAST(v.ID AS VARCHAR(10)) = @cliente) ";
                    }
                    
                    sql += "ORDER BY v.DATA_VENDA DESC, v.ID DESC";

                    using (var cmd = new FbCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@inicio", inicio.Date);
                        cmd.Parameters.AddWithValue("@fim", fim.Date.AddDays(1).AddSeconds(-1));
                        
                        if (!string.IsNullOrEmpty(cliente))
                        {
                            cmd.Parameters.AddWithValue("@cliente", "%" + cliente + "%");
                        }

                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                lista.Add(new Venda
                                {
                                    Id = reader.GetInt32(0),
                                    CodCliente = reader.IsDBNull(1) ? (int?)null : reader.GetInt32(1),
                                    NomeCliente = reader.IsDBNull(2) ? "CLIENTE NÃO INFORMADO" : reader.GetString(2),
                                    DataVenda = reader.GetDateTime(3),
                                    FormaPagamento = reader.IsDBNull(4) ? "" : reader.GetString(4),
                                    Status = reader.IsDBNull(5) ? "ABERTA" : reader.GetString(5),
                                    ValorTotal = reader.IsDBNull(6) ? 0 : reader.GetDecimal(6),
                                    ResumoItens = reader.IsDBNull(7) ? "" : reader.GetString(7)
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao listar vendas por período: " + ex.Message);
            }
            return lista;
        }

        public List<ProdutoRelatorio> RelatorioVendasPorProduto(DateTime inicio, DateTime fim)
        {
            var lista = new List<ProdutoRelatorio>();
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql = @"SELECT 
                                    p.ID, 
                                    p.CODIGO, 
                                    p.NOME, 
                                    SUM(i.QUANTIDADE) as TOTAL_QTD, 
                                    SUM(i.VALOR_TOTAL) as TOTAL_VENDA,
                                    SUM(i.QUANTIDADE * COALESCE(i.VALOR_CUSTO, p.VALOR_CUSTO, 0)) as TOTAL_CUSTO
                                  FROM ITEM_VENDA i
                                  JOIN VENDA v ON i.ID_VENDA = v.ID
                                  JOIN PRODUTOS p ON i.COD_PRODUTO = p.ID
                                  WHERE v.DATA_VENDA BETWEEN @inicio AND @fim
                                  AND v.STATUS <> 'CANCELADA'
                                  GROUP BY p.ID, p.CODIGO, p.NOME
                                  ORDER BY TOTAL_VENDA DESC";

                    using (var cmd = new FbCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@inicio", inicio.Date);
                        cmd.Parameters.AddWithValue("@fim", fim.Date.AddDays(1).AddSeconds(-1));

                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                lista.Add(new ProdutoRelatorio
                                {
                                    Id = reader.GetInt32(0),
                                    Codigo = reader.IsDBNull(1) ? "" : reader.GetString(1),
                                    Nome = reader.IsDBNull(2) ? "" : reader.GetString(2),
                                    Quantidade = reader.GetDecimal(3),
                                    ValorVenda = reader.GetDecimal(4),
                                    ValorCustoTotal = reader.GetDecimal(5)
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show("Erro ao gerar relatório de vendas por produto: " + ex.Message);
            }
            return lista;
        }

        public Venda? ObterPorId(int id)
        {
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql = @"SELECT v.ID, v.COD_CLIENTE, c.NOME as NOME_CLIENTE, v.DATA_VENDA, 
                                         v.FORMA_PAGAMENTO, v.STATUS, v.VALOR_TOTAL, v.DESCONTO_TOTAL,
                                         v.JUROS_TOTAL, v.OBSERVACAO, v.USUARIO_ID, v.DATA_CADASTRO, 
                                         v.USUARIO_ATUALIZACAO_ID, v.DATA_ATUALIZACAO,
                                         u1.NOME as NOME_USUARIO_CADASTRO,
                                         u2.NOME as NOME_USUARIO_ATUALIZACAO
                                  FROM VENDA v
                                  LEFT JOIN CLIENTES c ON v.COD_CLIENTE = c.ID_CLIENTE
                                  LEFT JOIN USUARIOS u1 ON v.USUARIO_ID = u1.ID_USUARIO
                                  LEFT JOIN USUARIOS u2 ON v.USUARIO_ATUALIZACAO_ID = u2.ID_USUARIO
                                  WHERE v.ID = @id";

                    using (var cmd = new FbCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                return new Venda
                                {
                                    Id = reader.GetInt32(0),
                                    CodCliente = reader.IsDBNull(1) ? (int?)null : reader.GetInt32(1),
                                    NomeCliente = reader.IsDBNull(2) ? "CLIENTE NÃO INFORMADO" : reader.GetString(2),
                                    DataVenda = reader.GetDateTime(3),
                                    FormaPagamento = reader.IsDBNull(4) ? "" : reader.GetString(4),
                                    Status = reader.IsDBNull(5) ? "ABERTA" : reader.GetString(5),
                                    ValorTotal = reader.IsDBNull(6) ? 0 : reader.GetDecimal(6),
                                    DescontoTotal = reader.IsDBNull(7) ? 0 : reader.GetDecimal(7),
                                    JurosTotal = reader.IsDBNull(8) ? 0 : reader.GetDecimal(8),
                                    Observacao = reader.IsDBNull(9) ? "" : reader.GetString(9),
                                    UsuarioId = reader.IsDBNull(10) ? (int?)null : reader.GetInt32(10),
                                    DataCadastro = reader.IsDBNull(11) ? (DateTime?)null : reader.GetDateTime(11),
                                    UsuarioAtualizacaoId = reader.IsDBNull(12) ? (int?)null : reader.GetInt32(12),
                                    DataAtualizacao = reader.IsDBNull(13) ? (DateTime?)null : reader.GetDateTime(13),
                                    NomeUsuarioCadastro = reader.IsDBNull(14) ? "N/A" : reader.GetString(14),
                                    NomeUsuarioAtualizacao = reader.IsDBNull(15) ? "N/A" : reader.GetString(15)
                                };
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao obter venda: " + ex.Message);
            }
            return null;
        }

        public void Excluir(int vendaId)
        {
            ContasReceberDAL receberDal = new ContasReceberDAL();
            ProdutoDAL produtoDal = new ProdutoDAL();
            Venda? v = ObterPorId(vendaId);

            if (receberDal.TemParcelasPagas(vendaId))
            {
                throw new Exception("Não é possível excluir esta venda! Existem parcelas QUITADAS vinculadas a ela.");
            }

            using (var conn = Database.GetConnection())
            {
                conn.Open();
                using (var trans = conn.BeginTransaction())
                {
                    try
                    {
                        // 1. Estornar estoque dos itens com Log
                        var itens = ListarItens(vendaId);
                        foreach (var item in itens)
                        {
                            produtoDal.EstornarEstoqueAtomico(item.ProdutoId, item.Quantidade, "EXCLUSÃO VENDA", vendaId, trans);
                        }

                        // 2. Excluir contas a receber
                        receberDal.ExcluirPorVenda(vendaId, trans);

                        // 3. Excluir itens da venda
                        string sqlItens = "DELETE FROM ITEM_VENDA WHERE ID_VENDA = @id_venda";
                        using (var cmdItens = new FbCommand(sqlItens, conn, trans))
                        {
                            cmdItens.Parameters.AddWithValue("@id_venda", vendaId);
                            cmdItens.ExecuteNonQuery();
                        }

                        // 4. Excluir a venda
                        AuditoriaDAL.Registrar("EXCLUSÃO", "VENDA", vendaId.ToString(), "Venda excluída (incluindo itens e financeiro relacionado).", trans);

                        string sqlVenda = "DELETE FROM VENDA WHERE ID = @id";
                        using (var cmdVenda = new FbCommand(sqlVenda, conn, trans))
                        {
                            cmdVenda.Parameters.AddWithValue("@id", vendaId);
                            cmdVenda.ExecuteNonQuery();
                        }

                        // 5. Atualizar histórico do cliente se houver
                        if (v != null && v.CodCliente.HasValue)
                        {
                            new ClienteDAL().AtualizarHistoricoCliente(v.CodCliente.Value, trans);
                        }

                        trans.Commit();
                    }
                    catch
                    {
                        trans.Rollback();
                        throw;
                    }
                }
            }
        }

        public void QuitarVenda(int vendaId, FbTransaction? trans = null)
        {
            try
            {
                FbConnection conn = trans?.Connection ?? Database.GetConnection();
                bool fecharConexao = trans == null;

                try
                {
                    if (conn.State != System.Data.ConnectionState.Open) conn.Open();
                    string sql = "UPDATE VENDA SET STATUS = 'QUITADA' WHERE ID = @id";
                    using (var cmd = new FbCommand(sql, conn, trans))
                    {
                        cmd.Parameters.AddWithValue("@id", vendaId);
                        cmd.ExecuteNonQuery();
                        
                        AuditoriaDAL.Registrar("QUITAÇÃO", "VENDA", vendaId.ToString(), "Venda quitada pelo sistema.", trans);
                    }
                }
                finally
                {
                    if (fecharConexao) conn.Dispose();
                }
            }
            catch (Exception ex)
            {
                throw new Exception("Erro ao quitar venda: " + ex.Message);
            }
        }
    }
}
