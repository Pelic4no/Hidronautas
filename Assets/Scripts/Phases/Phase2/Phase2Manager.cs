using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Phase2Manager: Gerencia a Fase 2 — "Separe as Imagens Sustentáveis e Não Sustentáveis".
///
/// FLUXO:
/// 1. 6 imagens aparecem na área central azul (misturadas).
/// 2. Jogador arrasta cada imagem para o lado correto:
///    - Verde (#00bf63) = Sustentável
///    - Vermelho (#ff3131) = Não Sustentável
/// 3. Ao colocar todos os 6 itens corretamente, avança para a Fase 3.
///
/// ESTRUTURA DA CENA "Phase2":
/// - Canvas
///   - BackgroundImage          ← [QUADRO_FUNDO] - Image
///   - TxtInstruction           ← "SEPARE AS IMAGENS..." - TMP_Text
///   - ExampleGifImage          ← Gif mostrando drag & drop - RawImage (TODO: gif)
///   - MainBoard                ← Quadro principal (#cde6f5)
///     - ZoneSustainable        ← Painel verde esquerdo - DropZone (Sustainable)
///       - TxtSustainable       ← "SUSTENTÁVEL" - TMP_Text
///     - ZoneCenter             ← Área central azul com os itens soltos
///       - DragItem0..5         ← 6x DraggableItem
///     - ZoneNonSustainable     ← Painel vermelho direito - DropZone (NonSustainable)
///       - TxtNonSustainable    ← "NÃO SUSTENTÁVEL" - TMP_Text
///   - HintPanel                ← Painel de dica
///     - HintItemImage          ← Imagem do item + fundo verde
///     - BtnCloseHint           ← Fechar dica
///   - HUDPrefab                ← HUD com barra de tempo
/// </summary>
public class Phase2Manager : MonoBehaviour
{
    // ── Drop Zones ───────────────────────────────────────────────
    [Header("Zonas de Drop")]
    [SerializeField] private DropZone zoneSustainable;
    [SerializeField] private DropZone zoneNonSustainable;

    // ── Itens Arrastáveis ────────────────────────────────────────
    [Header("Itens Sustentáveis")]
    [SerializeField] private DraggableItem itemTorneireFechada;    // TODO: sprite
    [SerializeField] private DraggableItem itemRegandoPlanta;      // TODO: sprite
    [SerializeField] private DraggableItem itemChuvaNatureza;      // TODO: sprite

    [Header("Itens Não Sustentáveis")]
    [SerializeField] private DraggableItem itemTorneiraAberta;     // TODO: sprite
    [SerializeField] private DraggableItem itemRioPoluido;         // TODO: sprite
    [SerializeField] private DraggableItem itemPoluicaoFabrica;    // TODO: sprite

    // ── Sprites ──────────────────────────────────────────────────
    // Carregadas automaticamente em runtime de Assets/Resources/Phase2Sprites/.
    // Os campos do Inspector são opcionais: se preenchidos, sobrescrevem o autoload.
    [Header("Sprites (opcional — autoload de Resources/Phase2Sprites)")]
    [SerializeField] private Sprite spriteTorneireFechada;
    [SerializeField] private Sprite spriteRegandoPlanta;
    [SerializeField] private Sprite spriteChuvaNatureza;
    [SerializeField] private Sprite spriteTorneiraAberta;
    [SerializeField] private Sprite spriteRioPoluido;
    [SerializeField] private Sprite spritePoluicaoFabrica;

    private const string SpritesResourcePath = "Phase2Sprites/";

    // ── Dica ─────────────────────────────────────────────────────
    [Header("Dica")]
    [SerializeField] private GameObject hintPanel;
    [SerializeField] private Image hintItemImage;            // Mostra [IMAGEM_TORNEIRA_FECHADA]
    [SerializeField] private Image hintBackgroundImage;      // Fundo verde
    [SerializeField] private Button btnCloseHint;

    // ── HUD ──────────────────────────────────────────────────────
    [Header("HUD")]
    [SerializeField] private HUDController hud;

    // ── Estado ───────────────────────────────────────────────────
    private int correctlyPlacedCount = 0;
    private int totalItems = 6; // atualizado dinamicamente em SetupItems

    // Mapeamento: DraggableItem → tipo correto
    private Dictionary<DraggableItem, DraggableItem.ItemType> itemTypes;

