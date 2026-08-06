using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

/// <summary>
/// PhaseVideoController: Monta em runtime o "quadro" de vídeo de uma fase.
///
/// O quadro é um overlay que cobre a tela inteira e contém:
/// - A área onde o vídeo é exibido (RawImage alimentado por um RenderTexture).
/// - Um botão de FECHAR no canto (mesmo sprite dos outros: Resources/UISprites/exit).
/// - Um botão grande de PLAY (sprite azul Resources/UISprites/play_azul) para reassistir.
///
/// O vídeo COMEÇA SOZINHO ao abrir o quadro (antes da fase, e quando reaberto pelo
/// botão de play da dica). O botão grande de play serve para reassistir após terminar.
///
/// Toda a construção é feita por código (sem depender de configuração na cena),
/// seguindo o mesmo padrão dos demais elementos do projeto montados em runtime.
/// </summary>
public class PhaseVideoController : MonoBehaviour
{
    private GameObject overlay;       // raiz visual (liga/desliga ao mostrar/fechar)
    private RawImage videoDisplay;
    private VideoPlayer videoPlayer;
    private AudioSource audioSource;
    private RenderTexture renderTexture;
    private GameObject playButton;    // botão grande de play (reassistir)
    private System.Action onClosed;

    /// <summary>
    /// Cria o quadro de vídeo carregando o clip de Resources (caminho sem extensão,
    /// ex.: "Videos/VideoFase1"). <paramref name="onClosed"/> é chamado quando o
    /// jogador fecha o quadro pelo botão de fechar.
    /// </summary>
    public static PhaseVideoController Create(string clipResourcePath, System.Action onClosed)
    {
        Canvas canvas = FindMainCanvas();
        if (canvas == null)
        {
            Debug.LogWarning("[PhaseVideoController] MainCanvas não encontrado — quadro de vídeo não criado.");
            return null;
        }

        var go = new GameObject("PhaseVideoController");
        go.transform.SetParent(canvas.transform, false);
        var ctrl = go.AddComponent<PhaseVideoController>();
        ctrl.onClosed = onClosed;

        var clip = Resources.Load<VideoClip>(clipResourcePath);
        if (clip == null)
            Debug.LogWarning($"[PhaseVideoController] Clip de vídeo NÃO encontrado em Resources/{clipResourcePath}");

        ctrl.Build(clip);
        return ctrl;
    }

    // ── Construção da UI ─────────────────────────────────────────

