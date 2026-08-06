using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// ScoreManager: Gerencia o sistema de pontuação por tempo e estrelas.
///
/// REGRAS DE ESTRELAS (por tempo decorrido na fase):
/// - Concluiu em < 2.5 min (150s)        → 3 estrelas
/// - Concluiu entre 2.5 min e 5 min      → 2 estrelas
/// - Concluiu em > 5 min                 → 1 estrela
/// - O jogador SEMPRE ganha pelo menos 1 estrela.
///
/// A barra é dividida em 3 segmentos iguais de 2.5 min (150s), totalizando 7.5 min.
/// A barra cai da esquerda para a direita conforme o tempo passa.
///
/// PENALIDADE POR ERROS:
/// - A cada 3 erros na fase, a barra cai para o limiar inferior e o jogador perde 1 estrela.
/// - Nunca desce abaixo de 1 estrela.
///
/// ESCOPO POR FASE:
/// - Cada fase chama StartTimer() ao iniciar, zerando tempo, estrelas e contador de erros.
/// - Na Fase 3, o timer é iniciado uma única vez no início da fase e mantém uma única
///   pontuação para as 3 subfases.
/// </summary>
public class ScoreManager : MonoBehaviour
{
    // ── Singleton ────────────────────────────────────────────────
    public static ScoreManager Instance { get; private set; }

    // ── Configuração ─────────────────────────────────────────────
    [Header("Configuração de Tempo")]
    [Tooltip("Tempo total da barra em segundos (3 segmentos de 150s = 7.5 min)")]
    [SerializeField] private float totalTime = 450f;

    [Tooltip("Limiar (em segundos restantes) para manter 3 estrelas — concluir até 2.5 min")]
    [SerializeField] private float threeStarsThreshold = 300f; // > 300s restantes ⇒ < 150s decorridos (2.5 min)

    [Tooltip("Limiar (em segundos restantes) para manter 2 estrelas — concluir até 5 min")]
    [SerializeField] private float twoStarsThreshold = 150f;   // > 150s restantes ⇒ < 300s decorridos (5 min)

    [Header("Penalidade por erros")]
    [Tooltip("Número de erros consecutivos que disparam a perda de 1 estrela")]
    [SerializeField] private int mistakesPerPenalty = 3;

    // ── Estado ───────────────────────────────────────────────────
    private float timeRemaining;
    private bool  isRunning = false;
    private int   currentStars = 3; // começa com 3 estrelas
    private int   mistakeCount = 0;   // erros desde a última penalidade (zera a cada 3)
    private int   totalMistakes = 0;  // total de erros na fase (para o relatório)

    // ── Estrelas ganhas na fase atual ────────────────────────────
    public int CurrentStars => currentStars;

    // ── Progresso da barra (0.0 a 1.0) ──────────────────────────
    public float TimeFill => Mathf.Clamp01(timeRemaining / totalTime);

    // ── Eventos (observados pela HUD) ────────────────────────────
    [HideInInspector] public UnityEvent<float> OnTimeChanged;   // fill 0–1
    [HideInInspector] public UnityEvent<int>   OnStarsChanged;  // estrelas 1–3
    [HideInInspector] public UnityEvent        OnTimeExpired;

    // ─────────────────────────────────────────────────────────────
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        if (OnTimeChanged  == null) OnTimeChanged  = new UnityEvent<float>();
        if (OnStarsChanged == null) OnStarsChanged = new UnityEvent<int>();
        if (OnTimeExpired  == null) OnTimeExpired  = new UnityEvent();

