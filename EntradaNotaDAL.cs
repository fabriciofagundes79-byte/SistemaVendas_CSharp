using System;
using System.Collections.Generic;
using FirebirdSql.Data.FirebirdClient;
using MessageBox = System.Windows.MessageBox;

namespace SistemaVendas
{
    public class EntradaNotaDAL
    {
        private ProdutoDAL _produtoDal = new ProdutoDAL();
        private ContasPagarDAL _contasPagarDal = new ContasPagarDAL();

        public int InserirNota(EntradaNota nota)
        {
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql = @"
                        INSERT INTO NOTAS_FORNECEDOR (
                            ID_FORNECEDOR, CHAVE_ACESSO, SERIE, NUMERO,
                            DATA_EMISSAO, DATA_ENTRADA, VALOR_PRODUTOS,
                            VALOR_FRETE, VALOR_SEGURO, OUTRAS_DESPESAS,
                            VALOR_DESCONTO, VALOR_TOTAL, CFOP,
                            NATUREZA_OPERACAO, PROTOCOLO, XML_COMPLETO,
                            STATUS, USUARIO_ID, TIPO_NOTA
                        ) VALUES (@id_forn, @chave, @serie, @numero, @d_emissao, @d_entrada, 
                        @v_prod, @v_frete, @v_seg, @v_outras, @v_desc, @v_total, @cfop, 
                        @natureza, @protocolo, @xml, @status, @usuario, @tipo)
                        RETURNING ID";

                    using (var cmd = new FbCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@id_forn", nota.IdFornecedor);
                        cmd.Parameters.AddWithValue("@chave", nota.ChaveAcesso);
                        cmd.Parameters.AddWithValue("@serie", nota.Serie);
                        cmd.Parameters.AddWithValue("@numero", nota.Numero);
                        cmd.Parameters.AddWithValue("@d_emissao", nota.DataEmissao);
                        cmd.Parameters.AddWithValue("@d_entrada", nota.DataEntrada);
                        cmd.Parameters.AddWithValue("@v_prod", nota.ValorProdutos);
                        cmd.Parameters.AddWithValue("@v_frete", nota.ValorFrete);
                        cmd.Parameters.AddWithValue("@v_seg", nota.ValorSeguro);
                        cmd.Parameters.AddWithValue("@v_outras", nota.OutrasDespesas);
                        cmd.Parameters.AddWithValue("@v_desc", nota.ValorDesconto);
                        cmd.Parameters.AddWithValue("@v_total", nota.ValorTotal);
                        cmd.Parameters.AddWithValue("@cfop", (object?)nota.CFOP ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@natureza", nota.NaturezaOperacao);
                        cmd.Parameters.AddWithValue("@protocolo", (object?)nota.Protocolo ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@xml", (object?)nota.XmlCompleto ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@status", nota.Status);
                        cmd.Parameters.AddWithValue("@usuario", nota.UsuarioId);
                        cmd.Parameters.AddWithValue("@tipo", nota.TipoNota);

                        nota.Id = Convert.ToInt32(cmd.ExecuteScalar());
                        return nota.Id;
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"Erro ao inserir nota fiscal: {ex.Message}");
            }
        }