    private void Build(VideoClip clip)
    {
        float aspect = (clip != null && clip.height > 0) ? (float)clip.width / clip.height : 16f / 9f;

        // ── Overlay raiz (cobre a tela e bloqueia cliques atrás) ──
        overlay = new GameObject("VideoOverlay", typeof(RectTransform));
        overlay.transform.SetParent(transform, false);
        var bg = overlay.AddComponent<Image>();
        bg.color = new Color(0f, 0f, 0f, 0.92f);
        bg.raycastTarget = true;
        Stretch(overlay);

        // ── Moldura do quadro (mantém a proporção do vídeo) ──
        const float maxW = 1280f, maxH = 700f;
        float w = maxW, h = maxW / aspect;
        if (h > maxH) { h = maxH; w = maxH * aspect; }

        var frame = new GameObject("VideoFrame", typeof(RectTransform));
        frame.transform.SetParent(overlay.transform, false);
        var frameImg = frame.AddComponent<Image>();
        frameImg.sprite = UIShapes.GetRoundedRectWithBorderSprite();
        frameImg.type = Image.Type.Sliced;
        frameImg.color = new Color(0.07f, 0.09f, 0.13f, 1f);
        Center(frame, Vector2.zero, new Vector2(w + 24f, h + 24f));

        // ── Área de exibição do vídeo ──
        var displayGO = new GameObject("VideoDisplay", typeof(RectTransform));
        displayGO.transform.SetParent(frame.transform, false);
        videoDisplay = displayGO.AddComponent<RawImage>();
        videoDisplay.color = new Color(0.05f, 0.06f, 0.09f, 1f);
        videoDisplay.raycastTarget = false;
        Center(displayGO, Vector2.zero, new Vector2(w, h));

        // ── Áudio do vídeo (AudioSource é mais confiável no Editor que Direct) ──
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.volume = 2f;   // reforça o volume dos vídeos explicativos

        // ── VideoPlayer + RenderTexture ──
        videoPlayer = gameObject.AddComponent<VideoPlayer>();
        videoPlayer.playOnAwake = false;
        videoPlayer.isLooping = false;
        videoPlayer.source = VideoSource.VideoClip;
        videoPlayer.renderMode = VideoRenderMode.RenderTexture;
        videoPlayer.audioOutputMode = VideoAudioOutputMode.AudioSource;
        videoPlayer.SetTargetAudioSource(0, audioSource);
        videoPlayer.skipOnDrop = true;
        videoPlayer.waitForFirstFrame = true;
        videoPlayer.loopPointReached += OnVideoFinished;
        videoPlayer.errorReceived += OnVideoError;

        if (clip != null)
        {
            videoPlayer.clip = clip;
            int rtW = Mathf.Clamp((int)clip.width, 16, 1920);
            int rtH = Mathf.Clamp((int)clip.height, 16, 1080);
            renderTexture = new RenderTexture(rtW, rtH, 0);
            renderTexture.Create();
            ClearToBlack(renderTexture);   // evita "lixo" no quadro antes do 1º frame
            videoPlayer.targetTexture = renderTexture;
            videoDisplay.texture = renderTexture;
            videoDisplay.color = Color.white;   // mostra o vídeo sem escurecer
        }

        // ── Botão grande de PLAY/reassistir (centro, azul) ──
        playButton = MakeIconButton(frame.transform, "BtnPlayVideo", "UISprites/play_azul",
            Vector2.zero, new Vector2(200f, 200f), OnPlayPressed);
        NarrationTrigger.Attach(playButton, NarrationKey.WatchVideo);
        playButton.SetActive(false);   // o vídeo começa sozinho; aparece só para reassistir

        // ── Botão de FECHAR (canto superior direito da moldura) ──
        var closeBtn = MakeIconButton(frame.transform, "BtnCloseVideo", "UISprites/exit",
            Vector2.zero, new Vector2(72f, 72f), OnClosePressed);
        var crt = (RectTransform)closeBtn.transform;
        crt.anchorMin = crt.anchorMax = new Vector2(1f, 1f);
        crt.pivot = new Vector2(1f, 1f);
        crt.anchoredPosition = new Vector2(-12f, -12f);
        // Não existe áudio de "Fechar"; então o X do quadro de vídeo usa "Sair".
        NarrationTrigger.Attach(closeBtn, NarrationKey.QuitButton);

        overlay.SetActive(false);
    }

    // ── API pública ──────────────────────────────────────────────

    /// <summary>Mostra o quadro por cima de tudo e JÁ COMEÇA a reproduzir o vídeo.</summary>
    public void Show()
    {
        if (overlay == null) return;
        overlay.SetActive(true);
        transform.SetAsLastSibling();   // garante que fica acima dos demais elementos
        PlayVideo();
    }

    /// <summary>Fecha o quadro de vídeo (para a reprodução) sem disparar onClosed.</summary>
    public void Hide()
    {
        playRequested = false;
        if (videoPlayer != null) videoPlayer.Stop();   // também cancela um Prepare em andamento
        if (overlay != null) overlay.SetActive(false);
    }

    /// <summary>
    /// Cria um botão de play AZUL (sprite play_azul) reutilizável — usado pelo painel
    /// de dica de cada fase para reabrir o quadro de vídeo.
    /// </summary>
    public static GameObject CreateBluePlayButton(Transform parent, Vector2 anchoredPos,
        Vector2 size, UnityEngine.Events.UnityAction onClick)
    {
        var go = MakeIconButton(parent, "BtnPlayHint", "UISprites/play_azul", anchoredPos, size, onClick);
        NarrationTrigger.Attach(go, NarrationKey.WatchVideo);
        return go;
    }

