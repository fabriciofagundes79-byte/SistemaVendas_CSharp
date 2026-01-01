namespace SistemaVendas
{
    public static class Sessao
    {
        public static int UsuarioId { get; set; } = 1; // Default para admin se não logado corretamente
        public static string UsuarioNome { get; set; } = "ADMIN";
        public static string UsuarioPerfil { get; set; } = "ADMINISTRADOR";
    }
}
