using NextLevelAgentClient.Core.Services;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace NextLevelAgentClient.Core
{
    /// <summary>
    /// Descobre qual jogo do catálogo está em primeiro plano (dono da janela em foco), para o
    /// heartbeat informar ao backend o que está sendo jogado na estação.
    /// </summary>
    public sealed class GameDetector
    {
        // Nome de processo normalizado -> id do jogo. Substituído por inteiro a cada atualização
        // do catálogo (troca de referência atômica), então leituras concorrentes são seguras.
        private volatile IReadOnlyDictionary<string, string> _gameIdByExecutable = new Dictionary<string, string>();

        private readonly int _ownProcessId = Environment.ProcessId;

        /// <summary>
        /// Substitui o catálogo de jogos usado na detecção.
        /// </summary>
        public void UpdateCatalog(IReadOnlyList<GameCatalogEntry> catalog)
        {
            var map = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (GameCatalogEntry game in catalog)
            {
                if (game.Executables == null) continue;
                foreach (string executable in game.Executables)
                {
                    string normalized = NormalizeExecutable(executable);
                    if (normalized.Length > 0)
                        map.TryAdd(normalized, game.Id);
                }
            }

            _gameIdByExecutable = map;
        }

        /// <summary>
        /// Retorna o id do jogo do catálogo dono da janela em primeiro plano, ou null se a janela
        /// em foco não for de nenhum jogo conhecido (ou não for possível descobrir o processo).
        /// </summary>
        public string? GetForegroundGameId()
        {
            IReadOnlyDictionary<string, string> map = _gameIdByExecutable;
            if (map.Count == 0) return null;

            try
            {
                nint hwnd = GetForegroundWindow();
                if (hwnd == nint.Zero) return null;

                GetWindowThreadProcessId(hwnd, out uint pid);
                if (pid == 0 || pid == _ownProcessId) return null;

                using Process process = Process.GetProcessById((int)pid);
                string processName = NormalizeExecutable(process.ProcessName);

                return map.TryGetValue(processName, out string? gameId) ? gameId : null;
            }
            catch (Exception ex)
            {
                // Processo pode ter encerrado entre as chamadas, ou o acesso pode ser negado.
                Debug.WriteLine($"Falha ao detectar jogo em primeiro plano: {ex.Message}");
                return null;
            }
        }

        // Minúsculas e sem ".exe" no final, para comparar com Process.ProcessName (que vem sem extensão).
        private static string NormalizeExecutable(string? executable)
        {
            if (string.IsNullOrWhiteSpace(executable)) return string.Empty;

            string normalized = executable.Trim().ToLowerInvariant();
            if (normalized.EndsWith(".exe", StringComparison.Ordinal))
                normalized = normalized[..^4];

            return normalized;
        }

        [DllImport("user32.dll")]
        private static extern nint GetForegroundWindow();

        [DllImport("user32.dll", SetLastError = true)]
        private static extern uint GetWindowThreadProcessId(nint hWnd, out uint lpdwProcessId);
    }
}
