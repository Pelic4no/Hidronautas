using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
using TMPro;

/// <summary>
/// Phase1Manager: Gerencia a Fase 1 — "Ligue as Imagens Iguais".
///
/// FLUXO DA FASE:
/// 1. Exibe vídeo introdutório sobre estados da água.
/// 2. Após o vídeo, inicia o gameplay de conexão.
/// 3. Jogador clica em uma imagem de cada lado para ligar pares.
/// 4. Ao ligar todos os 3 pares corretamente, avança para a Fase 2.
///
/// ESTRUTURA DA CENA "Phase1":
/// (Adicionar HUDPrefab como filho do Canvas)
/// - Canvas
///   - VideoPanel            ← Painel do vídeo (desativa após o vídeo)
///     - VideoPlayer         ← VideoPlayer component - RawImage
///     - BtnSkipVideo        ← Botão pular vídeo - Button
///   - GamePanel             ← Painel principal da fase (ativa após o vídeo)
///     - TxtInstruction      ← "LIGUE AS IMAGENS IGUAIS" - TMP_Text
///     - ExampleGifImage     ← [IMAGEM1_EXEMPLO] → [IMAGEM2_EXEMPLO] - RawImage (gif animado)
///     - LeftColumn          ← Coluna esquerda com 3 ConnectionItems (estados da água)
///       - ItemLeft0         ← ConnectionItem (GELO)
///       - ItemLeft1         ← ConnectionItem (ÁGUA)
///       - ItemLeft2         ← ConnectionItem (VAPOR)
///     - RightColumn         ← Coluna direita com 3 ConnectionItems (exemplos práticos)
///       - ItemRight0        ← ConnectionItem (EXEMPLO_GELO)
///       - ItemRight1        ← ConnectionItem (EXEMPLO_AGUA)
///       - ItemRight2        ← ConnectionItem (EXEMPLO_VAPOR)
///     - ConnectionCanvas    ← Canvas para desenhar linhas de conexão (Sort Order alto)
///   - HUDPrefab             ← Prefab HUD com barra de tempo + estrelas + botão dica
///   - HintPanel             ← Painel de dica (desativado por padrão)
///     - HintImage           ← Mostra par exemplo: GELO = EXEMPLO_GELO
///     - BtnCloseHint        ← Fechar dica - Button
/// </summary>
public class Phase1Manager : MonoBehaviour
{
    // ── Vídeo ────────────────────────────────────────────────────
    [Header("Vídeo Introdutório")]
    [SerializeField] private GameObject videoPanel;
    [SerializeField] private VideoPlayer videoPlayer;
    [Tooltip("Vídeo explicativo sobre os estados da água — TODO: adicionar vídeo")]
    [SerializeField] private VideoClip introVideo;          // TODO: adicionar vídeo
    [SerializeField] private Button btnSkipVideo;

    // ── Gameplay ─────────────────────────────────────────────────
    [Header("Painel de Jogo")]
    [SerializeField] private GameObject gamePanel;

    [Header("Itens da Coluna Esquerda (estados da água)")]
    [SerializeField] private ConnectionItem itemLeft0;  // GELO
    [SerializeField] private ConnectionItem itemLeft1;  // ÁGUA
    [SerializeField] private ConnectionItem itemLeft2;  // VAPOR

    [Header("Itens da Coluna Direita (exemplos práticos)")]
    [SerializeField] private ConnectionItem itemRight0; // EXEMPLO_GELO   → par com left0
    [SerializeField] private ConnectionItem itemRight1; // EXEMPLO_AGUA   → par com left1
    [SerializeField] private ConnectionItem itemRight2; // EXEMPLO_VAPOR  → par com left2

    [Header("Canvas para linhas de conexão")]
    [SerializeField] private Canvas connectionCanvas;

    // ── Dica ─────────────────────────────────────────────────────
    [Header("Dica")]
    [SerializeField] private GameObject hintPanel;
    [SerializeField] private Button btnCloseHint;

    // ── HUD ──────────────────────────────────────────────────────
    [Header("HUD")]
    [SerializeField] private HUDController hud;

