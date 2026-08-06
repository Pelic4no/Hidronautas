using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// AccessibilityManager: Gerencia o sistema de acessibilidade do jogo.
/// Quando ativado, ao passar o mouse sobre elementos de UI,
/// uma narração em áudio descreve o elemento.
///
/// USO:
/// Adicione o componente NarrationTrigger em qualquer objeto de UI
/// que precise de narração, e defina a chave NarrationKey correspondente.
/// </summary>
public class AccessibilityManager : MonoBehaviour
{
    // ── Singleton ────────────────────────────────────────────────
    public static AccessibilityManager Instance { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    /// <summary>
    /// Toca a narração associada a uma chave, se a narração estiver habilitada.
    /// </summary>
    public void TriggerNarration(NarrationKey key)
    {
        AudioManager.Instance?.PlayNarration(key);
    }

    /// <summary>
    /// Interrompe narração em andamento.
    /// </summary>
    public void StopNarration()
    {
        AudioManager.Instance?.StopNarration();
    }
}
