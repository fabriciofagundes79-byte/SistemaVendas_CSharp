using FirebirdSql.Data.FirebirdClient;
using System;
using System.Collections.Generic;

// Alias para evitar ambiguidade com System.Windows.Forms
using MessageBox = System.Windows.MessageBox;

namespace SistemaVendas
{
    public class ProdutoDAL
    {
        public List<Produto> ListarTodos()
        {
            return Buscar("");
        }

        public Produto? ObterPorId(int id)
        {
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql = @"SELECT ID, NOME, CODIGO, PRECO as PRECO_VENDA, QUANTIDADE, FORNECEDOR, VALOR_CUSTO, MARGEM as MARGEM_LUCRO, 
                                 GRUPO_ID, ESTOQUE_MINIMO, ULTIMA_MOVIMENTACAO, ATIVO,
                                 USUARIO_CADASTRO_ID, DATA_CADASTRO, USUARIO_ATUALIZACAO_ID, DATA_ATUALIZACAO 
                                 FROM PRODUTOS WHERE ID = @id";
                    
                    using (var cmd = new FbCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                return new Produto
                                {
                                    Id = reader.GetInt32(0),
                                    Nome = reader.IsDBNull(1) ? "" : reader.GetString(1),
                                    Codigo = reader.IsDBNull(2) ? "" : reader.GetString(2),
                                    PrecoVenda = reader.IsDBNull(3) ? 0 : reader.GetDecimal(3),
                                    Quantidade = reader.IsDBNull(4) ? 0 : reader.GetDecimal(4),
                                    Fornecedor = reader.IsDBNull(5) ? "" : reader.GetString(5),
                                    ValorCusto = reader.IsDBNull(6) ? 0 : reader.GetDecimal(6),
                                    MargemLucro = reader.IsDBNull(7) ? 0 : reader.GetDecimal(7),
                                    GrupoId = reader.IsDBNull(8) ? (int?)null : reader.GetInt32(8),
                                    EstoqueMinimo = reader.IsDBNull(9) ? 0 : reader.GetDecimal(9),
                                    UltimaMovimentacao = reader.IsDBNull(10) ? (DateTime?)null : reader.GetDateTime(10),
                                    Ativo = reader.IsDBNull(11) || Convert.ToInt32(reader.GetValue(11)) == 1,
                                    UsuarioCadastroId = reader.IsDBNull(12) ? (int?)null : reader.GetInt32(12),
                                    DataCadastro = reader.IsDBNull(13) ? (DateTime?)null : reader.GetDateTime(13),
                                    UsuarioAtualizacaoId = reader.IsDBNull(14) ? (int?)null : reader.GetInt32(14),
                                    DataAtualizacao = reader.IsDBNull(15) ? (DateTime?)null : reader.GetDateTime(15)
                                };
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao obter produto por ID: " + ex.Message);
            }
            return null;
        }

        public Produto? ObterPorCodigo(string codigo)
        {
            if (string.IsNullOrWhiteSpace(codigo)) return null;
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql = @"SELECT ID, NOME, CODIGO, PRECO as PRECO_VENDA, QUANTIDADE, FORNECEDOR, VALOR_CUSTO, MARGEM as MARGEM_LUCRO, 
                                 GRUPO_ID, ESTOQUE_MINIMO, ULTIMA_MOVIMENTACAO, ATIVO,
                                 USUARIO_CADASTRO_ID, DATA_CADASTRO, USUARIO_ATUALIZACAO_ID, DATA_ATUALIZACAO 
                                 FROM PRODUTOS WHERE CODIGO = @cod";
                    
                    using (var cmd = new FbCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@cod", codigo);
                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                return new Produto
                                {
                                    Id = reader.GetInt32(0),
                                    Nome = reader.IsDBNull(1) ? "" : reader.GetString(1),
                                    Codigo = reader.IsDBNull(2) ? "" : reader.GetString(2),
                                    PrecoVenda = reader.IsDBNull(3) ? 0 : reader.GetDecimal(3),
                                    Quantidade = reader.IsDBNull(4) ? 0 : reader.GetDecimal(4),
                                    Fornecedor = reader.IsDBNull(5) ? "" : reader.GetString(5),
                                    ValorCusto = reader.IsDBNull(6) ? 0 : reader.GetDecimal(6),
                                    MargemLucro = reader.IsDBNull(7) ? 0 : reader.GetDecimal(7),
                                    GrupoId = reader.IsDBNull(8) ? (int?)null : reader.GetInt32(8),
                                    EstoqueMinimo = reader.IsDBNull(9) ? 0 : reader.GetDecimal(9),
                                    UltimaMovimentacao = reader.IsDBNull(10) ? (DateTime?)null : reader.GetDateTime(10),
                                    Ativo = reader.IsDBNull(11) || Convert.ToInt32(reader.GetValue(11)) == 1,
                                    UsuarioCadastroId = reader.IsDBNull(12) ? (int?)null : reader.GetInt32(12),
                                    DataCadastro = reader.IsDBNull(13) ? (DateTime?)null : reader.GetDateTime(13),
                                    UsuarioAtualizacaoId = reader.IsDBNull(14) ? (int?)null : reader.GetInt32(14),
                                    DataAtualizacao = reader.IsDBNull(15) ? (DateTime?)null : reader.GetDateTime(15)
                                };
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao obter produto por código: " + ex.Message);
            }
            return null;
        }

