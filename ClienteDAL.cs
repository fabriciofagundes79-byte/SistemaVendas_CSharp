using FirebirdSql.Data.FirebirdClient;
using System;
using System.Collections.Generic;
using System.Text;
using System.Linq;

// Alias para evitar ambiguidade com System.Windows.Forms
using MessageBox = System.Windows.MessageBox;

namespace SistemaVendas
{
    public class ClienteDAL
    {
        public List<Cliente> Listar()
        {
            return Buscar("");
        }

        public List<Cliente> Buscar(string termo)
        {
            var lista = new List<Cliente>();
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql = @"SELECT 
                        ID_CLIENTE, NOME, DOCUMENTO, RG, TELEFONE, EMAIL,
                        ENDERECO, BAIRRO, CIDADE, ESTADO, CEP, DATA_CADASTRO,
                        LIMITE_CREDITO, USA_LIMITE_CREDITO, USUARIO_CADASTRO_ID, 
                        USUARIO_ATUALIZACAO_ID, DATA_ATUALIZACAO, ATIVO, GRUPO_CLIENTE_ID,
                        TAXA_JUROS, MARGEM_REVENDA, CLIENTE_REVENDA,
                        DATA_PRIMEIRA_COMPRA, DATA_ULTIMA_COMPRA, VALOR_PRIMEIRA_COMPRA,
                        VALOR_ULTIMA_COMPRA, MAIOR_COMPRA, PRAZO_PAGAMENTO, BLOQUEADO, APELIDO
                        FROM CLIENTES ";
                    
                    if (!string.IsNullOrEmpty(termo))
                    {
                        sql += "WHERE (NOME LIKE @termo OR DOCUMENTO LIKE @termo) AND ATIVO = 1 ";
                    }
                    else
                    {
                        sql += "WHERE ATIVO = 1 ";
                    }
                    
                    sql += "ORDER BY NOME";
                    
                    using (var cmd = new FbCommand(sql, conn))
                    {
                        if (!string.IsNullOrEmpty(termo))
                        {
                            cmd.Parameters.AddWithValue("@termo", "%" + termo + "%");
                        }

                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                lista.Add(new Cliente
                                {
                                    Id = reader.GetInt32(0),
                                    Nome = reader.IsDBNull(1) ? "" : reader.GetString(1),
                                    Documento = reader.IsDBNull(2) ? "" : reader.GetString(2),
                                    RG = reader.IsDBNull(3) ? "" : reader.GetString(3),
                                    Telefone = reader.IsDBNull(4) ? "" : reader.GetString(4),
                                    Email = reader.IsDBNull(5) ? "" : reader.GetString(5),
                                    Endereco = reader.IsDBNull(6) ? "" : reader.GetString(6),
                                    Bairro = reader.IsDBNull(7) ? "" : reader.GetString(7),
                                    Cidade = reader.IsDBNull(8) ? "" : reader.GetString(8),
                                    Estado = reader.IsDBNull(9) ? "" : reader.GetString(9),
                                    CEP = reader.IsDBNull(10) ? "" : reader.GetString(10),
                                    DataCadastro = reader.IsDBNull(11) ? (DateTime?)null : reader.GetDateTime(11),
                                    LimiteCredito = reader.IsDBNull(12) ? 0 : reader.GetDecimal(12),
                                    UsaLimiteCredito = !reader.IsDBNull(13) && Convert.ToInt32(reader.GetValue(13)) == 1,
                                    UsuarioCadastroId = reader.IsDBNull(14) ? (int?)null : reader.GetInt32(14),
                                    UsuarioAtualizacaoId = reader.IsDBNull(15) ? (int?)null : reader.GetInt32(15),
                                    DataAtualizacao = reader.IsDBNull(16) ? (DateTime?)null : reader.GetDateTime(16),
                                    Ativo = reader.IsDBNull(17) || Convert.ToInt32(reader.GetValue(17)) == 1,
                                    GrupoId = reader.IsDBNull(18) ? (int?)null : reader.GetInt32(18),
                                    TaxaJuros = reader.IsDBNull(19) ? 0 : reader.GetDecimal(19),
                                    MargemRevenda = reader.IsDBNull(20) ? 0 : reader.GetDecimal(20),
                                    ClienteRevenda = !reader.IsDBNull(21) && Convert.ToInt32(reader.GetValue(21)) == 1,
                                    DataPrimeiraCompra = reader.IsDBNull(22) ? (DateTime?)null : reader.GetDateTime(22),
                                    DataUltimaCompra = reader.IsDBNull(23) ? (DateTime?)null : reader.GetDateTime(23),
                                    ValorPrimeiraCompra = reader.IsDBNull(24) ? 0 : reader.GetDecimal(24),
                                    ValorUltimaCompra = reader.IsDBNull(25) ? 0 : reader.GetDecimal(25),
                                    MaiorCompra = reader.IsDBNull(26) ? 0 : reader.GetDecimal(26),
                                    PrazoPagamento = reader.IsDBNull(27) ? 0 : reader.GetInt32(27),
                                    Bloqueado = !reader.IsDBNull(28) && Convert.ToInt32(reader.GetValue(28)) == 1,
                                    Apelido = reader.IsDBNull(29) ? "" : reader.GetString(29)
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao buscar clientes: " + ex.Message);
            }
            return lista;
        }

        public Cliente? ObterPorId(int id)
        {
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql = @"SELECT 
                        ID_CLIENTE, NOME, DOCUMENTO, RG, TELEFONE, EMAIL,
                        ENDERECO, BAIRRO, CIDADE, ESTADO, CEP, DATA_CADASTRO,
                        LIMITE_CREDITO, USA_LIMITE_CREDITO, USUARIO_CADASTRO_ID, 
                        USUARIO_ATUALIZACAO_ID, DATA_ATUALIZACAO, ATIVO, GRUPO_CLIENTE_ID,
                        TAXA_JUROS, MARGEM_REVENDA, CLIENTE_REVENDA,
                        DATA_PRIMEIRA_COMPRA, DATA_ULTIMA_COMPRA, VALOR_PRIMEIRA_COMPRA,
                        VALOR_ULTIMA_COMPRA, MAIOR_COMPRA, PRAZO_PAGAMENTO, BLOQUEADO, APELIDO
                        FROM CLIENTES WHERE ID_CLIENTE = @id";

                    using (var cmd = new FbCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                return new Cliente
                                {
                                    Id = reader.GetInt32(0),
                                    Nome = reader.IsDBNull(1) ? "" : reader.GetString(1),
                                    Documento = reader.IsDBNull(2) ? "" : reader.GetString(2),
                                    RG = reader.IsDBNull(3) ? "" : reader.GetString(3),
                                    Telefone = reader.IsDBNull(4) ? "" : reader.GetString(4),
                                    Email = reader.IsDBNull(5) ? "" : reader.GetString(5),
                                    Endereco = reader.IsDBNull(6) ? "" : reader.GetString(6),
                                    Bairro = reader.IsDBNull(7) ? "" : reader.GetString(7),
                                    Cidade = reader.IsDBNull(8) ? "" : reader.GetString(8),
                                    Estado = reader.IsDBNull(9) ? "" : reader.GetString(9),
                                    CEP = reader.IsDBNull(10) ? "" : reader.GetString(10),
                                    DataCadastro = reader.IsDBNull(11) ? (DateTime?)null : reader.GetDateTime(11),
                                    LimiteCredito = reader.IsDBNull(12) ? 0 : reader.GetDecimal(12),
                                    UsaLimiteCredito = !reader.IsDBNull(13) && Convert.ToInt32(reader.GetValue(13)) == 1,
                                    UsuarioCadastroId = reader.IsDBNull(14) ? (int?)null : reader.GetInt32(14),
                                    UsuarioAtualizacaoId = reader.IsDBNull(15) ? (int?)null : reader.GetInt32(15),
                                    DataAtualizacao = reader.IsDBNull(16) ? (DateTime?)null : reader.GetDateTime(16),
                                    Ativo = reader.IsDBNull(17) || Convert.ToInt32(reader.GetValue(17)) == 1,
                                    GrupoId = reader.IsDBNull(18) ? (int?)null : reader.GetInt32(18),
                                    TaxaJuros = reader.IsDBNull(19) ? 0 : reader.GetDecimal(19),
                                    MargemRevenda = reader.IsDBNull(20) ? 0 : reader.GetDecimal(20),
                                    ClienteRevenda = !reader.IsDBNull(21) && Convert.ToInt32(reader.GetValue(21)) == 1,
                                    DataPrimeiraCompra = reader.IsDBNull(22) ? (DateTime?)null : reader.GetDateTime(22),
                                    DataUltimaCompra = reader.IsDBNull(23) ? (DateTime?)null : reader.GetDateTime(23),
                                    ValorPrimeiraCompra = reader.IsDBNull(24) ? 0 : reader.GetDecimal(24),
                                    ValorUltimaCompra = reader.IsDBNull(25) ? 0 : reader.GetDecimal(25),
                                    MaiorCompra = reader.IsDBNull(26) ? 0 : reader.GetDecimal(26),
                                    PrazoPagamento = reader.IsDBNull(27) ? 0 : reader.GetInt32(27),
                                    Bloqueado = !reader.IsDBNull(28) && Convert.ToInt32(reader.GetValue(28)) == 1,
                                    Apelido = reader.IsDBNull(29) ? "" : reader.GetString(29)
                                };
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao obter cliente: " + ex.Message);
            }
            return null;
        }

        public bool Salvar(Cliente c, bool importarComId = false, FbConnection? connExterna = null, FbTransaction? transExterna = null)
        {
            return SalvarInterno(c, importarComId, connExterna, transExterna, true);
        }

        private bool SalvarInterno(Cliente c, bool importarComId, FbConnection? connExterna, FbTransaction? transExterna, bool permitirRetry)
        {
            try
            {
                bool fecharConexao = false;
                FbConnection conn;
                if (connExterna != null)
                {
                    conn = connExterna;
                }
                else
                {
                    conn = Database.GetConnection();
                    conn.Open();
                    fecharConexao = true;
                }

                try
                {
                    string sql;
                    if (c.Id > 0 && !importarComId)
                    {
                        sql = @"UPDATE CLIENTES SET 
                                NOME=@nome, DOCUMENTO=@documento, RG=@rg, TELEFONE=@telefone, EMAIL=@email,
                                ENDERECO=@endereco, BAIRRO=@bairro, CIDADE=@cidade, ESTADO=@estado, CEP=@cep,
                                LIMITE_CREDITO=@limite, USA_LIMITE_CREDITO=@usa_limite, 
                                USUARIO_ATUALIZACAO_ID=@u_alt, DATA_ATUALIZACAO=CURRENT_TIMESTAMP, ATIVO=@ativo,
                                GRUPO_CLIENTE_ID=@grupo_id, TAXA_JUROS=@juros, MARGEM_REVENDA=@margem_rev,
                                CLIENTE_REVENDA=@cli_rev, PRAZO_PAGAMENTO=@prazo, BLOQUEADO=@bloqueado, APELIDO=@apelido
                                WHERE ID_CLIENTE=@id";
                    }
                    else
                    {
                        if (importarComId)
                        {
                            sql = @"INSERT INTO CLIENTES (
                                    ID_CLIENTE, NOME, DOCUMENTO, RG, TELEFONE, EMAIL,
                                    ENDERECO, BAIRRO, CIDADE, ESTADO, CEP, DATA_CADASTRO,
                                    LIMITE_CREDITO, USA_LIMITE_CREDITO, ATIVO, USUARIO_CADASTRO_ID,
                                    DATA_ATUALIZACAO, GRUPO_CLIENTE_ID, TAXA_JUROS, MARGEM_REVENDA, CLIENTE_REVENDA,
                                    PRAZO_PAGAMENTO, BLOQUEADO, APELIDO
                                    ) VALUES (@id, @nome, @documento, @rg, @telefone, @email,
                                    @endereco, @bairro, @cidade, @estado, @cep, CURRENT_TIMESTAMP,
                                    @limite, @usa_limite, @ativo, @u_cad, CURRENT_TIMESTAMP, @grupo_id,
                                    @juros, @margem_rev, @cli_rev, @prazo, @bloqueado, @apelido)";
                        }
                        else
                        {
                            sql = @"INSERT INTO CLIENTES (
                                    NOME, DOCUMENTO, RG, TELEFONE, EMAIL,
                                    ENDERECO, BAIRRO, CIDADE, ESTADO, CEP, DATA_CADASTRO,
                                    LIMITE_CREDITO, USA_LIMITE_CREDITO, ATIVO, USUARIO_CADASTRO_ID,
                                    DATA_ATUALIZACAO, GRUPO_CLIENTE_ID, TAXA_JUROS, MARGEM_REVENDA, CLIENTE_REVENDA,
                                    PRAZO_PAGAMENTO, BLOQUEADO, APELIDO
                                    ) VALUES (@nome, @documento, @rg, @telefone, @email,
                                    @endereco, @bairro, @cidade, @estado, @cep, CURRENT_TIMESTAMP,
                                    @limite, @usa_limite, @ativo, @u_cad, CURRENT_TIMESTAMP, @grupo_id,
                                    @juros, @margem_rev, @cli_rev, @prazo, @bloqueado, @apelido)
                                    RETURNING ID_CLIENTE";
                        }
                    }

                    using (var cmd = new FbCommand(sql, conn, transExterna))
                    {
                        // Helper para truncar e evitar null
                        string T(string? v, int len) => (v ?? "").Length > len ? v!.Substring(0, len).Trim() : (v ?? "").Trim();
                        
                        // Limpeza agressiva do documento
                        string docLimpo = c.Documento ?? "";
                        docLimpo = new string(docLimpo.Where(char.IsLetterOrDigit).ToArray());

                        cmd.Parameters.AddWithValue("@nome", T(c.Nome, 400));
                        
                        string d = T(docLimpo, 50);
                        cmd.Parameters.AddWithValue("@documento", string.IsNullOrEmpty(d) ? DBNull.Value : d);
                        
                        cmd.Parameters.AddWithValue("@rg", T(c.RG, 120));
                        cmd.Parameters.AddWithValue("@telefone", T(c.Telefone, 80));
                        
                        string em = T(c.Email, 400);
                        cmd.Parameters.AddWithValue("@email", string.IsNullOrEmpty(em) ? DBNull.Value : em);
                        
                        cmd.Parameters.AddWithValue("@endereco", T(c.Endereco, 1000));
                        cmd.Parameters.AddWithValue("@bairro", T(c.Bairro, 400));
                        cmd.Parameters.AddWithValue("@cidade", T(c.Cidade, 400));
                        cmd.Parameters.AddWithValue("@estado", T(c.Estado, 8));
                        cmd.Parameters.AddWithValue("@cep", T(c.CEP, 30));
                        cmd.Parameters.AddWithValue("@limite", c.LimiteCredito);
                        cmd.Parameters.AddWithValue("@usa_limite", c.UsaLimiteCredito ? 1 : 0);
                        cmd.Parameters.AddWithValue("@ativo", c.Ativo ? 1 : 0);
                        cmd.Parameters.AddWithValue("@grupo_id", (object?)c.GrupoId ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@juros", c.TaxaJuros);
                        cmd.Parameters.AddWithValue("@margem_rev", c.MargemRevenda);
                        cmd.Parameters.AddWithValue("@cli_rev", c.ClienteRevenda ? 1 : 0);
                        cmd.Parameters.AddWithValue("@prazo", c.PrazoPagamento);
                        cmd.Parameters.AddWithValue("@bloqueado", c.Bloqueado ? 1 : 0);
                        cmd.Parameters.AddWithValue("@apelido", T(c.Apelido, 400));
                        
                        if (c.Id > 0 && !importarComId)
                            cmd.Parameters.AddWithValue("@u_alt", Sessao.UsuarioId);
                        else
                            cmd.Parameters.AddWithValue("@u_cad", Sessao.UsuarioId);

                        if (c.Id > 0)
                        {
                            cmd.Parameters.AddWithValue("@id", c.Id);
                            if (sql.Contains("RETURNING"))
                            {
                                var result = cmd.ExecuteScalar();
                                if (result != null && result != DBNull.Value)
                                    c.Id = Convert.ToInt32(result);
                            }
                            else
                            {
                                cmd.ExecuteNonQuery();
                            }
                        }
                        else
                        {
                            var result = cmd.ExecuteScalar();
                            if (result != null && result != DBNull.Value)
                                c.Id = Convert.ToInt32(result);
                        }
                    }
                    return true;
                }
                finally
                {
                    if (fecharConexao) conn.Close();
                }
            }
            catch (Exception ex)
            {
                if (permitirRetry && (ex.Message.Contains("violation of PRIMARY or UNIQUE KEY") || ex.Message.Contains("PK_CLIENTES")))
                {
                    try
                    {
                        // Sincroniza o generator (MAX ID + 1) e tenta novamente
                        SincronizarGenerator(false); // false para não mostrar mensagem de sucesso no meio do processo
                        return SalvarInterno(c, importarComId, connExterna, transExterna, false);
                    }
                    catch (Exception exSync)
                    {
                        throw new Exception($"Erro de chave primária ao salvar cliente '{c.Nome}'. Tentativa de correção automática falhou: {exSync.Message}. Original: {ex.Message}");
                    }
                }
                throw new Exception($"Erro ao salvar cliente '{c.Nome}': {ex.Message}");
            }
        }

        public void AtualizarHistoricoCliente(int clienteId, FbTransaction? trans = null)
        {
            try
            {
                FbConnection conn = trans?.Connection ?? Database.GetConnection();
                bool fecharConexao = trans == null;

                try
                {
                    if (conn.State != System.Data.ConnectionState.Open) conn.Open();

                    // Query para obter estatísticas de vendas do cliente
                    string sqlStats = @"
                        SELECT 
                            MIN(DATA_VENDA) as DATA_PRIMEIRA,
                            MAX(DATA_VENDA) as DATA_ULTIMA,
                            (SELECT FIRST 1 VALOR_TOTAL FROM VENDA WHERE COD_CLIENTE = @cliId ORDER BY DATA_VENDA ASC, ID ASC) as VALOR_PRIMEIRA,
                            (SELECT FIRST 1 VALOR_TOTAL FROM VENDA WHERE COD_CLIENTE = @cliId ORDER BY DATA_VENDA DESC, ID DESC) as VALOR_ULTIMA,
                            MAX(VALOR_TOTAL) as MAIOR_VENDA
                        FROM VENDA 
                        WHERE COD_CLIENTE = @cliId AND STATUS <> 'CANCELADA'";

                    DateTime? dataPrimeira = null;
                    DateTime? dataUltima = null;
                    decimal valorPrimeira = 0;
                    decimal valorUltima = 0;
                    decimal maiorVenda = 0;

                    using (var cmd = new FbCommand(sqlStats, conn, trans))
                    {
                        cmd.Parameters.AddWithValue("@cliId", clienteId);
                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                dataPrimeira = reader.IsDBNull(0) ? (DateTime?)null : reader.GetDateTime(0);
                                dataUltima = reader.IsDBNull(1) ? (DateTime?)null : reader.GetDateTime(1);
                                valorPrimeira = reader.IsDBNull(2) ? 0 : reader.GetDecimal(2);
                                valorUltima = reader.IsDBNull(3) ? 0 : reader.GetDecimal(3);
                                maiorVenda = reader.IsDBNull(4) ? 0 : reader.GetDecimal(4);
                            }
                        }
                    }

                    // Atualiza a tabela CLIENTES
                    string sqlUpdate = @"
                        UPDATE CLIENTES SET 
                            DATA_PRIMEIRA_COMPRA = @dataP,
                            DATA_ULTIMA_COMPRA = @dataU,
                            VALOR_PRIMEIRA_COMPRA = @valorP,
                            VALOR_ULTIMA_COMPRA = @valorU,
                            MAIOR_COMPRA = @maior
                        WHERE ID_CLIENTE = @id";

                    using (var cmd = new FbCommand(sqlUpdate, conn, trans))
                    {
                        cmd.Parameters.AddWithValue("@dataP", (object?)dataPrimeira ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@dataU", (object?)dataUltima ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@valorP", valorPrimeira);
                        cmd.Parameters.AddWithValue("@valorU", valorUltima);
                        cmd.Parameters.AddWithValue("@maior", maiorVenda);
                        cmd.Parameters.AddWithValue("@id", clienteId);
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
                // Logar erro ou silenciar se não for crítico
                System.Diagnostics.Debug.WriteLine("Erro ao atualizar histórico do cliente: " + ex.Message);
            }
        }

        public List<ProdutoHistoricoCliente> ObterProdutosComprados(int clienteId, DateTime? inicio = null, DateTime? fim = null)
        {
            var lista = new List<ProdutoHistoricoCliente>();
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql = @"
                        SELECT 
                            i.COD_PRODUTO,
                            p.NOME as NOME_PRODUTO,
                            SUM(i.QUANTIDADE) as QTD_TOTAL,
                            (SELECT FIRST 1 PRECO_UNIT FROM ITEM_VENDA iv 
                             JOIN VENDA v2 ON iv.ID_VENDA = v2.ID 
                             WHERE v2.COD_CLIENTE = @cliId AND iv.COD_PRODUTO = i.COD_PRODUTO 
                             ORDER BY v2.DATA_VENDA DESC, v2.ID DESC) as ULTIMO_PRECO,
                            SUM(i.VALOR_TOTAL) as TOTAL_GASTO,
                            MAX(v.DATA_VENDA) as DATA_ULTIMA
                        FROM ITEM_VENDA i
                        JOIN VENDA v ON i.ID_VENDA = v.ID
                        JOIN PRODUTOS p ON i.COD_PRODUTO = p.ID
                        WHERE v.COD_CLIENTE = @cliId AND v.STATUS <> 'CANCELADA' ";

                    if (inicio.HasValue) sql += " AND v.DATA_VENDA >= @inicio ";
                    if (fim.HasValue) sql += " AND v.DATA_VENDA <= @fim ";

                    sql += @" GROUP BY i.COD_PRODUTO, p.NOME
                              ORDER BY TOTAL_GASTO DESC";

                    using (var cmd = new FbCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@cliId", clienteId);
                        if (inicio.HasValue) cmd.Parameters.AddWithValue("@inicio", inicio.Value);
                        if (fim.HasValue) cmd.Parameters.AddWithValue("@fim", fim.Value.Date.AddDays(1).AddSeconds(-1)); // Final do dia

                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                lista.Add(new ProdutoHistoricoCliente
                                {
                                    ProdutoId = reader.GetInt32(0),
                                    NomeProduto = reader.GetString(1),
                                    QuantidadeTotal = reader.GetDecimal(2),
                                    UltimoPreco = reader.GetDecimal(3),
                                    ValorTotalGasto = reader.GetDecimal(4),
                                    DataUltimaCompra = reader.GetDateTime(5)
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Erro ao obter produtos comprados: " + ex.Message);
            }
            return lista;
        }

        public void AtualizarGenerator(int novoValor)
        {
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string[] generators = { "GEN_CLIENTES_ID", "GEN_CLIENTE_ID", "CLIENTES_ID_GEN" };
                    foreach (var gen in generators)
                    {
                        try
                        {
                            using (var cmd = new FbCommand($"SET GENERATOR {gen} TO {novoValor}", conn))
                            {
                                cmd.ExecuteNonQuery();
                            }
                            break;
                        }
                        catch { }
                    }
                }
            }
            catch { }
        }

        public bool Excluir(int id)
        {
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql = "DELETE FROM CLIENTES WHERE ID_CLIENTE = @id";
                    using (var cmd = new FbCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        cmd.ExecuteNonQuery();
                    }
                    return true;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao excluir cliente: " + ex.Message);
                return false;
            }
        }

