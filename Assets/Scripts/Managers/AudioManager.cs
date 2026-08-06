using UnityEngine;

/// <summary>
/// AudioManager: Gerencia toda a parte de áudio do jogo HIDRONAUTAS.
/// Singleton persistente entre cenas.
/// Responsável por: música ambiente, SFX, narração de acessibilidade.
///
/// COMO ADICIONAR ÁUDIOS DEPOIS:
/// 1. Importe o arquivo .wav ou .mp3 em Assets/Audio/
/// 2. Arraste para o campo correspondente no Inspector do AudioManager
/// </summary>
public class AudioManager : MonoBehaviour
{
    // ── Singleton ────────────────────────────────────────────────
    public static AudioManager Instance { get; private set; }

    // ── Sources ──────────────────────────────────────────────────
    [Header("Audio Sources")]
    [SerializeField] private AudioSource musicSource;      // Música de fundo
    [SerializeField] private AudioSource sfxSource;        // Efeitos sonoros
    [SerializeField] private AudioSource narrationSource;  // Narração de acessibilidade

    // ── Música Ambiente ──────────────────────────────────────────
    [Header("Música Ambiente")]
    [Tooltip("Música leve que toca em loop durante todo o jogo")]
    [SerializeField] private AudioClip backgroundMusic; // TODO: adicionar arquivo de música

    // ── SFX Gerais ───────────────────────────────────────────────
    [Header("Efeitos Sonoros")]
    [Tooltip("Som ao clicar em um botão")]
    [SerializeField] private AudioClip sfxButtonClick;    // TODO: adicionar SFX

    [Tooltip("Som de acerto numa atividade")]
    [SerializeField] private AudioClip sfxCorrect;         // TODO: adicionar SFX

    [Tooltip("Som de erro numa atividade")]
    [SerializeField] private AudioClip sfxWrong;           // TODO: adicionar SFX

    [Tooltip("Som ao completar uma fase")]
    [SerializeField] private AudioClip sfxPhaseComplete;   // TODO: adicionar SFX

    [Tooltip("Som da tela de vitória final")]
    [SerializeField] private AudioClip sfxVictory;         // TODO: adicionar SFX

    [Tooltip("Som ao arrastar um item (drag)")]
    [SerializeField] private AudioClip sfxDrag;            // TODO: adicionar SFX

    [Tooltip("Som ao soltar um item corretamente (drop)")]
    [SerializeField] private AudioClip sfxDrop;            // TODO: adicionar SFX