        public List<Produto> BuscarPorSimilaridade(string descricao)
        {
            var lista = new List<Produto>();
            if (string.IsNullOrWhiteSpace(descricao)) return lista;

            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    // Busca por partes da descrição para sugerir
                    string sql = @"SELECT FIRST 5 ID, NOME, CODIGO, MARGEM as MARGEM_LUCRO, PRECO as PRECO_VENDA 
                                 FROM PRODUTOS 
                                 WHERE ATIVO = 1 AND NOME LIKE @termo 
                                 ORDER BY NOME";

                    using (var cmd = new FbCommand(sql, conn))
                    {
                        // Pega as primeiras 2 palavras da descrição para uma busca mais ampla
                        var palavras = descricao.Split(' ');
                        string termo = palavras.Length > 0 ? palavras[0] : descricao;
                        if (palavras.Length > 1) termo += "%" + palavras[1];

                        cmd.Parameters.AddWithValue("@termo", "%" + termo + "%");
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                lista.Add(new Produto
                                {
                                    Id = reader.GetInt32(0),
                                    Nome = reader.GetString(1),
                                    Codigo = reader.IsDBNull(2) ? "" : reader.GetString(2),
                                    MargemLucro = reader.IsDBNull(3) ? 0 : reader.GetDecimal(3),
                                    PrecoVenda = reader.IsDBNull(4) ? 0 : reader.GetDecimal(4)
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Erro ao buscar similaridade: " + ex.Message);
            }
            return lista;
        }

        public List<Produto> Buscar(string termo)
        {
            var lista = new List<Produto>();
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql = @"SELECT ID, NOME, CODIGO, PRECO as PRECO_VENDA, QUANTIDADE, FORNECEDOR, VALOR_CUSTO, MARGEM as MARGEM_LUCRO, 
                                 GRUPO_ID, ESTOQUE_MINIMO, ULTIMA_MOVIMENTACAO, ATIVO,
                                 USUARIO_CADASTRO_ID, DATA_CADASTRO, USUARIO_ATUALIZACAO_ID, DATA_ATUALIZACAO 
                                 FROM PRODUTOS ";
                    
                    if (!string.IsNullOrEmpty(termo))
                    {
                        sql += "WHERE NOME LIKE @termo OR CODIGO LIKE @termo OR CAST(ID AS VARCHAR(10)) = @termo_exato ";
                    }
                    
                    sql += "ORDER BY NOME";
                    
                    using (var cmd = new FbCommand(sql, conn))
                    {
                        if (!string.IsNullOrEmpty(termo))
                        {
                            cmd.Parameters.AddWithValue("@termo", "%" + termo + "%");
                            cmd.Parameters.AddWithValue("@termo_exato", termo);
                        }

                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                lista.Add(new Produto
                                {
                                    Id = reader.GetInt32(0),
                                    Nome = reader.IsDBNull(1) ? "" : reader.GetString(1),
                                    Codigo = reader.IsDBNull(2) ? "" : reader.GetString(2),
                                    PrecoVenda = reader.IsDBNull(3) ? 0 : reader.GetDecimal(3),
                                    Quantidade = reader.IsDBNull(4) ? 0 : reader.GetDecimal(4),
                                    Fornecedor = reader.IsDBNull(5) ? "" : reader.GetString(5),
                                    ValorCusto = reader.IsDBNull(6) ? 0 : reader.GetDecimal(6),
                                    MargemLucro = reader.IsDBNull(7) ? 0 : reader.GetDecimal(7),
                                    GrupoId = reader.IsDBNull(8) ? (int?)null : reader.GetInt32(8),
                                    EstoqueMinimo = reader.IsDBNull(9) ? 0 : reader.GetDecimal(9),
                                    UltimaMovimentacao = reader.IsDBNull(10) ? (DateTime?)null : reader.GetDateTime(10),
                                    Ativo = reader.IsDBNull(11) || Convert.ToInt32(reader.GetValue(11)) == 1,
                                    UsuarioCadastroId = reader.IsDBNull(12) ? (int?)null : reader.GetInt32(12),
                                    DataCadastro = reader.IsDBNull(13) ? (DateTime?)null : reader.GetDateTime(13),
                                    UsuarioAtualizacaoId = reader.IsDBNull(14) ? (int?)null : reader.GetInt32(14),
                                    DataAtualizacao = reader.IsDBNull(15) ? (DateTime?)null : reader.GetDateTime(15)
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show("Erro ao buscar produtos: " + ex.Message);
            }
            return lista;
        }

        public bool AtualizarEstoqueECusto(int id, decimal quantidadeAdicionar, decimal novoCusto = 0, FbTransaction? trans = null, string motivo = "COMPRA/ENTRADA")
        {
            try
            {
                FbConnection conn = trans?.Connection ?? Database.GetConnection();
                bool fecharConexao = trans == null;

                try
                {
                    if (conn.State != System.Data.ConnectionState.Open) conn.Open();

                    // Lock do registro para garantir atomicidade (Modelo Python)
                    string sqlSelect = "SELECT QUANTIDADE FROM PRODUTOS WHERE ID = @id FOR UPDATE WITH LOCK";
                    decimal estoqueAtual = 0;
                    using (var cmdSelect = new FbCommand(sqlSelect, conn, trans))
                    {
                        cmdSelect.Parameters.AddWithValue("@id", id);
                        var result = cmdSelect.ExecuteScalar();
                        if (result == null || result == DBNull.Value) return false;
                        estoqueAtual = Convert.ToDecimal(result);
                    }

                    decimal novoEstoque = estoqueAtual + quantidadeAdicionar;
                    string sqlUpdate;

                    if (novoCusto > 0)
                    {
                        sqlUpdate = @"UPDATE PRODUTOS SET 
                                     QUANTIDADE = @qtd,
                                     VALOR_CUSTO = @custo,
                                     ULTIMA_MOVIMENTACAO = CURRENT_TIMESTAMP
                                     WHERE ID = @id";
                    }
                    else
                    {
                        sqlUpdate = @"UPDATE PRODUTOS SET 
                                     QUANTIDADE = @qtd,
                                     ULTIMA_MOVIMENTACAO = CURRENT_TIMESTAMP
                                     WHERE ID = @id";
                    }

                    using (var cmdUpdate = new FbCommand(sqlUpdate, conn, trans))
                    {
                        cmdUpdate.Parameters.AddWithValue("@qtd", novoEstoque);
                        if (novoCusto > 0) cmdUpdate.Parameters.AddWithValue("@custo", novoCusto);
                        cmdUpdate.Parameters.AddWithValue("@id", id);
                        cmdUpdate.ExecuteNonQuery();
                    }

                    // Registrar movimentação
                    RegistrarMovimentacao(new MovimentacaoEstoque
                    {
                        ProdutoId = id,
                        Tipo = quantidadeAdicionar >= 0 ? "ENTRADA" : "SAIDA",
                        Quantidade = Math.Abs(quantidadeAdicionar),
                        Motivo = motivo,
                        SaldoAnterior = estoqueAtual,
                        SaldoAtual = novoEstoque
                    }, trans);

                    return true;
                }
                finally
                {
                    if (fecharConexao) conn.Dispose();
                }
            }
                catch (Exception ex)
                {
                    if (trans == null)
                    {
                        System.Windows.MessageBox.Show("Erro ao atualizar estoque/custo: " + ex.Message);
                        return false;
                    }
                    else
                    {
                        throw new Exception("Erro ao atualizar estoque/custo na transação: " + ex.Message, ex);
                    }
                }
        }

        public decimal BaixarEstoqueAtomico(int produtoId, decimal quantidade, FbTransaction? trans = null)
        {
            return BaixarEstoqueAtomico(produtoId, quantidade, "VENDA", null, trans);
        }

        public decimal BaixarEstoqueAtomico(int produtoId, decimal quantidade, string motivo, int? idReferencia, FbTransaction? trans = null)
        {
            try
            {
                FbConnection conn = trans?.Connection ?? Database.GetConnection();
                bool fecharConexao = trans == null;

                try
                {
                    if (conn.State != System.Data.ConnectionState.Open) conn.Open();

                    // Lock do registro para evitar concorrência (Modelo Python)
                    string sqlSelect = "SELECT QUANTIDADE FROM PRODUTOS WHERE ID = @id FOR UPDATE WITH LOCK";
                    decimal estoqueAtual = 0;

                    using (var cmdSelect = new FbCommand(sqlSelect, conn, trans))
                    {
                        cmdSelect.Parameters.AddWithValue("@id", produtoId);
                        var result = cmdSelect.ExecuteScalar();
                        if (result == null) throw new Exception($"Produto ID {produtoId} não encontrado.");
                        estoqueAtual = Convert.ToDecimal(result);
                    }

                    if (quantidade > estoqueAtual)
                    {
                        throw new Exception($"Estoque insuficiente para o produto ID {produtoId}. Disponível: {estoqueAtual}, Solicitado: {quantidade}");
                    }

                    decimal novoEstoque = estoqueAtual - quantidade;
                    string sqlUpdate = "UPDATE PRODUTOS SET QUANTIDADE = @novo_estoque, ULTIMA_MOVIMENTACAO = CURRENT_TIMESTAMP WHERE ID = @id";
                    
                    using (var cmdUpdate = new FbCommand(sqlUpdate, conn, trans))
                    {
                        cmdUpdate.Parameters.AddWithValue("@novo_estoque", novoEstoque);
                        cmdUpdate.Parameters.AddWithValue("@id", produtoId);
                        cmdUpdate.ExecuteNonQuery();
                    }

                    // Registrar movimentação
                    RegistrarMovimentacao(new MovimentacaoEstoque
                    {
                        ProdutoId = produtoId,
                        Tipo = "SAIDA",
                        Quantidade = quantidade,
                        Motivo = motivo,
                        IdReferencia = idReferencia,
                        SaldoAnterior = estoqueAtual,
                        SaldoAtual = novoEstoque
                    }, trans);

                    return novoEstoque;
                }
                finally
                {
                    if (fecharConexao) conn.Dispose();
                }
            }
            catch (Exception ex)
            {
                throw new Exception("Erro na baixa atômica de estoque: " + ex.Message);
            }
        }

        public void EstornarEstoqueAtomico(int produtoId, decimal quantidade, FbTransaction? trans = null)
        {
            EstornarEstoqueAtomico(produtoId, quantidade, "ESTORNO", null, trans);
        }

        public void EstornarEstoqueAtomico(int produtoId, decimal quantidade, string motivo, int? idReferencia, FbTransaction? trans = null)
        {
            try
            {
                FbConnection conn = trans?.Connection ?? Database.GetConnection();
                bool fecharConexao = trans == null;

                try
                {
                    if (conn.State != System.Data.ConnectionState.Open) conn.Open();

                    // Lock do registro (Modelo Python)
                    string sqlSelect = "SELECT QUANTIDADE FROM PRODUTOS WHERE ID = @id FOR UPDATE WITH LOCK";
                    decimal estoqueAtual = 0;

                    using (var cmdSelect = new FbCommand(sqlSelect, conn, trans))
                    {
                        cmdSelect.Parameters.AddWithValue("@id", produtoId);
                        var result = cmdSelect.ExecuteScalar();
                        if (result == null) throw new Exception($"Produto ID {produtoId} não encontrado.");
                        estoqueAtual = Convert.ToDecimal(result);
                    }

                    decimal novoEstoque = estoqueAtual + quantidade;
                    string sqlUpdate = "UPDATE PRODUTOS SET QUANTIDADE = @novo_estoque, ULTIMA_MOVIMENTACAO = CURRENT_TIMESTAMP WHERE ID = @id";

                    using (var cmdUpdate = new FbCommand(sqlUpdate, conn, trans))
                    {
                        cmdUpdate.Parameters.AddWithValue("@novo_estoque", novoEstoque);
                        cmdUpdate.Parameters.AddWithValue("@id", produtoId);
                        cmdUpdate.ExecuteNonQuery();
                    }

                    // Registrar movimentação
                    RegistrarMovimentacao(new MovimentacaoEstoque
                    {
                        ProdutoId = produtoId,
                        Tipo = "ENTRADA",
                        Quantidade = quantidade,
                        Motivo = motivo,
                        IdReferencia = idReferencia,
                        SaldoAnterior = estoqueAtual,
                        SaldoAtual = novoEstoque
                    }, trans);
                }
                finally
                {
                    if (fecharConexao) conn.Dispose();
                }
            }
            catch (Exception ex)
            {
                throw new Exception("Erro no estorno atômico de estoque: " + ex.Message);
            }
        }

        public void RegistrarMovimentacao(MovimentacaoEstoque mov, FbTransaction? trans = null)
        {
            try
            {
                FbConnection conn = trans?.Connection ?? Database.GetConnection();
                bool fecharConexao = trans == null;

                try
                {
                    if (conn.State != System.Data.ConnectionState.Open) conn.Open();

                    string sql = @"INSERT INTO MOVIMENTACAO_ESTOQUE (
                                    ID_PRODUTO, TIPO, QUANTIDADE, DATA_MOVIMENTACAO, 
                                    USUARIO_ID, MOTIVO, ID_REFERENCIA, SALDO_ANTERIOR, SALDO_ATUAL
                                ) VALUES (
                                    @prod, @tipo, @qtd, CURRENT_TIMESTAMP, 
                                    @user, @motivo, @ref, @anterior, @atual
                                )";

                    using (var cmd = new FbCommand(sql, conn, trans))
                    {
                        cmd.Parameters.AddWithValue("@prod", mov.ProdutoId);
                        cmd.Parameters.AddWithValue("@tipo", mov.Tipo);
                        cmd.Parameters.AddWithValue("@qtd", mov.Quantidade);
                        cmd.Parameters.AddWithValue("@user", (object?)Sessao.UsuarioId ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@motivo", mov.Motivo);
                        cmd.Parameters.AddWithValue("@ref", (object?)mov.IdReferencia ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@anterior", mov.SaldoAnterior);
                        cmd.Parameters.AddWithValue("@atual", mov.SaldoAtual);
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
                System.Diagnostics.Debug.WriteLine("Erro ao registrar movimentação de estoque: " + ex.Message);
            }
        }

        public bool AtualizarMargemEPreco(int id, decimal margem, decimal precoVenda, FbTransaction? trans = null)
        {
            try
            {
                FbConnection conn = trans?.Connection ?? Database.GetConnection();
                bool fecharConexao = trans == null;
                try
                {
                    if (conn.State != System.Data.ConnectionState.Open) conn.Open();
                    string sql = @"UPDATE PRODUTOS SET 
                                 MARGEM = @margem,
                                 PRECO = @preco
                                 WHERE ID = @id";

                    using (var cmd = new FbCommand(sql, conn, trans))
                    {
                        cmd.Parameters.AddWithValue("@margem", margem);
                        cmd.Parameters.AddWithValue("@preco", precoVenda);
                        cmd.Parameters.AddWithValue("@id", id);
                        cmd.ExecuteNonQuery();
                    }
                    return true;
                }
                finally
                {
                    if (fecharConexao) conn.Dispose();
                }
            }
            catch (Exception ex)
            {
                if (trans == null) MessageBox.Show("Erro ao atualizar margem/preço: " + ex.Message);
                return false;
            }

        }
        public bool Salvar(Produto p)
        {
            return SalvarInterno(p, true);
        }

        private bool SalvarInterno(Produto p, bool permitirRetry)
        {
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql;
                    if (p.Id > 0)
                    {
                        // Obter estoque anterior para log de ajuste manual
                        decimal estoqueAnterior = 0;
                        using (var cmdOld = new FbCommand("SELECT QUANTIDADE FROM PRODUTOS WHERE ID = @id", conn))
                        {
                            cmdOld.Parameters.AddWithValue("@id", p.Id);
                            estoqueAnterior = Convert.ToDecimal(cmdOld.ExecuteScalar() ?? 0);
                        }

                        sql = @"UPDATE PRODUTOS SET 
                                NOME=@nome, CODIGO=@codigo, PRECO=@preco, QUANTIDADE=@quantidade, 
                                FORNECEDOR=@fornecedor, VALOR_CUSTO=@custo, MARGEM=@margem, 
                                GRUPO_ID=@grupo_id, ESTOQUE_MINIMO=@estoque_min, ATIVO=@ativo,
                                USUARIO_ATUALIZACAO_ID=@u_alt, DATA_ATUALIZACAO=CURRENT_TIMESTAMP
                                WHERE ID=@id";

                        using (var cmd = new FbCommand(sql, conn))
                        {
                            cmd.Parameters.AddWithValue("@nome", p.Nome ?? "");
                            cmd.Parameters.AddWithValue("@codigo", p.Codigo ?? "");
                            cmd.Parameters.AddWithValue("@preco", p.PrecoVenda);
                            cmd.Parameters.AddWithValue("@quantidade", p.Quantidade);
                            cmd.Parameters.AddWithValue("@fornecedor", p.Fornecedor ?? "");
                            cmd.Parameters.AddWithValue("@custo", p.ValorCusto);
                            cmd.Parameters.AddWithValue("@margem", p.MargemLucro);
                            cmd.Parameters.AddWithValue("@grupo_id", (object?)p.GrupoId ?? DBNull.Value);
                            cmd.Parameters.AddWithValue("@estoque_min", p.EstoqueMinimo);
                            cmd.Parameters.AddWithValue("@ativo", p.Ativo ? 1 : 0);
                            cmd.Parameters.AddWithValue("@u_alt", Sessao.UsuarioId);
                            cmd.Parameters.AddWithValue("@id", p.Id);
                            cmd.ExecuteNonQuery();
                        }

                        // Se a quantidade mudou, registra ajuste manual
                        if (p.Quantidade != estoqueAnterior)
                        {
                            RegistrarMovimentacao(new MovimentacaoEstoque
                            {
                                ProdutoId = p.Id,
                                Tipo = p.Quantidade > estoqueAnterior ? "ENTRADA" : "SAIDA",
                                Quantidade = Math.Abs(p.Quantidade - estoqueAnterior),
                                Motivo = "AJUSTE MANUAL",
                                SaldoAnterior = estoqueAnterior,
                                SaldoAtual = p.Quantidade
                            });
                        }
                    }
                    else
                    {
                        sql = @"INSERT INTO PRODUTOS (
                                NOME, CODIGO, PRECO, QUANTIDADE, FORNECEDOR, VALOR_CUSTO, MARGEM, 
                                GRUPO_ID, ESTOQUE_MINIMO, ATIVO, DATA_CADASTRO, USUARIO_CADASTRO_ID, DATA_ATUALIZACAO
                                ) VALUES (@nome, @codigo, @preco, @quantidade, @fornecedor, @custo, @margem, 
                                @grupo_id, @estoque_min, @ativo, CURRENT_TIMESTAMP, @u_cad, CURRENT_TIMESTAMP)
                                RETURNING ID";

                        using (var cmd = new FbCommand(sql, conn))
                        {
                            cmd.Parameters.AddWithValue("@nome", p.Nome ?? "");
                            cmd.Parameters.AddWithValue("@codigo", p.Codigo ?? "");
                            cmd.Parameters.AddWithValue("@preco", p.PrecoVenda);
                            cmd.Parameters.AddWithValue("@quantidade", p.Quantidade);
                            cmd.Parameters.AddWithValue("@fornecedor", p.Fornecedor ?? "");
                            cmd.Parameters.AddWithValue("@custo", p.ValorCusto);
                            cmd.Parameters.AddWithValue("@margem", p.MargemLucro);
                            cmd.Parameters.AddWithValue("@grupo_id", (object?)p.GrupoId ?? DBNull.Value);
                            cmd.Parameters.AddWithValue("@estoque_min", p.EstoqueMinimo);
                            cmd.Parameters.AddWithValue("@ativo", p.Ativo ? 1 : 0);
                            cmd.Parameters.AddWithValue("@u_cad", Sessao.UsuarioId);
                            p.Id = Convert.ToInt32(cmd.ExecuteScalar());
                        }

                        // Registro inicial de estoque
                        if (p.Quantidade != 0)
                        {
                            RegistrarMovimentacao(new MovimentacaoEstoque
                            {
                                ProdutoId = p.Id,
                                Tipo = "ENTRADA",
                                Quantidade = p.Quantidade,
                                Motivo = "ESTOQUE INICIAL",
                                SaldoAnterior = 0,
                                SaldoAtual = p.Quantidade
                            });
                        }
                    }
                    return true;
                }
            }
            catch (Exception ex)
            {
                if (permitirRetry && (ex.Message.Contains("violation of PRIMARY or UNIQUE KEY") || ex.Message.Contains("PK_PRODUTOS")))
                {
                    try
                    {
                        // Sincroniza o generator e tenta salvar novamente
                        SincronizarGenerator(false);
                        return SalvarInterno(p, false);
                    }
                    catch (Exception exSync)
                    {
                        throw new Exception($"Erro de chave primária ao salvar produto '{p.Nome}'. Tentativa de correção automática falhou: {exSync.Message}. Original: {ex.Message}");
                    }
                }
                MessageBox.Show("Erro ao salvar produto: " + ex.Message);
                return false;
            }
        }

        public void SincronizarGenerator(bool mostrarMensagem = true)
        {
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    
                    // 1. Detectar se usa IDENTITY (Firebird 3+) ou Generator Tradicional
                    bool isIdentity = false;
                    string identityColumn = "";
                    string generatorName = "";

                    string sqlDetect = @"
                        SELECT 
                            f.RDB$FIELD_NAME, 
                            f.RDB$IDENTITY_TYPE,
                            f.RDB$GENERATOR_NAME
                        FROM RDB$RELATION_FIELDS f
                        WHERE f.RDB$RELATION_NAME = 'PRODUTOS' 
                        AND f.RDB$IDENTITY_TYPE IS NOT NULL";

                    using (var cmd = new FbCommand(sqlDetect, conn))
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            identityColumn = reader[0].ToString()?.Trim() ?? "";
                            isIdentity = true;
                        }
                    }

                    // 2. Obter o valor máximo atual
                    int maxId = 0;
                    using (var cmdMax = new FbCommand("SELECT MAX(ID) FROM PRODUTOS", conn))
                    {
                        var result = cmdMax.ExecuteScalar();
                        if (result != null && result != DBNull.Value) maxId = Convert.ToInt32(result);
                    }

                    // 3. Sincronizar usando a sintaxe apropriada
                    if (isIdentity)
                    {
                        // Padrão Firebird 4 (IDENTITY)
                        using (var cmdSet = new FbCommand($"ALTER TABLE PRODUTOS ALTER COLUMN {identityColumn} RESTART WITH {maxId + 1}", conn))
                        {
                            cmdSet.ExecuteNonQuery();
                        }
                        if (mostrarMensagem)
                            MessageBox.Show($"Sincronização Firebird 4 concluída!\nColuna Identity (Produtos): {identityColumn}\nReiniciado com: {maxId + 1}", "Sucesso");
                    }
                    else
                    {
                        // Padrão Tradicional (Generator)
                        using (var cmdGen = new FbCommand("SELECT RDB$GENERATOR_NAME FROM RDB$GENERATORS WHERE RDB$SYSTEM_FLAG = 0 AND (RDB$GENERATOR_NAME LIKE '%PRODUTO%' OR RDB$GENERATOR_NAME LIKE '%ID_PROD%')", conn))
                        {
                            var result = cmdGen.ExecuteScalar();
                            if (result != null) generatorName = result.ToString()?.Trim() ?? "";
                        }

                        if (string.IsNullOrEmpty(generatorName)) generatorName = "GEN_PRODUTOS_ID";

                        using (var cmdSet = new FbCommand($"SET GENERATOR {generatorName} TO {maxId}", conn))
                        {
                            cmdSet.ExecuteNonQuery();
                        }
                        if (mostrarMensagem)
                            MessageBox.Show($"Sincronização Tradicional concluída!\nGenerator (Produtos): {generatorName}\nNovo valor: {maxId}", "Sucesso");
                    }
                }
            }
            catch (Exception ex)
            {
                if (mostrarMensagem)
                    MessageBox.Show("Erro ao sincronizar banco de produtos: " + ex.Message, "Erro");
                else
                    throw;
            }
        }