        public void LimparTabela()
        {
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    
                    using (var trans = conn.BeginTransaction())
                    {
                        try
                        {
                            string[] tabelasRelacionadas = { 
                                "BAIXA_CONTAS_ITENS",
                                "BAIXA_CONTAS",
                                "CONTAS_RECEBER",
                                "ITEM_VENDA",
                                "VENDA",
                                "VENDAS",
                                "CAIXA",
                                "UTILIZACAO_CREDITOS",
                                "CREDITOS_CLIENTE"
                            };

                            foreach (var tabela in tabelasRelacionadas)
                            {
                                try
                                {
                                    using (var cmdRel = new FbCommand($"DELETE FROM {tabela}", conn, trans))
                                    {
                                        cmdRel.ExecuteNonQuery();
                                    }
                                }
                                catch (Exception exTabela) 
                                { 
                                    if (exTabela.Message.Contains("Table unknown") || exTabela.Message.Contains("não encontrada"))
                                        continue;
                                    
                                    // Se o erro for de foreign key, tentamos ignorar e continuar para a próxima tabela, 
                                    // mas registramos no debug.
                                    System.Diagnostics.Debug.WriteLine($"Erro ao limpar tabela {tabela}: {exTabela.Message}");
                                    
                                    // Se for uma tabela crítica e der erro de FK, pode ser que a limpeza falhe no final em CLIENTES.
                                }
                            }

                            try
                            {
                                using (var cmd = new FbCommand("DELETE FROM CLIENTES", conn, trans))
                                {
                                    cmd.ExecuteNonQuery();
                                }
                            }
                            catch (Exception exCli)
                            {
                                throw new Exception($"Erro ao deletar de CLIENTES. Verifique se há vendas ou contas vinculadas. Detalhe: {exCli.Message}");
                            }

                            string[] generators = { "GEN_CLIENTES_ID", "GEN_CLIENTE_ID", "CLIENTES_ID_GEN" };
                            foreach (var gen in generators)
                            {
                                try
                                {
                                    using (var cmdGen = new FbCommand($"SET GENERATOR {gen} TO 0", conn, trans))
                                    {
                                        cmdGen.ExecuteNonQuery();
                                    }
                                }
                                catch { }
                            }

                            trans.Commit();
                        }
                        catch (Exception)
                        {
                            if (trans != null) trans.Rollback();
                            throw;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception("Erro detalhado na limpeza: " + ex.Message);
            }
        }

        public string DiagnosticarSchema()
        {
            return DiagnosticarSchemaCompleto();
        }

        public string DiagnosticarSchemaCompleto()
        {
            var sb = new System.Text.StringBuilder();
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    sb.AppendLine($"--- DIAGNÓSTICO FIREBIRD {conn.ServerVersion} ---");
                    
                    // 1. Verificar colunas, tipos e se é IDENTITY
                    sb.AppendLine("\n[COLUNAS DA TABELA CLIENTES]");
                    string sqlColunas = @"
                        SELECT 
                            f.RDB$FIELD_NAME, 
                            f.RDB$IDENTITY_TYPE,
                            f.RDB$GENERATOR_NAME,
                            t.RDB$TYPE_NAME
                        FROM RDB$RELATION_FIELDS f
                        JOIN RDB$FIELDS fld ON f.RDB$FIELD_SOURCE = fld.RDB$FIELD_NAME
                        JOIN RDB$TYPES t ON fld.RDB$FIELD_TYPE = t.RDB$TYPE
                        WHERE f.RDB$RELATION_NAME = 'CLIENTES' 
                        AND t.RDB$FIELD_NAME = 'RDB$FIELD_TYPE'";
                    
                    using (var cmd = new FbCommand(sqlColunas, conn))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            string nome = reader[0].ToString()?.Trim() ?? "";
                            string identityType = reader[1]?.ToString() ?? "0"; // 1=Always, 2=By Default
                            string genName = reader[2]?.ToString()?.Trim() ?? "N/A";
                            sb.AppendLine($"Campo: {nome} | Identity Type: {identityType} | Sequence Vinculada: {genName}");
                        }
                    }