    // ── Imagens (Sprites) ────────────────────────────────────────
    // Carregadas automaticamente em runtime de Assets/Resources/Phase1Sprites/.
    // Os campos do Inspector são opcionais: se preenchidos, sobrescrevem o autoload.
    [Header("Sprites dos Itens (opcional — autoload de Resources/Phase1Sprites)")]
    [SerializeField] private Sprite spriteGelo;
    [SerializeField] private Sprite spriteAgua;
    [SerializeField] private Sprite spriteVapor;
    [SerializeField] private Sprite spriteExemploGelo;
    [SerializeField] private Sprite spriteExemploAgua;
    [SerializeField] private Sprite spriteExemploVapor;

    private const string SpritesResourcePath = "Phase1Sprites/";

    // ── Estado interno ────────────────────────────────────────────
    private ConnectionItem selectedItem = null;
    private List<ConnectionPair> confirmedPairs = new List<ConnectionPair>();
    private int totalPairs = 3;

    // Mapeamento de pares corretos: índice esquerda → índice direita
    // Left0(GELO)→Right0(EXEMPLO_GELO), Left1(AGUA)→Right1, Left2(VAPOR)→Right2
    private Dictionary<ConnectionItem, ConnectionItem> correctPairs;

    // Lista de linhas desenhadas (LineRenderer ou UI.Image simples)
    private List<GameObject> drawnLines = new List<GameObject>();

    // Linha-prévia elástica que segue o mouse depois do primeiro clique
    private RectTransform previewLine;

    // ─────────────────────────────────────────────────────────────
    private void Start()
    {
        // Inicia o timer próprio da Fase 1 (tempo e pontuação resetam a cada fase)
        ScoreManager.Instance?.StartTimer();

        // ── Vídeo introdutório AINDA NÃO implementado ──
        // Por enquanto pulamos o painel de vídeo e vamos direto para o gameplay,
        // assim o GIF de exemplo fica visível durante toda a fase.
        videoPanel?.SetActive(false);
        gamePanel?.SetActive(true);

        // Auto-carrega sprites de Resources se não foram atribuídos no Inspector
        LoadSpritesFromResources();

        // Configura sprites nos itens
        SetupItems();

        // Substitui o placeholder "[GIF EXEMPLO]" pelo GIF animado real
        SetupExampleGif();

        // Aplica sprites na dica (HintImageLeft/HintImageRight) e oculta textos placeholder
        SetupHintPanel();

        // Configura pares corretos
        correctPairs = new Dictionary<ConnectionItem, ConnectionItem>
        {
            { itemLeft0, itemRight0 },
            { itemLeft1, itemRight1 },
            { itemLeft2, itemRight2 }
        };

        // Mapeia cada item ao seu sprite (usado pela dica inteligente)
        BuildItemSpriteMap();

        // Registra callbacks de clique em cada item
        RegisterItemCallbacks();

        hintPanel?.SetActive(false);

        // Aumenta o quadro de dica e coloca o botão de play azul dentro dele
        SetupHintQuadro();

        // Configura dica no HUD (dica inteligente; disponível o tempo todo)
        hud?.SetHintCallback(OnHintButton);

        // Fecha painel de dica
        btnCloseHint?.onClick.AddListener(() => hintPanel?.SetActive(false));

        // Cria e exibe o quadro de vídeo introdutório da fase
        SetupIntroVideo();
    }

    // ── Vídeo (quadro construído em runtime) ─────────────────────

    private PhaseVideoController videoController;

    private void SetupIntroVideo()
    {
        videoController = PhaseVideoController.Create("Videos/VideoFase1", OnVideoClosed);
        ShowVideoQuadro();
    }

    /// <summary>Pausa o timer e mostra o quadro de vídeo por cima da fase.</summary>
    private void ShowVideoQuadro()
    {
        if (videoController == null) return;
        ScoreManager.Instance?.PauseTimer();
        videoController.Show();
    }

    /// <summary>Chamado quando o jogador fecha o quadro de vídeo: retoma a fase.</summary>
    private void OnVideoClosed()
    {
        gamePanel?.SetActive(true);
        ScoreManager.Instance?.ResumeTimer();
    }