        public bool Excluir(int id)
        {
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql = "DELETE FROM PRODUTOS WHERE ID = @id";
                    using (var cmd = new FbCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        cmd.ExecuteNonQuery();
                        return true;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao excluir produto: " + ex.Message);
                return false;
            }
        }

        public List<AuditoriaEstoque> ObterAuditoriaEstoque()
        {
            var lista = new List<AuditoriaEstoque>();
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql = @"
                        SELECT 
                            p.ID, 
                            p.NOME, 
                            p.CODIGO, 
                            p.QUANTIDADE as ESTOQUE_ATUAL,
                            (SELECT COALESCE(SUM(iv.QUANTIDADE), 0) FROM ITEM_VENDA iv WHERE iv.COD_PRODUTO = p.ID) as TOTAL_VENDIDO,
                            (SELECT COALESCE(SUM(inf.QUANTIDADE), 0) FROM ITENS_NOTA_FORNECEDOR inf WHERE inf.ID_PRODUTO = p.ID) as TOTAL_COMPRADO
                        FROM PRODUTOS p
                        WHERE p.ATIVO = 1
                        ORDER BY p.NOME";

                    using (var cmd = new FbCommand(sql, conn))
                    {
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                lista.Add(new AuditoriaEstoque
                                {
                                    ProdutoId = reader.GetInt32(0),
                                    Nome = reader.GetString(1),
                                    Codigo = reader.IsDBNull(2) ? "" : reader.GetString(2),
                                    EstoqueAtual = reader.GetDecimal(3),
                                    TotalVendido = reader.GetDecimal(4),
                                    TotalComprado = reader.GetDecimal(5)
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao obter auditoria de estoque: " + ex.Message);
            }
            return lista;
        }

        public List<CompraHistorico> ListarHistoricoCompras(int produtoId, DateTime? inicio = null, DateTime? fim = null)
        {
            List<CompraHistorico> lista = new List<CompraHistorico>();
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql = @"
                        SELECT 
                            n.DATA_EMISSAO,
                            f.RAZAO_SOCIAL as FORNECEDOR,
                            i.QUANTIDADE,
                            i.VALOR_UNITARIO,
                            i.CUSTO_FINAL,
                            n.NUMERO as NOTA
                        FROM ITENS_NOTA_FORNECEDOR i
                        JOIN NOTAS_FORNECEDOR n ON i.ID_NOTA = n.ID
                        JOIN FORNECEDORES f ON n.ID_FORNECEDOR = f.ID
                        WHERE i.ID_PRODUTO = @produtoId ";

                    if (inicio.HasValue) sql += " AND n.DATA_EMISSAO >= @inicio ";
                    if (fim.HasValue) sql += " AND n.DATA_EMISSAO <= @fim ";

                    sql += " ORDER BY n.DATA_EMISSAO DESC";

                    using (var cmd = new FbCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@produtoId", produtoId);
                        if (inicio.HasValue) cmd.Parameters.AddWithValue("@inicio", inicio.Value);
                        if (fim.HasValue) cmd.Parameters.AddWithValue("@fim", fim.Value.Date.AddDays(1).AddSeconds(-1));

                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                lista.Add(new CompraHistorico
                                {
                                    Data = reader.GetDateTime(0),
                                    Fornecedor = reader.IsDBNull(1) ? "NÃO INFORMADO" : reader.GetString(1),
                                    Quantidade = Convert.ToInt32(reader.GetValue(2)),
                                    ValorUnitario = reader.GetDecimal(3),
                                    CustoFinal = reader.GetDecimal(4),
                                    Nota = reader.IsDBNull(5) ? "" : reader.GetString(5)
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao listar histórico de compras: " + ex.Message);
            }
            return lista;
        }
    }
}