        // Estado inicial consistente: barra cheia, 3 estrelas, parado.
        // Assim, qualquer HUD que consultar o estado antes de StartTimer
        // vê 100% / 3 estrelas — não 0% / 1 estrela (que seria a interpretação
        // de timeRemaining=0 pelo CalculateStars).
        timeRemaining = totalTime;
        currentStars  = 3;
        mistakeCount  = 0;
        totalMistakes = 0;
        isRunning     = false;
    }

    private void Update()
    {
        if (!isRunning) return;

        timeRemaining -= Time.deltaTime;

        if (timeRemaining <= 0f)
        {
            // Tempo "esgotado": barra fica em 0 e o jogador continua com 1 estrela
            // (garantia de mínimo). Não encerra a fase.
            timeRemaining = 0f;
            isRunning     = false;
            if (currentStars != 1)
            {
                currentStars = 1;
                OnStarsChanged.Invoke(currentStars);
            }
            OnTimeChanged.Invoke(0f);
            OnTimeExpired.Invoke();
            return;
        }

        // Atualiza estrelas baseado no tempo restante
        int newStars = CalculateStars(timeRemaining);
        if (newStars != currentStars)
        {
            currentStars = newStars;
            OnStarsChanged.Invoke(currentStars);
        }

        OnTimeChanged.Invoke(TimeFill);
    }

    // ── API Pública ──────────────────────────────────────────────

    /// <summary>
    /// Inicia (ou reinicia) o contador de tempo para uma fase. Zera tempo,
    /// estrelas e contador de erros — cada fase tem tempo/pontuação próprios.
    /// </summary>
    public void StartTimer()
    {
        timeRemaining = totalTime;
        currentStars  = 3;
        mistakeCount  = 0;
        totalMistakes = 0;
        isRunning     = true;
        OnTimeChanged.Invoke(1f);
        OnStarsChanged.Invoke(3);
    }

    /// <summary>
    /// Pausa o timer (ex.: durante vídeo introdutório).
    /// </summary>
    public void PauseTimer() => isRunning = false;

    /// <summary>
    /// Retoma o timer após pausa.
    /// </summary>
    public void ResumeTimer()
    {
        // Só retoma se ainda há tempo (evita reativar timer já esgotado).
        if (timeRemaining > 0f) isRunning = true;
    }

    /// <summary>
    /// Para o timer e retorna a pontuação final em estrelas.
    /// </summary>
    public int StopAndGetStars()
    {
        isRunning = false;
        currentStars = CalculateStars(timeRemaining);
        // Garante pelo menos 1 estrela
        currentStars = Mathf.Max(1, currentStars);
        return currentStars;
    }

    /// <summary>
    /// Registra um erro do jogador na fase atual. A cada <c>mistakesPerPenalty</c>
    /// erros (3, por padrão), a barra cai para o limiar inferior e o jogador
    /// perde 1 estrela. Mínimo de 1 estrela é sempre garantido.
    /// </summary>
    public void RegisterMistake()
    {
        totalMistakes++;
        mistakeCount++;
        if (mistakeCount >= mistakesPerPenalty)
        {
            mistakeCount = 0;
            ApplyStarPenalty();
        }
    }

    /// <summary>
    /// Penalidade de 1 estrela. Reduz o tempo restante para o limiar superior
    /// da faixa inferior atual (barra "cai" para a próxima zona).
    /// Nunca desce abaixo de 1 estrela.
    /// </summary>
    public void ApplyStarPenalty()
    {
        int target = Mathf.Max(1, currentStars - 1);

        // Coloca o tempo restante logo abaixo do limiar da estrela atual,
        // forçando o jogador para a próxima zona inferior.
        switch (target)
        {
            case 2:
                // Faixa de 2 estrelas: 150 < remaining ≤ 300.
                // Põe imediatamente abaixo do limiar de 3 estrelas (300s).
                timeRemaining = Mathf.Min(timeRemaining, threeStarsThreshold - 1f);
                break;
            case 1:
                // Faixa de 1 estrela: remaining ≤ 150.
                // Põe imediatamente abaixo do limiar de 2 estrelas (150s).
                timeRemaining = Mathf.Min(timeRemaining, twoStarsThreshold - 1f);
                break;
        }
        if (timeRemaining < 0f) timeRemaining = 0f;

        currentStars = target;
        OnTimeChanged.Invoke(TimeFill);
        OnStarsChanged.Invoke(currentStars);
    }

    /// <summary>
    /// Calcula quantas estrelas o jogador tem com base no tempo restante.
    /// remaining > 300s  (decorridos < 2.5 min) ⇒ 3 estrelas
    /// remaining > 150s  (decorridos < 5 min)   ⇒ 2 estrelas
    /// remaining ≤ 150s  (decorridos > 5 min)   ⇒ 1 estrela (mínimo)
    /// </summary>
    private int CalculateStars(float remaining)
    {
        if (remaining > threeStarsThreshold) return 3;
        if (remaining > twoStarsThreshold)   return 2;
        return 1;
    }

    /// <summary>
    /// Retorna o tempo restante em segundos (útil para debug).
    /// </summary>
    public float GetTimeRemaining() => timeRemaining;

    /// <summary>
    /// Retorna o número atual de erros acumulados na fase (útil para debug/HUD).
    /// </summary>
    public int GetMistakeCount() => mistakeCount;

    /// <summary>
    /// Tempo decorrido na fase em segundos (não conta o tempo com o timer pausado,
    /// ex.: durante o vídeo). Usado no relatório do professor.
    /// </summary>
    public float GetElapsedTime() => Mathf.Max(0f, totalTime - timeRemaining);

    /// <summary>
    /// Total de erros cometidos na fase atual (não zera nas penalidades).
    /// Usado no relatório do professor.
    /// </summary>
    public int GetTotalMistakes() => totalMistakes;
}
