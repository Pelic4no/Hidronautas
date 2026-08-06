#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// HidronautasSpriteWizard: Atribui automaticamente os sprites em
/// Assets/Sprites/** aos [SerializeField] dos scripts do jogo.
///
/// USO: menu HIDRONAUTAS > Atribuir Sprites (Auto)
///
/// O wizard percorre todas as cenas do projeto, encontra os managers
/// (Phase1Manager, Phase2Manager, Phase3Manager, HUDController,
/// ResultScreenUI) e preenche cada campo de Sprite conforme o mapa
/// abaixo. Campos que já estão preenchidos são MANTIDOS (nenhum valor
/// existente é sobrescrito).
/// </summary>
public static class HidronautasSpriteWizard
{
    const string SCENES_DIR = "Assets/Scenes/";

    // Mapeamento: nome do campo (em qualquer manager) → nome do arquivo
    // de sprite esperado (sem extensão). A busca acontece em
    // Assets/Sprites/** — qualquer pasta.
    static readonly Dictionary<string, string> FIELD_TO_SPRITE = new Dictionary<string, string>
    {
        // HUD
        { "starFilledSprite",     "estrela" },
        { "starEmptySprite",      "estrela_vazia" },

        // Phase1 — estados da água
        { "spriteGelo",           "imagem_gelo" },
        { "spriteAgua",           "imagem_agua" },
        { "spriteVapor",          "imagem_vapor" },
        { "spriteExemploGelo",    "exemplo_gelo" },
        { "spriteExemploAgua",    "exemplo_agua" },
        { "spriteExemploVapor",   "exemplo_vapor" },

        // Phase2 — sustentabilidade
        { "spriteTorneireFechada",  "exemplo_torneira_fechada" },
        { "spriteRegandoPlanta",    "exemplo_regando_plantas" },
        { "spriteChuvaNatureza",    "exemplo_chuva_natureza" },
        { "spriteTorneiraAberta",   "imagem_torneira_aberta" },
        { "spriteRioPoluido",       "exemplo_rio_poluido" },
        { "spritePoluicaoFabrica",  "imagem_poluicao_fabrica" },

        // Phase3 — quiz (perguntas)
        { "questionSprite1",      "imagem_gelo" },
        { "questionSprite2",      "imagem_vapor" },
        { "questionSprite3",      "imagem_agua" },

        // Phase3 — opções corretas
        { "s1Correct",            "exemplo_gelo" },
        { "s2Correct",            "exemplo_vapor" },
        { "s3Correct",            "exemplo_agua" },

        // Phase3 — opções erradas (placeholder único disponível)
        { "s1Wrong0",             "imagem_errada" },
        { "s1Wrong1",             "imagem_errada" },
        { "s1Wrong2",             "imagem_errada" },
        { "s2Wrong0",             "imagem_errada" },
        { "s2Wrong1",             "imagem_errada" },
        { "s2Wrong2",             "imagem_errada" },
        { "s3Wrong0",             "imagem_errada" },
        { "s3Wrong1",             "imagem_errada" },
        { "s3Wrong2",             "imagem_errada" },

        // Result
        { "trophySprite",         "icone_trofeu" },
    };

    [MenuItem("HIDRONAUTAS/Atribuir Sprites (Auto)")]
    public static void AssignAll()
    {
        EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();

        // 1. Indexa todos os sprites em Assets/Sprites/**
        var spriteByName = IndexAllSprites();
        Debug.Log($"[SpriteWizard] {spriteByName.Count} sprites indexados em Assets/Sprites/**");

        // 2. Para cada cena, carrega, percorre os MonoBehaviours e atribui
        string[] sceneFiles = Directory.GetFiles(SCENES_DIR, "*.unity");
        int totalAssigned = 0;

        foreach (string scenePath in sceneFiles)
        {
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

            int assignedInScene = 0;
            foreach (var go in scene.GetRootGameObjects())
            {
                assignedInScene += AssignInHierarchy(go, spriteByName);
            }

            if (assignedInScene > 0)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                Debug.Log($"[SpriteWizard] {scene.name}: {assignedInScene} campo(s) atribuído(s).");
            }

            totalAssigned += assignedInScene;
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"[SpriteWizard] Concluído — {totalAssigned} campo(s) atribuído(s) em todas as cenas.");
        EditorUtility.DisplayDialog(
            "HIDRONAUTAS — Sprites",
            $"Atribuição concluída.\n\n{totalAssigned} campo(s) preenchido(s).\n\nVerifique o Console para detalhes.",
            "OK");
    }

    static Dictionary<string, Sprite> IndexAllSprites()
    {
        var result = new Dictionary<string, Sprite>();
        string[] guids = AssetDatabase.FindAssets("t:Sprite", new[] { "Assets/Sprites" });
        foreach (string guid in guids)
        {
            string path   = AssetDatabase.GUIDToAssetPath(guid);
            var sprite    = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null) continue;
            string key    = Path.GetFileNameWithoutExtension(path);
            result[key]   = sprite;
        }
        return result;
    }

    static int AssignInHierarchy(GameObject root, Dictionary<string, Sprite> spriteByName)
    {
        int count = 0;
        foreach (var mb in root.GetComponentsInChildren<MonoBehaviour>(true))
        {
            if (mb == null) continue;
            count += AssignSpriteFields(mb, spriteByName);
        }
        return count;
    }

    static int AssignSpriteFields(MonoBehaviour target, Dictionary<string, Sprite> spriteByName)
    {
        var so = new SerializedObject(target);
        var it = so.GetIterator();
        bool enterChildren = true;
        int assigned = 0;

        while (it.NextVisible(enterChildren))
        {
            enterChildren = false;

            if (it.propertyType != SerializedPropertyType.ObjectReference) continue;
            if (it.objectReferenceValue != null) continue; // não sobrescreve
            if (!FIELD_TO_SPRITE.TryGetValue(it.name, out string spriteName)) continue;
            if (!spriteByName.TryGetValue(spriteName, out Sprite sprite)) continue;

            it.objectReferenceValue = sprite;
            assigned++;
            Debug.Log($"[SpriteWizard] {target.GetType().Name}.{it.name} ← {spriteName}.png");
        }

        if (assigned > 0) so.ApplyModifiedPropertiesWithoutUndo();
        return assigned;
    }
}
#endif