    // ── Carregamento de Sprites (Resources) ──────────────────────

    /// <summary>
    /// Carrega cada sprite de Assets/Resources/Phase1Sprites/ se ainda não estiver
    /// atribuído no Inspector. Usa LoadAll para suportar assets em modo "Multiple"
    /// (sliced) — pega o primeiro sprite encontrado no asset.
    /// </summary>
    private void LoadSpritesFromResources()
    {
        if (spriteGelo         == null) spriteGelo         = LoadFirstSprite("imagem_gelo");
        if (spriteAgua         == null) spriteAgua         = LoadFirstSprite("imagem_agua");
        if (spriteVapor        == null) spriteVapor        = LoadFirstSprite("imagem_vapor");
        if (spriteExemploGelo  == null) spriteExemploGelo  = LoadFirstSprite("exemplo_gelo");
        if (spriteExemploAgua  == null) spriteExemploAgua  = LoadFirstSprite("exemplo_agua");
        if (spriteExemploVapor == null) spriteExemploVapor = LoadFirstSprite("exemplo_vapor");
    }

    private static Sprite LoadFirstSprite(string fileName)
    {
        string path = SpritesResourcePath + fileName;
        // Tenta primeiro como sprite único
        var single = Resources.Load<Sprite>(path);
        if (single != null) return single;

        // Sprite em modo Multiple → LoadAll devolve cada sub-sprite
        var all = Resources.LoadAll<Sprite>(path);
        if (all != null && all.Length > 0) return all[0];

        Debug.LogWarning($"[Phase1Manager] Sprite não encontrado em Resources/{path}");
        return null;
    }

    // ── GIF Exemplo ──────────────────────────────────────────────

    /// <summary>
    /// Substitui o GameObject "GifExamplePlaceholder" (TMP_Text com "[GIF EXEMPLO]")
    /// por um Image + UIGifPlayer que reproduz Resources/Phase1Sprites/Gif1Frames em loop.
    /// </summary>
    private void SetupExampleGif()
    {
        GameObject placeholder = FindGameObjectInSceneByName("GifExamplePlaceholder");
        if (placeholder == null)
        {
            Debug.LogWarning("[Phase1Manager] GifExamplePlaceholder não encontrado na cena.");
            return;
        }

        // Remove qualquer Graphic anterior (TMP_Text "[GIF EXEMPLO]" ou Image antigo)
        // DestroyImmediate é necessário para liberar o CanvasRenderer antes de adicionar
        // o RawImage — senão dois Graphics no mesmo GameObject conflitam.
        var tmp = placeholder.GetComponent<TMP_Text>();
        if (tmp != null) DestroyImmediate(tmp);

        var oldImage = placeholder.GetComponent<Image>();
        if (oldImage != null) DestroyImmediate(oldImage);

        // RawImage é a tela onde o GIF é renderizado
        var raw = placeholder.GetComponent<RawImage>();
        if (raw == null) raw = placeholder.AddComponent<RawImage>();
        raw.raycastTarget = false;
        raw.color = Color.white;

        // Ancora o GIF no TOPO do canvas (igual ao TxtInstruction) para que ele
        // acompanhe o título em qualquer aspect ratio: o título tem 70 de altura
        // (anchoredY=-10, pivot top), terminando em canvas_top-80. Colocamos o GIF
        // logo abaixo, com pequena folga. Assim nunca há sobreposição com o título
        // mesmo em telas largas (21:9 etc.), onde a área visível vertical encolhe.
        // Tamanho 280x140 mantém o aspecto 2:1 dos frames (400x200): topo em
        // canvas_top-90 (+450) e base em +310, ~10px acima das colunas (topo +300).
        var rt = placeholder.GetComponent<RectTransform>();
        if (rt != null)
        {
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot     = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(280f, 140f);
            rt.anchoredPosition = new Vector2(0f, -90f);
        }

        // Garante que o GameObject está ativo (em Phase1 o GamePanel pai pode estar
        // inativo no scene asset; já forçamos active em Start, mas reforçamos aqui)
        placeholder.SetActive(true);

        // Anexa o player que carrega os frames de Resources/Phase1Sprites/Gif1Frames
        var player = placeholder.GetComponent<UIGifPlayer>();
        if (player == null) player = placeholder.AddComponent<UIGifPlayer>();
        player.SetFramesPath("Phase1Sprites/Gif1Frames");
    }