    // ─────────────────────────────────────────────────────────────
    private void Start()
    {
        // Cada fase tem tempo e pontuação próprios — reinicia o timer no início.
        ScoreManager.Instance?.StartTimer();

        LoadSpritesFromResources();
        SetupItems();
        SetupDropZones();
        ShrinkMainBoard();
        // Após reduzir o MainBoard precisamos reescalar/reposicionar os itens, pois
        // a cena os deixa em ±150 (130x130) — dimensões que vazam do ZoneCenter quando
        // o quadro encolhe (ZoneCenter passa de ~466 para ~364 de largura).
        ResizeAndPlaceItemsProportional();
        SetupExampleGif();

        hintPanel?.SetActive(false);
        btnCloseHint?.onClick.AddListener(() => hintPanel?.SetActive(false));

        BuildItemSpriteMap();
        SetupHintQuadro();
        hud?.SetHintCallback(OnHintButton);

        SetupItemNarration();

        // Quadro com cantos arredondados + contorno preto (e zonas arredondadas).
        StyleMainBoard();

        // Troca os textos "SUSTENTÁVEL/NÃO SUSTENTÁVEL" pelos sprites água feliz/doente.
        ReplaceZoneLabels();

        // Cria e exibe o quadro de vídeo introdutório da fase
        SetupIntroVideo();
    }

    /// <summary>Cantos arredondados + contorno preto no quadro; zonas também arredondadas.</summary>
    private void StyleMainBoard()
    {
        var board = FindGameObjectInSceneByName("MainBoard");
        if (board != null)
        {
            var img = board.GetComponent<Image>();
            if (img != null)
            {
                img.sprite = UIShapes.GetRoundedRectWithBorderSprite();
                img.type   = Image.Type.Sliced;
                img.color  = new Color(0.8f, 0.9f, 0.96f, 1f);   // #cde6f5 (a borda do sprite é preta)
            }
        }
        RoundZone(zoneSustainable);
        RoundZone(zoneNonSustainable);
    }

    private static void RoundZone(DropZone zone)
    {
        if (zone == null) return;
        var img = zone.GetComponent<Image>();
        if (img == null) return;
        Color keep = img.color;
        img.sprite = UIShapes.GetRoundedRectSprite();
        img.type   = Image.Type.Sliced;
        img.color  = keep;   // preserva o verde/vermelho da zona
    }

    /// <summary>Esconde os textos das zonas e mostra os sprites água feliz/doente no topo.</summary>
    private void ReplaceZoneLabels()
    {
        ReplaceZoneLabelWithSprite(zoneSustainable,    "TxtSustainable",    "Phase2Sprites/agua_feliz");
        ReplaceZoneLabelWithSprite(zoneNonSustainable, "TxtNonSustainable", "Phase2Sprites/agua_doente");
    }

