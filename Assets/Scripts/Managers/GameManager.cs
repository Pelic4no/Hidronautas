using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// GameManager: Controlador central do jogo HIDRONAUTAS.
/// Singleton que persiste entre todas as cenas.
/// Responsável por: fluxo de cenas, estado global, dados de jogadores.
/// </summary>
public class GameManager : MonoBehaviour
{
    // ── Singleton ────────────────────────────────────────────────
    public static GameManager Instance { get; private set; }

    // ── Modo de visualização ──────────────────────────────────────
    public enum ViewMode { Student, Teacher }
    public ViewMode CurrentViewMode { get; private set; } = ViewMode.Student;

    // ── Dados do jogador atual ────────────────────────────────────
    public string CurrentPlayerName { get; private set; } = "";
    private PlayerData currentPlayerData;

    // Lista de todos os jogadores da sessão (para relatório do professor)
    private List<PlayerData> allPlayersData = new List<PlayerData>();

    // Fase em andamento
    public int CurrentPhase { get; private set; } = 1;

    // Senha fixa da área restrita
    private const string TEACHER_PASSWORD = "professor";

    // ── Nomes das cenas (devem coincidir com Build Settings) ──────
    [Header("Nomes das Cenas")]
    [SerializeField] private string mainMenuScene   = "MainMenu";
    [SerializeField] private string nameInputScene  = "NameInput";
    [SerializeField] private string phase1Scene     = "Phase1";
    [SerializeField] private string phase2Scene     = "Phase2";
    [SerializeField] private string phase3Scene     = "Phase3";
    [SerializeField] private string resultScene     = "Result";

    // Cenas clone usadas APENAS para gravar GIFs de exemplo
    [Header("Cenas Clone (remover após gravar GIFs)")]
    [SerializeField] private string clonePhase1Scene = "ClonePhase1";
    [SerializeField] private string clonePhase2Scene = "ClonePhase2";

    // ─────────────────────────────────────────────────────────────
    private void Awake()
    {
        // Garante apenas uma instância persistente
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    // ── Jogador ──────────────────────────────────────────────────

    /// <summary>
    /// Define o nome do jogador e cria seu registro de progresso.
    /// Chamado pela tela de input de nome.
    /// </summary>
    public void SetPlayerName(string name)
    {
        CurrentPlayerName = name.Trim();
        currentPlayerData = new PlayerData(CurrentPlayerName);
        allPlayersData.Add(currentPlayerData);
    }

    /// <summary>
    /// Adiciona estrelas ao jogador atual ao terminar uma fase.
    /// </summary>
    public void AddStarsToCurrentPlayer(int stars)
    {
        currentPlayerData?.AddStars(stars);
    }

    /// <summary>
    /// Registra a conclusão de uma fase para o jogador atual.
    /// </summary>
    public void RegisterPhaseComplete(int phase)
    {
        currentPlayerData?.RegisterPhaseComplete(phase);
        CurrentPhase = phase + 1;
    }

    /// <summary>
    /// Registra o resultado completo de uma fase concluída (estrelas, tempo, erros e
    /// uso de dica) e soma as estrelas ao total. Usado pelas fases ao completar.
    /// </summary>
    public void CompletePhase(int phase, int stars, float timeSeconds, int mistakes, bool hintUsed)
    {
        currentPlayerData?.AddStars(stars);
        currentPlayerData?.RecordPhaseResult(phase, stars, timeSeconds, mistakes, hintUsed);
        CurrentPhase = phase + 1;
    }

    /// <summary>
    /// Retorna os dados do jogador atual.
    /// </summary>
    public PlayerData GetCurrentPlayerData() => currentPlayerData;

    /// <summary>
    /// Retorna todos os jogadores da sessão (para relatório).
    /// </summary>
    public List<PlayerData> GetAllPlayersData() => allPlayersData;

    // ── Senha / Modo ─────────────────────────────────────────────

    /// <summary>
    /// Verifica se a senha informada corresponde à senha do professor.
    /// </summary>
    public bool CheckTeacherPassword(string password) => password == TEACHER_PASSWORD;

    /// <summary>
    /// Define o modo de visualização: estudante ou professor.
    /// </summary>
    public void SetViewMode(ViewMode mode) => CurrentViewMode = mode;

    // ── Navegação ────────────────────────────────────────────────

    public void GoToMainMenu()    => SceneManager.LoadScene(mainMenuScene);
    public void GoToNameInput()   => SceneManager.LoadScene(nameInputScene);
    public void GoToPhase1()      => SceneManager.LoadScene(phase1Scene);
    public void GoToPhase2()      => SceneManager.LoadScene(phase2Scene);
    public void GoToPhase3()      => SceneManager.LoadScene(phase3Scene);
    public void GoToResult()      => SceneManager.LoadScene(resultScene);
    public void GoToClonePhase1() => SceneManager.LoadScene(clonePhase1Scene);
    public void GoToClonePhase2() => SceneManager.LoadScene(clonePhase2Scene);

    /// <summary>
    /// Avança automaticamente para a próxima fase com base na fase atual.
    /// </summary>
    public void GoToNextPhase()
    {
        switch (CurrentPhase)
        {
            case 1: GoToPhase2(); break;
            case 2: GoToPhase3(); break;
            case 3: GoToResult(); break;
            default: GoToResult(); break;
        }
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
