using FirebirdSql.Data.FirebirdClient;
using System;
using System.Collections.Generic;

// Alias para evitar ambiguidade com System.Windows.Forms
using MessageBox = System.Windows.MessageBox;

namespace SistemaVendas
{
    public class FuncionarioDAL
    {
        public List<Funcionario> ListarTodos()
        {
            var lista = new List<Funcionario>();
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql = "SELECT ID_FUNCIONARIO, NOME, CPF, CARGO, ATIVO FROM FUNCIONARIOS ORDER BY NOME";
                    using (var cmd = new FbCommand(sql, conn))
                    {
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                lista.Add(new Funcionario
                                {
                                    Id = reader.GetInt32(0),
                                    Nome = reader.IsDBNull(1) ? "" : reader.GetString(1),
                                    CPF = reader.IsDBNull(2) ? "" : reader.GetString(2),
                                    Cargo = reader.IsDBNull(3) ? "" : reader.GetString(3),
                                    Ativo = reader.IsDBNull(4) || Convert.ToInt32(reader.GetValue(4)) == 1
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show("Erro ao listar funcionários: " + ex.Message);
            }
            return lista;
        }

        public Funcionario? ObterPorId(int id)
        {
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql = @"SELECT ID_FUNCIONARIO, NOME, CPF, RG, TELEFONE, EMAIL, 
                                          ENDERECO, CIDADE, ESTADO, CEP, CARGO, SALARIO, 
                                          DATA_ADMISSAO, DATA_DEMISSAO, DATA_CADASTRO, 
                                          OBSERVACOES, ATIVO 
                                   FROM FUNCIONARIOS WHERE ID_FUNCIONARIO = @id";
                    using (var cmd = new FbCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                return new Funcionario
                                {
                                    Id = reader.GetInt32(0),
                                    Nome = reader.IsDBNull(1) ? "" : reader.GetString(1),
                                    CPF = reader.IsDBNull(2) ? "" : reader.GetString(2),
                                    RG = reader.IsDBNull(3) ? "" : reader.GetString(3),
                                    Telefone = reader.IsDBNull(4) ? "" : reader.GetString(4),
                                    Email = reader.IsDBNull(5) ? "" : reader.GetString(5),
                                    Endereco = reader.IsDBNull(6) ? "" : reader.GetString(6),
                                    Cidade = reader.IsDBNull(7) ? "" : reader.GetString(7),
                                    Estado = reader.IsDBNull(8) ? "" : reader.GetString(8),
                                    CEP = reader.IsDBNull(9) ? "" : reader.GetString(9),
                                    Cargo = reader.IsDBNull(10) ? "" : reader.GetString(10),
                                    Salario = reader.IsDBNull(11) ? 0 : reader.GetDecimal(11),
                                    DataAdmissao = reader.IsDBNull(12) ? null : (DateTime?)reader.GetDateTime(12),
                                    DataDemissao = reader.IsDBNull(13) ? null : (DateTime?)reader.GetDateTime(13),
                                    DataCadastro = reader.IsDBNull(14) ? null : (DateTime?)reader.GetDateTime(14),
                                    Observacoes = reader.IsDBNull(15) ? "" : reader.GetString(15),
                                    Ativo = reader.IsDBNull(16) || Convert.ToInt32(reader.GetValue(16)) == 1
                                };
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao obter funcionário: " + ex.Message);
            }
            return null;
        }

        public bool Salvar(Funcionario f)
        {
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql;
                    if (f.Id > 0)
                    {
                        sql = @"UPDATE FUNCIONARIOS SET 
                                    NOME=@nome, CPF=@cpf, RG=@rg, TELEFONE=@telefone, EMAIL=@email,
                                    ENDERECO=@endereco, CIDADE=@cidade, ESTADO=@estado, CEP=@cep,
                                    CARGO=@cargo, SALARIO=@salario, DATA_ADMISSAO=@data_adm, 
                                    DATA_DEMISSAO=@data_dem, OBSERVACOES=@obs, ATIVO=@ativo
                                WHERE ID_FUNCIONARIO=@id";
                    }
                    else
                    {
                        sql = @"INSERT INTO FUNCIONARIOS (
                                    NOME, CPF, RG, TELEFONE, EMAIL, ENDERECO, CIDADE, ESTADO, CEP,
                                    CARGO, SALARIO, DATA_ADMISSAO, DATA_CADASTRO, OBSERVACOES, ATIVO
                                ) VALUES (
                                    @nome, @cpf, @rg, @telefone, @email, @endereco, @cidade, @estado, @cep,
                                    @cargo, @salario, @data_adm, @data_cad, @obs, @ativo
                                ) RETURNING ID_FUNCIONARIO";
                    }

                    using (var cmd = new FbCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@nome", f.Nome ?? "");
                        cmd.Parameters.AddWithValue("@cpf", f.CPF ?? "");
                        cmd.Parameters.AddWithValue("@rg", f.RG ?? "");
                        cmd.Parameters.AddWithValue("@telefone", f.Telefone ?? "");
                        cmd.Parameters.AddWithValue("@email", f.Email ?? "");
                        cmd.Parameters.AddWithValue("@endereco", f.Endereco ?? "");
                        cmd.Parameters.AddWithValue("@cidade", f.Cidade ?? "");
                        cmd.Parameters.AddWithValue("@estado", f.Estado ?? "");
                        cmd.Parameters.AddWithValue("@cep", f.CEP ?? "");
                        cmd.Parameters.AddWithValue("@cargo", f.Cargo ?? "");
                        cmd.Parameters.AddWithValue("@salario", f.Salario);
                        cmd.Parameters.AddWithValue("@data_adm", (object?)f.DataAdmissao ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@obs", f.Observacoes ?? "");
                        cmd.Parameters.AddWithValue("@ativo", f.Ativo ? 1 : 0);

                        if (f.Id > 0)
                        {
                            cmd.Parameters.AddWithValue("@data_dem", (object?)f.DataDemissao ?? DBNull.Value);
                            cmd.Parameters.AddWithValue("@id", f.Id);
                            cmd.ExecuteNonQuery();
                        }
                        else
                        {
                            cmd.Parameters.AddWithValue("@data_cad", DateTime.Now);
                            f.Id = Convert.ToInt32(cmd.ExecuteScalar());
                        }
                    }
                    return true;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao salvar funcionário: " + ex.Message);
                return false;
            }
        }

        public bool Excluir(int id)
        {
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql = "DELETE FROM FUNCIONARIOS WHERE ID_FUNCIONARIO = @id";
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
                MessageBox.Show("Erro ao excluir funcionário: " + ex.Message);
                return false;
            }
        }
    }
}
