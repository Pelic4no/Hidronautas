using System.Collections.Generic;

/// <summary>
/// PlayerData: Armazena o progresso e status de um jogador.
/// Usado pelo GameManager e ReportUI para gerar relatórios.
/// </summary>
[System.Serializable]
public class PlayerData
{
    // Nome do jogador
    public string PlayerName { get; private set; }

    // Fases completadas (1, 2, 3)
    private HashSet<int> completedPhases = new HashSet<int>();

    // Pontuação total acumulada
    public int TotalStars { get; private set; } = 0;

    /// <summary>Resultado detalhado de uma fase (para o relatório do professor).</summary>
    [System.Serializable]
    public class PhaseResult
    {
        public bool  Completed;
        public int   Stars;
        public float TimeSeconds;
        public int   Mistakes;
        public bool  HintUsed;
    }

    // Resultado por número de fase (1, 2, 3)
    private Dictionary<int, PhaseResult> phaseResults = new Dictionary<int, PhaseResult>();

    // Construtor
    public PlayerData(string name)
    {
        PlayerName = name;
    }

    /// <summary>
    /// Registra que uma fase foi completada.
    /// </summary>
    public void RegisterPhaseComplete(int phaseNumber)
    {
        completedPhases.Add(phaseNumber);
    }

    /// <summary>
    /// Adiciona estrelas à pontuação total do jogador.
    /// </summary>
    public void AddStars(int stars)
    {
        TotalStars += stars;
    }

    /// <summary>
    /// Registra o resultado completo de uma fase concluída: estrelas, tempo, erros
    /// e se usou a dica. Também marca a fase como completada.
    /// </summary>
    public void RecordPhaseResult(int phaseNumber, int stars, float timeSeconds, int mistakes, bool hintUsed)
    {
        completedPhases.Add(phaseNumber);
        phaseResults[phaseNumber] = new PhaseResult
        {
            Completed   = true,
            Stars       = stars,
            TimeSeconds = timeSeconds,
            Mistakes    = mistakes,
            HintUsed    = hintUsed
        };
    }

    /// <summary>
    /// Retorna o resultado detalhado de uma fase, ou null se ela não foi completada.
    /// </summary>
    public PhaseResult GetPhaseResult(int phaseNumber)
        => phaseResults.TryGetValue(phaseNumber, out var r) ? r : null;

    /// <summary>
    /// Retorna o número de fases completadas.
    /// </summary>
    public int GetCompletedPhasesCount()
    {
        return completedPhases.Count;
    }

    /// <summary>
    /// Verifica se uma fase específica foi completada.
    /// </summary>
    public bool IsPhaseCompleted(int phaseNumber)
    {
        return completedPhases.Contains(phaseNumber);
    }

    /// <summary>
    /// Gera o texto de status para o relatório do professor.
    /// "Não completou"      → nenhuma fase concluída
    /// "Completou parcialmente" → pelo menos 1 fase
    /// "Completou"          → todas as 3 fases
    /// </summary>
    public string GetStatusText()
    {
        int count = GetCompletedPhasesCount();
        if (count == 0)   return "Não completou";
        if (count >= 3)   return "Completou";
        return "Completou parcialmente";
    }
}