    private static void ReplaceZoneLabelWithSprite(DropZone zone, string labelName, string spritePath)
    {
        if (zone == null) return;

        var labelT = zone.transform.Find(labelName);
        if (labelT != null) labelT.gameObject.SetActive(false);

        var sprite = Resources.Load<Sprite>(spritePath);
        if (sprite == null) return;

        var imgTr = zone.transform.Find("ZoneLabelImage") as RectTransform;
        Image img;
        if (imgTr == null)
        {
            var go = new GameObject("ZoneLabelImage", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(zone.transform, false);
            imgTr = (RectTransform)go.transform;
            imgTr.anchorMin = new Vector2(0.5f, 1f);
            imgTr.anchorMax = new Vector2(0.5f, 1f);
            imgTr.pivot     = new Vector2(0.5f, 1f);
            imgTr.anchoredPosition = new Vector2(0f, -12f);
            imgTr.sizeDelta = new Vector2(150f, 150f);
            img = go.GetComponent<Image>();
        }
        else img = imgTr.GetComponent<Image>();

        img.sprite = sprite;
        img.color = Color.white;
        img.preserveAspect = true;
        img.raycastTarget = false;
    }

    /// <summary>
    /// Narração de acessibilidade ao passar o mouse em cada item arrastável e nas
    /// duas zonas de drop (só toca com a acessibilidade ligada). Dica e voltar são
    /// configurados pelo HUD e pelo PhaseReturnSetup, respectivamente.
    /// </summary>
    private void SetupItemNarration()
    {
        NarrationTrigger.Attach(itemTorneireFechada?.gameObject, NarrationKey.Phase2TapOff);          // torneira desligada
        NarrationTrigger.Attach(itemTorneiraAberta?.gameObject,  NarrationKey.Phase2TapOn);           // torneira ligada
        NarrationTrigger.Attach(itemChuvaNatureza?.gameObject,   NarrationKey.Phase2Rain);            // chuva
        NarrationTrigger.Attach(itemRegandoPlanta?.gameObject,   NarrationKey.Phase2Watering);        // planta sendo regada
        NarrationTrigger.Attach(itemRioPoluido?.gameObject,      NarrationKey.Phase2PollutedRiver);   // rio poluído
        NarrationTrigger.Attach(itemPoluicaoFabrica?.gameObject, NarrationKey.Phase2Factory);         // fábrica poluindo

        NarrationTrigger.Attach(zoneSustainable?.gameObject,    NarrationKey.Phase2AreaSustainable);
        NarrationTrigger.Attach(zoneNonSustainable?.gameObject, NarrationKey.Phase2AreaNonSustainable);
    }

    /// <summary>
    /// Reescala e reposiciona os 6 itens arrastáveis em grid 3×2 dentro do ZoneCenter,
    /// proporcional ao MainBoard reduzido. Sem isto os itens permanecem nos offsets
    /// originais (±150 com 130×130) e vazam para as zonas verde/vermelha.
    ///
    /// ZoneCenter pós-shrink: ~364×430 (34% × 100% de 1100×440, menos sizeDelta -10).
    /// Posições ±115/±110 com 100×100 → extensão ±165 horizontal e ±160 vertical,
    /// margem confortável dentro do ZoneCenter.
    /// </summary>
    private void ResizeAndPlaceItemsProportional()
    {
        const float colX = 115f;
        const float rowY = 110f;
        const float itemSize = 100f;

        // Ordem: top-row (esq → dir), depois bottom-row (esq → dir). Mantém a mesma
        // distribuição visual da cena original (esq/mid/dir × topo/baixo).
        var slots = new (DraggableItem item, float x, float y)[]
        {
            (itemTorneireFechada, -colX,  rowY),
            (itemTorneiraAberta,   0f,    rowY),
            (itemChuvaNatureza,    colX,  rowY),
            (itemRioPoluido,      -colX, -rowY),
            (itemRegandoPlanta,    0f,   -rowY),
            (itemPoluicaoFabrica,  colX, -rowY),
        };

        foreach (var (item, x, y) in slots)
        {
            if (item == null) continue;
            var rt = item.transform as RectTransform;
            if (rt == null) continue;

            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot     = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(itemSize, itemSize);
            rt.anchoredPosition = new Vector2(x, y);

            // DraggableItem.Start() captura a posição original para o reset em drops
            // inválidos. Como a ordem de Start entre scripts não é determinística,
            // forçamos a recaptura para garantir que o reset volte para esta nova
            // posição (e não para a posição baked da cena).
            item.RefreshOriginalPosition();
        }
    }

    /// <summary>
    /// A cena vem com MainBoard em 1400x600 centrado em y=-20. Reduzimos para 1100x440
    /// em y=-30 para abrir espaço acima para o GIF (sem encostar) e ainda manter o
    /// quadro bem dimensionado para jogar.
    /// </summary>
    private void ShrinkMainBoard()
    {
        var board = FindGameObjectInSceneByName("MainBoard");
        if (board == null) return;
        var rt = board.GetComponent<RectTransform>();
        if (rt == null) return;
        rt.sizeDelta = new Vector2(1100f, 440f);
        // Mais para baixo para não encostar no GIF de exemplo no topo.
        rt.anchoredPosition = new Vector2(0f, -95f);
    }

    // ── GIF Exemplo ──────────────────────────────────────────────

    /// <summary>
    /// Substitui o GameObject "GifExamplePlaceholder" (TMP_Text com "[GIF EXEMPLO DRAG & DROP]")
    /// por um Image + UIGifPlayer que reproduz Resources/Phase2Sprites/Gif2Frames em loop.
    /// </summary>
    private void SetupExampleGif()
    {
        GameObject placeholder = FindGameObjectInSceneByName("GifExamplePlaceholder");
        if (placeholder == null)
        {
            Debug.LogWarning("[Phase2Manager] GifExamplePlaceholder não encontrado na cena.");
            return;
        }

        // Remove o TMP_Text "[GIF EXEMPLO DRAG & DROP]" e qualquer Image antigo para
        // liberar o CanvasRenderer (apenas um Graphic pode renderizar por GameObject).
        var tmp = placeholder.GetComponent<TMP_Text>();
        if (tmp != null) DestroyImmediate(tmp);

        var oldImage = placeholder.GetComponent<Image>();
        if (oldImage != null) DestroyImmediate(oldImage);

        var raw = placeholder.GetComponent<RawImage>();
        if (raw == null) raw = placeholder.AddComponent<RawImage>();
        raw.raycastTarget = false;
        raw.color = Color.white;

        // Ancora o GIF no TOPO do canvas (igual ao TxtInstruction) para acompanhar
        // o título em qualquer aspect ratio. O título tem 70 de altura (anchoredY=-10,
        // pivot top), terminando em canvas_top-80. O GIF entra logo abaixo, com folga,
        // de modo que nunca cubra o título nem o MainBoard (cujo topo está em y=+190).
        // Tamanho 480x240 mantém o aspecto 2:1 dos frames (400x200): topo em
        // canvas_top-90 (+450) e base em +210, ~20px acima do MainBoard (topo +190).
        var rt = placeholder.GetComponent<RectTransform>();
        if (rt != null)
        {
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot     = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(480f, 240f);
            rt.anchoredPosition = new Vector2(0f, -90f);
        }

        placeholder.SetActive(true);

        var player = placeholder.GetComponent<UIGifPlayer>();
        if (player == null) player = placeholder.AddComponent<UIGifPlayer>();
        player.SetFramesPath("Phase2Sprites/Gif2Frames");
    }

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

    // ── Carregamento de Sprites (Resources) ──────────────────────

    private void LoadSpritesFromResources()
    {
        if (spriteTorneireFechada == null) spriteTorneireFechada = LoadFirstSprite("torneira_fechada");
        if (spriteRegandoPlanta   == null) spriteRegandoPlanta   = LoadFirstSprite("regando_planta");
        if (spriteChuvaNatureza   == null) spriteChuvaNatureza   = LoadFirstSprite("chuva_natureza");
        if (spriteTorneiraAberta  == null) spriteTorneiraAberta  = LoadFirstSprite("torneira_aberta");
        if (spriteRioPoluido      == null) spriteRioPoluido      = LoadFirstSprite("rio_poluido");
        if (spritePoluicaoFabrica == null) spritePoluicaoFabrica = LoadFirstSprite("poluicao_fabrica");
    }

    private static Sprite LoadFirstSprite(string fileName)
    {
        string path = SpritesResourcePath + fileName;
        var single = Resources.Load<Sprite>(path);
        if (single != null) return single;

        var all = Resources.LoadAll<Sprite>(path);
        if (all != null && all.Length > 0) return all[0];

        Debug.LogWarning($"[Phase2Manager] Sprite não encontrado em Resources/{path}");
        return null;
    }

    // ── Setup ────────────────────────────────────────────────────

    private void SetupItems()
    {
        // Configura sprites e tipos via DraggableItem.Setup
        itemTorneireFechada?.Setup(spriteTorneireFechada, DraggableItem.ItemType.Sustainable);
        itemRegandoPlanta?.Setup(spriteRegandoPlanta,     DraggableItem.ItemType.Sustainable);
        itemChuvaNatureza?.Setup(spriteChuvaNatureza,     DraggableItem.ItemType.Sustainable);
        itemTorneiraAberta?.Setup(spriteTorneiraAberta,   DraggableItem.ItemType.NonSustainable);
        itemRioPoluido?.Setup(spriteRioPoluido,           DraggableItem.ItemType.NonSustainable);
        itemPoluicaoFabrica?.Setup(spritePoluicaoFabrica, DraggableItem.ItemType.NonSustainable);

        // Aplica visualmente o sprite + oculta o "Label" filho (texto baked com o nome)
        ApplyItemVisual(itemTorneireFechada, spriteTorneireFechada);
        ApplyItemVisual(itemRegandoPlanta,   spriteRegandoPlanta);
        ApplyItemVisual(itemChuvaNatureza,   spriteChuvaNatureza);
        ApplyItemVisual(itemTorneiraAberta,  spriteTorneiraAberta);
        ApplyItemVisual(itemRioPoluido,      spriteRioPoluido);
        ApplyItemVisual(itemPoluicaoFabrica, spritePoluicaoFabrica);

        // Mapa de tipos corretos — ignora itens não atribuídos no Inspector
        itemTypes = new Dictionary<DraggableItem, DraggableItem.ItemType>();
        void AddItem(DraggableItem item, DraggableItem.ItemType type)
        {
            if (item != null) itemTypes[item] = type;
        }
        AddItem(itemTorneireFechada, DraggableItem.ItemType.Sustainable);
        AddItem(itemRegandoPlanta,   DraggableItem.ItemType.Sustainable);
        AddItem(itemChuvaNatureza,   DraggableItem.ItemType.Sustainable);
        AddItem(itemTorneiraAberta,  DraggableItem.ItemType.NonSustainable);
        AddItem(itemRioPoluido,      DraggableItem.ItemType.NonSustainable);
        AddItem(itemPoluicaoFabrica, DraggableItem.ItemType.NonSustainable);

        // Total real de itens configurados (pode ser menos que 6 se algum não foi atribuído)
        totalItems = itemTypes.Count;

        // Registra callback de drop em todos os itens
        foreach (var item in itemTypes.Keys)
            item.SetDropCallback(OnItemDroppedOnType);
    }

    /// <summary>
    /// Aplica sprite + cor branca + preserveAspect direto no Image do item, e desativa
    /// o filho "Label" (TextMeshPro com o nome do item, ex.: "ChuvaNatureza") embutido
    /// na cena por cima do quadrado.
    /// </summary>
    private static void ApplyItemVisual(DraggableItem item, Sprite sprite)
    {
        if (item == null) return;

        var img = item.GetComponent<Image>();
        if (img != null && sprite != null)
        {
            img.sprite          = sprite;
            img.color           = Color.white;
            img.preserveAspect  = true;
        }

        var labelT = item.transform.Find("Label");
        if (labelT != null) labelT.gameObject.SetActive(false);
    }

    private void SetupDropZones()
    {
        zoneSustainable?.SetDropCallback(OnItemDropped);
        zoneNonSustainable?.SetDropCallback(OnItemDropped);
    }

    // ── Lógica de Drop ───────────────────────────────────────────

    private void OnItemDropped(DraggableItem item, DropZone zone)
    {
        if (item == null || item.IsPlaced) return;

        bool isCorrect = IsCorrectZone(item, zone.ZoneType);

        if (isCorrect)
        {
            // Correto!
            AudioManager.Instance?.PlaySFX(SFXType.Correct);
            item.PlaceInZone(zone.transform, zone.ZoneType);
            item.SetPlaced(true);
            correctlyPlacedCount++;

            CheckPhaseComplete();
        }
        else
        {
            // Errado — feedback visual e retorna à posição
            AudioManager.Instance?.PlaySFX(SFXType.Wrong);
            ScoreManager.Instance?.RegisterMistake();
            StartCoroutine(FlashItemWrong(item));
        }
    }

    // Sobrecarga chamada diretamente pelo DraggableItem (via callback interno)
    private void OnItemDroppedOnType(DraggableItem item, DropZoneType zoneType)
    {
        // Esta versão é acionada pelo DraggableItem diretamente — não usada nesta implementação.
        // A lógica principal está em OnItemDropped(DraggableItem, DropZone).
    }

    private bool IsCorrectZone(DraggableItem item, DropZoneType zoneType)
    {
        if (!itemTypes.TryGetValue(item, out DraggableItem.ItemType correctType))
            return false;

        return (correctType == DraggableItem.ItemType.Sustainable    && zoneType == DropZoneType.Sustainable) ||
               (correctType == DraggableItem.ItemType.NonSustainable && zoneType == DropZoneType.NonSustainable);
    }

    private IEnumerator FlashItemWrong(DraggableItem item)
    {
        Image img = item.GetComponent<Image>();
        if (img != null)
        {
            Color original = img.color;
            img.color = new Color(1f, 0.3f, 0.3f);
            yield return new WaitForSeconds(0.5f);
            img.color = original;
        }
    }

    private void CheckPhaseComplete()
    {
        if (correctlyPlacedCount >= totalItems)
        {
            StartCoroutine(CompletePhase());
        }
    }

    private IEnumerator CompletePhase()
    {
        int stars    = ScoreManager.Instance?.StopAndGetStars() ?? 1;
        float time   = ScoreManager.Instance?.GetElapsedTime() ?? 0f;
        int mistakes = ScoreManager.Instance?.GetTotalMistakes() ?? 0;
        GameManager.Instance?.CompletePhase(2, stars, time, mistakes, hintUsed);

        AudioManager.Instance?.PlaySFX(SFXType.PhaseComplete);

        yield return new WaitForSeconds(1.5f);

        GameManager.Instance?.GoToPhase3();
    }

    // ── Vídeo (quadro construído em runtime) ─────────────────────

    private PhaseVideoController videoController;

    private void SetupIntroVideo()
    {
        videoController = PhaseVideoController.Create("Videos/VideoFase2", OnVideoClosed);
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
        ScoreManager.Instance?.ResumeTimer();
    }

    // ── Dica inteligente ─────────────────────────────────────────

    // Sprite de cada item arrastável, para montar a dica dinamicamente.
    private Dictionary<DraggableItem, Sprite> itemSprites;

    private void BuildItemSpriteMap()
    {
        itemSprites = new Dictionary<DraggableItem, Sprite>();
        void Add(DraggableItem item, Sprite sprite) { if (item != null) itemSprites[item] = sprite; }
        Add(itemTorneireFechada, spriteTorneireFechada);
        Add(itemRegandoPlanta,   spriteRegandoPlanta);
        Add(itemChuvaNatureza,   spriteChuvaNatureza);
        Add(itemTorneiraAberta,  spriteTorneiraAberta);
        Add(itemRioPoluido,      spriteRioPoluido);
        Add(itemPoluicaoFabrica, spritePoluicaoFabrica);
    }

    // Item escolhido na 1ª dica — da 2ª vez em diante a dica é sempre a mesma.
    private DraggableItem lockedHintItem;
    private bool hintUsed;   // se a dica foi usada na fase (para o relatório)

    /// <summary>
    /// Mostra a dica. 1ª vez na fase: sorteia um item AINDA não colocado e o "trava".
    /// Da 2ª vez em diante: mostra sempre esse mesmo item. O fundo fica na cor da
    /// zona correta (verde = sustentável, vermelho = não). Disponível o tempo todo.
    /// </summary>
    private void OnHintButton()
    {
        if (hintPanel == null || itemTypes == null) return;

        hintUsed = true;
        if (lockedHintItem == null)
            lockedHintItem = PickPendingItem();
        if (lockedHintItem == null) { hintPanel.SetActive(true); return; }

        bool sustainable = itemTypes.TryGetValue(lockedHintItem, out var t)
                           && t == DraggableItem.ItemType.Sustainable;
        if (hintBackgroundImage != null)
            hintBackgroundImage.color = sustainable
                ? new Color(0f, 0.75f, 0.39f)   // #00bf63 verde
                : new Color(1f, 0.19f, 0.19f);  // #ff3131 vermelho

        Sprite sprite = (itemSprites != null && itemSprites.TryGetValue(lockedHintItem, out var s)) ? s : null;
        if (hintItemImage != null && sprite != null)
        {
            hintItemImage.sprite         = sprite;
            hintItemImage.color          = Color.white;
            hintItemImage.preserveAspect = true;
        }

        hintPanel.SetActive(true);
    }

    /// <summary>Sorteia um item ainda não colocado (nunca um que o jogador já posicionou).</summary>
    private DraggableItem PickPendingItem()
    {
        var pending = new List<DraggableItem>();
        foreach (var kv in itemTypes)
            if (kv.Key != null && !kv.Key.IsPlaced) pending.Add(kv.Key);

        if (pending.Count > 0) return pending[Random.Range(0, pending.Count)];

        foreach (var kv in itemTypes) return kv.Key; // fallback defensivo
        return null;
    }

    /// <summary>Botão de play AZUL dentro do quadro de dica: reabre o vídeo da fase.</summary>
    private void OnHintPlayPressed()
    {
        hintPanel?.SetActive(false);
        ShowVideoQuadro();
    }

    /// <summary>
    /// Aumenta o quadro de dica e adiciona o botão de play azul (ver vídeo) dentro
    /// dele, reposicionando os elementos para tudo caber.
    /// </summary>
    private void SetupHintQuadro()
    {
        if (hintPanel == null) return;

        var rt = hintPanel.transform as RectTransform;
        if (rt != null) rt.sizeDelta = new Vector2(520f, 500f);

        MoveHintChild("TxtHintTitle",   new Vector2(0f, 210f));
        MoveHintChild("HintBackground", new Vector2(0f, 50f));

        // Na dica, mostra só o ícone + o fundo (verde/vermelho): esconde o rótulo de texto.
        if (hintItemImage != null)
        {
            var lbl = hintItemImage.transform.Find("HintItemLabel");
            if (lbl != null) lbl.gameObject.SetActive(false);
        }

        PhaseVideoController.CreateBluePlayButton(
            hintPanel.transform, new Vector2(0f, -120f), new Vector2(140f, 140f), OnHintPlayPressed);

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
}
