using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// NarrationTrigger: ao passar o mouse sobre um botão/ícone,
///  - mostra um balão (tooltip) com o NOME do elemento (sempre), e
///  - toca a narração de voz correspondente (só com a acessibilidade ligada).
///
/// Os nomes batem com o conteúdo dos áudios de narração.
/// </summary>
public class NarrationTrigger : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler
{
    [Tooltip("Chave de narração que será tocada ao passar o mouse")]
    [SerializeField] private NarrationKey narrationKey;
    [SerializeField] private bool   hasAudioKey;   // se toca áudio (tem chave de narração)
    [SerializeField] private string label;         // nome exibido no balão

    // Nome exibido para cada narração (mesmo conteúdo dos áudios).
    private static readonly Dictionary<NarrationKey, string> Names = new Dictionary<NarrationKey, string>
    {
        { NarrationKey.PlayButton,    "Jogar" },
        { NarrationKey.OptionsButton, "Opções" },
        { NarrationKey.QuitButton,    "Sair" },
        { NarrationKey.Volume,        "Volume" },
        { NarrationKey.Accessibility, "Acessibilidade" },
        { NarrationKey.RestrictedArea,"Área do professor" },
        { NarrationKey.NameInput,     "Digite seu nome" },
        { NarrationKey.Phase1Ice,       "Gelo" },
        { NarrationKey.Phase1Water,     "Água" },
        { NarrationKey.Phase1Kettle,    "Vapor" },
        { NarrationKey.Phase1Snowflake, "Neve" },
        { NarrationKey.Phase1River,     "Rio" },
        { NarrationKey.Phase1Cloud,     "Nuvem" },
        { NarrationKey.Phase2TapOff,           "Torneira fechada" },
        { NarrationKey.Phase2TapOn,            "Torneira aberta" },
        { NarrationKey.Phase2Rain,             "Chuva" },
        { NarrationKey.Phase2Watering,         "Regar as plantas" },
        { NarrationKey.Phase2PollutedRiver,    "Rio poluído" },
        { NarrationKey.Phase2Factory,          "Fábrica poluindo" },
        { NarrationKey.Phase2AreaSustainable,    "Sustentável" },
        { NarrationKey.Phase2AreaNonSustainable, "Não sustentável" },
        { NarrationKey.ResultPlayAgain, "Jogar novamente" },
        { NarrationKey.ResultMainMenu,  "Menu" },
        { NarrationKey.HintButton,      "Dica" },
        { NarrationKey.Back,            "Voltar" },
        { NarrationKey.SeeAnswer,       "Ver resposta" },
        { NarrationKey.WatchVideo,      "Ver vídeo" },
    };

    /// <summary>Nome de exibição para uma chave de narração ("" se não houver).</summary>
    public static string NameFor(NarrationKey key) => Names.TryGetValue(key, out var n) ? n : "";

    /// <summary>
    /// Configura narração de voz + nome no balão a partir de uma chave.
    /// </summary>
    public static NarrationTrigger Attach(GameObject target, NarrationKey key)
    {
        var t = Ensure(target);
        if (t == null) return null;
        t.narrationKey = key;
        t.hasAudioKey  = true;
        t.label        = NameFor(key);
        return t;
    }

    /// <summary>
    /// Configura apenas o nome no balão (sem áudio) — para botões que não têm
    /// narração própria (ex.: "Fechar", "Confirmar").
    /// </summary>
    public static NarrationTrigger AttachLabel(GameObject target, string label)
    {
        var t = Ensure(target);
        if (t == null) return null;
        if (!string.IsNullOrEmpty(label)) t.label = label;
        return t;
    }

    private static NarrationTrigger Ensure(GameObject target)
    {
        if (target == null) return null;
        var trigger = target.GetComponent<NarrationTrigger>();
        if (trigger == null) trigger = target.AddComponent<NarrationTrigger>();
        return trigger;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        // Balão com o nome — sempre.
        TooltipUI.Show(label, transform as RectTransform);

        // Narração de voz — só com a acessibilidade ligada.
        if (hasAudioKey && AudioManager.Instance != null && AudioManager.Instance.IsNarrationEnabled())
            AccessibilityManager.Instance?.TriggerNarration(narrationKey);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        TooltipUI.Hide();
    }
}