    // ── Narração de Acessibilidade ───────────────────────────────
    // Cada NarrationKey aponta para um clip em Resources (caminho sem extensão).
    // Os clips são carregados automaticamente em Awake (ver AutoLoadNarrationClips).
    // Para trocar/adicionar uma narração, basta colocar o arquivo no caminho
    // correspondente — nenhuma referência no Inspector é necessária.
    private static readonly System.Collections.Generic.Dictionary<NarrationKey, string> NarrationResourcePaths =
        new System.Collections.Generic.Dictionary<NarrationKey, string>
    {
        // Menu principal e opções
        { NarrationKey.PlayButton,      "Audio/MenuNarration/play" },
        { NarrationKey.OptionsButton,   "Audio/MenuNarration/options" },
        { NarrationKey.QuitButton,      "Audio/MenuNarration/quit" },
        { NarrationKey.Volume,          "Audio/MenuNarration/volume" },
        { NarrationKey.Accessibility,   "Audio/MenuNarration/accessibility" },
        { NarrationKey.RestrictedArea,  "Audio/MenuNarration/teacher" },
        // Tela de nome
        { NarrationKey.NameInput,       "Audio/NameNarration/insert_name" },
        // Fase 1 — coluna esquerda (estados da água) e direita (exemplos)
        { NarrationKey.Phase1Ice,       "Audio/Phase1Narration/ice" },        // gelo
        { NarrationKey.Phase1Water,     "Audio/Phase1Narration/water" },      // gota d'água
        { NarrationKey.Phase1Kettle,    "Audio/Phase1Narration/kettle" },     // chaleira (vapor)
        { NarrationKey.Phase1Snowflake, "Audio/Phase1Narration/snowflake" },  // floco de neve (ex. gelo)
        { NarrationKey.Phase1River,     "Audio/Phase1Narration/river" },      // rio (ex. água)
        { NarrationKey.Phase1Cloud,     "Audio/Phase1Narration/cloud" },      // nuvem (ex. vapor)
        // Fase 2 — itens arrastáveis
        { NarrationKey.Phase2TapOff,           "Audio/Phase2Narration/tap_off" },         // torneira desligada
        { NarrationKey.Phase2TapOn,            "Audio/Phase2Narration/tap_on" },          // torneira ligada
        { NarrationKey.Phase2Rain,             "Audio/Phase2Narration/rain" },            // chuva
        { NarrationKey.Phase2Watering,         "Audio/Phase2Narration/watering" },        // planta sendo regada
        { NarrationKey.Phase2PollutedRiver,    "Audio/Phase2Narration/polluted_river" },  // rio poluído
        { NarrationKey.Phase2Factory,          "Audio/Phase2Narration/factory" },         // fábrica poluindo
        // Fase 2 — zonas de drop
        { NarrationKey.Phase2AreaSustainable,    "Audio/Phase2Narration/area_sustainable" },    // área sustentável
        { NarrationKey.Phase2AreaNonSustainable, "Audio/Phase2Narration/area_nonsustainable" }, // área não sustentável
        // Tela final (Result)
        { NarrationKey.ResultPlayAgain, "Audio/ResultNarration/play_again" }, // jogar novamente
        { NarrationKey.ResultMainMenu,  "Audio/ResultNarration/main_menu" },  // voltar ao menu principal
        // Botões comuns das fases
        { NarrationKey.HintButton,      "Audio/Phase1Narration/hint" },       // dica
        { NarrationKey.Back,            "Audio/Phase1Narration/back" },       // voltar
        { NarrationKey.SeeAnswer,       "Audio/Common/ver_resposta" },        // ver resposta (dica)
        { NarrationKey.WatchVideo,      "Audio/Common/ver_video" },           // ver vídeo (play)
    };

    // Cache de clips carregados (key → clip), populado em Awake.
    private readonly System.Collections.Generic.Dictionary<NarrationKey, AudioClip> narrationClips =
        new System.Collections.Generic.Dictionary<NarrationKey, AudioClip>();

    // ── Estado ───────────────────────────────────────────────────
    private bool isNarrationEnabled = true;
    private float masterVolume = 1f;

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

        // Verifica e cria AudioSources se necessário
        EnsureAudioSources();

