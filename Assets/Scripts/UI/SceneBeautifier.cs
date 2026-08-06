using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// SceneBeautifier: Aplica acabamento visual em runtime a cada cena carregada.
///
/// 1. FUNDO — troca o "BackgroundImage" da cena pelo sprite correto de
///    Resources/UISprites (fases, tela de nome e tela final). O menu é tratado
///    pelo próprio MainMenuUI.
///
/// 2. TEXTOS — realça todos os textos (TMP): opacidade cheia (corrige "apagado"),
///    negrito, tamanho mínimo e CONTORNO PRETO (para destacar sobre os fundos).
///    Nas telas de nome/final os textos ficam amarelos (menos o campo de digitar).
///
/// O realce de texto roda UM FRAME depois do carregamento da cena, porque o
/// contorno precisa do material do TMP — que só é criado quando o texto renderiza
/// pela primeira vez. Aplicar antes disso lançava UnassignedReferenceException.
///
/// É um MonoBehaviour persistente criado automaticamente no início do jogo.
/// </summary>
public class SceneBeautifier : MonoBehaviour
{
    private const float MinFontSize = 22f;
    private static readonly Color Yellow = new Color(1f, 0.92f, 0.16f);

    private static SceneBeautifier instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (instance != null) return;
        var go = new GameObject("SceneBeautifier");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<SceneBeautifier>();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        Apply(SceneManager.GetActiveScene());   // cena inicial já carregada
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Apply(scene);

    private void Apply(Scene scene)
    {
        if (!scene.IsValid()) return;
        ApplyBackground(scene);                          // imediato (sem material)
        StartCoroutine(EnhanceTextsNextFrame(scene));    // após os materiais existirem
    }

    private IEnumerator EnhanceTextsNextFrame(Scene scene)
    {
        yield return null;   // espera o Canvas renderizar uma vez (cria os materiais do TMP)
        if (scene.IsValid() && scene.isLoaded)
        {
            EnhanceTexts(scene);
            EnsureSelectableTooltips(scene);   // nome (tooltip) em todos os botões
        }
    }

    // ── Fundo ────────────────────────────────────────────────────

    private static void ApplyBackground(Scene scene)
    {
        string resource = BackgroundResourceFor(scene.name);
        if (resource == null) return;

        var sprite = Resources.Load<Sprite>(resource);
        if (sprite == null)
        {
            Debug.LogWarning($"[SceneBeautifier] Fundo não encontrado em Resources/{resource}");
            return;
        }

        var bgImg = FindImageByName(scene, "BackgroundImage");
        if (bgImg == null) return;

        bgImg.sprite        = sprite;
        bgImg.color         = Color.white;
        bgImg.type          = Image.Type.Simple;
        bgImg.preserveAspect = false;
    }

    private static string BackgroundResourceFor(string sceneName)
    {
        switch (sceneName)
        {
            case "NameInput": return "UISprites/fundo_final_nome";
            case "Result":    return "UISprites/fundo_final_nome";
            case "Phase1":
            case "Phase2":
            case "Phase3":    return "UISprites/fundo_fase";
            default:          return null;   // MainMenu é tratado pelo MainMenuUI
        }
    }

    // ── Textos ───────────────────────────────────────────────────

    private static void EnhanceTexts(Scene scene)
    {
        bool yellowScene = scene.name == "NameInput" || scene.name == "Result";

        foreach (var root in scene.GetRootGameObjects())
        {
            var texts = root.GetComponentsInChildren<TMP_Text>(true);
            foreach (var t in texts)
            {
                if (t == null) continue;
                string n = t.gameObject.name;

                // Pula placeholders e as próprias cópias de contorno.
                if (n == "Placeholder" || n.Contains("_OutlineCopy")) continue;

                // Cada texto é tratado isoladamente: um texto problemático nunca
                // pode interromper o realce dos demais nem a cena.
                try
                {
                    bool isInputText = n == "Text";   // texto digitado no campo de nome

                    if (t.color.a < 1f)
                    {
                        var c = t.color; c.a = 1f; t.color = c;
                    }

                    t.fontStyle |= FontStyles.Bold;

                    if (!t.enableAutoSizing && t.fontSize < MinFontSize)
                        t.fontSize = MinFontSize;

                    if (isInputText) continue;   // campo de nome fica como está

                    if (yellowScene && n != "TxtError")
                        t.color = Yellow;

                    // Contorno preto (cópias do texto atrás dele) — só em textos visíveis.
                    if (t.gameObject.activeInHierarchy)
                        TextOutline.Apply(t, Color.black);
                }
                catch (System.Exception)
                {
                    // Ignora este texto e segue para os próximos.
                }
            }
        }
    }

    // ── Tooltips em botões/seletores ─────────────────────────────

    // Botões cujo nome também possui áudio de narração.
    private static readonly System.Collections.Generic.Dictionary<string, NarrationKey> KeyByName =
        new System.Collections.Generic.Dictionary<string, NarrationKey>
    {
        { "BtnAccessibility",  NarrationKey.Accessibility },
        { "BtnRestrictedArea", NarrationKey.RestrictedArea },
        { "BtnTeacher",        NarrationKey.RestrictedArea },
        { "SliderVolume",      NarrationKey.Volume },
    };

    // Botões que mostram só o nome (sem áudio próprio).
    private static readonly System.Collections.Generic.Dictionary<string, string> LabelByName =
        new System.Collections.Generic.Dictionary<string, string>
    {
        { "BtnClose",           "Fechar" },
        { "BtnCloseReport",     "Fechar" },
        { "BtnCloseHint",       "Fechar" },
        { "BtnConfirmPassword", "Confirmar" },
        { "BtnGenerateReport",  "Gerar relatório" },
        { "BtnStudent",         "Estudante" },
        { "BtnSkipVideo",       "Pular" },
        { "InputPassword",      "Digite a senha" },
    };

    /// <summary>
    /// Garante que TODO botão/seletor da cena mostre um nome ao passar o mouse.
    /// Elementos que já têm NarrationTrigger (itens, opções, botões do menu…) são
    /// preservados; os demais recebem um nome por mapa ou pelo texto do próprio botão.
    /// </summary>
    private static void EnsureSelectableTooltips(Scene scene)
    {
        foreach (var root in scene.GetRootGameObjects())
        {
            var selectables = root.GetComponentsInChildren<Selectable>(true);
            foreach (var s in selectables)
            {
                if (s == null) continue;
                var go = s.gameObject;
                if (go.GetComponent<NarrationTrigger>() != null) continue;   // já tem nome/narração

                if (KeyByName.TryGetValue(go.name, out var key))
                    NarrationTrigger.Attach(go, key);
                else if (LabelByName.TryGetValue(go.name, out var lbl))
                    NarrationTrigger.AttachLabel(go, lbl);
                else
                {
                    string txt = VisibleLabel(go);
                    if (!string.IsNullOrEmpty(txt)) NarrationTrigger.AttachLabel(go, txt);
                }
            }
        }
    }

    private static string VisibleLabel(GameObject go)
    {
        var t = go.GetComponentInChildren<TMP_Text>(true);
        if (t != null && t.gameObject.activeInHierarchy && !string.IsNullOrWhiteSpace(t.text))
            return t.text;
        return null;
    }

    // ── Helpers ──────────────────────────────────────────────────

    private static Image FindImageByName(Scene scene, string name)
    {
        foreach (var root in scene.GetRootGameObjects())
        {
            var images = root.GetComponentsInChildren<Image>(true);
            foreach (var img in images)
                if (img.gameObject.name == name) return img;
        }
        return null;
    }
}
