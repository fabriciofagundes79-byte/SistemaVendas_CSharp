using FirebirdSql.Data.FirebirdClient;
using System;
using System.Collections.Generic;

// Alias para evitar ambiguidade com System.Windows.Forms
using MessageBox = System.Windows.MessageBox;

namespace SistemaVendas
{
    public class ContasReceberDAL
    {
        public void Inserir(ContaReceber cr, FbTransaction trans = null)
        {
            try
            {
                FbConnection conn = trans?.Connection ?? Database.GetConnection();
                bool fecharConexao = trans == null;

                try
                {
                    if (conn.State != System.Data.ConnectionState.Open) conn.Open();

                    string sql = @"INSERT INTO CONTAS_RECEBER (
                                    ID_VENDA, COD_CLIENTE, DATA_LANCAMENTO, DATA_VENCIMENTO,
                                    VALOR_ORIGINAL, STATUS, FORMA_PAGAMENTO, OBSERVACAO, ID_BAIXA
                                ) VALUES (@id_venda, @cod_cliente, @data_lancamento, @data_vencimento,
                                    @valor_original, @status, @forma_pagamento, @observacao, @id_baixa)";

                    using (var cmd = new FbCommand(sql, conn, trans))
                    {
                        cmd.Parameters.AddWithValue("@id_venda", (object)cr.IdVenda ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@cod_cliente", (object)cr.CodCliente ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@data_lancamento", cr.DataLancamento);
                        cmd.Parameters.AddWithValue("@data_vencimento", cr.DataVencimento);
                        cmd.Parameters.AddWithValue("@valor_original", cr.ValorOriginal);
                        cmd.Parameters.AddWithValue("@status", cr.Status);
                        cmd.Parameters.AddWithValue("@forma_pagamento", cr.FormaPagamento);
                        cmd.Parameters.AddWithValue("@observacao", cr.Observacao ?? "");
                        cmd.Parameters.AddWithValue("@id_baixa", (object)cr.IdBaixa ?? DBNull.Value);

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
                throw new Exception("Erro ao inserir conta a receber: " + ex.Message);
            }
        }

        public void InserirParcelas(List<ContaReceber> parcelas)
        {
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    using (var trans = conn.BeginTransaction())
                    {
                        string sql = @"INSERT INTO CONTAS_RECEBER (
                                        ID_VENDA, COD_CLIENTE, DATA_LANCAMENTO, DATA_VENCIMENTO,
                                        VALOR_ORIGINAL, STATUS, FORMA_PAGAMENTO, OBSERVACAO
                                    ) VALUES (@id_venda, @cod_cliente, @data_lancamento, @data_vencimento,
                                        @valor_original, @status, @forma_pagamento, @observacao)";

                        foreach (var cr in parcelas)
                        {
                            using (var cmd = new FbCommand(sql, conn, trans))
                            {
                                cmd.Parameters.AddWithValue("@id_venda", cr.IdVenda);
                                cmd.Parameters.AddWithValue("@cod_cliente", cr.CodCliente);
                                cmd.Parameters.AddWithValue("@data_lancamento", cr.DataLancamento);
                                cmd.Parameters.AddWithValue("@data_vencimento", cr.DataVencimento);
                                cmd.Parameters.AddWithValue("@valor_original", cr.ValorOriginal);
                                cmd.Parameters.AddWithValue("@status", cr.Status);
                                cmd.Parameters.AddWithValue("@forma_pagamento", cr.FormaPagamento);
                                cmd.Parameters.AddWithValue("@observacao", cr.Observacao ?? "");

                                cmd.ExecuteNonQuery();
                            }
                        }

                        trans.Commit();
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception("Erro ao inserir parcelas: " + ex.Message);
            }
        }

        public void ExcluirPorVenda(int vendaId, FbTransaction? trans = null)
        {
            try
            {
                FbConnection conn = trans?.Connection ?? Database.GetConnection();
                bool fecharConexao = trans == null;

                try
                {
                    if (conn.State != System.Data.ConnectionState.Open) conn.Open();
                    string sql = "DELETE FROM CONTAS_RECEBER WHERE ID_VENDA = @vendaId AND (STATUS = 'PENDENTE' OR STATUS IS NULL)";
                    using (var cmd = new FbCommand(sql, conn, trans))
                    {
                        cmd.Parameters.AddWithValue("@vendaId", vendaId);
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
                throw new Exception("Erro ao excluir contas a receber da venda: " + ex.Message);
            }
        }

        public bool TemParcelasPagas(int vendaId)
        {
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql = "SELECT COUNT(*) FROM CONTAS_RECEBER WHERE ID_VENDA = @vendaId AND STATUS = 'PAGO'";
                    using (var cmd = new FbCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@vendaId", vendaId);
                        return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
                    }
                }
            }
            catch
            {
                return false;
            }
        }

