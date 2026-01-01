using FirebirdSql.Data.FirebirdClient;
using System;
using System.Collections.Generic;
using MessageBox = System.Windows.MessageBox;

namespace SistemaVendas
{
    public class FornecedorDAL
    {
        public List<Fornecedor> Listar()
        {
            return Buscar("");
        }

        public List<Fornecedor> ListarTodos()
        {
            return Buscar("");
        }

        public List<Fornecedor> Buscar(string termo)
        {
            var lista = new List<Fornecedor>();
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql = @"SELECT 
                        ID, RAZAO_SOCIAL, NOME_FANTASIA, CNPJ, IE,
                        ENDERECO, NUMERO, COMPLEMENTO, BAIRRO, CIDADE, UF, CEP,
                        TELEFONE, EMAIL, ATIVO, DATA_CADASTRO, 
                        USUARIO_CADASTRO_ID, USUARIO_ATUALIZACAO_ID, DATA_ATUALIZACAO 
                        FROM FORNECEDORES ";
                    
                    if (!string.IsNullOrEmpty(termo))
                    {
                        sql += "WHERE RAZAO_SOCIAL LIKE @termo OR NOME_FANTASIA LIKE @termo OR CNPJ LIKE @termo ";
                    }
                    
                    sql += "ORDER BY RAZAO_SOCIAL";
                    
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
                                lista.Add(new Fornecedor
                                {
                                    Id = reader.GetInt32(0),
                                    RazaoSocial = reader.IsDBNull(1) ? "" : reader.GetString(1),
                                    NomeFantasia = reader.IsDBNull(2) ? "" : reader.GetString(2),
                                    CNPJ = reader.IsDBNull(3) ? "" : reader.GetString(3),
                                    IE = reader.IsDBNull(4) ? "" : reader.GetString(4),
                                    Endereco = reader.IsDBNull(5) ? "" : reader.GetString(5),
                                    Numero = reader.IsDBNull(6) ? "" : reader.GetString(6),
                                    Complemento = reader.IsDBNull(7) ? "" : reader.GetString(7),
                                    Bairro = reader.IsDBNull(8) ? "" : reader.GetString(8),
                                    Cidade = reader.IsDBNull(9) ? "" : reader.GetString(9),
                                    UF = reader.IsDBNull(10) ? "" : reader.GetString(10),
                                    CEP = reader.IsDBNull(11) ? "" : reader.GetString(11),
                                    Telefone = reader.IsDBNull(12) ? "" : reader.GetString(12),
                                    Email = reader.IsDBNull(13) ? "" : reader.GetString(13),
                                    Ativo = reader.IsDBNull(14) || Convert.ToInt32(reader.GetValue(14)) == 1,
                                    DataCadastro = reader.IsDBNull(15) ? (DateTime?)null : reader.GetDateTime(15),
                                    UsuarioCadastroId = reader.IsDBNull(16) ? (int?)null : reader.GetInt32(16),
                                    UsuarioAtualizacaoId = reader.IsDBNull(17) ? (int?)null : reader.GetInt32(17),
                                    DataAtualizacao = reader.IsDBNull(18) ? (DateTime?)null : reader.GetDateTime(18)
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao buscar fornecedores: " + ex.Message);
            }
            return lista;
        }

        public Fornecedor? BuscarPorCNPJ(string cnpj)
        {
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql = @"SELECT 
                        ID, RAZAO_SOCIAL, NOME_FANTASIA, CNPJ, IE,
                        ENDERECO, NUMERO, COMPLEMENTO, BAIRRO, CIDADE, UF, CEP,
                        TELEFONE, EMAIL, ATIVO, DATA_CADASTRO, 
                        USUARIO_CADASTRO_ID, USUARIO_ATUALIZACAO_ID, DATA_ATUALIZACAO 
                        FROM FORNECEDORES WHERE CNPJ = @cnpj";

                    using (var cmd = new FbCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@cnpj", cnpj);
                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                return new Fornecedor
                                {
                                    Id = reader.GetInt32(0),
                                    RazaoSocial = reader.IsDBNull(1) ? "" : reader.GetString(1),
                                    NomeFantasia = reader.IsDBNull(2) ? "" : reader.GetString(2),
                                    CNPJ = reader.IsDBNull(3) ? "" : reader.GetString(3),
                                    IE = reader.IsDBNull(4) ? "" : reader.GetString(4),
                                    Endereco = reader.IsDBNull(5) ? "" : reader.GetString(5),
                                    Numero = reader.IsDBNull(6) ? "" : reader.GetString(6),
                                    Complemento = reader.IsDBNull(7) ? "" : reader.GetString(7),
                                    Bairro = reader.IsDBNull(8) ? "" : reader.GetString(8),
                                    Cidade = reader.IsDBNull(9) ? "" : reader.GetString(9),
                                    UF = reader.IsDBNull(10) ? "" : reader.GetString(10),
                                    CEP = reader.IsDBNull(11) ? "" : reader.GetString(11),
                                    Telefone = reader.IsDBNull(12) ? "" : reader.GetString(12),
                                    Email = reader.IsDBNull(13) ? "" : reader.GetString(13),
                                    Ativo = reader.IsDBNull(14) || Convert.ToInt32(reader.GetValue(14)) == 1,
                                    DataCadastro = reader.IsDBNull(15) ? (DateTime?)null : reader.GetDateTime(15),
                                    UsuarioCadastroId = reader.IsDBNull(16) ? (int?)null : reader.GetInt32(16),
                                    UsuarioAtualizacaoId = reader.IsDBNull(17) ? (int?)null : reader.GetInt32(17),
                                    DataAtualizacao = reader.IsDBNull(18) ? (DateTime?)null : reader.GetDateTime(18)
                                };
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao buscar fornecedor por CNPJ: " + ex.Message);
            }
            return null;
        }

        public Fornecedor? ObterPorId(int id)
        {
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql = @"SELECT 
                        ID, RAZAO_SOCIAL, NOME_FANTASIA, CNPJ, IE,
                        ENDERECO, NUMERO, COMPLEMENTO, BAIRRO, CIDADE, UF, CEP,
                        TELEFONE, EMAIL, ATIVO, DATA_CADASTRO, 
                        USUARIO_CADASTRO_ID, USUARIO_ATUALIZACAO_ID, DATA_ATUALIZACAO 
                        FROM FORNECEDORES WHERE ID = @id";

                    using (var cmd = new FbCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                return new Fornecedor
                                {
                                    Id = reader.GetInt32(0),
                                    RazaoSocial = reader.IsDBNull(1) ? "" : reader.GetString(1),
                                    NomeFantasia = reader.IsDBNull(2) ? "" : reader.GetString(2),
                                    CNPJ = reader.IsDBNull(3) ? "" : reader.GetString(3),
                                    IE = reader.IsDBNull(4) ? "" : reader.GetString(4),
                                    Endereco = reader.IsDBNull(5) ? "" : reader.GetString(5),
                                    Numero = reader.IsDBNull(6) ? "" : reader.GetString(6),
                                    Complemento = reader.IsDBNull(7) ? "" : reader.GetString(7),
                                    Bairro = reader.IsDBNull(8) ? "" : reader.GetString(8),
                                    Cidade = reader.IsDBNull(9) ? "" : reader.GetString(9),
                                    UF = reader.IsDBNull(10) ? "" : reader.GetString(10),
                                    CEP = reader.IsDBNull(11) ? "" : reader.GetString(11),
                                    Telefone = reader.IsDBNull(12) ? "" : reader.GetString(12),
                                    Email = reader.IsDBNull(13) ? "" : reader.GetString(13),
                                    Ativo = reader.IsDBNull(14) || Convert.ToInt32(reader.GetValue(14)) == 1,
                                    DataCadastro = reader.IsDBNull(15) ? (DateTime?)null : reader.GetDateTime(15),
                                    UsuarioCadastroId = reader.IsDBNull(16) ? (int?)null : reader.GetInt32(16),
                                    UsuarioAtualizacaoId = reader.IsDBNull(17) ? (int?)null : reader.GetInt32(17),
                                    DataAtualizacao = reader.IsDBNull(18) ? (DateTime?)null : reader.GetDateTime(18)
                                };
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao obter fornecedor: " + ex.Message);
            }
            return null;
        }

        public bool Salvar(Fornecedor f)
        {
            try
            {
                using (var conn = Database.GetConnection())
                {
                    conn.Open();
                    string sql;
                    if (f.Id > 0)
                    {
                        sql = @"UPDATE FORNECEDORES SET 
                                RAZAO_SOCIAL=@razao, NOME_FANTASIA=@fantasia, CNPJ=@cnpj, IE=@ie,
                                ENDERECO=@end, NUMERO=@num, COMPLEMENTO=@comp, BAIRRO=@bairro,
                                CIDADE=@cidade, UF=@uf, CEP=@cep, TELEFONE=@tel, EMAIL=@email, 
                                ATIVO=@ativo, USUARIO_ATUALIZACAO_ID=@u_alt, DATA_ATUALIZACAO=CURRENT_TIMESTAMP
                                WHERE ID=@id";
                    }
                    else
                    {
                        sql = @"INSERT INTO FORNECEDORES (
                                RAZAO_SOCIAL, NOME_FANTASIA, CNPJ, IE,
                                ENDERECO, NUMERO, COMPLEMENTO, BAIRRO,
                                CIDADE, UF, CEP, TELEFONE, EMAIL, ATIVO,
                                DATA_CADASTRO, USUARIO_CADASTRO_ID, DATA_ATUALIZACAO
                                ) VALUES (@razao, @fantasia, @cnpj, @ie,
                                @end, @num, @comp, @bairro,
                                @cidade, @uf, @cep, @tel, @email, @ativo,
                                CURRENT_TIMESTAMP, @u_cad, CURRENT_TIMESTAMP)
                                RETURNING ID";
                    }

                    using (var cmd = new FbCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@razao", f.RazaoSocial ?? "");
                        cmd.Parameters.AddWithValue("@fantasia", f.NomeFantasia ?? "");
                        cmd.Parameters.AddWithValue("@cnpj", f.CNPJ ?? "");
                        cmd.Parameters.AddWithValue("@ie", f.IE ?? "");
                        cmd.Parameters.AddWithValue("@end", f.Endereco ?? "");
                        cmd.Parameters.AddWithValue("@num", f.Numero ?? "");
                        cmd.Parameters.AddWithValue("@comp", f.Complemento ?? "");
                        cmd.Parameters.AddWithValue("@bairro", f.Bairro ?? "");
                        cmd.Parameters.AddWithValue("@cidade", f.Cidade ?? "");
                        cmd.Parameters.AddWithValue("@uf", f.UF ?? "");
                        cmd.Parameters.AddWithValue("@cep", f.CEP ?? "");
                        cmd.Parameters.AddWithValue("@tel", f.Telefone ?? "");
                        cmd.Parameters.AddWithValue("@email", f.Email ?? "");
                        cmd.Parameters.AddWithValue("@ativo", f.Ativo ? 1 : 0);
                        
                        if (f.Id > 0)
                        {
                            cmd.Parameters.AddWithValue("@u_alt", Sessao.UsuarioId);
                            cmd.Parameters.AddWithValue("@id", f.Id);
                            cmd.ExecuteNonQuery();
                        }
                        else
                        {
                            cmd.Parameters.AddWithValue("@u_cad", Sessao.UsuarioId);
                            f.Id = Convert.ToInt32(cmd.ExecuteScalar());
                        }
                    }
                    return true;
                }
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show("Erro ao salvar fornecedor: " + ex.Message);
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
                    string sql = "DELETE FROM FORNECEDORES WHERE ID = @id";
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
                MessageBox.Show("Erro ao excluir fornecedor: " + ex.Message);
                return false;
            }
        }
    }
}