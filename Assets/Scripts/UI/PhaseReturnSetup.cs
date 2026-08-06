using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Cria automaticamente um botão de "Retornar ao Menu" no canto superior
/// esquerdo de cada cena de fase. Usa o sprite Resources/UISprites/return.
///
/// Quando o jogador clica:
/// - Para o timer (pausa).
/// - Volta ao menu sem registrar a fase atual como concluída.
/// - O relatório do professor mostrará "Não completou" se sair na Fase 1
///   ou "Completou parcialmente" se sair em fases posteriores
///   (a lógica já existe em PlayerData.GetStatusText()).
/// </summary>
public static class PhaseReturnSetup
{
    private const string ButtonName = "BtnReturnToMenu_Auto";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void RegisterCallback()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void OnFirstLoad()
    {
        TryAddToScene(SceneManager.GetActiveScene());
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        TryAddToScene(scene);
    }

    private static void TryAddToScene(Scene scene)
    {
        if (!IsPhaseScene(scene.name)) return;
        AddReturnButtonToScene(scene);
    }

    private static bool IsPhaseScene(string sceneName)
    {
        switch (sceneName)
        {
            case "Phase1":
            case "Phase2":
            case "Phase3":
            case "ClonePhase1":
            case "ClonePhase2":
                return true;
            default:
                return false;
        }
    }

    private static void AddReturnButtonToScene(Scene scene)
    {
        // Procura primeiro um canvas chamado "MainCanvas"; senão qualquer canvas Overlay/ScreenSpaceCamera
        Canvas mainCanvas = null;
        Canvas fallback = null;
        foreach (var root in scene.GetRootGameObjects())
        {
            var canvases = root.GetComponentsInChildren<Canvas>(true);
            foreach (var c in canvases)
            {
                if (c.renderMode == RenderMode.WorldSpace) continue;
                if (c.gameObject.name == "MainCanvas") { mainCanvas = c; break; }
                if (fallback == null) fallback = c;
            }
            if (mainCanvas != null) break;
        }
        if (mainCanvas == null) mainCanvas = fallback;
        if (mainCanvas == null) return;

        // Já existe? (para não duplicar em recargas)
        var existing = mainCanvas.transform.Find(ButtonName);
        if (existing != null) return;

        Sprite returnSprite = Resources.Load<Sprite>("UISprites/return");

        // Cria o GameObject do botão
        var go = new GameObject(ButtonName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        go.transform.SetParent(mainCanvas.transform, false);

        var rt = (RectTransform)go.transform;
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot     = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(15f, -15f);
        rt.sizeDelta        = new Vector2(64f, 64f);

        var img = go.GetComponent<Image>();
        if (returnSprite != null)
        {
            img.sprite = returnSprite;
            img.color  = Color.white;
        }
        else
        {
            // Fallback visual (sem sprite): retângulo opaco para não ficar invisível
            img.color = new Color(0.85f, 0.85f, 0.85f, 0.9f);
        }
        img.preserveAspect = true;
        img.raycastTarget  = true;

        // Garante que fique acima de outros elementos do canvas
        go.transform.SetAsLastSibling();

        var btn = go.GetComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(OnReturnClicked);

        // Narração "voltar" ao passar o mouse (só toca com a acessibilidade ligada)
        NarrationTrigger.Attach(go, NarrationKey.Back);
    }

    private static void OnReturnClicked()
    {
        AudioManager.Instance?.PlaySFX(SFXType.ButtonClick);
        // Pausa o timer para evitar que continue rodando enquanto está no menu
        ScoreManager.Instance?.PauseTimer();
        GameManager.Instance?.GoToMainMenu();
    }
}
