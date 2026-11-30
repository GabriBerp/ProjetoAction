// Versao do protocolo de sala: host e cliente so entram se falarem a mesma.
// Ela viaja no anuncio (mural) e no pedido de conexao (aprovacao do host).
public static class NetworkVersion
{
    public const string Value = "1";

    public static bool Matches(string other) => !string.IsNullOrEmpty(other) && other == Value;
}