    /// <summary>
    /// Cria um botão de FECHAR (sprite exit) reutilizável. O chamador posiciona como
    /// quiser (ex.: canto superior direito de um quadro).
    /// </summary>
    public static GameObject CreateCloseButton(Transform parent, Vector2 size,
        UnityEngine.Events.UnityAction onClick)
    {
        var go = MakeIconButton(parent, "BtnClose", "UISprites/exit", Vector2.zero, size, onClick);
        // Não existe áudio de "Fechar"; então o X do quadro de vídeo usa "Sair".
        NarrationTrigger.Attach(go, NarrationKey.QuitButton);
        return go;
    }

    // ── Reprodução ───────────────────────────────────────────────

    private bool playRequested;

    private void PlayVideo()
    {
        if (videoPlayer == null || videoPlayer.clip == null) return;
        if (playButton != null) playButton.SetActive(false);

        if (videoPlayer.isPrepared)
        {
            videoPlayer.frame = 0;   // reassistir: recomeça do início
            videoPlayer.Play();
        }
        else
        {
            // Prepara primeiro e toca no prepareCompleted — mais confiável do que
            // chamar Play() no mesmo frame em que o VideoPlayer acabou de ser criado.
            playRequested = true;
            videoPlayer.prepareCompleted -= OnPrepared;
            videoPlayer.prepareCompleted += OnPrepared;
            videoPlayer.Prepare();
        }
    }

    private void OnPrepared(VideoPlayer vp)
    {
        if (!playRequested) return;
        playRequested = false;
        vp.Play();
    }

    private void OnPlayPressed()
    {
        AudioManager.Instance?.PlaySFX(SFXType.ButtonClick);
        PlayVideo();
    }

    private void OnVideoFinished(VideoPlayer vp)
    {
        // Ao terminar, mostra o play grande para permitir reassistir.
        if (playButton != null && videoPlayer != null && videoPlayer.clip != null)
            playButton.SetActive(true);
    }

    private void OnVideoError(VideoPlayer vp, string message)
    {
        Debug.LogError($"[PhaseVideoController] Erro ao reproduzir vídeo: {message}");
        // Falhou a reprodução → ao menos deixa o botão de play visível para nova tentativa.
        if (playButton != null) playButton.SetActive(true);
    }

    private void OnClosePressed()
    {
        AudioManager.Instance?.PlaySFX(SFXType.ButtonClick);
        Hide();
        onClosed?.Invoke();
    }

    private void OnDestroy()
    {
        if (renderTexture != null)
        {
            renderTexture.Release();
            Destroy(renderTexture);
        }
    }

    // ── Helpers ──────────────────────────────────────────────────

    private static GameObject MakeIconButton(Transform parent, string name, string spritePath,
        Vector2 anchoredPos, Vector2 size, UnityEngine.Events.UnityAction onClick)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);

        var img = go.GetComponent<Image>();
        var sprite = Resources.Load<Sprite>(spritePath);
        if (sprite != null)
        {
            img.sprite = sprite;
            img.color = Color.white;
        }
        else
        {
            img.color = new Color(0.85f, 0.85f, 0.85f, 0.9f);
        }
        img.preserveAspect = true;
        img.raycastTarget = true;

        var btn = go.GetComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(onClick);

        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;
        return go;
    }

    private static void Stretch(GameObject go)
    {
        var r = go.GetComponent<RectTransform>() ?? go.AddComponent<RectTransform>();
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
    }

    private static void Center(GameObject go, Vector2 pos, Vector2 size)
    {
        var r = go.GetComponent<RectTransform>() ?? go.AddComponent<RectTransform>();
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
        r.pivot = new Vector2(0.5f, 0.5f);
        r.anchoredPosition = pos;
        r.sizeDelta = size;
    }

    private static void ClearToBlack(RenderTexture rt)
    {
        var prev = RenderTexture.active;
        RenderTexture.active = rt;
        GL.Clear(true, true, Color.black);
        RenderTexture.active = prev;
    }

    public static Canvas FindMainCanvas()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        Canvas fallback = null;
        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var c in root.GetComponentsInChildren<Canvas>(true))
            {
                if (c.renderMode == RenderMode.WorldSpace) continue;
                if (c.gameObject.name == "MainCanvas") return c;
                if (fallback == null) fallback = c;
            }
        }
        return fallback;
    }
}