        public void InserirItem(ItemEntradaNota item)
        {
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql = @"
                        INSERT INTO ITENS_NOTA_FORNECEDOR (
                            ID_NOTA, ID_PRODUTO, CODIGO_PRODUTO, DESCRICAO,
                            NCM, CFOP, UNIDADE, QUANTIDADE, VALOR_UNITARIO,
                            VALOR_TOTAL, VALOR_DESCONTO, VALOR_FRETE_RATEADO,
                            VALOR_OUTRAS_DESPESAS, CUSTO_FINAL, MARGEM_LUCRO, PRECO_VENDA
                        ) VALUES (@id_nota, @id_prod, @cod, @desc, @ncm, @cfop, @un, @qtd, @v_unit, 
                        @v_total, @v_desc, @v_frete_r, @v_outras_r, @custo_f, @margem, @preco)";

                    using (var cmd = new FbCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@id_nota", item.IdNota);
                        cmd.Parameters.AddWithValue("@id_prod", (object?)item.IdProduto ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@cod", item.CodigoProduto);
                        cmd.Parameters.AddWithValue("@desc", item.Descricao);
                        cmd.Parameters.AddWithValue("@ncm", (object?)item.NCM ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@cfop", (object?)item.CFOP ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@un", (object?)item.Unidade ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@qtd", item.Quantidade);
                        cmd.Parameters.AddWithValue("@v_unit", item.ValorUnitario);
                        cmd.Parameters.AddWithValue("@v_total", item.ValorTotal);
                        cmd.Parameters.AddWithValue("@v_desc", item.ValorDesconto);
                        cmd.Parameters.AddWithValue("@v_frete_r", item.ValorFreteRateado);
                        cmd.Parameters.AddWithValue("@v_outras_r", item.ValorOutrasDespesas);
                        cmd.Parameters.AddWithValue("@custo_f", item.CustoFinal);
                        cmd.Parameters.AddWithValue("@margem", item.MargemLucro);
                        cmd.Parameters.AddWithValue("@preco", item.PrecoVenda);

                        cmd.ExecuteNonQuery();
                    }

                    // Atualiza estoque e custo se o produto estiver vinculado
                    if (item.IdProduto.HasValue)
                    {
                        _produtoDal.AtualizarEstoqueECusto(item.IdProduto.Value, item.Quantidade, item.CustoFinal);
                        
                        // Atualiza margem e preço de venda se informados
                        if (item.MargemLucro > 0 || item.PrecoVenda > 0)
                        {
                            _produtoDal.AtualizarMargemEPreco(item.IdProduto.Value, item.MargemLucro, item.PrecoVenda);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"Erro ao inserir item da nota: {ex.Message}");
            }
        }

        public void AtualizarNota(EntradaNota nota)
        {
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql = @"
                        UPDATE NOTAS_FORNECEDOR SET
                            ID_FORNECEDOR = @id_forn, SERIE = @serie, NUMERO = @numero,
                            DATA_EMISSAO = @d_emissao, DATA_ENTRADA = @d_entrada, 
                            VALOR_PRODUTOS = @v_prod, VALOR_FRETE = @v_frete, 
                            VALOR_SEGURO = @v_seg, OUTRAS_DESPESAS = @v_outras,
                            VALOR_DESCONTO = @v_desc, VALOR_TOTAL = @v_total, 
                            CFOP = @cfop, NATUREZA_OPERACAO = @natureza, 
                            STATUS = @status, USUARIO_ID = @usuario
                        WHERE ID = @id";

                    using (var cmd = new FbCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@id", nota.Id);
                        cmd.Parameters.AddWithValue("@id_forn", nota.IdFornecedor);
                        cmd.Parameters.AddWithValue("@serie", nota.Serie);
                        cmd.Parameters.AddWithValue("@numero", nota.Numero);
                        cmd.Parameters.AddWithValue("@d_emissao", nota.DataEmissao);
                        cmd.Parameters.AddWithValue("@d_entrada", nota.DataEntrada);
                        cmd.Parameters.AddWithValue("@v_prod", nota.ValorProdutos);
                        cmd.Parameters.AddWithValue("@v_frete", nota.ValorFrete);
                        cmd.Parameters.AddWithValue("@v_seg", nota.ValorSeguro);
                        cmd.Parameters.AddWithValue("@v_outras", nota.OutrasDespesas);
                        cmd.Parameters.AddWithValue("@v_desc", nota.ValorDesconto);
                        cmd.Parameters.AddWithValue("@v_total", nota.ValorTotal);
                        cmd.Parameters.AddWithValue("@cfop", (object?)nota.CFOP ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@natureza", nota.NaturezaOperacao);
                        cmd.Parameters.AddWithValue("@status", nota.Status);
                        cmd.Parameters.AddWithValue("@usuario", nota.UsuarioId);

                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"Erro ao atualizar nota fiscal: {ex.Message}");
            }
        }

        public void ExcluirNota(int idNota)
        {
            try
            {
                // 1. Verificar se há parcelas pagas
                if (_contasPagarDal.TemContasPagas(idNota))
                {
                    throw new Exception("Não é possível excluir uma nota que possui parcelas PAGAS. Estorne os pagamentos primeiro.");
                }

                // 2. Obter itens para estornar estoque
                var itens = ListarItens(idNota);
                if (itens.Count == 0)
                {
                    // Se não tem itens, talvez a nota já tenha sido excluída ou deu erro na busca
                    // Mas vamos prosseguir para garantir a limpeza do cabeçalho se ele ainda existir
                }
                
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    using (var trans = conn.BeginTransaction())
                    {
                        try
                        {
                            int itensEstornados = 0;
                            // 3. Estornar estoque com Log
                            foreach (var item in itens)
                            {
                                if (item.IdProduto.HasValue && item.IdProduto.Value > 0)
                                {
                                    // Subtrai a quantidade que foi adicionada (passa negativo para o método)
                                    bool ok = _produtoDal.AtualizarEstoqueECusto(item.IdProduto.Value, -item.Quantidade, 0, trans, "EXCLUSÃO NOTA #" + idNota);
                                    if (ok) itensEstornados++;
                                }
                            }

                            // 4. Excluir contas a pagar
                            _contasPagarDal.ExcluirPorNota(idNota, trans);

                            // 5. Excluir itens da nota
                            string sqlItens = "DELETE FROM ITENS_NOTA_FORNECEDOR WHERE ID_NOTA = @id_nota";
                            using (var cmdItens = new FbCommand(sqlItens, conn, trans))
                            {
                                cmdItens.Parameters.AddWithValue("@id_nota", idNota);
                                cmdItens.ExecuteNonQuery();
                            }

                            // 6. Excluir a nota
                            string sqlNota = "DELETE FROM NOTAS_FORNECEDOR WHERE ID = @id";
                            using (var cmdNota = new FbCommand(sqlNota, conn, trans))
                            {
                                cmdNota.Parameters.AddWithValue("@id", idNota);
                                cmdNota.ExecuteNonQuery();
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
            catch (Exception ex)
            {
                throw new Exception(ex.Message);
            }
        }

        public int InserirNotaCompleta(EntradaNota nota, List<ItemEntradaNota> itens, List<ContasPagar> parcelas)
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
                            // 1. Inserir Cabeçalho
                            string sqlNota = @"
                                INSERT INTO NOTAS_FORNECEDOR (
                                    ID_FORNECEDOR, CHAVE_ACESSO, SERIE, NUMERO,
                                    DATA_EMISSAO, DATA_ENTRADA, VALOR_PRODUTOS, VALOR_FRETE,
                                    VALOR_SEGURO, OUTRAS_DESPESAS, VALOR_DESCONTO, VALOR_TOTAL,
                                    CFOP, NATUREZA_OPERACAO, XML_COMPLETO, STATUS, USUARIO_ID,
                                    GERAR_CONTAS_PAGAR, ATUALIZAR_CUSTO, TIPO_NOTA
                                ) VALUES (
                                    @id_forn, @chave, @serie, @numero, @d_emissao, @d_entrada,
                                    @v_prod, @v_frete, @v_seg, @v_outras, @v_desc, @v_total,
                                    @cfop, @natureza, @xml, @status, @usuario,
                                    @gerar_cp, @atu_custo, @tipo
                                ) RETURNING ID";

                            int idNota;
                            using (var cmdNota = new FbCommand(sqlNota, conn, trans))
                            {
                                cmdNota.Parameters.AddWithValue("@id_forn", nota.IdFornecedor);
                                cmdNota.Parameters.AddWithValue("@chave", (object?)nota.ChaveAcesso ?? DBNull.Value);
                                cmdNota.Parameters.AddWithValue("@serie", nota.Serie);
                                cmdNota.Parameters.AddWithValue("@numero", nota.Numero);
                                cmdNota.Parameters.AddWithValue("@d_emissao", nota.DataEmissao);
                                cmdNota.Parameters.AddWithValue("@d_entrada", nota.DataEntrada);
                                cmdNota.Parameters.AddWithValue("@v_prod", nota.ValorProdutos);
                                cmdNota.Parameters.AddWithValue("@v_frete", nota.ValorFrete);
                                cmdNota.Parameters.AddWithValue("@v_seg", nota.ValorSeguro);
                                cmdNota.Parameters.AddWithValue("@v_outras", nota.OutrasDespesas);
                                cmdNota.Parameters.AddWithValue("@v_desc", nota.ValorDesconto);
                                cmdNota.Parameters.AddWithValue("@v_total", nota.ValorTotal);
                                cmdNota.Parameters.AddWithValue("@cfop", (object?)nota.CFOP ?? DBNull.Value);
                                cmdNota.Parameters.AddWithValue("@natureza", nota.NaturezaOperacao);
                                cmdNota.Parameters.AddWithValue("@xml", (object?)nota.XmlCompleto ?? DBNull.Value);
                                cmdNota.Parameters.AddWithValue("@status", nota.Status);
                                cmdNota.Parameters.AddWithValue("@usuario", nota.UsuarioId);
                                cmdNota.Parameters.AddWithValue("@gerar_cp", nota.GerarContasPagar ? 1 : 0);
                                cmdNota.Parameters.AddWithValue("@atu_custo", nota.AtualizarCusto ? 1 : 0);
                                cmdNota.Parameters.AddWithValue("@tipo", nota.TipoNota);
                                idNota = Convert.ToInt32(cmdNota.ExecuteScalar());
                            }

                            // 2. Inserir itens e atualizar estoque/custo/preço
                            foreach (var item in itens)
                            {
                                item.IdNota = idNota;
                                InserirItemComTransacao(item, trans, nota.AtualizarCusto);
                            }

                            // 3. Inserir parcelas
                            if (nota.GerarContasPagar)
                            {
                                foreach (var cp in parcelas)
                                {
                                    cp.IdNotaFornecedor = idNota;
                                    InserirContaComTransacao(cp, trans);
                                }
                            }

                            trans.Commit();
                            return idNota;
                        }
                        catch
                        {
                            trans.Rollback();
                            throw;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception(ex.Message);
            }
        }

        public void AtualizarNotaCompleta(EntradaNota nota, List<ItemEntradaNota> itens, List<ContasPagar> parcelas)
        {
            try
            {
                // 1. Verificar parcelas pagas
                if (_contasPagarDal.TemContasPagas(nota.Id))
                {
                    throw new Exception("Não é possível editar uma nota que possui parcelas PAGAS. Estorne os pagamentos primeiro.");
                }

                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    using (var trans = conn.BeginTransaction())
                    {
                        try
                        {
                            // 2. Estornar estoque dos itens ANTIGOS
                            var itensAntigos = ListarItens(nota.Id);
                            foreach (var itemOld in itensAntigos)
                            {
                                if (itemOld.IdProduto.HasValue)
                                {
                                    _produtoDal.AtualizarEstoqueECusto(itemOld.IdProduto.Value, -itemOld.Quantidade, 0, trans, "ESTORNO EDIÇÃO NOTA #" + nota.Id);
                                }
                            }

                            // 3. Limpar itens e contas antigos
                            ExcluirItensPorNota(nota.Id, trans);
                            _contasPagarDal.ExcluirPorNota(nota.Id, trans);

                            // 4. Atualizar Cabeçalho da Nota
                            string sqlNota = @"
                                UPDATE NOTAS_FORNECEDOR SET
                                    ID_FORNECEDOR = @id_forn, SERIE = @serie, NUMERO = @numero,
                                    DATA_EMISSAO = @d_emissao, DATA_ENTRADA = @d_entrada, 
                                    VALOR_PRODUTOS = @v_prod, VALOR_FRETE = @v_frete, 
                                    VALOR_SEGURO = @v_seg, OUTRAS_DESPESAS = @v_outras,
                                    VALOR_DESCONTO = @v_desc, VALOR_TOTAL = @v_total, 
                                    CFOP = @cfop, NATUREZA_OPERACAO = @natureza, 
                                    STATUS = @status, USUARIO_ID = @usuario,
                                    GERAR_CONTAS_PAGAR = @gerar_cp, ATUALIZAR_CUSTO = @atu_custo,
                                    TIPO_NOTA = @tipo
                                WHERE ID = @id";

                            using (var cmdNota = new FbCommand(sqlNota, conn, trans))
                            {
                                cmdNota.Parameters.AddWithValue("@id", nota.Id);
                                cmdNota.Parameters.AddWithValue("@id_forn", nota.IdFornecedor);
                                cmdNota.Parameters.AddWithValue("@serie", nota.Serie);
                                cmdNota.Parameters.AddWithValue("@numero", nota.Numero);
                                cmdNota.Parameters.AddWithValue("@d_emissao", nota.DataEmissao);
                                cmdNota.Parameters.AddWithValue("@d_entrada", nota.DataEntrada);
                                cmdNota.Parameters.AddWithValue("@v_prod", nota.ValorProdutos);
                                cmdNota.Parameters.AddWithValue("@v_frete", nota.ValorFrete);
                                cmdNota.Parameters.AddWithValue("@v_seg", nota.ValorSeguro);
                                cmdNota.Parameters.AddWithValue("@v_outras", nota.OutrasDespesas);
                                cmdNota.Parameters.AddWithValue("@v_desc", nota.ValorDesconto);
                                cmdNota.Parameters.AddWithValue("@v_total", nota.ValorTotal);
                                cmdNota.Parameters.AddWithValue("@cfop", (object?)nota.CFOP ?? DBNull.Value);
                                cmdNota.Parameters.AddWithValue("@natureza", nota.NaturezaOperacao);
                                cmdNota.Parameters.AddWithValue("@status", nota.Status);
                                cmdNota.Parameters.AddWithValue("@usuario", nota.UsuarioId);
                                cmdNota.Parameters.AddWithValue("@gerar_cp", nota.GerarContasPagar ? 1 : 0);
                                cmdNota.Parameters.AddWithValue("@atu_custo", nota.AtualizarCusto ? 1 : 0);
                                cmdNota.Parameters.AddWithValue("@tipo", nota.TipoNota);
                                cmdNota.ExecuteNonQuery();
                            }

                            // 5. Inserir NOVOS itens e atualizar estoque/custo
                            foreach (var item in itens)
                            {
                                item.IdNota = nota.Id;
                                InserirItemComTransacao(item, trans, nota.AtualizarCusto);
                            }

                            // 6. Inserir NOVAS parcelas
                            if (nota.GerarContasPagar)
                            {
                                foreach (var cp in parcelas)
                                {
                                    cp.IdNotaFornecedor = nota.Id;
                                    InserirContaComTransacao(cp, trans);
                                }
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
            catch (Exception ex)
            {
                throw new Exception(ex.Message);
            }
        }

        private void InserirItemComTransacao(ItemEntradaNota item, FbTransaction trans, bool atualizarCusto = true)
        {
            string sql = @"
                INSERT INTO ITENS_NOTA_FORNECEDOR (
                    ID_NOTA, ID_PRODUTO, CODIGO_PRODUTO, DESCRICAO,
                    NCM, CFOP, UNIDADE, QUANTIDADE, VALOR_UNITARIO,
                    VALOR_TOTAL, VALOR_DESCONTO, VALOR_FRETE_RATEADO,
                    VALOR_OUTRAS_DESPESAS, CUSTO_FINAL, MARGEM_LUCRO, PRECO_VENDA
                ) VALUES (@id_nota, @id_prod, @cod, @desc, @ncm, @cfop, @un, @qtd, @v_unit, 
                @v_total, @v_desc, @v_frete_r, @v_outras_r, @custo_f, @margem, @preco)";

            using (var cmd = new FbCommand(sql, trans.Connection, trans))
            {
                cmd.Parameters.AddWithValue("@id_nota", item.IdNota);
                cmd.Parameters.AddWithValue("@id_prod", (object?)item.IdProduto ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@cod", item.CodigoProduto);
                cmd.Parameters.AddWithValue("@desc", item.Descricao);
                cmd.Parameters.AddWithValue("@ncm", (object?)item.NCM ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@cfop", (object?)item.CFOP ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@un", (object?)item.Unidade ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@qtd", item.Quantidade);
                cmd.Parameters.AddWithValue("@v_unit", item.ValorUnitario);
                cmd.Parameters.AddWithValue("@v_total", item.ValorTotal);
                cmd.Parameters.AddWithValue("@v_desc", item.ValorDesconto);
                cmd.Parameters.AddWithValue("@v_frete_r", item.ValorFreteRateado);
                cmd.Parameters.AddWithValue("@v_outras_r", item.ValorOutrasDespesas);
                cmd.Parameters.AddWithValue("@custo_f", item.CustoFinal);
                cmd.Parameters.AddWithValue("@margem", item.MargemLucro);
                cmd.Parameters.AddWithValue("@preco", item.PrecoVenda);
                cmd.ExecuteNonQuery();
            }

            if (item.IdProduto.HasValue)
            {
                _produtoDal.AtualizarEstoqueECusto(item.IdProduto.Value, item.Quantidade, atualizarCusto ? item.CustoFinal : 0, trans, "ENTRADA NOTA #" + item.IdNota);
                _produtoDal.AtualizarMargemEPreco(item.IdProduto.Value, item.MargemLucro, item.PrecoVenda, trans);
            }
        }

        private void InserirContaComTransacao(ContasPagar cp, FbTransaction trans)
        {
            string sql = @"
                INSERT INTO CONTAS_PAGAR (
                    ID_NOTA_FORNECEDOR, ID_FORNECEDOR, DATA_LANCAMENTO,
                    DATA_VENCIMENTO, VALOR_ORIGINAL, STATUS,
                    FORMA_PAGAMENTO, OBSERVACAO, USUARIO_ID
                ) VALUES (@id_nota, @id_forn, @data_lan, @data_ven, @valor, @status, @forma, @obs, @usuario)";

            using (var cmd = new FbCommand(sql, trans.Connection, trans))
            {
                cmd.Parameters.AddWithValue("@id_nota", (object?)cp.IdNotaFornecedor ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@id_forn", cp.IdFornecedor);
                cmd.Parameters.AddWithValue("@data_lan", cp.DataLancamento);
                cmd.Parameters.AddWithValue("@data_ven", cp.DataVencimento);
                cmd.Parameters.AddWithValue("@valor", cp.ValorOriginal);
                cmd.Parameters.AddWithValue("@status", cp.Status);
                cmd.Parameters.AddWithValue("@forma", cp.FormaPagamento);
                cmd.Parameters.AddWithValue("@obs", (object?)cp.Observacao ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@usuario", cp.UsuarioId);
                cmd.ExecuteNonQuery();
            }
        }

        public void ExcluirItensPorNota(int idNota, FbTransaction? trans = null)
        {
            try
            {
                FbConnection conn = trans?.Connection ?? Database.GetConnection();
                bool fecharConexao = trans == null;
                try
                {
                    if (conn.State != System.Data.ConnectionState.Open) conn.Open();

                    string sql = "DELETE FROM ITENS_NOTA_FORNECEDOR WHERE ID_NOTA = @id_nota";
                    using (var cmd = new FbCommand(sql, conn, trans))
                    {
                        cmd.Parameters.AddWithValue("@id_nota", idNota);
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
                throw new Exception($"Erro ao excluir itens da nota: {ex.Message}");
            }
        }

        public EntradaNota? ObterPorChaveAcesso(string chave)
        {
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql = "SELECT ID, NUMERO, SERIE FROM NOTAS_FORNECEDOR WHERE CHAVE_ACESSO = @chave";
                    using (var cmd = new FbCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@chave", chave);
                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                return new EntradaNota
                                {
                                    Id = reader.GetInt32(0),
                                    Numero = reader.GetString(1),
                                    Serie = reader.GetString(2)
                                };
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao buscar nota por chave: " + ex.Message);
            }
            return null;
        }

        public List<EntradaNota> ListarTodas(int? idFornecedor = null, string busca = "")
        {
            var lista = new List<EntradaNota>();
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql = @"
                        SELECT n.*, f.RAZAO_SOCIAL 
                        FROM NOTAS_FORNECEDOR n
                        JOIN FORNECEDORES f ON n.ID_FORNECEDOR = f.ID
                        WHERE 1=1 ";

                    if (idFornecedor.HasValue) sql += " AND n.ID_FORNECEDOR = @id_forn ";
                    if (!string.IsNullOrEmpty(busca)) sql += " AND (n.NUMERO LIKE @busca OR n.CHAVE_ACESSO LIKE @busca OR f.RAZAO_SOCIAL LIKE @busca) ";

                    sql += " ORDER BY n.DATA_ENTRADA DESC";

                    using (var cmd = new FbCommand(sql, conn))
                    {
                        if (idFornecedor.HasValue) cmd.Parameters.AddWithValue("@id_forn", idFornecedor.Value);
                        if (!string.IsNullOrEmpty(busca)) cmd.Parameters.AddWithValue("@busca", "%" + busca + "%");

                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                lista.Add(new EntradaNota
                                {
                                    Id = reader.GetInt32(reader.GetOrdinal("ID")),
                                    IdFornecedor = reader.GetInt32(reader.GetOrdinal("ID_FORNECEDOR")),
                                    ChaveAcesso = reader.IsDBNull(reader.GetOrdinal("CHAVE_ACESSO")) ? "" : reader.GetString(reader.GetOrdinal("CHAVE_ACESSO")),
                                    Serie = reader.IsDBNull(reader.GetOrdinal("SERIE")) ? "" : reader.GetString(reader.GetOrdinal("SERIE")),
                                    Numero = reader.IsDBNull(reader.GetOrdinal("NUMERO")) ? "" : reader.GetString(reader.GetOrdinal("NUMERO")),
                                    DataEmissao = reader.GetDateTime(reader.GetOrdinal("DATA_EMISSAO")),
                                    DataEntrada = reader.GetDateTime(reader.GetOrdinal("DATA_ENTRADA")),
                                    ValorProdutos = reader.GetDecimal(reader.GetOrdinal("VALOR_PRODUTOS")),
                                    ValorFrete = reader.GetDecimal(reader.GetOrdinal("VALOR_FRETE")),
                                    ValorSeguro = reader.GetDecimal(reader.GetOrdinal("VALOR_SEGURO")),
                                    OutrasDespesas = reader.GetDecimal(reader.GetOrdinal("OUTRAS_DESPESAS")),
                                    ValorDesconto = reader.GetDecimal(reader.GetOrdinal("VALOR_DESCONTO")),
                                    ValorTotal = reader.GetDecimal(reader.GetOrdinal("VALOR_TOTAL")),
                                    CFOP = reader.IsDBNull(reader.GetOrdinal("CFOP")) ? "" : reader.GetString(reader.GetOrdinal("CFOP")),
                                    NaturezaOperacao = reader.IsDBNull(reader.GetOrdinal("NATUREZA_OPERACAO")) ? "" : reader.GetString(reader.GetOrdinal("NATUREZA_OPERACAO")),
                                    Protocolo = reader.IsDBNull(reader.GetOrdinal("PROTOCOLO")) ? "" : reader.GetString(reader.GetOrdinal("PROTOCOLO")),
                                    Status = reader.IsDBNull(reader.GetOrdinal("STATUS")) ? "" : reader.GetString(reader.GetOrdinal("STATUS")),
                                    UsuarioId = reader.GetInt32(reader.GetOrdinal("USUARIO_ID")),
                                    GerarContasPagar = reader.IsDBNull(reader.GetOrdinal("GERAR_CONTAS_PAGAR")) || reader.GetInt32(reader.GetOrdinal("GERAR_CONTAS_PAGAR")) == 1,
                                    AtualizarCusto = reader.IsDBNull(reader.GetOrdinal("ATUALIZAR_CUSTO")) || reader.GetInt32(reader.GetOrdinal("ATUALIZAR_CUSTO")) == 1,
                                    TipoNota = reader.IsDBNull(reader.GetOrdinal("TIPO_NOTA")) ? "COMPRA" : reader.GetString(reader.GetOrdinal("TIPO_NOTA")),
                                    NomeFornecedor = reader.IsDBNull(reader.GetOrdinal("RAZAO_SOCIAL")) ? "" : reader.GetString(reader.GetOrdinal("RAZAO_SOCIAL"))
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao listar notas fiscais: " + ex.Message);
            }
            return lista;
        }

        public List<ItemEntradaNota> ListarItens(int idNota)
        {
            var lista = new List<ItemEntradaNota>();
            using (var conn = Database.GetConnection())
            {
                conn.Open();
                string sql = @"
                    SELECT i.*, p.NOME as NOME_PRODUTO
                    FROM ITENS_NOTA_FORNECEDOR i
                    LEFT JOIN PRODUTOS p ON i.ID_PRODUTO = p.ID
                    WHERE i.ID_NOTA = @id_nota";

                using (var cmd = new FbCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@id_nota", idNota);
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var item = new ItemEntradaNota();
                            
                            // Usar GetOrdinal para ser robusto a mudanças na ordem das colunas
                            item.Id = reader.GetInt32(reader.GetOrdinal("ID"));
                            item.IdNota = reader.GetInt32(reader.GetOrdinal("ID_NOTA"));
                            
                            int colIdProd = reader.GetOrdinal("ID_PRODUTO");
                            item.IdProduto = reader.IsDBNull(colIdProd) ? (int?)null : reader.GetInt32(colIdProd);
                            
                            int colCod = reader.GetOrdinal("CODIGO_PRODUTO");
                            item.CodigoProduto = reader.IsDBNull(colCod) ? "" : reader.GetString(colCod);
                            
                            int colDesc = reader.GetOrdinal("DESCRICAO");
                            item.Descricao = reader.IsDBNull(colDesc) ? "" : reader.GetString(colDesc);
                            
                            int colNcm = reader.GetOrdinal("NCM");
                            item.NCM = reader.IsDBNull(colNcm) ? "" : reader.GetString(colNcm);
                            
                            int colCfop = reader.GetOrdinal("CFOP");
                            item.CFOP = reader.IsDBNull(colCfop) ? "" : reader.GetString(colCfop);
                            
                            int colUn = reader.GetOrdinal("UNIDADE");
                            item.Unidade = reader.IsDBNull(colUn) ? "" : reader.GetString(colUn);
                            
                            item.Quantidade = reader.GetDecimal(reader.GetOrdinal("QUANTIDADE"));
                            item.ValorUnitario = reader.GetDecimal(reader.GetOrdinal("VALOR_UNITARIO"));
                            item.ValorTotal = reader.GetDecimal(reader.GetOrdinal("VALOR_TOTAL"));
                            item.ValorDesconto = reader.GetDecimal(reader.GetOrdinal("VALOR_DESCONTO"));
                            item.ValorFreteRateado = reader.GetDecimal(reader.GetOrdinal("VALOR_FRETE_RATEADO"));
                            item.ValorOutrasDespesas = reader.GetDecimal(reader.GetOrdinal("VALOR_OUTRAS_DESPESAS"));
                            item.CustoFinal = reader.GetDecimal(reader.GetOrdinal("CUSTO_FINAL"));
                            
                            int colMargem = reader.GetOrdinal("MARGEM_LUCRO");
                            item.MargemLucro = reader.IsDBNull(colMargem) ? 0 : reader.GetDecimal(colMargem);
                            
                            int colPreco = reader.GetOrdinal("PRECO_VENDA");
                            item.PrecoVenda = reader.IsDBNull(colPreco) ? 0 : reader.GetDecimal(colPreco);
                            
                            int colNomeProd = reader.GetOrdinal("NOME_PRODUTO");
                            item.NomeProduto = reader.IsDBNull(colNomeProd) ? "" : reader.GetString(colNomeProd);
                            
                            lista.Add(item);
                        }
                    }
                }
            }
            return lista;
        }
    }
}