        // Carrega todas as narrações de acessibilidade de Resources.
        AutoLoadNarrationClips();
    }

    /// <summary>
    /// Carrega cada clip de narração de Resources usando o mapa NarrationResourcePaths.
    /// </summary>
    private void AutoLoadNarrationClips()
    {
        narrationClips.Clear();
        foreach (var kv in NarrationResourcePaths)
        {
            var clip = Resources.Load<AudioClip>(kv.Value);
            if (clip != null) narrationClips[kv.Key] = clip;
            else Debug.LogWarning($"[AudioManager] Narração não encontrada: Resources/{kv.Value} (key {kv.Key}).");
        }
    }

    private void Start()
    {
        PlayBackgroundMusic();
    }

    /// <summary>
    /// Garante que todos os AudioSources existam no GameObject.
    /// </summary>
    private void EnsureAudioSources()
    {
        if (musicSource == null)
        {
            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.loop = true;
            musicSource.playOnAwake = false;
        }
        if (sfxSource == null)
        {
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
        }
        if (narrationSource == null)
        {
            narrationSource = gameObject.AddComponent<AudioSource>();
            narrationSource.playOnAwake = false;
        }
    }

    // ── API Pública ──────────────────────────────────────────────

    /// <summary>
    /// Inicia a música de fundo em loop.
    /// </summary>
    public void PlayBackgroundMusic()
    {
        if (backgroundMusic == null) return; // TODO: música não atribuída
        if (musicSource.isPlaying) return;
        musicSource.clip = backgroundMusic;
        musicSource.loop = true;
        musicSource.Play();
    }

    /// <summary>
    /// Toca um efeito sonoro específico pelo tipo enum.
    /// </summary>
    public void PlaySFX(SFXType type)
    {
        AudioClip clip = GetSFXClip(type);
        if (clip == null) return;
        sfxSource.PlayOneShot(clip);
    }

    /// <summary>
    /// Toca a narração de acessibilidade de um elemento de UI.
    /// Só executa se a narração estiver habilitada.
    /// </summary>
    public void PlayNarration(NarrationKey key)
    {
        if (!isNarrationEnabled) return;
        AudioClip clip = GetNarrationClip(key);
        if (clip == null) return;

        // Interrompe narração anterior e inicia a nova
        narrationSource.Stop();
        narrationSource.clip = clip;
        narrationSource.Play();
    }

    /// <summary>
    /// Interrompe qualquer narração em andamento.
    /// </summary>
    public void StopNarration()
    {
        narrationSource.Stop();
    }

    /// <summary>
    /// Liga ou desliga o sistema de narração de acessibilidade.
    /// </summary>
    public void SetNarrationEnabled(bool enabled)
    {
        isNarrationEnabled = enabled;
        if (!enabled) narrationSource.Stop();
    }

    public bool IsNarrationEnabled() => isNarrationEnabled;

    /// <summary>
    /// Ajusta o volume geral (0.0 a 1.0).
    /// </summary>
    public void SetMasterVolume(float volume)
    {
        masterVolume = Mathf.Clamp01(volume);
        musicSource.volume    = masterVolume;
        sfxSource.volume      = masterVolume;
        narrationSource.volume = masterVolume;
    }

    public float GetMasterVolume() => masterVolume;

    // ── Helpers Privados ─────────────────────────────────────────

    private AudioClip GetSFXClip(SFXType type)
    {
        switch (type)
        {
            case SFXType.ButtonClick:    return sfxButtonClick;
            case SFXType.Correct:        return sfxCorrect;
            case SFXType.Wrong:          return sfxWrong;
            case SFXType.PhaseComplete:  return sfxPhaseComplete;
            case SFXType.Victory:        return sfxVictory;
            case SFXType.Drag:           return sfxDrag;
            case SFXType.Drop:           return sfxDrop;
            default: return null;
        }
    }

    private AudioClip GetNarrationClip(NarrationKey key)
    {
        return narrationClips.TryGetValue(key, out var clip) ? clip : null;
    }
}

// ── Enums de Áudio ────────────────────────────────────────────────

/// <summary>
/// Tipos de efeitos sonoros do jogo.
/// </summary>
public enum SFXType
{
    ButtonClick,
    Correct,
    Wrong,
    PhaseComplete,
    Victory,
    Drag,
    Drop
}

/// <summary>
/// Chaves para identificar cada narração de acessibilidade.
/// </summary>
public enum NarrationKey
{
    PlayButton,
    OptionsButton,
    QuitButton,
    Volume,
    Accessibility,
    RestrictedArea,
    Phase1Instruction,
    Phase2Instruction,
    Phase3Instruction,
    HintButton,
    Victory,
    // Tela de nome
    NameInput,
    // Fase 1 — itens
    Phase1Ice,
    Phase1Water,
    Phase1Kettle,
    Phase1Snowflake,
    Phase1River,
    Phase1Cloud,
    // Fase 2 — itens e zonas
    Phase2TapOff,
    Phase2TapOn,
    Phase2Rain,
    Phase2Watering,
    Phase2PollutedRiver,
    Phase2Factory,
    Phase2AreaSustainable,
    Phase2AreaNonSustainable,
    // Tela final (Result)
    ResultPlayAgain,
    ResultMainMenu,
    // Botão voltar (comum às fases)
    Back,
    // Botões de dica/vídeo (comuns às fases)
    SeeAnswer,   // "ver resposta" — botão de dica
    WatchVideo   // "ver vídeo" — botão de play do quadro de vídeo
}