        public bool TemParcelasEmAtraso(int clienteId)
        {
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    // Considera em atraso se a data de vencimento for menor que hoje e o status não for PAGO
                    string sql = "SELECT COUNT(*) FROM CONTAS_RECEBER WHERE COD_CLIENTE = @clienteId AND STATUS <> 'PAGO' AND DATA_VENCIMENTO < CURRENT_DATE";
                    using (var cmd = new FbCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@clienteId", clienteId);
                        return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
                    }
                }
            }
            catch
            {
                return false;
            }
        }

        public decimal ObterSaldoDevedor(int clienteId)
        {
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql = "SELECT SUM(VALOR_ORIGINAL - COALESCE(VALOR_PAGO, 0)) FROM CONTAS_RECEBER WHERE COD_CLIENTE = @id AND STATUS <> 'PAGO'";
                    using (var cmd = new FbCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@id", clienteId);
                        var result = cmd.ExecuteScalar();
                        return result != DBNull.Value ? Convert.ToDecimal(result) : 0;
                    }
                }
            }
            catch
            {
                return 0;
            }
        }

        public List<ContaReceber> BuscarPorVenda(int vendaId)
        {
            var lista = new List<ContaReceber>();
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql = "SELECT * FROM CONTAS_RECEBER WHERE ID_VENDA = @vendaId ORDER BY DATA_VENCIMENTO";
                    using (var cmd = new FbCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@vendaId", vendaId);
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                lista.Add(new ContaReceber
                                {
                                    Id = reader.GetInt32(reader.GetOrdinal("ID")),
                                    IdVenda = reader.IsDBNull(reader.GetOrdinal("ID_VENDA")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("ID_VENDA")),
                                    CodCliente = reader.IsDBNull(reader.GetOrdinal("COD_CLIENTE")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("COD_CLIENTE")),
                                    DataLancamento = reader.GetDateTime(reader.GetOrdinal("DATA_LANCAMENTO")),
                                    DataVencimento = reader.GetDateTime(reader.GetOrdinal("DATA_VENCIMENTO")),
                                    ValorOriginal = reader.GetDecimal(reader.GetOrdinal("VALOR_ORIGINAL")),
                                    ValorPago = reader.IsDBNull(reader.GetOrdinal("VALOR_PAGO")) ? 0 : reader.GetDecimal(reader.GetOrdinal("VALOR_PAGO")),
                                    Status = reader.GetString(reader.GetOrdinal("STATUS")),
                                    FormaPagamento = reader.IsDBNull(reader.GetOrdinal("FORMA_PAGAMENTO")) ? "" : reader.GetString(reader.GetOrdinal("FORMA_PAGAMENTO")),
                                    Observacao = reader.IsDBNull(reader.GetOrdinal("OBSERVACAO")) ? "" : reader.GetString(reader.GetOrdinal("OBSERVACAO"))
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao buscar contas por venda: " + ex.Message);
            }
            return lista;
        }

        public List<ContaReceber> ListarPorFiltros(int? clienteId, string status, DateTime? dataIni, DateTime? dataFim)
        {
            var lista = new List<ContaReceber>();
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql = @"SELECT cr.ID, cr.ID_VENDA, cr.COD_CLIENTE, c.NOME as NOME_CLIENTE, 
                                 cr.DATA_LANCAMENTO, cr.DATA_VENCIMENTO, cr.DATA_PAGAMENTO, 
                                 cr.VALOR_ORIGINAL, cr.VALOR_PAGO, cr.STATUS, cr.FORMA_PAGAMENTO, cr.OBSERVACAO, cr.ID_BAIXA
                                 FROM CONTAS_RECEBER cr
                                 LEFT JOIN CLIENTES c ON c.ID_CLIENTE = cr.COD_CLIENTE
                                 WHERE 1=1 ";

                    if (clienteId.HasValue) sql += " AND cr.COD_CLIENTE = @clienteId ";
                    if (!string.IsNullOrEmpty(status) && status != "TODAS") sql += " AND cr.STATUS = @status ";
                    
                    if (dataIni.HasValue) 
                    {
                        sql += " AND cr.DATA_VENCIMENTO >= @dataIni ";
                    }
                    if (dataFim.HasValue) 
                    {
                        sql += " AND cr.DATA_VENCIMENTO <= @dataFim ";
                    }

                    sql += " ORDER BY cr.DATA_VENCIMENTO, c.NOME";

                    using (var cmd = new FbCommand(sql, conn))
                    {
                        if (clienteId.HasValue) cmd.Parameters.AddWithValue("@clienteId", clienteId.Value);
                        if (!string.IsNullOrEmpty(status) && status != "TODAS") cmd.Parameters.AddWithValue("@status", status);
                        
                        if (dataIni.HasValue) 
                        {
                            // Garantir que a data inicial comece no início do dia
                            cmd.Parameters.AddWithValue("@dataIni", dataIni.Value.Date);
                        }
                        if (dataFim.HasValue) 
                        {
                            // Garantir que a data final inclua todo o dia (até 23:59:59)
                            cmd.Parameters.AddWithValue("@dataFim", dataFim.Value.Date.AddDays(1).AddSeconds(-1));
                        }

                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                lista.Add(new ContaReceber
                                {
                                    Id = reader.GetInt32(0),
                                    IdVenda = reader.IsDBNull(1) ? (int?)null : reader.GetInt32(1),
                                    CodCliente = reader.IsDBNull(2) ? (int?)null : reader.GetInt32(2),
                                    NomeCliente = reader.IsDBNull(3) ? "CONSUMIDOR FINAL" : reader.GetString(3),
                                    DataLancamento = reader.GetDateTime(4),
                                    DataVencimento = reader.GetDateTime(5),
                                    DataPagamento = reader.IsDBNull(6) ? (DateTime?)null : reader.GetDateTime(6),
                                    ValorOriginal = reader.GetDecimal(7),
                                    ValorPago = reader.IsDBNull(8) ? 0 : reader.GetDecimal(8),
                                    Status = reader.GetString(9),
                                    FormaPagamento = reader.IsDBNull(10) ? "" : reader.GetString(10),
                                    Observacao = reader.IsDBNull(11) ? "" : reader.GetString(11),
                                    IdBaixa = reader.IsDBNull(12) ? (int?)null : reader.GetInt32(12)
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao listar contas a receber: " + ex.Message);
            }
            return lista;
        }

        private int ObterProximoIDBaixa(FbConnection conn, FbTransaction trans)
        {
            try
            {
                string sql = "SELECT GEN_ID(GEN_BAIXA_CONTAS_ID, 1) FROM RDB$DATABASE";
                using (var cmd = new FbCommand(sql, conn, trans))
                {
                    return Convert.ToInt32(cmd.ExecuteScalar());
                }
            }
            catch
            {
                string sql = "SELECT COALESCE(MAX(ID), 0) + 1 FROM BAIXA_CONTAS";
                using (var cmd = new FbCommand(sql, conn, trans))
                {
                    return Convert.ToInt32(cmd.ExecuteScalar());
                }
            }
        }

        private int ObterProximoIDBaixaItem(FbConnection conn, FbTransaction trans)
        {
            try
            {
                string sql = "SELECT GEN_ID(GEN_BAIXA_CONTAS_ITENS_ID, 1) FROM RDB$DATABASE";
                using (var cmd = new FbCommand(sql, conn, trans))
                {
                    return Convert.ToInt32(cmd.ExecuteScalar());
                }
            }
            catch
            {
                string sql = "SELECT COALESCE(MAX(ID), 0) + 1 FROM BAIXA_CONTAS_ITENS";
                using (var cmd = new FbCommand(sql, conn, trans))
                {
                    return Convert.ToInt32(cmd.ExecuteScalar());
                }
            }
        }

        public void RealizarBaixaLote(List<ContaReceber> contas, decimal valorPagoEfetivo, decimal valorDesconto, decimal valorJuros, decimal valorCreditoUsar, string formaPagto, string obs, DateTime dataPagamento)
        {
            using (var conn = Database.GetConnection())
            {
                conn.Open();
                using (var trans = conn.BeginTransaction())
                {
                    try
                    {
                        // 1. Gerar Cabeçalho da Baixa
                        int idBaixa = ObterProximoIDBaixa(conn, trans);
                        string sqlBaixa = @"INSERT INTO BAIXA_CONTAS (ID, ID_CLIENTE, DATA_BAIXA, VALOR_PAGO, TIPO_BAIXA, FORMA_PAGAMENTO, DESCONTO, JUROS, OBSERVACAO)
                                          VALUES (@id, @cli, @data, @valor, @tipo, @forma, @desc, @juros, @obs)";
                        
                        using (var cmdBaixa = new FbCommand(sqlBaixa, conn, trans))
                        {
                            cmdBaixa.Parameters.AddWithValue("@id", idBaixa);
                            cmdBaixa.Parameters.AddWithValue("@cli", contas[0].IdCliente);
                            cmdBaixa.Parameters.AddWithValue("@data", dataPagamento);
                            cmdBaixa.Parameters.AddWithValue("@valor", valorPagoEfetivo);
                            cmdBaixa.Parameters.AddWithValue("@tipo", contas.Count > 1 ? "LOTE" : "TOTAL");
                            cmdBaixa.Parameters.AddWithValue("@forma", formaPagto);
                            cmdBaixa.Parameters.AddWithValue("@desc", valorDesconto);
                            cmdBaixa.Parameters.AddWithValue("@juros", valorJuros);
                            cmdBaixa.Parameters.AddWithValue("@obs", obs);
                            cmdBaixa.ExecuteNonQuery();
                        }

                        // Valor total que será distribuído entre os títulos (dinheiro + crédito usado + desconto - juros)
                        decimal valorTotalDisponivel = valorPagoEfetivo + valorCreditoUsar + valorDesconto - valorJuros;
                        decimal restante = valorTotalDisponivel;

                        // 2. Consumir Créditos Existentes
                        if (valorCreditoUsar > 0)
                        {
                            var credDal = new CreditosClienteDAL();
                            credDal.ConsumirSaldoComHistorico(contas[0].IdCliente, valorCreditoUsar, idBaixa, trans);
                        }

                        // 3. Distribuir entre os títulos (Ordenados por vencimento para pagar os mais antigos primeiro)
                        contas.Sort((x, y) => x.DataVencimento.CompareTo(y.DataVencimento));

                        decimal valorTotalBaixado = 0;

                        foreach (var conta in contas)
                        {
                            if (restante <= 0) break;

                            decimal saldoDevedor = conta.ValorOriginal - conta.ValorPago;
                            decimal baixar = Math.Min(restante, saldoDevedor);
                            valorTotalBaixado += baixar;

                            // Proporção para rateio de desconto e juros neste título específico
                            decimal proporcao = valorTotalDisponivel > 0 ? baixar / valorTotalDisponivel : 0;
                            decimal descontoTitulo = valorDesconto * proporcao;
                            decimal jurosTitulo = valorJuros * proporcao;

                            string novoStatus = (conta.ValorPago + baixar >= conta.ValorOriginal - 0.01m) ? "PAGO" : "PARCIAL";

                            // Gravar Item da Baixa
                            int idItem = ObterProximoIDBaixaItem(conn, trans);
                            string sqlItem = @"INSERT INTO BAIXA_CONTAS_ITENS (ID, ID_BAIXA, ID_CONTA_RECEBER, VALOR_CONTA, VALOR_PAGO, SALDO_APOS_BAIXA, DESCONTO_ITEM, JUROS_ITEM)
                                             VALUES (@id, @idbaixa, @idconta, @vlrconta, @vlrpago, @saldo, @desc, @juros)";
                            
                            using (var cmdItem = new FbCommand(sqlItem, conn, trans))
                            {
                                cmdItem.Parameters.AddWithValue("@id", idItem);
                                cmdItem.Parameters.AddWithValue("@idbaixa", idBaixa);
                                cmdItem.Parameters.AddWithValue("@idconta", conta.Id);
                                cmdItem.Parameters.AddWithValue("@vlrconta", conta.ValorOriginal);
                                cmdItem.Parameters.AddWithValue("@vlrpago", baixar);
                                cmdItem.Parameters.AddWithValue("@saldo", conta.ValorOriginal - (conta.ValorPago + baixar));
                                cmdItem.Parameters.AddWithValue("@desc", descontoTitulo);
                                cmdItem.Parameters.AddWithValue("@juros", jurosTitulo);
                                cmdItem.ExecuteNonQuery();
                            }

                            // Atualizar Título
                            string sql = @"UPDATE CONTAS_RECEBER 
                                         SET VALOR_PAGO = VALOR_PAGO + @valor,
                                             STATUS = @status,
                                             DATA_PAGAMENTO = @data,
                                             FORMA_PAGAMENTO = @forma,
                                             DESCONTO = COALESCE(DESCONTO, 0) + @desconto,
                                             JUROS = COALESCE(JUROS, 0) + @juros,
                                             ID_BAIXA = @idBaixa
                                         WHERE ID = @id";

                            using (var cmd = new FbCommand(sql, conn, trans))
                            {
                                cmd.Parameters.AddWithValue("@valor", baixar);
                                cmd.Parameters.AddWithValue("@status", novoStatus);
                                cmd.Parameters.AddWithValue("@data", dataPagamento);
                                cmd.Parameters.AddWithValue("@forma", formaPagto);
                                cmd.Parameters.AddWithValue("@desconto", descontoTitulo);
                                cmd.Parameters.AddWithValue("@juros", jurosTitulo);
                                cmd.Parameters.AddWithValue("@id", conta.Id);
                                cmd.Parameters.AddWithValue("@idBaixa", idBaixa);
                                cmd.ExecuteNonQuery();
                            }

                            restante -= baixar;
                        }

                        // 4. Lógica de Diferença (Falta ou Sobra)
                        decimal totalOriginalSelecionado = 0;
                        foreach (var c in contas) totalOriginalSelecionado += (c.ValorOriginal - c.ValorPago);

                        // Se faltou dinheiro para cobrir o total selecionado (Débito Anterior)
                        if (valorTotalBaixado < totalOriginalSelecionado)
                        { 
                            decimal falta = totalOriginalSelecionado - valorTotalBaixado;
                            
                            // 1. Consolidar o saldo restante: fechar os títulos originais 
                            // e registrar o "pagamento virtual" do saldo para que o estorno funcione.
                            foreach (var conta in contas)
                            {
                                // Recarregar o título para pegar o VALOR_PAGO atualizado após a baixa parcial
                                decimal saldoRestanteNesteTitulo = 0;
                                string sqlBuscaSaldo = "SELECT VALOR_ORIGINAL - VALOR_PAGO FROM CONTAS_RECEBER WHERE ID = @id";
                                using (var cmdBusca = new FbCommand(sqlBuscaSaldo, conn, trans))
                                {
                                    cmdBusca.Parameters.AddWithValue("@id", conta.Id);
                                    saldoRestanteNesteTitulo = Convert.ToDecimal(cmdBusca.ExecuteScalar());
                                }

                                if (saldoRestanteNesteTitulo > 0)
                                {
                                    // Gravar um item de "Ajuste/Consolidação" para que o estorno saiba quanto devolver
                                    int idItemAjuste = ObterProximoIDBaixaItem(conn, trans);
                                    string sqlItemAjuste = @"INSERT INTO BAIXA_CONTAS_ITENS (ID, ID_BAIXA, ID_CONTA_RECEBER, VALOR_CONTA, VALOR_PAGO, SALDO_APOS_BAIXA)
                                                     VALUES (@id, @idbaixa, @idconta, @vlrconta, @vlrpago, @saldo)";
                                    using (var cmdItemAdj = new FbCommand(sqlItemAjuste, conn, trans))
                                    {
                                        cmdItemAdj.Parameters.AddWithValue("@id", idItemAjuste);
                                        cmdItemAdj.Parameters.AddWithValue("@idbaixa", idBaixa);
                                        cmdItemAdj.Parameters.AddWithValue("@idconta", conta.Id);
                                        cmdItemAdj.Parameters.AddWithValue("@vlrconta", conta.ValorOriginal);
                                        cmdItemAdj.Parameters.AddWithValue("@vlrpago", saldoRestanteNesteTitulo);
                                        cmdItemAdj.Parameters.AddWithValue("@saldo", 0);
                                        cmdItemAdj.ExecuteNonQuery();
                                    }

                                    // Fechar o título original
                                    string sqlFechar = "UPDATE CONTAS_RECEBER SET STATUS = 'PAGO', VALOR_PAGO = VALOR_ORIGINAL, ID_BAIXA = @idBaixa WHERE ID = @id";
                                    using (var cmdFechar = new FbCommand(sqlFechar, conn, trans))
                                    {
                                        cmdFechar.Parameters.AddWithValue("@idBaixa", idBaixa);
                                        cmdFechar.Parameters.AddWithValue("@id", conta.Id);
                                        cmdFechar.ExecuteNonQuery();
                                    }
                                }
                            }

                            // 2. Cria um NOVO título unificado do que sobrou (Débito Anterior)
                            Inserir(new ContaReceber {
                                CodCliente = contas[0].IdCliente,
                                DataLancamento = DateTime.Now,
                                DataVencimento = DateTime.Now.AddDays(30), // Vencimento padrão 30 dias para o resto
                                ValorOriginal = falta,
                                Status = "PENDENTE",
                                Observacao = $"Débito anterior referente à baixa ID {idBaixa} em {dataPagamento:dd/MM/yyyy}. Ref: {obs}",
                                IdBaixa = idBaixa
                            }, trans);
                        }

                        // 5. Gerar Novo Crédito se houver sobra (Recebimento Antecipado)
                        if (restante > 0.01m)
                        {
                            var credDal = new CreditosClienteDAL();
                            credDal.Inserir(new CreditoCliente
                            {
                                IdCliente = contas[0].IdCliente,
                                DataCredito = dataPagamento,
                                Valor = restante,
                                SaldoDisponivel = restante,
                                Origem = "BAIXA_CONTAS",
                                FormaPagamento = formaPagto,
                                Observacao = $"[BAIXA ID {idBaixa}] Sobra de recebimento em lote: " + obs
                            }, trans);
                        }

                        // 6. Lançar no Caixa (Apenas o valor pago efetivamente em dinheiro/pix/etc)
                        if (valorPagoEfetivo > 0)
                        {
                            var caixaDal = new CaixaDAL();
                            caixaDal.Inserir(new MovimentacaoCaixa
                            {
                                Tipo = "ENTRADA",
                                Descricao = $"Recebimento Lote - Cliente {contas[0].IdCliente}",
                                Valor = valorPagoEfetivo,
                                FormaPagamento = formaPagto,
                                DataLancamento = dataPagamento,
                                Observacao = obs,
                                IdBaixa = idBaixa
                            }, trans);

                            // Contrapartida para formas eletrônicas
                            string forma = formaPagto.ToUpper();
                            if (forma.Contains("PIX") || forma.Contains("CARTÃO") || forma.Contains("TRANSFERÊNCIA") || forma.Contains("CARTAO") || forma.Contains("TRANSFERENCIA"))
                            {
                                caixaDal.Inserir(new MovimentacaoCaixa
                                {
                                    Tipo = "SAIDA",
                                    Descricao = $"CONTRAPARTIDA {forma} - Lote Cliente {contas[0].IdCliente}",
                                    Valor = valorPagoEfetivo,
                                    FormaPagamento = "DINHEIRO",
                                    DataLancamento = dataPagamento,
                                    Observacao = $"Contrapartida de recebimento eletrônico ({forma})",
                                    IdBaixa = idBaixa
                                }, trans);
                            }
                        }

                        // 7. Se títulos foram quitados, verificar se a venda pode ser quitada
                        foreach (var conta in contas)
                        {
                            if (conta.IdVenda > 0)
                            {
                                string sqlCheck = "SELECT COUNT(*) FROM CONTAS_RECEBER WHERE ID_VENDA = @idVenda AND STATUS <> 'PAGO'";
                                using (var cmdCheck = new FbCommand(sqlCheck, conn, trans))
                                {
                                    cmdCheck.Parameters.AddWithValue("@idVenda", conta.IdVenda);
                                    int pendentes = Convert.ToInt32(cmdCheck.ExecuteScalar());
                                    if (pendentes == 0)
                                    {
                                        new VendaDAL().QuitarVenda(conta.IdVenda.Value, trans);
                                    }
                                }
                            }
                        }

                        trans.Commit();
                    }
                    catch (Exception ex)
                    {
                        trans.Rollback();
                        throw new Exception("Erro ao realizar baixa em lote: " + ex.Message);
                    }
                }
            }
        }

        public void RealizarBaixa(List<ContaReceber> contas, decimal valorPagoDinheiro, decimal valorCreditoUsar, string formaPagto, string obs)
        {
            using (var conn = Database.GetConnection())
            {
                conn.Open();
                using (var trans = conn.BeginTransaction())
                {
                    try
                    {
                        // 1. Gerar Cabeçalho da Baixa
                        int idBaixa = ObterProximoIDBaixa(conn, trans);
                        string sqlBaixa = @"INSERT INTO BAIXA_CONTAS (ID, ID_CLIENTE, DATA_BAIXA, VALOR_PAGO, TIPO_BAIXA, FORMA_PAGAMENTO, OBSERVACAO)
                                          VALUES (@id, @cli, @data, @valor, @tipo, @forma, @obs)";
                        
                        using (var cmdBaixa = new FbCommand(sqlBaixa, conn, trans))
                        {
                            cmdBaixa.Parameters.AddWithValue("@id", idBaixa);
                            cmdBaixa.Parameters.AddWithValue("@cli", contas[0].IdCliente);
                            cmdBaixa.Parameters.AddWithValue("@data", DateTime.Now);
                            cmdBaixa.Parameters.AddWithValue("@valor", valorPagoDinheiro);
                            cmdBaixa.Parameters.AddWithValue("@tipo", "TOTAL");
                            cmdBaixa.Parameters.AddWithValue("@forma", formaPagto);
                            cmdBaixa.Parameters.AddWithValue("@obs", obs);
                            cmdBaixa.ExecuteNonQuery();
                        }

                        decimal valorTotalDisponivel = valorPagoDinheiro + valorCreditoUsar;
                        decimal restante = valorTotalDisponivel;

                        // 2. Processar Créditos (Consumo)
                        if (valorCreditoUsar > 0)
                        {
                            var credDal = new CreditosClienteDAL();
                            credDal.ConsumirSaldoComHistorico(contas[0].IdCliente, valorCreditoUsar, idBaixa, trans);
                        }

                        // 3. Atualizar Títulos
                        foreach (var conta in contas)
                        {
                            if (restante <= 0) break;

                            decimal saldoDevedor = conta.ValorOriginal - conta.ValorPago;
                            decimal baixar = Math.Min(restante, saldoDevedor);

                            // Gravar Item da Baixa
                            int idItem = ObterProximoIDBaixaItem(conn, trans);
                            string sqlItem = @"INSERT INTO BAIXA_CONTAS_ITENS (ID, ID_BAIXA, ID_CONTA_RECEBER, VALOR_CONTA, VALOR_PAGO, SALDO_APOS_BAIXA)
                                             VALUES (@id, @idbaixa, @idconta, @vlrconta, @vlrpago, @saldo)";
                            
                            using (var cmdItem = new FbCommand(sqlItem, conn, trans))
                            {
                                cmdItem.Parameters.AddWithValue("@id", idItem);
                                cmdItem.Parameters.AddWithValue("@idbaixa", idBaixa);
                                cmdItem.Parameters.AddWithValue("@idconta", conta.Id);
                                cmdItem.Parameters.AddWithValue("@vlrconta", conta.ValorOriginal);
                                cmdItem.Parameters.AddWithValue("@vlrpago", baixar);
                                cmdItem.Parameters.AddWithValue("@saldo", conta.ValorOriginal - (conta.ValorPago + baixar));
                                cmdItem.ExecuteNonQuery();
                            }

                            string novoStatus = (conta.ValorPago + baixar >= conta.ValorOriginal - 0.01m) ? "PAGO" : "PARCIAL";

                            string sql = @"UPDATE CONTAS_RECEBER 
                                         SET VALOR_PAGO = VALOR_PAGO + @valor,
                                             STATUS = @status,
                                             DATA_PAGAMENTO = @data,
                                             FORMA_PAGAMENTO = @forma,
                                             ID_BAIXA = @idBaixa
                                         WHERE ID = @id";

                            using (var cmd = new FbCommand(sql, conn, trans))
                            {
                                cmd.Parameters.AddWithValue("@valor", baixar);
                                cmd.Parameters.AddWithValue("@status", novoStatus);
                                cmd.Parameters.AddWithValue("@data", DateTime.Now);
                                cmd.Parameters.AddWithValue("@forma", formaPagto);
                                cmd.Parameters.AddWithValue("@idBaixa", idBaixa);
                                cmd.Parameters.AddWithValue("@id", conta.Id);
                                cmd.ExecuteNonQuery();

                                AuditoriaDAL.Registrar("BAIXA", "CONTAS_RECEBER", conta.Id.ToString(), $"Baixa de título realizada. Valor baixado: {baixar:C2}, Novo Status: {novoStatus}", trans);
                            }

                            restante -= baixar;
                        }

                        // 4. Gerar Crédito de Sobra
                        if (restante > 0.01m)
                        {
                            var credDal = new CreditosClienteDAL();
                            credDal.Inserir(new CreditoCliente
                            {
                                IdCliente = contas[0].IdCliente,
                                DataCredito = DateTime.Now,
                                Valor = restante,
                                SaldoDisponivel = restante,
                                Origem = "BAIXA_CONTAS",
                                FormaPagamento = formaPagto,
                                Observacao = $"[BAIXA ID {idBaixa}] Sobra de pagamento: " + obs
                            }, trans);
                        }

                        // 5. Lançar no Caixa (Apenas o dinheiro efetivo)
                        if (valorPagoDinheiro > 0)
                        {
                            var caixaDal = new CaixaDAL();
                            caixaDal.Inserir(new MovimentacaoCaixa
                            {
                                Tipo = "ENTRADA",
                                Descricao = $"Recebimento Cliente {contas[0].IdCliente}",
                                Valor = valorPagoDinheiro,
                                FormaPagamento = formaPagto,
                                DataLancamento = DateTime.Now,
                                Observacao = obs,
                                IdBaixa = idBaixa
                            }, trans);

                            // Contrapartida para formas eletrônicas
                            string forma = formaPagto.ToUpper();
                            if (forma.Contains("PIX") || forma.Contains("CARTÃO") || forma.Contains("TRANSFERÊNCIA") || forma.Contains("CARTAO") || forma.Contains("TRANSFERENCIA"))
                            {
                                caixaDal.Inserir(new MovimentacaoCaixa
                                {
                                    Tipo = "SAIDA",
                                    Descricao = $"CONTRAPARTIDA {forma} - Cliente {contas[0].IdCliente}",
                                    Valor = valorPagoDinheiro,
                                    FormaPagamento = "DINHEIRO",
                                    DataLancamento = DateTime.Now,
                                    Observacao = $"Contrapartida de recebimento eletrônico ({forma})",
                                    IdBaixa = idBaixa
                                }, trans);
                            }
                        }

                        // 6. Se títulos foram quitados, verificar se a venda pode ser quitada
                        foreach (var conta in contas)
                        {
                            AuditoriaDAL.Registrar("BAIXA", "CONTAS_RECEBER", conta.Id.ToString(), $"Baixa de título realizada. Valor: {conta.ValorOriginal:C2}, Forma: {formaPagto}", trans);

                            if (conta.IdVenda > 0)
                            {
                                string sqlCheck = "SELECT COUNT(*) FROM CONTAS_RECEBER WHERE ID_VENDA = @idVenda AND STATUS <> 'PAGO'";
                                using (var cmdCheck = new FbCommand(sqlCheck, conn, trans))
                                {
                                    cmdCheck.Parameters.AddWithValue("@idVenda", conta.IdVenda);
                                    int pendentes = Convert.ToInt32(cmdCheck.ExecuteScalar());
                                    if (pendentes == 0)
                                    {
                                        new VendaDAL().QuitarVenda(conta.IdVenda.Value, trans);
                                    }
                                }
                            }
                        }

                        trans.Commit();
                    }
                    catch (Exception ex)
                    {
                        trans.Rollback();
                        throw new Exception("Erro na baixa simplificada: " + ex.Message);
                    }
                }
            }
        }

        public List<BaixaConta> ListarBaixas(int? clienteId, DateTime? inicio, DateTime? fim)
        {
            var lista = new List<BaixaConta>();
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql = @"SELECT b.ID, b.ID_CLIENTE, c.NOME, b.DATA_BAIXA, b.VALOR_PAGO, 
                                 b.TIPO_BAIXA, b.FORMA_PAGAMENTO, b.DESCONTO, b.JUROS, b.OBSERVACAO
                                 FROM BAIXA_CONTAS b
                                 LEFT JOIN CLIENTES c ON c.ID_CLIENTE = b.ID_CLIENTE
                                 WHERE 1=1 ";

                    if (clienteId.HasValue && clienteId > 0) sql += " AND b.ID_CLIENTE = @clienteId ";
                    if (inicio.HasValue) sql += " AND b.DATA_BAIXA >= @inicio ";
                    if (fim.HasValue) sql += " AND b.DATA_BAIXA <= @fim ";

                    sql += " ORDER BY b.DATA_BAIXA DESC, b.ID DESC";

                    using (var cmd = new FbCommand(sql, conn))
                    {
                        if (clienteId.HasValue && clienteId > 0) cmd.Parameters.AddWithValue("@clienteId", clienteId.Value);
                        if (inicio.HasValue) cmd.Parameters.AddWithValue("@inicio", inicio.Value.Date);
                        if (fim.HasValue) cmd.Parameters.AddWithValue("@fim", fim.Value.Date.AddDays(1).AddSeconds(-1));

                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                lista.Add(new BaixaConta
                                {
                                    Id = reader.GetInt32(0),
                                    IdCliente = reader.GetInt32(1),
                                    NomeCliente = reader.IsDBNull(2) ? "N/A" : reader.GetString(2),
                                    DataBaixa = reader.GetDateTime(3),
                                    ValorPago = reader.GetDecimal(4),
                                    TipoBaixa = reader.IsDBNull(5) ? "" : reader.GetString(5),
                                    FormaPagamento = reader.IsDBNull(6) ? "" : reader.GetString(6),
                                    Desconto = reader.IsDBNull(7) ? 0 : reader.GetDecimal(7),
                                    Juros = reader.IsDBNull(8) ? 0 : reader.GetDecimal(8),
                                    Observacao = reader.IsDBNull(9) ? "" : reader.GetString(9)
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception("Erro ao listar histórico de baixas: " + ex.Message);
            }
            return lista;
        }

        public List<BaixaContaItem> ListarItensBaixa(int idBaixa)
        {
            var lista = new List<BaixaContaItem>();
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql = @"SELECT i.ID, i.ID_BAIXA, i.ID_CONTA_RECEBER, i.VALOR_CONTA, i.VALOR_PAGO, 
                                 i.SALDO_APOS_BAIXA, i.DESCONTO_ITEM, i.JUROS_ITEM, cr.DATA_VENCIMENTO
                                 FROM BAIXA_CONTAS_ITENS i
                                 INNER JOIN CONTAS_RECEBER cr ON cr.ID = i.ID_CONTA_RECEBER
                                 WHERE i.ID_BAIXA = @idBaixa";

                    using (var cmd = new FbCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@idBaixa", idBaixa);
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                lista.Add(new BaixaContaItem
                                {
                                    Id = reader.GetInt32(0),
                                    IdBaixa = reader.GetInt32(1),
                                    IdContaReceber = reader.GetInt32(2),
                                    ValorConta = reader.GetDecimal(3),
                                    ValorPago = reader.GetDecimal(4),
                                    SaldoAposBaixa = reader.GetDecimal(5),
                                    DescontoItem = reader.IsDBNull(6) ? 0 : reader.GetDecimal(6),
                                    JurosItem = reader.IsDBNull(7) ? 0 : reader.GetDecimal(7),
                                    DataVencimento = reader.GetDateTime(8)
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception("Erro ao listar itens da baixa: " + ex.Message);
            }
            return lista;
        }

        public void EstornarBaixaCompleta(int idBaixa)
        {
            using (var conn = Database.GetConnection())
            {
                conn.Open();
                using (var trans = conn.BeginTransaction())
                {
                    try
                    {
                        // 1. Obter dados da baixa
                        decimal valorPagoTotal = 0;
                        int idCliente = 0;
                        string formaPagamento = "";
                        string sqlBuscaBaixa = "SELECT VALOR_PAGO, ID_CLIENTE, FORMA_PAGAMENTO FROM BAIXA_CONTAS WHERE ID = @id";
                        using (var cmd = new FbCommand(sqlBuscaBaixa, conn, trans))
                        {
                            cmd.Parameters.AddWithValue("@id", idBaixa);
                            using (var reader = cmd.ExecuteReader())
                            {
                                if (reader.Read())
                                {
                                    valorPagoTotal = reader.GetDecimal(0);
                                    idCliente = reader.GetInt32(1);
                                    formaPagamento = reader.IsDBNull(2) ? "" : reader.GetString(2);
                                }
                                else
                                {
                                    throw new Exception($"Baixa ID {idBaixa} não encontrada no histórico!");
                                }
                            }
                        }

                        // 2. Reverter Utilização de Créditos
                        string sqlUtil = "SELECT ID_CREDITO, VALOR_UTILIZADO FROM UTILIZACAO_CREDITOS WHERE ID_BAIXA = @id";
                        var utilizacoes = new List<(int idCredito, decimal valor)>();
                        using (var cmd = new FbCommand(sqlUtil, conn, trans))
                        {
                            cmd.Parameters.AddWithValue("@id", idBaixa);
                            using (var reader = cmd.ExecuteReader())
                            {
                                while (reader.Read())
                                {
                                    utilizacoes.Add((reader.GetInt32(0), reader.GetDecimal(1)));
                                }
                            }
                        }

                        foreach (var util in utilizacoes)
                        {
                            string sqlDevolve = "UPDATE CREDITOS_CLIENTE SET SALDO_DISPONIVEL = SALDO_DISPONIVEL + @valor WHERE ID = @id";
                            using (var cmd = new FbCommand(sqlDevolve, conn, trans))
                            {
                                cmd.Parameters.AddWithValue("@valor", util.valor);
                                cmd.Parameters.AddWithValue("@id", util.idCredito);
                                cmd.ExecuteNonQuery();
                            }
                        }
                        
                        string sqlDelUtil = "DELETE FROM UTILIZACAO_CREDITOS WHERE ID_BAIXA = @id";
                        using (var cmd = new FbCommand(sqlDelUtil, conn, trans))
                        {
                            cmd.Parameters.AddWithValue("@id", idBaixa);
                            cmd.ExecuteNonQuery();
                        }

                        // 3. Remover Créditos Gerados pela Baixa (Sobra/Recebimento Antecipado)
                        string sqlDelCredGerado = @"DELETE FROM CREDITOS_CLIENTE 
                                                  WHERE ORIGEM = 'BAIXA_CONTAS' 
                                                  AND ID_CLIENTE = @cli 
                                                  AND OBSERVACAO LIKE @obs 
                                                  AND ABS(SALDO_DISPONIVEL - VALOR) < 0.01";
                        using (var cmd = new FbCommand(sqlDelCredGerado, conn, trans))
                        {
                            cmd.Parameters.AddWithValue("@cli", idCliente);
                            cmd.Parameters.AddWithValue("@obs", $"%[BAIXA ID {idBaixa}]%");
                            cmd.ExecuteNonQuery();
                        }

                        // 4. Reverter Títulos (CONTAS_RECEBER)
                        string sqlItens = "SELECT ID_CONTA_RECEBER, VALOR_PAGO, DESCONTO_ITEM, JUROS_ITEM FROM BAIXA_CONTAS_ITENS WHERE ID_BAIXA = @id";
                        var itens = new List<(int idConta, decimal valorPago, decimal desconto, decimal juros)>();
                        using (var cmd = new FbCommand(sqlItens, conn, trans))
                        {
                            cmd.Parameters.AddWithValue("@id", idBaixa);
                            using (var reader = cmd.ExecuteReader())
                            {
                                while (reader.Read())
                                {
                                    itens.Add((reader.GetInt32(0), reader.GetDecimal(1), 
                                               reader.IsDBNull(2) ? 0 : reader.GetDecimal(2), 
                                               reader.IsDBNull(3) ? 0 : reader.GetDecimal(3)));
                                }
                            }
                        }

                        foreach (var item in itens)
                        {
                            string sqlRevConta = @"UPDATE CONTAS_RECEBER 
                                                 SET VALOR_PAGO = VALOR_PAGO - @valor,
                                                     DESCONTO = COALESCE(DESCONTO, 0) - @desc,
                                                     JUROS = COALESCE(JUROS, 0) - @juros,
                                                     STATUS = CASE WHEN (VALOR_PAGO - @valor) <= 0 THEN 'PENDENTE' ELSE 'PARCIAL' END,
                                                     DATA_PAGAMENTO = CASE WHEN (VALOR_PAGO - @valor) <= 0 THEN NULL ELSE DATA_PAGAMENTO END,
                                                     ID_BAIXA = CASE WHEN (VALOR_PAGO - @valor) <= 0 THEN NULL ELSE ID_BAIXA END
                                                 WHERE ID = @id";
                            using (var cmd = new FbCommand(sqlRevConta, conn, trans))
                            {
                                cmd.Parameters.AddWithValue("@valor", item.valorPago);
                                cmd.Parameters.AddWithValue("@desc", item.desconto);
                                cmd.Parameters.AddWithValue("@juros", item.juros);
                                cmd.Parameters.AddWithValue("@id", item.idConta);
                                cmd.ExecuteNonQuery();
                            }
                        }

                        // 5. Remover Títulos de "Débito Restante" gerados nesta baixa
                        string sqlDelResto = "DELETE FROM CONTAS_RECEBER WHERE ID_BAIXA = @id AND VALOR_PAGO = 0 AND STATUS = 'PENDENTE'";
                        using (var cmd = new FbCommand(sqlDelResto, conn, trans))
                        {
                            cmd.Parameters.AddWithValue("@id", idBaixa);
                            cmd.ExecuteNonQuery();
                        }

                        // 6. Remover Lançamentos do Caixa
                        string sqlDelCaixa = "DELETE FROM CAIXA WHERE ID_BAIXA = @id";
                        using (var cmd = new FbCommand(sqlDelCaixa, conn, trans))
                        {
                            cmd.Parameters.AddWithValue("@id", idBaixa);
                            cmd.ExecuteNonQuery();
                        }

                        // 7. Remover Cabeçalho e Itens (Cascade deleta itens se configurado, mas vamos garantir)
                        string sqlDelItens = "DELETE FROM BAIXA_CONTAS_ITENS WHERE ID_BAIXA = @id";
                        using (var cmd = new FbCommand(sqlDelItens, conn, trans))
                        {
                            cmd.Parameters.AddWithValue("@id", idBaixa);
                            cmd.ExecuteNonQuery();
                        }

                        string sqlDelBaixa = "DELETE FROM BAIXA_CONTAS WHERE ID = @id";
                        using (var cmd = new FbCommand(sqlDelBaixa, conn, trans))
                        {
                            cmd.Parameters.AddWithValue("@id", idBaixa);
                            cmd.ExecuteNonQuery();
                        }

                        trans.Commit();
                    }
                    catch (Exception ex)
                    {
                        trans.Rollback();
                        throw new Exception("Erro ao estornar baixa completa: " + ex.Message);
                    }
                }
            }
        }

        public void EstornarTitulo(int idConta)
        {
            using (var conn = Database.GetConnection())
            {
                conn.Open();
                using (var trans = conn.BeginTransaction())
                {
                    try
                    {
                        // 1. Obter valor para estornar do caixa
                        decimal valorEstorno = 0;
                        string sqlBusca = "SELECT VALOR_PAGO FROM CONTAS_RECEBER WHERE ID = @id";
                        using (var cmd = new FbCommand(sqlBusca, conn, trans))
                        {
                            cmd.Parameters.AddWithValue("@id", idConta);
                            valorEstorno = Convert.ToDecimal(cmd.ExecuteScalar());
                        }

                        // 2. Resetar o título
                        string sqlUpdate = "UPDATE CONTAS_RECEBER SET VALOR_PAGO = 0, STATUS = 'PENDENTE', DATA_PAGAMENTO = NULL WHERE ID = @id";
                        using (var cmd = new FbCommand(sqlUpdate, conn, trans))
                        {
                            cmd.Parameters.AddWithValue("@id", idConta);
                            cmd.ExecuteNonQuery();
                        }

                        // 3. Lançar saída no caixa para compensar
                        var caixaDal = new CaixaDAL();
                        caixaDal.Inserir(new MovimentacaoCaixa
                        {
                            Tipo = "SAIDA",
                            Descricao = $"Estorno Título ID {idConta}",
                            Valor = valorEstorno,
                            DataLancamento = DateTime.Now,
                            FormaPagamento = "ESTORNO"
                        }, trans);

                        trans.Commit();
                    }
                    catch (Exception ex)
                    {
                        trans.Rollback();
                        throw new Exception("Erro ao estornar título: " + ex.Message);
                    }
                }
            }
        }
    }
}