    /// <summary>
    /// Procura por nome em toda a cena ativa, inclusive em GameObjects desativados.
    /// </summary>
    private static GameObject FindGameObjectInSceneByName(string name)
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        var roots = scene.GetRootGameObjects();
        foreach (var root in roots)
        {
            var found = FindRecursive(root.transform, name);
            if (found != null) return found;
        }
        return null;
    }

    private static GameObject FindRecursive(Transform t, string name)
    {
        if (t.name == name) return t.gameObject;
        for (int i = 0; i < t.childCount; i++)
        {
            var found = FindRecursive(t.GetChild(i), name);
            if (found != null) return found;
        }
        return null;
    }

    // ── Dica (HintPanel) ─────────────────────────────────────────

    /// <summary>
    /// Localiza HintImageLeft/HintImageRight dentro do hintPanel, atribui os sprites
    /// (GELO ↔ EXEMPLO_GELO, par usado como exemplo) e oculta os textos placeholder
    /// HintLabelLeft/HintLabelRight.
    /// </summary>
    private void SetupHintPanel()
    {
        if (hintPanel == null) return;

        ApplyHintSprite(hintPanel.transform, "HintImageLeft",  "HintLabelLeft",  spriteGelo);
        ApplyHintSprite(hintPanel.transform, "HintImageRight", "HintLabelRight", spriteExemploGelo);
    }

    private static void ApplyHintSprite(Transform parent, string imageName, string labelName, Sprite sprite)
    {
        Transform imgT = parent.Find(imageName);
        if (imgT == null) return;

        var img = imgT.GetComponent<Image>();
        if (img != null && sprite != null)
        {
            img.sprite          = sprite;
            img.color           = Color.white;
            img.preserveAspect  = true;
        }

        // Oculta o texto placeholder (ex: "GELO", "EX_GELO") agora que temos a imagem
        Transform labelT = imgT.Find(labelName);
        if (labelT != null) labelT.gameObject.SetActive(false);
    }

    // ── Configuração dos Itens ────────────────────────────────────

    private void SetupItems()
    {
        // Coluna esquerda (estados da água) — registra ItemId/Side/sprite no ConnectionItem
        itemLeft0?.Setup(spriteGelo,         "Gelo",  ConnectionSide.Left);
        itemLeft1?.Setup(spriteAgua,         "Água",  ConnectionSide.Left);
        itemLeft2?.Setup(spriteVapor,        "Vapor", ConnectionSide.Left);

        // Coluna direita (exemplos práticos) — posições embaralhadas em relação à esquerda
        itemRight0?.Setup(spriteExemploGelo,  "Exemplo Gelo",  ConnectionSide.Right);
        itemRight1?.Setup(spriteExemploAgua,  "Exemplo Água",  ConnectionSide.Right);
        itemRight2?.Setup(spriteExemploVapor, "Exemplo Vapor", ConnectionSide.Right);

        // Aplica visualmente o sprite + esconde o "Label" filho (baked na cena com o nome)
        ApplyItemVisual(itemLeft0,  spriteGelo);
        ApplyItemVisual(itemLeft1,  spriteAgua);
        ApplyItemVisual(itemLeft2,  spriteVapor);
        ApplyItemVisual(itemRight0, spriteExemploGelo);
        ApplyItemVisual(itemRight1, spriteExemploAgua);
        ApplyItemVisual(itemRight2, spriteExemploVapor);

        // Alinha os 6 itens de forma uniforme em tamanho e espaçamento. A cena traz
        // ±220 e 140x140; reduzimos para 120x120 com y = ±170 / 0, para abrir espaço
        // no topo para o GIF.
        //
        // A coluna ESQUERDA fica fixa (Gelo / Água / Vapor) e a coluna DIREITA é
        // embaralhada para que cada exemplo NÃO fique alinhado com seu par — assim
        // o jogador precisa de fato pensar para ligar as imagens.
        const float topY    =  170f;
        const float midY    =    0f;
        const float bottomY = -170f;
        const float itemSize = 120f;

        ApplyItemRect(itemLeft0,  topY,    itemSize);
        ApplyItemRect(itemLeft1,  midY,    itemSize);
        ApplyItemRect(itemLeft2,  bottomY, itemSize);

        // Só existem duas permutações de {top,mid,bottom} em que NENHUM item da
        // direita compartilha Y com seu par à esquerda (derangements de 3):
        //   [mid, bottom, top]  e  [bottom, top, mid].
        // Sorteia uma das duas a cada partida para variar.
        float[] ys = { topY, midY, bottomY };
        int[] perm = Random.value < 0.5f ? new[] { 1, 2, 0 } : new[] { 2, 0, 1 };

        ApplyItemRect(itemRight0, ys[perm[0]], itemSize);
        ApplyItemRect(itemRight1, ys[perm[1]], itemSize);
        ApplyItemRect(itemRight2, ys[perm[2]], itemSize);

        // Narração de acessibilidade ao passar o mouse em cada item (só toca com a
        // acessibilidade ligada). Chaves mapeadas à imagem real de cada item.
        NarrationTrigger.Attach(itemLeft0?.gameObject,  NarrationKey.Phase1Ice);       // gelo
        NarrationTrigger.Attach(itemLeft1?.gameObject,  NarrationKey.Phase1Water);     // gota d'água
        NarrationTrigger.Attach(itemLeft2?.gameObject,  NarrationKey.Phase1Kettle);    // chaleira (vapor)
        NarrationTrigger.Attach(itemRight0?.gameObject, NarrationKey.Phase1Snowflake); // floco de neve
        NarrationTrigger.Attach(itemRight1?.gameObject, NarrationKey.Phase1River);     // rio
        NarrationTrigger.Attach(itemRight2?.gameObject, NarrationKey.Phase1Cloud);     // nuvem
    }

    private static void ApplyItemRect(ConnectionItem item, float y, float size)
    {
        if (item == null) return;
        var rt = item.transform as RectTransform;
        if (rt == null) return;
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot     = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(0f, y);
        rt.sizeDelta = new Vector2(size, size);
    }

    /// <summary>
    /// Aplica sprite + cor branca + preserveAspect direto no Image do item, e desativa
    /// o filho "Label" (TextMeshPro com o nome estado, ex.: "GELO") que está embutido
    /// na cena por cima do quadrado.
    /// </summary>
    private static void ApplyItemVisual(ConnectionItem item, Sprite sprite)
    {
        if (item == null) return;

        // Fundo: cartão branco arredondado para destacar o ícone sobre o cenário.
        // (O feedback de seleção/acerto colore este cartão.)
        var img = item.GetComponent<Image>();
        if (img != null)
        {
            img.sprite          = UIShapes.GetRoundedRectSprite();
            img.type            = Image.Type.Sliced;
            img.color           = Color.black;   // fundo preto realça o ícone
            img.preserveAspect  = false;
        }

        // Ícone como filho, por cima do cartão.
        var iconTr = item.transform.Find("Icon") as RectTransform;
        Image iconImg;
        if (iconTr == null)
        {
            var go = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(item.transform, false);
            iconTr = (RectTransform)go.transform;
            iconTr.anchorMin = Vector2.zero; iconTr.anchorMax = Vector2.one;
            iconTr.offsetMin = new Vector2(12f, 12f);
            iconTr.offsetMax = new Vector2(-12f, -12f);
            iconImg = go.GetComponent<Image>();
        }
        else iconImg = iconTr.GetComponent<Image>();

        if (iconImg != null && sprite != null)
        {
            iconImg.sprite         = sprite;
            iconImg.color          = Color.white;
            iconImg.preserveAspect = true;
            iconImg.raycastTarget  = false;
        }

        var labelT = item.transform.Find("Label");
        if (labelT != null) labelT.gameObject.SetActive(false);
    }

    private void RegisterItemCallbacks()
    {
        ConnectionItem[] allItems = { itemLeft0, itemLeft1, itemLeft2,
                                      itemRight0, itemRight1, itemRight2 };
        foreach (var item in allItems)
            item?.SetClickCallback(OnItemClicked);
    }

    // ── Lógica de Conexão ────────────────────────────────────────

    private void OnItemClicked(ConnectionItem clicked)
    {
        // Se o item já está conectado, ignora
        if (clicked.IsConnected) return;

        if (selectedItem == null)
        {
            // Primeiro clique: seleciona o item
            selectedItem = clicked;
            clicked.SetSelected(true);
        }
        else
        {
            // Segundo clique: tenta ligar
            if (selectedItem == clicked)
            {
                // Clicou no mesmo → desseleciona
                selectedItem.SetSelected(false);
                selectedItem = null;
                return;
            }

            // Valida se são lados diferentes (esquerda ↔ direita)
            if (selectedItem.Side == clicked.Side)
            {
                // Mesmo lado → troca seleção
                selectedItem.SetSelected(false);
                selectedItem = clicked;
                clicked.SetSelected(true);
                return;
            }

            // Determina qual é esquerda e qual é direita
            ConnectionItem leftItem  = selectedItem.Side == ConnectionSide.Left ? selectedItem : clicked;
            ConnectionItem rightItem = selectedItem.Side == ConnectionSide.Right ? selectedItem : clicked;

            if (IsCorrectPair(leftItem, rightItem))
            {
                // Par correto!
                AudioManager.Instance?.PlaySFX(SFXType.Correct);
                leftItem.SetConnected(true);
                rightItem.SetConnected(true);
                DrawConnectionLine(leftItem, rightItem, Color.green);
                confirmedPairs.Add(new ConnectionPair(leftItem, rightItem));
                CheckPhaseComplete();
            }
            else
            {
                // Par errado
                AudioManager.Instance?.PlaySFX(SFXType.Wrong);
                ScoreManager.Instance?.RegisterMistake();
                StartCoroutine(FlashWrong(leftItem, rightItem));
            }

            selectedItem.SetSelected(false);
            selectedItem = null;
        }
    }

    private bool IsCorrectPair(ConnectionItem left, ConnectionItem right)
    {
        return correctPairs.TryGetValue(left, out ConnectionItem expected) && expected == right;
    }

    private IEnumerator FlashWrong(ConnectionItem a, ConnectionItem b)
    {
        a.SetWrongFlash(true);
        b.SetWrongFlash(true);
        yield return new WaitForSeconds(0.6f);
        a.SetWrongFlash(false);
        b.SetWrongFlash(false);
    }

    private void CheckPhaseComplete()
    {
        if (confirmedPairs.Count >= totalPairs)
        {
            StartCoroutine(CompletePhase());
        }
    }

    private IEnumerator CompletePhase()
    {
        int stars    = ScoreManager.Instance?.StopAndGetStars() ?? 1;
        float time   = ScoreManager.Instance?.GetElapsedTime() ?? 0f;
        int mistakes = ScoreManager.Instance?.GetTotalMistakes() ?? 0;
        GameManager.Instance?.CompletePhase(1, stars, time, mistakes, hintUsed);

        AudioManager.Instance?.PlaySFX(SFXType.PhaseComplete);

        yield return new WaitForSeconds(1.5f);

        GameManager.Instance?.GoToPhase2();
    }

    // ── Dica inteligente ─────────────────────────────────────────

    // Sprite de cada item, para montar a dica dinamicamente.
    private Dictionary<ConnectionItem, Sprite> itemSprites;

    private void BuildItemSpriteMap()
    {
        itemSprites = new Dictionary<ConnectionItem, Sprite>();
        void Add(ConnectionItem item, Sprite sprite) { if (item != null) itemSprites[item] = sprite; }
        Add(itemLeft0,  spriteGelo);        Add(itemLeft1,  spriteAgua);        Add(itemLeft2,  spriteVapor);
        Add(itemRight0, spriteExemploGelo); Add(itemRight1, spriteExemploAgua); Add(itemRight2, spriteExemploVapor);
    }

    // Par escolhido na 1ª dica — a partir da 2ª vez a dica é sempre a mesma.
    private ConnectionItem lockedHintLeft;
    private bool hintUsed;   // se a dica foi usada na fase (para o relatório)

    /// <summary>
    /// Mostra a dica. 1ª vez na fase: sorteia um par AINDA não ligado e o "trava".
    /// Da 2ª vez em diante: mostra sempre esse mesmo par (mesmo que já tenha sido
    /// ligado depois). O botão de dica fica disponível o tempo todo.
    /// </summary>
    private void OnHintButton()
    {
        if (hintPanel == null) return;

        hintUsed = true;
        if (lockedHintLeft == null)
            lockedHintLeft = PickPendingLeft();

        ConnectionItem right = correctPairs[lockedHintLeft];
        ApplyHintSprite(hintPanel.transform, "HintImageLeft",  "HintLabelLeft",  SpriteForItem(lockedHintLeft));
        ApplyHintSprite(hintPanel.transform, "HintImageRight", "HintLabelRight", SpriteForItem(right));
        hintPanel.SetActive(true);
    }

    /// <summary>Sorteia um par correto cujo item ainda não foi ligado (nunca um já resolvido).</summary>
    private ConnectionItem PickPendingLeft()
    {
        var pending = new List<ConnectionItem>();
        foreach (var kv in correctPairs)
            if (kv.Key != null && !kv.Key.IsConnected) pending.Add(kv.Key);

        if (pending.Count > 0) return pending[Random.Range(0, pending.Count)];

        // Fallback defensivo: todos já ligados (a fase terminaria antes disso).
        var it = correctPairs.Keys.GetEnumerator();
        it.MoveNext();
        return it.Current;
    }

    /// <summary>Botão de play AZUL dentro do quadro de dica: reabre o vídeo da fase.</summary>
    private void OnHintPlayPressed()
    {
        hintPanel?.SetActive(false);
        ShowVideoQuadro();
    }

    private Sprite SpriteForItem(ConnectionItem item)
        => (item != null && itemSprites != null && itemSprites.TryGetValue(item, out var s)) ? s : null;

    /// <summary>
    /// Aumenta o quadro de dica e adiciona o botão de play azul (ver vídeo) dentro
    /// dele, reposicionando os elementos para tudo caber.
    /// </summary>
    private void SetupHintQuadro()
    {
        if (hintPanel == null) return;

        var rt = hintPanel.transform as RectTransform;
        if (rt != null) rt.sizeDelta = new Vector2(640f, 480f);

        MoveHintChild("TxtHintTitle",   new Vector2(0f, 200f));
        MoveHintChild("HintImageLeft",  new Vector2(-140f, 70f));
        MoveHintChild("TxtEquals",      new Vector2(0f, 70f));
        MoveHintChild("HintImageRight", new Vector2(140f, 70f));

        PhaseVideoController.CreateBluePlayButton(
            hintPanel.transform, new Vector2(0f, -95f), new Vector2(150f, 150f), OnHintPlayPressed);

        StyleHintCloseButton(btnCloseHint);
    }

    private void MoveHintChild(string childName, Vector2 anchoredPos)
    {
        var t = hintPanel.transform.Find(childName) as RectTransform;
        if (t != null) t.anchoredPosition = anchoredPos;
    }

    /// <summary>Deixa o botão de fechar do quadro de dica só com o ícone (exit), no canto.</summary>
    private static void StyleHintCloseButton(Button btn)
    {
        if (btn == null) return;

        var img = btn.GetComponent<Image>();
        var exit = Resources.Load<Sprite>("UISprites/exit");
        if (img != null)
        {
            if (exit != null) img.sprite = exit;
            img.type = Image.Type.Simple;
            img.color = Color.white;
            img.preserveAspect = true;
        }

        var colors = btn.colors;
        colors.normalColor      = Color.white;
        colors.highlightedColor = new Color(0.9f, 0.9f, 0.9f);
        colors.pressedColor     = new Color(0.75f, 0.75f, 0.75f);
        colors.selectedColor    = Color.white;
        btn.colors = colors;

        var label = btn.transform.Find("Label");
        if (label != null) label.gameObject.SetActive(false);

        var rt = (RectTransform)btn.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot     = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(-12f, -12f);
        rt.sizeDelta = new Vector2(64f, 64f);
    }

    // ── Linha de Conexão ─────────────────────────────────────────

    /// <summary>
    /// Desenha uma linha entre dois itens conectados.
    /// Usa um RawImage com whiteTexture (renderiza retângulo sólido sem precisar de sprite).
    /// </summary>
    private void DrawConnectionLine(ConnectionItem a, ConnectionItem b, Color color)
    {
        if (connectionCanvas == null) return;

        var rt = CreateLineRect("ConnectionLine", color);
        Vector2 posA = WorldToLocalCanvas(a.transform.position);
        Vector2 posB = WorldToLocalCanvas(b.transform.position);
        StretchLine(rt, posA, posB);

        drawnLines.Add(rt.gameObject);
    }

    /// <summary>Cria um RectTransform com RawImage colorido, filho do connectionCanvas.</summary>
    private RectTransform CreateLineRect(string name, Color color)
    {
        var go = new GameObject(name);
        go.transform.SetParent(connectionCanvas.transform, false);

        var img = go.AddComponent<RawImage>();
        img.texture       = Texture2D.whiteTexture;  // sempre renderiza
        img.color         = color;
        img.raycastTarget = false;                   // não bloqueia cliques nos próximos itens

        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot     = new Vector2(0.5f, 0.5f);
        return rt;
    }

    /// <summary>Estica um RectTransform de linha entre dois pontos (em coordenadas locais do canvas).</summary>
    private static void StretchLine(RectTransform rt, Vector2 posA, Vector2 posB)
    {
        Vector2 midPoint = (posA + posB) / 2f;
        float distance   = Vector2.Distance(posA, posB);
        float angle      = Mathf.Atan2(posB.y - posA.y, posB.x - posA.x) * Mathf.Rad2Deg;

        rt.anchoredPosition = midPoint;
        rt.sizeDelta        = new Vector2(distance, 6f);
        rt.localRotation    = Quaternion.Euler(0, 0, angle);
    }

    private Vector2 WorldToLocalCanvas(Vector3 worldPos)
        => connectionCanvas.transform.InverseTransformPoint(worldPos);

    // ── Linha-prévia (acompanha o mouse após o primeiro clique) ──────

    private void EnsurePreviewLine()
    {
        if (previewLine != null) return;
        previewLine = CreateLineRect("PreviewLine", new Color(1f, 0.95f, 0.3f, 0.8f));
        previewLine.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (selectedItem == null)
        {
            if (previewLine != null && previewLine.gameObject.activeSelf)
                previewLine.gameObject.SetActive(false);
            return;
        }

        EnsurePreviewLine();
        if (!previewLine.gameObject.activeSelf) previewLine.gameObject.SetActive(true);

        var canvasRT = connectionCanvas.transform as RectTransform;
        Canvas rootCanvas = connectionCanvas.rootCanvas;
        Camera cam = rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay
            ? null
            : rootCanvas.worldCamera;

        Vector2 posA;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvasRT,
            RectTransformUtility.WorldToScreenPoint(cam, selectedItem.transform.position),
            cam, out posA);

        Vector2 posB;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvasRT, Input.mousePosition, cam, out posB);

        StretchLine(previewLine, posA, posB);
    }
}

// ── Estruturas auxiliares ─────────────────────────────────────────

[System.Serializable]
public struct ConnectionPair
{
    public ConnectionItem Left;
    public ConnectionItem Right;
    public ConnectionPair(ConnectionItem l, ConnectionItem r) { Left = l; Right = r; }
}

public enum ConnectionSide { Left, Right }