                    // 2. Verificar Triggers
                    sb.AppendLine("\n[TRIGGERS ATIVOS]");
                    using (var cmdTrig = new FbCommand("SELECT RDB$TRIGGER_NAME, RDB$TRIGGER_SOURCE FROM RDB$TRIGGERS WHERE RDB$RELATION_NAME = 'CLIENTES' AND RDB$SYSTEM_FLAG = 0 AND RDB$TRIGGER_INACTIVE = 0", conn))
                    using (var reader = cmdTrig.ExecuteReader())
                    {
                        while (reader.Read())
                            sb.AppendLine($"Trigger: {reader[0].ToString()?.Trim()} | Fonte: {reader[1].ToString()?.Trim()}");
                    }

                    // 3. Verificar Generators (Sequences)
                    sb.AppendLine("\n[GENERATORS DO SISTEMA]");
                    using (var cmdGen = new FbCommand("SELECT RDB$GENERATOR_NAME FROM RDB$GENERATORS WHERE RDB$SYSTEM_FLAG = 0", conn))
                    using (var reader = cmdGen.ExecuteReader())
                    {
                        while (reader.Read())
                            sb.AppendLine($"Generator: {reader[0].ToString()?.Trim()}");
                    }
                }
            }
            catch (Exception ex)
            {
                sb.AppendLine("Erro no diagnóstico: " + ex.Message);
            }
            
            // Salva em arquivo para eu poder ler o resultado
            System.IO.File.WriteAllText("diagnostico_fb4.txt", sb.ToString());
            return sb.ToString();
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
                        WHERE f.RDB$RELATION_NAME = 'CLIENTES' 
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
                    using (var cmdMax = new FbCommand("SELECT MAX(ID_CLIENTE) FROM CLIENTES", conn))
                    {
                        var result = cmdMax.ExecuteScalar();
                        if (result != null && result != DBNull.Value) maxId = Convert.ToInt32(result);
                    }

                    // 3. Sincronizar usando a sintaxe apropriada
                    if (isIdentity)
                    {
                        // Padrão Firebird 4 (IDENTITY)
                        using (var cmdSet = new FbCommand($"ALTER TABLE CLIENTES ALTER COLUMN {identityColumn} RESTART WITH {maxId + 1}", conn))
                        {
                            cmdSet.ExecuteNonQuery();
                        }
                        if (mostrarMensagem)
                            MessageBox.Show($"Sincronização Firebird 4 concluída!\nColuna Identity: {identityColumn}\nReiniciado com: {maxId + 1}", "Sucesso");
                    }
                    else
                    {
                        // Padrão Tradicional (Generator)
                        using (var cmdGen = new FbCommand("SELECT RDB$GENERATOR_NAME FROM RDB$GENERATORS WHERE RDB$SYSTEM_FLAG = 0 AND RDB$GENERATOR_NAME LIKE '%CLIENTE%'", conn))
                        {
                            var result = cmdGen.ExecuteScalar();
                            if (result != null) generatorName = result.ToString()?.Trim() ?? "";
                        }

                        if (string.IsNullOrEmpty(generatorName)) generatorName = "GEN_CLIENTES_ID";

                        using (var cmdSet = new FbCommand($"SET GENERATOR {generatorName} TO {maxId}", conn))
                        {
                            cmdSet.ExecuteNonQuery();
                        }
                        if (mostrarMensagem)
                            MessageBox.Show($"Sincronização Tradicional concluída!\nGenerator: {generatorName}\nNovo valor: {maxId}", "Sucesso");
                    }
                }
            }
            catch (Exception ex)
            {
                if (mostrarMensagem)
                    MessageBox.Show("Erro ao sincronizar banco: " + ex.Message, "Erro");
                else
                    throw;
            }
        }
    }
}
