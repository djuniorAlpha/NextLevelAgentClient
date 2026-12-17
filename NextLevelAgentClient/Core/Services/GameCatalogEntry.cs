namespace NextLevelAgentClient.Core.Services
{
    /// <summary>
    /// Jogo do catálogo configurado pelo admin (GET games/catalog). Executables são os nomes de
    /// processo que identificam o jogo, com ou sem ".exe" e sem distinção de maiúsculas/minúsculas.
    /// </summary>
    public sealed record GameCatalogEntry(string Id, string Name, IReadOnlyList<string> Executables);
}
