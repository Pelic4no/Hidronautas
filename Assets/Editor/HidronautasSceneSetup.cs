#if UNITY_EDITOR
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.Video;

/// <summary>
/// Configura todas as cenas do HIDRONAUTAS via menu do Editor.
/// Menu: HIDRONAUTAS > Configurar Todas as Cenas
///
/// Execute UMA VEZ após abrir o projeto para montar toda a hierarquia de UI.
/// Pode re-executar individualmente por cena sem afetar as demais.
/// </summary>
public static class HidronautasSceneSetup
{
    const string SCENES = "Assets/Scenes/";

    // ─── Menu Principal ──────────────────────────────────────────────────────

    [MenuItem("HIDRONAUTAS/Configurar Todas as Cenas")]
    public static void SetupAll()
    {
        EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
        AddScenesToBuildSettings();
        SetupMainMenuScene();
        SetupNameInputScene();
        SetupPhase1Scene();
        SetupPhase2Scene();
        SetupPhase3Scene();
        SetupResultScene();
        SetupClonePhase1Scene();
        SetupClonePhase2Scene();
        EditorSceneManager.OpenScene(SCENES + "MainMenu.unity");
        Debug.Log("[HIDRONAUTAS] Todas as cenas configuradas com sucesso!");
    }

    [MenuItem("HIDRONAUTAS/Cenas Individuais/MainMenu")]
    static void MenuMain()       { SetupMainMenuScene(); }
    [MenuItem("HIDRONAUTAS/Cenas Individuais/NameInput")]
    static void MenuName()       { SetupNameInputScene(); }
    [MenuItem("HIDRONAUTAS/Cenas Individuais/Phase1")]
    static void MenuP1()         { SetupPhase1Scene(); }
    [MenuItem("HIDRONAUTAS/Cenas Individuais/Phase2")]
    static void MenuP2()         { SetupPhase2Scene(); }
    [MenuItem("HIDRONAUTAS/Cenas Individuais/Phase3")]
    static void MenuP3()         { SetupPhase3Scene(); }
    [MenuItem("HIDRONAUTAS/Cenas Individuais/Result")]
    static void MenuResult()     { SetupResultScene(); }
    [MenuItem("HIDRONAUTAS/Cenas Individuais/ClonePhase1")]
    static void MenuClone1()     { SetupClonePhase1Scene(); }
    [MenuItem("HIDRONAUTAS/Cenas Individuais/ClonePhase2")]
    static void MenuClone2()     { SetupClonePhase2Scene(); }

    // ─── Build Settings ──────────────────────────────────────────────────────

    static void AddScenesToBuildSettings()
    {
        var names = new[] { "MainMenu","NameInput","Phase1","Phase2","Phase3","Result","ClonePhase1","ClonePhase2" };
        var list  = new List<EditorBuildSettingsScene>();
        foreach (var n in names)
        {
            string path = SCENES + n + ".unity";
            if (System.IO.File.Exists(path))
                list.Add(new EditorBuildSettingsScene(path, true));
        }
        EditorBuildSettings.scenes = list.ToArray();
        Debug.Log("[HIDRONAUTAS] Build Settings atualizado.");
    }

    // ═════════════════════════════════════════════════════════════════════════
    // CENA: MainMenu
    // ═════════════════════════════════════════════════════════════════════════
    static void SetupMainMenuScene()
    {
        var scene = OpenAndClear("MainMenu");
        MakeCamera();
        MakeEventSystem();
        MakeManagers();                        // singletons DontDestroyOnLoad

        var canvas = MakeCanvas("MainCanvas");
        var ct     = canvas.transform;

        // Fundo
        var bg = MakeImage(ct, "BackgroundImage", new Color(0.1f, 0.3f, 0.5f));
        Stretch(bg.gameObject);

        // Título placeholder
        var titleGO = MakeImage(ct, "TitleImage", new Color(0f, 0.55f, 0.75f));
        Center(titleGO.gameObject, new Vector2(0, 340), new Vector2(600, 110));
        MakeTMP(titleGO.transform, "TitleText", "HIDRONAUTAS", 52, Color.white);
        Stretch(titleGO.transform.GetChild(0).gameObject);

        // BtnQuit (canto superior esquerdo, pequeno)
        var btnQuit = MakeButton(ct, "BtnQuit", "✕", new Color(0.7f, 0.1f, 0.1f));
        var bqR     = RT(btnQuit.gameObject);
        bqR.anchorMin = bqR.anchorMax = new Vector2(0, 1);
        bqR.pivot     = new Vector2(0, 1);
        bqR.anchoredPosition = new Vector2(8, -8);
        bqR.sizeDelta = new Vector2(55, 55);

        // BtnPlay
        var btnPlay = MakeButton(ct, "BtnPlay", "▶  JOGAR", new Color(0.1f, 0.6f, 0.2f));
        Center(btnPlay.gameObject, new Vector2(0, 60), new Vector2(260, 90));

        // BtnOptions
        var btnOptions = MakeButton(ct, "BtnOptions", "⚙  OPÇÕES", new Color(0.2f, 0.4f, 0.7f));
        Center(btnOptions.gameObject, new Vector2(0, -60), new Vector2(260, 90));

        // ── Painel de Opções ────────────────────────────────────────
        var optPanel = MakePanel(ct, "OptionsPanel", new Color(0.08f, 0.08f, 0.15f, 0.97f));
        optPanel.SetActive(false);
        Center(optPanel, new Vector2(0, 0), new Vector2(720, 580));
        var optT = optPanel.transform;

        MakeTMP(optT, "TxtOpcoesTitle", "OPÇÕES", 34, Color.white);
        Center(optT.GetChild(0).gameObject, new Vector2(0, 250), new Vector2(600, 50));

        var btnClose = MakeButton(optT, "BtnClose", "✕", new Color(0.6f, 0.1f, 0.1f));
        var bcR = RT(btnClose.gameObject);
        bcR.anchorMin = bcR.anchorMax = new Vector2(1, 1);
        bcR.pivot     = new Vector2(1, 1);
        bcR.anchoredPosition = new Vector2(-10, -10);
        bcR.sizeDelta = new Vector2(48, 48);

        MakeTMP(optT, "LblVolume", "Volume:", 20, Color.white);
        Center(optT.GetChild(optT.childCount - 1).gameObject, new Vector2(-210, 165), new Vector2(130, 36));

        var sliderVolume = MakeSlider(optT, "SliderVolume");
        Center(sliderVolume.gameObject, new Vector2(90, 165), new Vector2(300, 36));

        var btnAccess = MakeButton(optT, "BtnAccessibility", "♿  Acessibilidade", new Color(0.2f, 0.5f, 0.5f));
        Center(btnAccess.gameObject, new Vector2(0, 80), new Vector2(310, 64));
        var accessIcon = btnAccess.GetComponent<Image>();

        var btnRestrict = MakeButton(optT, "BtnRestrictedArea", "🔒  Área Restrita", new Color(0.5f, 0.3f, 0.1f));
        Center(btnRestrict.gameObject, new Vector2(0, -10), new Vector2(310, 64));

        // Sub-painel Área Restrita
        var restrictPanel = MakePanel(optT, "RestrictedAreaPanel", new Color(0.04f, 0.04f, 0.2f, 0.99f));
        restrictPanel.SetActive(false);
        Stretch(restrictPanel);
        var rpt = restrictPanel.transform;

        MakeTMP(rpt, "TxtRestrictedTitle", "ÁREA RESTRITA\n🔒", 28, Color.white);
        Center(rpt.GetChild(0).gameObject, new Vector2(0, 170), new Vector2(450, 80));

        var inputPwd = MakeInputField(rpt, "InputPassword", "Digite a senha...");
        Center(inputPwd.gameObject, new Vector2(0, 60), new Vector2(360, 58));

        var btnConfPwd = MakeButton(rpt, "BtnConfirmPassword", "Confirmar", new Color(0.1f, 0.5f, 0.2f));
        Center(btnConfPwd.gameObject, new Vector2(0, -20), new Vector2(200, 54));

        var txtPwdErr = MakeTMP(rpt, "TxtPasswordError", "", 18, Color.red);
        Center(txtPwdErr.gameObject, new Vector2(0, -90), new Vector2(400, 36));

        // ModeSelectionGroup (inicialmente oculto)
        var modeGroup = new GameObject("ModeSelectionGroup");
        modeGroup.transform.SetParent(rpt, false);
        modeGroup.SetActive(false);
        var mgR = modeGroup.AddComponent<RectTransform>();
        mgR.anchorMin = mgR.anchorMax = new Vector2(0.5f, 0.5f);
        mgR.anchoredPosition = new Vector2(0, -170);
        mgR.sizeDelta         = new Vector2(480, 70);

        var btnStudent = MakeButton(modeGroup.transform, "BtnStudent", "👤 Estudante", new Color(0.1f, 0.4f, 0.7f));
        Center(btnStudent.gameObject, new Vector2(-120, 0), new Vector2(200, 60));

        var btnTeacher = MakeButton(modeGroup.transform, "BtnTeacher", "🎓 Professor", new Color(0.5f, 0.2f, 0.5f));
        Center(btnTeacher.gameObject, new Vector2(120, 0), new Vector2(200, 60));

        // Painel de Relatório (na cena principal, não dentro do optPanel)
        var reportPanel = MakePanel(ct, "ReportPanel", new Color(0.04f, 0.1f, 0.04f, 0.98f));
        reportPanel.SetActive(false);
        Center(reportPanel, new Vector2(0, 0), new Vector2(820, 620));
        var rpT = reportPanel.transform;

        MakeTMP(rpT, "TxtReportTitle", "RELATÓRIO DE ALUNOS", 30, Color.white);
        Center(rpT.GetChild(0).gameObject, new Vector2(0, 270), new Vector2(720, 50));

        var txtReport = MakeTMP(rpT, "TxtReport", "Clique em Gerar Relatório.", 18, Color.white);
        txtReport.alignment = TextAlignmentOptions.TopLeft;
        Center(txtReport.gameObject, new Vector2(0, 40), new Vector2(760, 380));

        var btnGenRep = MakeButton(rpT, "BtnGenerateReport", "Gerar Relatório", new Color(0.1f, 0.5f, 0.1f));
        Center(btnGenRep.gameObject, new Vector2(-130, -255), new Vector2(220, 56));

        var btnCloseRep = MakeButton(rpT, "BtnCloseReport", "Fechar", new Color(0.5f, 0.1f, 0.1f));
        Center(btnCloseRep.gameObject, new Vector2(130, -255), new Vector2(160, 56));

        // ── Atribuir Scripts ─────────────────────────────────────────
        var ctrl = new GameObject("UIController");
        var mainUI = ctrl.AddComponent<MainMenuUI>();
        var optUI  = ctrl.AddComponent<OptionsMenuUI>();

        SetF(mainUI, "btnPlay",       btnPlay);
        SetF(mainUI, "btnOptions",    btnOptions);
        SetF(mainUI, "btnQuit",       btnQuit);
        SetF(mainUI, "optionsPanel",  optPanel);

        SetF(optUI, "sliderVolume",        sliderVolume);
        SetF(optUI, "btnAccessibility",    btnAccess);
        SetF(optUI, "accessibilityIcon",   accessIcon);
        SetF(optUI, "btnRestrictedArea",   btnRestrict);
        SetF(optUI, "restrictedAreaPanel", restrictPanel);
        SetF(optUI, "inputPassword",       inputPwd);
        SetF(optUI, "btnConfirmPassword",  btnConfPwd);
        SetF(optUI, "txtPasswordError",    txtPwdErr);
        SetF(optUI, "btnStudent",          btnStudent);
        SetF(optUI, "btnTeacher",          btnTeacher);
        SetF(optUI, "modeSelectionGroup",  modeGroup);
        SetF(optUI, "reportPanel",         reportPanel);
        SetF(optUI, "txtReport",           txtReport);
        SetF(optUI, "btnGenerateReport",   btnGenRep);
        SetF(optUI, "btnCloseReport",      btnCloseRep);
        SetF(optUI, "btnClose",            btnClose);

        Save(scene);
        Debug.Log("[HIDRONAUTAS] MainMenu configurado.");
    }

    // ═════════════════════════════════════════════════════════════════════════
    // CENA: NameInput
    // ═════════════════════════════════════════════════════════════════════════
    static void SetupNameInputScene()
    {
        var scene = OpenAndClear("NameInput");
        MakeCamera();
        MakeEventSystem();

        var canvas = MakeCanvas("MainCanvas");
        var ct     = canvas.transform;

        var bg = MakeImage(ct, "BackgroundImage", new Color(0.08f, 0.25f, 0.45f));
        Stretch(bg.gameObject);

        MakeTMP(ct, "TxtTitle", "HIDRONAUTAS", 48, Color.white);
        Center(ct.GetChild(1).gameObject, new Vector2(0, 300), new Vector2(700, 80));

        var txt = MakeTMP(ct, "TxtInstructions", "Como você se chama?", 36, Color.white);
        Center(txt.gameObject, new Vector2(0, 130), new Vector2(700, 60));

        var inputName = MakeInputField(ct, "InputFieldName", "Digite seu nome aqui...");
        Center(inputName.gameObject, new Vector2(0, 20), new Vector2(600, 70));

        var txtErr = MakeTMP(ct, "TxtError", "", 20, Color.red);
        Center(txtErr.gameObject, new Vector2(0, -60), new Vector2(600, 40));

        var btnConfirm = MakeButton(ct, "BtnConfirm", "▶  COMEÇAR", new Color(0.1f, 0.6f, 0.2f));
        Center(btnConfirm.gameObject, new Vector2(0, -140), new Vector2(280, 80));

        var ctrl = new GameObject("UIController");
        var nameUI = ctrl.AddComponent<NameInputUI>();
        SetF(nameUI, "inputFieldName", inputName);
        SetF(nameUI, "btnConfirm",     btnConfirm);
        SetF(nameUI, "txtError",       txtErr);

        Save(scene);
        Debug.Log("[HIDRONAUTAS] NameInput configurado.");
    }

    // ═════════════════════════════════════════════════════════════════════════
    // CENA: Phase1
    // ═════════════════════════════════════════════════════════════════════════
    static void SetupPhase1Scene()
    {
        var scene = OpenAndClear("Phase1");
        MakeCamera();
        MakeEventSystem();

        var canvas = MakeCanvas("MainCanvas");
        var ct     = canvas.transform;

        var bg = MakeImage(ct, "BackgroundImage", new Color(0.1f, 0.2f, 0.35f));
        Stretch(bg.gameObject);

        // ── Painel do Vídeo ──────────────────────────────────────────
        var videoPanel = MakePanel(ct, "VideoPanel", new Color(0, 0, 0, 0.95f));
        Stretch(videoPanel);
        var vpt = videoPanel.transform;

        MakeTMP(vpt, "TxtVideoTitle", "ESTADOS DA ÁGUA", 40, Color.white);
        Center(vpt.GetChild(0).gameObject, new Vector2(0, 380), new Vector2(800, 70));

        var rawVideo = new GameObject("VideoDisplay");
        rawVideo.transform.SetParent(vpt, false);
        var rawImg = rawVideo.AddComponent<RawImage>();
        rawImg.color = Color.black;
        Center(rawVideo, new Vector2(0, 30), new Vector2(960, 540));

        var videoPlayerGO = new GameObject("VideoPlayer");
        videoPlayerGO.transform.SetParent(vpt, false);
        var vp = videoPlayerGO.AddComponent<VideoPlayer>();
        vp.renderMode = VideoRenderMode.RenderTexture; // TODO: conectar RenderTexture ao RawImage

        var btnSkip = MakeButton(vpt, "BtnSkipVideo", "Pular ▶▶", new Color(0.4f, 0.4f, 0.4f));
        Center(btnSkip.gameObject, new Vector2(0, -340), new Vector2(200, 60));

        // ── Painel de Jogo ───────────────────────────────────────────
        var gamePanel = MakePanel(ct, "GamePanel", new Color(0, 0, 0, 0));
        Stretch(gamePanel);
        gamePanel.SetActive(false);
        var gpt = gamePanel.transform;

        MakeTMP(gpt, "TxtInstruction", "LIGUE AS IMAGENS IGUAIS", 40, Color.yellow);
        var instrRt = RT(gpt.GetChild(0).gameObject);
        instrRt.anchorMin = new Vector2(0, 1); instrRt.anchorMax = new Vector2(1, 1);
        instrRt.pivot     = new Vector2(0.5f, 1);
        instrRt.anchoredPosition = new Vector2(0, -10);
        instrRt.sizeDelta = new Vector2(0, 70);

        // Gif de exemplo (placeholder)
        MakeTMP(gpt, "GifExamplePlaceholder", "[GIF EXEMPLO]", 20, new Color(1,1,0,0.5f));
        Center(gpt.GetChild(1).gameObject, new Vector2(0, 300), new Vector2(400, 50));

        // ── Canvas de linhas de conexão ─────────────────────────────
        var connCanvasGO = new GameObject("ConnectionCanvas");
        connCanvasGO.transform.SetParent(gpt, false);
        var connCanvas = connCanvasGO.AddComponent<Canvas>();
        connCanvas.overrideSorting = true;
        connCanvas.sortingOrder    = 10;
        connCanvasGO.AddComponent<GraphicRaycaster>();
        Stretch(connCanvasGO);

        // ── Colunas de itens ─────────────────────────────────────────
        // Esquerda: estados da água
        var leftCol = new GameObject("LeftColumn");
        leftCol.transform.SetParent(gpt, false);
        var lcR = leftCol.AddComponent<RectTransform>();
        lcR.anchorMin = lcR.anchorMax = new Vector2(0.2f, 0.5f);
        lcR.sizeDelta = new Vector2(160, 450);
        lcR.anchoredPosition = Vector2.zero;

        // Direita: exemplos práticos — posições TROCADAS para não ficarem alinhadas
        var rightCol = new GameObject("RightColumn");
        rightCol.transform.SetParent(gpt, false);
        var rcR = rightCol.AddComponent<RectTransform>();
        rcR.anchorMin = rcR.anchorMax = new Vector2(0.8f, 0.5f);
        rcR.sizeDelta = new Vector2(160, 450);
        rcR.anchoredPosition = Vector2.zero;

        // Posições Y para itens (esquerda: topo/meio/base | direita: deslocadas)
        float[] leftY  = {  140f,   0f, -140f };
        float[] rightY = { -100f, 120f,  -20f };  // propositalmente fora de ordem

        var leftItems  = new ConnectionItem[3];
        var rightItems = new ConnectionItem[3];
        string[] leftLabels  = { "GELO",      "ÁGUA",       "VAPOR"       };
        string[] rightLabels = { "EX_GELO",   "EX_ÁGUA",    "EX_VAPOR"    };
        Color[]  leftColors  = { new Color(0.5f,0.8f,1f), new Color(0.2f,0.6f,1f), new Color(0.7f,0.7f,0.9f) };
        Color[]  rightColors = { new Color(0.9f,0.9f,1f), new Color(0.3f,0.7f,1f), new Color(0.6f,0.6f,0.8f) };

        for (int i = 0; i < 3; i++)
        {
            leftItems[i]  = MakeConnectionItem(leftCol.transform,  "ItemLeft"  + i, leftLabels[i],  leftColors[i],  leftY[i]);
            rightItems[i] = MakeConnectionItem(rightCol.transform, "ItemRight" + i, rightLabels[i], rightColors[i], rightY[i]);
        }

        // ── Painel de Dica ───────────────────────────────────────────
        var hintPanel = MakePanel(ct, "HintPanel", new Color(0, 0, 0, 0.9f));
        hintPanel.SetActive(false);
        Center(hintPanel, new Vector2(0, 0), new Vector2(600, 350));
        var hpt = hintPanel.transform;

        MakeTMP(hpt, "TxtHintTitle", "DICA", 30, Color.yellow);
        Center(hpt.GetChild(0).gameObject, new Vector2(0, 130), new Vector2(500, 50));

        var hintLeft  = MakeImage(hpt, "HintImageLeft",  new Color(0.5f, 0.8f, 1f));
        Center(hintLeft.gameObject, new Vector2(-130, 0), new Vector2(140, 140));
        MakeTMP(hintLeft.transform, "HintLabelLeft", "GELO", 22, Color.black);
        Stretch(hintLeft.transform.GetChild(0).gameObject);

        MakeTMP(hpt, "TxtEquals", "=", 48, Color.white);
        Center(hpt.GetChild(hpt.childCount - 1).gameObject, new Vector2(0, 0), new Vector2(60, 60));

        var hintRight = MakeImage(hpt, "HintImageRight", new Color(0.9f, 0.9f, 1f));
        Center(hintRight.gameObject, new Vector2(130, 0), new Vector2(140, 140));
        MakeTMP(hintRight.transform, "HintLabelRight", "EX_GELO", 18, Color.black);
        Stretch(hintRight.transform.GetChild(0).gameObject);

        var btnCloseHint = MakeButton(hpt, "BtnCloseHint", "Fechar", new Color(0.5f, 0.1f, 0.1f));
        Center(btnCloseHint.gameObject, new Vector2(0, -135), new Vector2(180, 54));

        // ── HUD ─────────────────────────────────────────────────────
        var (hud, hudCtrl) = MakeHUD(ct);

        // ── Script Phase1Manager ─────────────────────────────────────
        var ctrl = new GameObject("Phase1Controller");
        var p1   = ctrl.AddComponent<Phase1Manager>();

        SetF(p1, "videoPanel",    videoPanel);
        SetF(p1, "videoPlayer",   vp);
        SetF(p1, "btnSkipVideo",  btnSkip);
        SetF(p1, "gamePanel",     gamePanel);
        SetF(p1, "itemLeft0",     leftItems[0]);
        SetF(p1, "itemLeft1",     leftItems[1]);
        SetF(p1, "itemLeft2",     leftItems[2]);
        SetF(p1, "itemRight0",    rightItems[0]);
        SetF(p1, "itemRight1",    rightItems[1]);
        SetF(p1, "itemRight2",    rightItems[2]);
        SetF(p1, "connectionCanvas", connCanvas);
        SetF(p1, "hintPanel",    hintPanel);
        SetF(p1, "btnCloseHint", btnCloseHint);
        SetF(p1, "hud",          hudCtrl);

        Save(scene);
        Debug.Log("[HIDRONAUTAS] Phase1 configurado.");
    }

    // ═════════════════════════════════════════════════════════════════════════
    // CENA: Phase2
    // ═════════════════════════════════════════════════════════════════════════
    static void SetupPhase2Scene()
    {
        var scene = OpenAndClear("Phase2");
        MakeCamera();
        MakeEventSystem();

        var canvas = MakeCanvas("MainCanvas");
        var ct     = canvas.transform;

        var bg = MakeImage(ct, "BackgroundImage", new Color(0.05f, 0.2f, 0.1f));
        Stretch(bg.gameObject);

        // Instrução
        var txtInstr = MakeTMP(ct, "TxtInstruction",
            "SEPARE AS IMAGENS\nSUSTENTÁVEIS E NÃO SUSTENTÁVEIS", 34, Color.white);
        var tiR = RT(txtInstr.gameObject);
        tiR.anchorMin = new Vector2(0, 1); tiR.anchorMax = new Vector2(1, 1);
        tiR.pivot     = new Vector2(0.5f, 1);
        tiR.anchoredPosition = new Vector2(0, -5);
        tiR.sizeDelta = new Vector2(0, 100);

        // GIF de exemplo placeholder
        var gifPlaceholder = MakeTMP(ct, "GifExamplePlaceholder", "[GIF EXEMPLO DRAG & DROP]", 18, new Color(1,1,0,0.5f));
        Center(gifPlaceholder.gameObject, new Vector2(0, 330), new Vector2(500, 40));

        // ── Quadro principal ─────────────────────────────────────────
        var mainBoard = MakePanel(ct, "MainBoard", new Color(0.8f, 0.9f, 0.96f));  // #cde6f5
        Center(mainBoard, new Vector2(0, -20), new Vector2(1400, 600));
        var mbt = mainBoard.transform;

        // Zona Sustentável (Esquerda — Verde #00bf63)
        var zoneSust = MakePanel(mbt, "ZoneSustainable", new Color(0f, 0.75f, 0.39f));
        var zsR = RT(zoneSust);
        zsR.anchorMin = new Vector2(0,0); zsR.anchorMax = new Vector2(0.33f,1);
        zsR.offsetMin = new Vector2(5, 5); zsR.offsetMax = new Vector2(-5, -5);
        zoneSust.AddComponent<DropZone>();
        var dzSust = zoneSust.GetComponent<DropZone>();
        SetF(dzSust, "ZoneType", 0); // Sustainable = 0

        MakeTMP(zoneSust.transform, "TxtSustainable", "SUSTENTÁVEL ✅", 24, Color.white);
        var sLbl = RT(zoneSust.transform.GetChild(0).gameObject);
        sLbl.anchorMin = new Vector2(0,1); sLbl.anchorMax = new Vector2(1,1);
        sLbl.pivot = new Vector2(0.5f,1);
        sLbl.anchoredPosition = new Vector2(0,-10);
        sLbl.sizeDelta = new Vector2(0, 50);

        // Zona Central — Azul (itens soltos aqui)
        var zoneCenter = MakePanel(mbt, "ZoneCenter", new Color(0.8f, 0.9f, 0.96f, 0f));
        var zcR = RT(zoneCenter);
        zcR.anchorMin = new Vector2(0.33f, 0); zcR.anchorMax = new Vector2(0.67f, 1);
        zcR.offsetMin = new Vector2(5, 5); zcR.offsetMax = new Vector2(-5, -5);

        // Zona Não Sustentável (Direita — Vermelho #ff3131)
        var zoneNonSust = MakePanel(mbt, "ZoneNonSustainable", new Color(1f, 0.19f, 0.19f));
        var znR = RT(zoneNonSust);
        znR.anchorMin = new Vector2(0.67f, 0); znR.anchorMax = new Vector2(1f, 1);
        znR.offsetMin = new Vector2(5, 5); znR.offsetMax = new Vector2(-5, -5);
        zoneNonSust.AddComponent<DropZone>();
        var dzNonSust = zoneNonSust.GetComponent<DropZone>();
        SetF(dzNonSust, "ZoneType", 1); // NonSustainable = 1

        MakeTMP(zoneNonSust.transform, "TxtNonSustainable", "NÃO SUSTENTÁVEL ❌", 24, Color.white);
        var nsLbl = RT(zoneNonSust.transform.GetChild(0).gameObject);
        nsLbl.anchorMin = new Vector2(0,1); nsLbl.anchorMax = new Vector2(1,1);
        nsLbl.pivot     = new Vector2(0.5f, 1);
        nsLbl.anchoredPosition = new Vector2(0, -10);
        nsLbl.sizeDelta = new Vector2(0, 50);

        // ── 6 Itens Arrastáveis (na zona central) ───────────────────
        string[] itemNames  = { "TorneireFechada","RegandoPlanta","ChuvaNatureza","TorneiraAberta","RioPoluido","PoluicaoFabrica" };
        Color[]  itemColors = {
            new Color(0.2f, 0.8f, 0.4f),  // sust
            new Color(0.3f, 0.9f, 0.3f),  // sust
            new Color(0.1f, 0.7f, 0.9f),  // sust
            new Color(1f,   0.4f, 0.4f),  // não-sust
            new Color(0.8f, 0.3f, 0.2f),  // não-sust
            new Color(0.6f, 0.2f, 0.2f),  // não-sust
        };
        // Posições misturadas para não ficarem alinhadas por tipo
        Vector2[] itemPos = {
            new Vector2(-20, 160), new Vector2(30, -80), new Vector2(-40, 40),
            new Vector2(15, 120),  new Vector2(-25, -140), new Vector2(10, -20)
        };
        var dragItems = new DraggableItem[6];
        for (int i = 0; i < 6; i++)
            dragItems[i] = MakeDraggableItem(zoneCenter.transform, "Item_" + itemNames[i], itemNames[i], itemColors[i], itemPos[i]);

        // ── Painel de Dica ───────────────────────────────────────────
        var hintPanel = MakePanel(ct, "HintPanel", new Color(0, 0, 0, 0.9f));
        hintPanel.SetActive(false);
        Center(hintPanel, new Vector2(0, 0), new Vector2(500, 320));
        var hpt = hintPanel.transform;

        MakeTMP(hpt, "TxtHintTitle", "DICA", 28, Color.yellow);
        Center(hpt.GetChild(0).gameObject, new Vector2(0, 120), new Vector2(400, 48));

        var hintBg = MakePanel(hpt, "HintBackground", new Color(0f, 0.75f, 0.39f));
        Center(hintBg, new Vector2(0, 0), new Vector2(200, 200));

        var hintItem = MakeImage(hintBg.transform, "HintItemImage", new Color(0.2f, 0.8f, 0.4f));
        Center(hintItem.gameObject, new Vector2(0, 0), new Vector2(160, 160));
        MakeTMP(hintItem.transform, "HintItemLabel", "TORNEIRA\nFECHADA", 18, Color.black);
        Stretch(hintItem.transform.GetChild(0).gameObject);

        var btnCloseHint = MakeButton(hpt, "BtnCloseHint", "Fechar", new Color(0.5f, 0.1f, 0.1f));
        Center(btnCloseHint.gameObject, new Vector2(0, -120), new Vector2(180, 52));

        // ── HUD ─────────────────────────────────────────────────────
        var (hud, hudCtrl) = MakeHUD(ct);

        // ── Script Phase2Manager ─────────────────────────────────────
        var ctrl = new GameObject("Phase2Controller");
        var p2   = ctrl.AddComponent<Phase2Manager>();

        SetF(p2, "zoneSustainable",    dzSust);
        SetF(p2, "zoneNonSustainable", dzNonSust);
        SetF(p2, "itemTorneireFechada", dragItems[0]);
        SetF(p2, "itemRegandoPlanta",   dragItems[1]);
        SetF(p2, "itemChuvaNatureza",   dragItems[2]);
        SetF(p2, "itemTorneiraAberta",  dragItems[3]);
        SetF(p2, "itemRioPoluido",      dragItems[4]);
        SetF(p2, "itemPoluicaoFabrica", dragItems[5]);
        SetF(p2, "hintPanel",          hintPanel);
        SetF(p2, "hintItemImage",      hintItem);
        SetF(p2, "hintBackgroundImage", hintBg.GetComponent<Image>());
        SetF(p2, "btnCloseHint",       btnCloseHint);
        SetF(p2, "hud",                hudCtrl);

        Save(scene);
        Debug.Log("[HIDRONAUTAS] Phase2 configurado.");
    }

    // ═════════════════════════════════════════════════════════════════════════
    // CENA: Phase3
    // ═════════════════════════════════════════════════════════════════════════
    static void SetupPhase3Scene()
    {
        var scene = OpenAndClear("Phase3");
        MakeCamera();
        MakeEventSystem();

        var canvas = MakeCanvas("MainCanvas");
        var ct     = canvas.transform;

        var bg = MakeImage(ct, "BackgroundImage", new Color(0.1f, 0.1f, 0.3f));
        Stretch(bg.gameObject);

        // Instrução
        var instrGO = MakeTMP(ct, "TxtInstruction", "ESCOLHA A IMAGEM CORRETA", 38, Color.yellow);
        var iR = RT(instrGO.gameObject);
        iR.anchorMin = new Vector2(0,1); iR.anchorMax = new Vector2(1,1);
        iR.pivot = new Vector2(0.5f, 1);
        iR.anchoredPosition = new Vector2(0, -5);
        iR.sizeDelta = new Vector2(0, 70);

        // Indicador subfase "1 / 3"
        var txtSubphase = MakeTMP(ct, "TxtSubphase", "1 / 3", 28, Color.white);
        Center(txtSubphase.gameObject, new Vector2(0, 330), new Vector2(200, 50));

        // Imagem principal da pergunta
        var mainQImg = MakeImage(ct, "MainQuestionImage", new Color(0.3f, 0.5f, 0.8f));
        Center(mainQImg.gameObject, new Vector2(0, 160), new Vector2(280, 280));
        MakeTMP(mainQImg.transform, "QuestionLabel", "[PERGUNTA]", 22, Color.white);
        Stretch(mainQImg.transform.GetChild(0).gameObject);

        // Feedback de resultado
        var txtFeedback = MakeTMP(ct, "TxtResultFeedback", "", 32, Color.white);
        Center(txtFeedback.gameObject, new Vector2(0, -30), new Vector2(700, 55));

        // Grid de 4 opções
        var grid = new GameObject("OptionsGrid");
        grid.transform.SetParent(ct, false);
        var gridR = grid.AddComponent<RectTransform>();
        gridR.anchorMin = gridR.anchorMax = new Vector2(0.5f, 0.5f);
        gridR.anchoredPosition = new Vector2(0, -250);
        gridR.sizeDelta = new Vector2(900, 260);
        var glg = grid.AddComponent<GridLayoutGroup>();
        glg.cellSize        = new Vector2(200, 220);
        glg.spacing         = new Vector2(20, 20);
        glg.constraint      = GridLayoutGroup.Constraint.FixedColumnCount;
        glg.constraintCount = 4;
        glg.childAlignment  = TextAnchor.MiddleCenter;

        Color[] optColors = {
            new Color(0.4f, 0.4f, 0.7f),
            new Color(0.5f, 0.3f, 0.6f),
            new Color(0.3f, 0.5f, 0.5f),
            new Color(0.6f, 0.4f, 0.3f)
        };
        string[] optLabels = { "Opção A", "Opção B", "Opção C", "Opção D" };
        var options = new QuizOption[4];
        for (int i = 0; i < 4; i++)
            options[i] = MakeQuizOption(grid.transform, "Option" + i, optLabels[i], optColors[i]);

        // ── HUD ─────────────────────────────────────────────────────
        var (hud, hudCtrl) = MakeHUD(ct);

        // ── Script Phase3Manager ─────────────────────────────────────
        var ctrl = new GameObject("Phase3Controller");
        var p3   = ctrl.AddComponent<Phase3Manager>();

        SetF(p3, "mainQuestionImage", mainQImg);
        SetF(p3, "txtSubphase",       txtSubphase);
        SetF(p3, "txtResultFeedback", txtFeedback);
        SetF(p3, "option0",           options[0]);
        SetF(p3, "option1",           options[1]);
        SetF(p3, "option2",           options[2]);
        SetF(p3, "option3",           options[3]);
        SetF(p3, "hud",               hudCtrl);

        Save(scene);
        Debug.Log("[HIDRONAUTAS] Phase3 configurado.");
    }

    // ═════════════════════════════════════════════════════════════════════════
    // CENA: Result
    // ═════════════════════════════════════════════════════════════════════════
    static void SetupResultScene()
    {
        var scene = OpenAndClear("Result");
        MakeCamera();
        MakeEventSystem();

        var canvas = MakeCanvas("MainCanvas");
        var ct     = canvas.transform;

        var bg = MakeImage(ct, "BackgroundImage", new Color(0.05f, 0.15f, 0.05f));
        Stretch(bg.gameObject);

        // Troféu placeholder
        var trophy = MakeImage(ct, "TrophyImage", new Color(1f, 0.84f, 0f));
        Center(trophy.gameObject, new Vector2(0, 220), new Vector2(200, 200));
        MakeTMP(trophy.transform, "TrophyLabel", "🏆", 80, new Color(0.8f, 0.6f, 0f));
        Stretch(trophy.transform.GetChild(0).gameObject);

        var txtVictory = MakeTMP(ct, "TxtVictory", "Você venceu!!", 58, Color.yellow);
        Center(txtVictory.gameObject, new Vector2(0, 50), new Vector2(900, 90));

        var txtScore = MakeTMP(ct, "TxtScore", "Total de pontos: --", 36, Color.white);
        Center(txtScore.gameObject, new Vector2(0, -50), new Vector2(700, 60));

        var btnPlayAgain = MakeButton(ct, "BtnPlayAgain", "▶  JOGAR NOVAMENTE", new Color(0.1f, 0.5f, 0.1f));
        Center(btnPlayAgain.gameObject, new Vector2(-160, -180), new Vector2(280, 80));

        var btnMainMenu = MakeButton(ct, "BtnMainMenu", "🏠  MENU", new Color(0.2f, 0.3f, 0.6f));
        Center(btnMainMenu.gameObject, new Vector2(160, -180), new Vector2(200, 80));

        var ctrl = new GameObject("UIController");
        var resultUI = ctrl.AddComponent<ResultScreenUI>();
        SetF(resultUI, "txtVictory",  txtVictory);
        SetF(resultUI, "txtScore",    txtScore);
        SetF(resultUI, "trophyImage", trophy);
        SetF(resultUI, "btnPlayAgain", btnPlayAgain);
        SetF(resultUI, "btnMainMenu",  btnMainMenu);

        Save(scene);
        Debug.Log("[HIDRONAUTAS] Result configurado.");
    }

    // ═════════════════════════════════════════════════════════════════════════
    // CENA: ClonePhase1 (para gravação de GIFs — remover depois)
    // ═════════════════════════════════════════════════════════════════════════
    static void SetupClonePhase1Scene()
    {
        var scene = OpenAndClear("ClonePhase1");
        MakeCamera();
        MakeEventSystem();

        var canvas = MakeCanvas("MainCanvas");
        var ct     = canvas.transform;

        var bg = MakeImage(ct, "BackgroundImage", new Color(0.15f, 0.25f, 0.4f));
        Stretch(bg.gameObject);

        MakeTMP(ct, "TxtInstruction", "LIGUE AS IMAGENS IGUAIS", 40, Color.yellow);
        var iR = RT(ct.GetChild(1).gameObject);
        iR.anchorMin = new Vector2(0,1); iR.anchorMax = new Vector2(1,1);
        iR.pivot = new Vector2(0.5f,1);
        iR.anchoredPosition = new Vector2(0,-5);
        iR.sizeDelta = new Vector2(0, 70);

        // Canvas de linhas
        var connGO = new GameObject("ConnectionCanvas");
        connGO.transform.SetParent(ct, false);
        var connC = connGO.AddComponent<Canvas>();
        connC.overrideSorting = true; connC.sortingOrder = 10;
        connGO.AddComponent<GraphicRaycaster>();
        Stretch(connGO);

        // Colunas (mesma estrutura do Phase1 mas sem HUD)
        var leftCol  = new GameObject("LeftColumn");
        leftCol.transform.SetParent(ct, false);
        var lR = leftCol.AddComponent<RectTransform>();
        lR.anchorMin = lR.anchorMax = new Vector2(0.2f, 0.5f);
        lR.sizeDelta = new Vector2(160, 450);

        var rightCol = new GameObject("RightColumn");
        rightCol.transform.SetParent(ct, false);
        var rR = rightCol.AddComponent<RectTransform>();
        rR.anchorMin = rR.anchorMax = new Vector2(0.8f, 0.5f);
        rR.sizeDelta = new Vector2(160, 450);

        float[] ly = {  140f,   0f, -140f };
        float[] ry = { -100f, 120f,  -20f };
        var leftItems  = new ConnectionItem[3];
        var rightItems = new ConnectionItem[3];
        string[] ll = { "GELO", "ÁGUA", "VAPOR" };
        string[] rl = { "EX_GELO", "EX_ÁGUA", "EX_VAPOR" };
        Color[] lc  = { new Color(0.5f,0.8f,1f), new Color(0.2f,0.6f,1f), new Color(0.7f,0.7f,0.9f) };
        Color[] rc  = { new Color(0.9f,0.9f,1f), new Color(0.3f,0.7f,1f), new Color(0.6f,0.6f,0.8f) };

        for (int i = 0; i < 3; i++)
        {
            leftItems[i]  = MakeConnectionItem(leftCol.transform,  "CloneLeft"  + i, ll[i], lc[i], ly[i]);
            rightItems[i] = MakeConnectionItem(rightCol.transform, "CloneRight" + i, rl[i], rc[i], ry[i]);
        }

        var ctrl  = new GameObject("CloneController");
        var clone = ctrl.AddComponent<ClonePhase1Manager>();
        SetF(clone, "cloneLeft0",  leftItems[0]);
        SetF(clone, "cloneLeft1",  leftItems[1]);
        SetF(clone, "cloneLeft2",  leftItems[2]);
        SetF(clone, "cloneRight0", rightItems[0]);
        SetF(clone, "cloneRight1", rightItems[1]);
        SetF(clone, "cloneRight2", rightItems[2]);
        SetF(clone, "connectionCanvas", connC);

        Save(scene);
        Debug.Log("[HIDRONAUTAS] ClonePhase1 configurado.");
    }

    // ═════════════════════════════════════════════════════════════════════════
    // CENA: ClonePhase2 (para gravação de GIFs — remover depois)
    // ═════════════════════════════════════════════════════════════════════════
    static void SetupClonePhase2Scene()
    {
        var scene = OpenAndClear("ClonePhase2");
        MakeCamera();
        MakeEventSystem();

        var canvas = MakeCanvas("MainCanvas");
        var ct     = canvas.transform;

        var bg = MakeImage(ct, "BackgroundImage", new Color(0.05f, 0.2f, 0.1f));
        Stretch(bg.gameObject);

        MakeTMP(ct, "TxtInstruction", "SEPARE: SUSTENTÁVEL / NÃO SUSTENTÁVEL", 34, Color.white);
        var iR = RT(ct.GetChild(1).gameObject);
        iR.anchorMin = new Vector2(0,1); iR.anchorMax = new Vector2(1,1);
        iR.pivot = new Vector2(0.5f,1);
        iR.anchoredPosition = new Vector2(0,-5);
        iR.sizeDelta = new Vector2(0, 80);

        // Board
        var board = MakePanel(ct, "MainBoard", new Color(0.8f, 0.9f, 0.96f));
        Center(board, new Vector2(0, -30), new Vector2(1400, 570));
        var bt = board.transform;

        var zoneSust = MakePanel(bt, "ZoneSustainable", new Color(0f, 0.75f, 0.39f));
        var zsR = RT(zoneSust);
        zsR.anchorMin = new Vector2(0,0); zsR.anchorMax = new Vector2(0.33f,1);
        zsR.offsetMin = new Vector2(5,5);  zsR.offsetMax = new Vector2(-5,-5);
        zoneSust.AddComponent<DropZone>();
        var dzSust = zoneSust.GetComponent<DropZone>();
        SetF(dzSust, "ZoneType", 0);

        var zoneCenter = MakePanel(bt, "ZoneCenter", new Color(0.8f,0.9f,0.96f,0f));
        RT(zoneCenter).anchorMin = new Vector2(0.33f,0); RT(zoneCenter).anchorMax = new Vector2(0.67f,1);

        var zoneNonSust = MakePanel(bt, "ZoneNonSustainable", new Color(1f,0.19f,0.19f));
        var znR = RT(zoneNonSust);
        znR.anchorMin = new Vector2(0.67f,0); znR.anchorMax = new Vector2(1f,1);
        znR.offsetMin = new Vector2(5,5);  znR.offsetMax = new Vector2(-5,-5);
        zoneNonSust.AddComponent<DropZone>();
        var dzNonSust = zoneNonSust.GetComponent<DropZone>();
        SetF(dzNonSust, "ZoneType", 1);

        Color[] iColors = {
            new Color(0.2f,0.8f,0.4f), new Color(0.3f,0.9f,0.3f), new Color(0.1f,0.7f,0.9f),
            new Color(1f,0.4f,0.4f),   new Color(0.8f,0.3f,0.2f), new Color(0.6f,0.2f,0.2f)
        };
        string[] iNames = { "Clone_S1","Clone_S2","Clone_S3","Clone_NS1","Clone_NS2","Clone_NS3" };
        Vector2[] iPos  = {
            new Vector2(-20, 150), new Vector2(25, -70), new Vector2(-35, 35),
            new Vector2(10, 100),  new Vector2(-20,-130), new Vector2(5, -10)
        };
        var dragItems = new DraggableItem[6];
        for (int i = 0; i < 6; i++)
            dragItems[i] = MakeDraggableItem(zoneCenter.transform, iNames[i], iNames[i], iColors[i], iPos[i]);

        var ctrl  = new GameObject("CloneController");
        var clone = ctrl.AddComponent<ClonePhase2Manager>();
        SetF(clone, "cloneZoneSustainable",    dzSust);
        SetF(clone, "cloneZoneNonSustainable", dzNonSust);
        SetF(clone, "cloneItem0", dragItems[0]);
        SetF(clone, "cloneItem1", dragItems[1]);
        SetF(clone, "cloneItem2", dragItems[2]);
        SetF(clone, "cloneItem3", dragItems[3]);
        SetF(clone, "cloneItem4", dragItems[4]);
        SetF(clone, "cloneItem5", dragItems[5]);

        Save(scene);
        Debug.Log("[HIDRONAUTAS] ClonePhase2 configurado.");
    }

    // ═════════════════════════════════════════════════════════════════════════
    // HELPERS — Infraestrutura
    // ═════════════════════════════════════════════════════════════════════════

    static UnityEngine.SceneManagement.Scene OpenAndClear(string sceneName)
    {
        var scene = EditorSceneManager.OpenScene(SCENES + sceneName + ".unity", OpenSceneMode.Single);
        // Remove todos os root objects da cena
        var roots = scene.GetRootGameObjects();
        foreach (var go in roots)
            Object.DestroyImmediate(go);
        return scene;
    }

    static void Save(UnityEngine.SceneManagement.Scene scene)
    {
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    static void MakeCamera()
    {
        var camGO = new GameObject("Main Camera");
        camGO.tag = "MainCamera";
        var cam = camGO.AddComponent<Camera>();
        cam.clearFlags     = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.1f, 0.1f, 0.1f);
        cam.orthographic   = true;
        cam.orthographicSize = 5f;
        cam.transform.position = new Vector3(0, 0, -10);
        camGO.AddComponent<AudioListener>();
    }

    static void MakeEventSystem()
    {
        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<StandaloneInputModule>();
    }

    /// <summary>
    /// Cria os Managers singletons (GameManager, AudioManager, ScoreManager, AccessibilityManager).
    /// Ficam apenas no MainMenu — DontDestroyOnLoad persiste para as demais cenas.
    /// </summary>
    static void MakeManagers()
    {
        // GameManager
        var gmGO = new GameObject("GameManager");
        gmGO.AddComponent<GameManager>();

        // AudioManager (3 AudioSources — criados automaticamente em EnsureAudioSources se nulos)
        var amGO = new GameObject("AudioManager");
        var am   = amGO.AddComponent<AudioManager>();
        var mSrc = amGO.AddComponent<AudioSource>(); mSrc.loop = true; mSrc.playOnAwake = false;
        var sSrc = amGO.AddComponent<AudioSource>(); sSrc.playOnAwake = false;
        var nSrc = amGO.AddComponent<AudioSource>(); nSrc.playOnAwake = false;
        SetF(am, "musicSource",    mSrc);
        SetF(am, "sfxSource",      sSrc);
        SetF(am, "narrationSource", nSrc);

        // ScoreManager
        var smGO = new GameObject("ScoreManager");
        smGO.AddComponent<ScoreManager>();

        // AccessibilityManager
        var acGO = new GameObject("AccessibilityManager");
        acGO.AddComponent<AccessibilityManager>();
    }

    // ═════════════════════════════════════════════════════════════════════════
    // HELPERS — UI
    // ═════════════════════════════════════════════════════════════════════════

    static Canvas MakeCanvas(string name)
    {
        var go     = new GameObject(name);
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode         = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode     = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight  = 0.5f;

        go.AddComponent<GraphicRaycaster>();
        return canvas;
    }

    static GameObject MakePanel(Transform parent, string name, Color color)
    {
        var go  = new GameObject(name);
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.color = color;
        return go;
    }

    static Button MakeButton(Transform parent, string name, string label, Color bg)
    {
        var go  = new GameObject(name);
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.color = bg;
        var btn = go.AddComponent<Button>();
        var cs  = btn.colors;
        cs.highlightedColor = bg * 1.2f;
        cs.pressedColor     = bg * 0.7f;
        btn.colors = cs;

        var txtGO = new GameObject("Label");
        txtGO.transform.SetParent(go.transform, false);
        var tmp = txtGO.AddComponent<TextMeshProUGUI>();
        tmp.text      = label;
        tmp.fontSize  = 24;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color     = Color.white;
        Stretch(txtGO);

        return btn;
    }

    static Image MakeImage(Transform parent, string name, Color color)
    {
        var go  = new GameObject(name);
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.color = color;
        return img;
    }

    static TextMeshProUGUI MakeTMP(Transform parent, string name, string text, float size, Color color)
    {
        var go  = new GameObject(name);
        go.transform.SetParent(parent, false);
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text      = text;
        tmp.fontSize  = size;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color     = color;
        return tmp;
    }

    static Slider MakeSlider(Transform parent, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<RectTransform>();

        // Background
        var bgGO  = new GameObject("Background");
        bgGO.transform.SetParent(go.transform, false);
        var bgImg = bgGO.AddComponent<Image>();
        bgImg.color = new Color(0.3f, 0.3f, 0.3f);
        Stretch(bgGO);

        // Fill Area
        var fillAreaGO = new GameObject("Fill Area");
        fillAreaGO.transform.SetParent(go.transform, false);
        var faR = fillAreaGO.AddComponent<RectTransform>();
        faR.anchorMin = new Vector2(0, 0.25f); faR.anchorMax = new Vector2(1, 0.75f);
        faR.offsetMin = new Vector2(5, 0);    faR.offsetMax = new Vector2(-15, 0);

        var fillGO  = new GameObject("Fill");
        fillGO.transform.SetParent(fillAreaGO.transform, false);
        var fillImg = fillGO.AddComponent<Image>();
        fillImg.color = new Color(0.2f, 0.6f, 0.9f);
        Stretch(fillGO);

        // Handle Slide Area
        var hsaGO = new GameObject("Handle Slide Area");
        hsaGO.transform.SetParent(go.transform, false);
        var hsaR = hsaGO.AddComponent<RectTransform>();
        hsaR.anchorMin = Vector2.zero; hsaR.anchorMax = Vector2.one;
        hsaR.offsetMin = new Vector2(10,0); hsaR.offsetMax = new Vector2(-10,0);

        var handleGO  = new GameObject("Handle");
        handleGO.transform.SetParent(hsaGO.transform, false);
        var handleImg = handleGO.AddComponent<Image>();
        handleImg.color = Color.white;
        var hR = handleGO.GetComponent<RectTransform>();
        hR.sizeDelta = new Vector2(20, 20);
        hR.anchorMin = hR.anchorMax = new Vector2(0.5f, 0.5f);

        // Slider component
        var slider         = go.AddComponent<Slider>();
        slider.fillRect    = fillGO.GetComponent<RectTransform>();
        slider.handleRect  = handleGO.GetComponent<RectTransform>();
        slider.minValue    = 0f;
        slider.maxValue    = 1f;
        slider.value       = 1f;
        slider.direction   = Slider.Direction.LeftToRight;

        return slider;
    }

    static TMP_InputField MakeInputField(Transform parent, string name, string placeholder)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var bg = go.AddComponent<Image>();
        bg.color = new Color(0.9f, 0.9f, 0.9f);

        // Text Area
        var taGO = new GameObject("Text Area");
        taGO.transform.SetParent(go.transform, false);
        taGO.AddComponent<RectMask2D>();
        var taR = taGO.GetComponent<RectTransform>() ?? taGO.AddComponent<RectTransform>();
        taR.anchorMin = Vector2.zero; taR.anchorMax = Vector2.one;
        taR.offsetMin = new Vector2(8, 4); taR.offsetMax = new Vector2(-8, -4);

        // Placeholder
        var phGO = new GameObject("Placeholder");
        phGO.transform.SetParent(taGO.transform, false);
        var phTMP = phGO.AddComponent<TextMeshProUGUI>();
        phTMP.text      = placeholder;
        phTMP.fontSize  = 22;
        phTMP.color     = new Color(0.5f, 0.5f, 0.5f);
        phTMP.alignment = TextAlignmentOptions.MidlineLeft;
        Stretch(phGO);

        // Text
        var txtGO  = new GameObject("Text");
        txtGO.transform.SetParent(taGO.transform, false);
        var txtTMP = txtGO.AddComponent<TextMeshProUGUI>();
        txtTMP.text      = "";
        txtTMP.fontSize  = 22;
        txtTMP.color     = Color.black;
        txtTMP.alignment = TextAlignmentOptions.MidlineLeft;
        Stretch(txtGO);

        // TMP_InputField component
        var field              = go.AddComponent<TMP_InputField>();
        field.textViewport     = taGO.GetComponent<RectTransform>();
        field.textComponent    = txtTMP;
        field.placeholder      = phTMP;
        field.caretWidth       = 2;
        field.selectionColor   = new Color(0.2f, 0.6f, 0.9f, 0.5f);

        return field;
    }

    /// <summary>
    /// Cria o HUD (barra de tempo + estrelas + botão dica).
    /// Retorna o GameObject e o HUDController.
    /// </summary>
    static (GameObject go, HUDController ctrl) MakeHUD(Transform canvasTransform)
    {
        var hud = new GameObject("HUD");
        hud.transform.SetParent(canvasTransform, false);
        var hudR = hud.AddComponent<RectTransform>();
        hudR.anchorMin = new Vector2(0, 1); hudR.anchorMax = new Vector2(1, 1);
        hudR.pivot     = new Vector2(0.5f, 1);
        hudR.anchoredPosition = Vector2.zero;
        hudR.sizeDelta = new Vector2(0, 80);

        // Fundo da barra
        var barBg = MakeImage(hud.transform, "TimeBarBackground", new Color(0.3f, 0.1f, 0.1f));
        var bbR = RT(barBg.gameObject);
        bbR.anchorMin = new Vector2(0.1f, 0.15f); bbR.anchorMax = new Vector2(0.9f, 0.85f);
        bbR.offsetMin = bbR.offsetMax = Vector2.zero;

        // Fill vermelho
        var fill = MakeImage(barBg.transform, "TimeBarFill", new Color(0.85f, 0.1f, 0.1f));
        var fR   = fill.GetComponent<RectTransform>();
        fR.anchorMin = Vector2.zero; fR.anchorMax = Vector2.one;
        fR.offsetMin = fR.offsetMax = Vector2.zero;
        fill.type       = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillOrigin = (int)Image.OriginHorizontal.Right; // diminui da direita para a esquerda

        // Divisores de terço
        for (int i = 1; i <= 2; i++)
        {
            var div = MakeImage(barBg.transform, "Divider" + i, new Color(0.5f, 0.2f, 0.2f));
            var dR  = div.GetComponent<RectTransform>();
            dR.anchorMin = new Vector2(i / 3f - 0.005f, 0); dR.anchorMax = new Vector2(i / 3f + 0.005f, 1);
            dR.offsetMin = dR.offsetMax = Vector2.zero;
        }

        // Estrelas (placeholders coloridas)
        Color[] starColors = { new Color(1,0.8f,0), new Color(1,0.8f,0), new Color(1,0.8f,0) };
        float[] starX = { 0.16f, 0.5f, 0.83f };
        var starImgs  = new Image[3];
        for (int i = 0; i < 3; i++)
        {
            var starGO = new GameObject("Star" + i);
            starGO.transform.SetParent(hud.transform, false);
            var starImg = starGO.AddComponent<Image>();
            starImg.color = starColors[i];
            var sR = starGO.GetComponent<RectTransform>();
            sR.anchorMin = sR.anchorMax = new Vector2(starX[i], 0);
            sR.pivot     = new Vector2(0.5f, 1);
            sR.anchoredPosition = new Vector2(0, 0);
            sR.sizeDelta = new Vector2(36, 36);
            var lbl = new GameObject("StarLabel");
            lbl.transform.SetParent(starGO.transform, false);
            var lt = lbl.AddComponent<TextMeshProUGUI>();
            lt.text = "★"; lt.fontSize = 28; lt.alignment = TextAlignmentOptions.Center;
            lt.color = Color.white;
            Stretch(lbl);
            starImgs[i] = starImg;
        }

        // Botão de dica "?"
        var btnHint = MakeButton(hud.transform, "BtnHint", "?", new Color(0.7f, 0.6f, 0.1f));
        var bhR = RT(btnHint.gameObject);
        bhR.anchorMin = bhR.anchorMax = new Vector2(1, 0.5f);
        bhR.pivot     = new Vector2(1, 0.5f);
        bhR.anchoredPosition = new Vector2(-10, 0);
        bhR.sizeDelta = new Vector2(70, 70);

        var hudCtrl = hud.AddComponent<HUDController>();
        SetF(hudCtrl, "timeBarFill", fill);
        SetF(hudCtrl, "starLeft",    starImgs[0]);
        SetF(hudCtrl, "starCenter",  starImgs[1]);
        SetF(hudCtrl, "starRight",   starImgs[2]);
        SetF(hudCtrl, "btnHint",     btnHint);

        return (hud, hudCtrl);
    }

    /// <summary>
    /// Cria um ConnectionItem (Fase 1) com placeholder colorido.
    /// </summary>
    static ConnectionItem MakeConnectionItem(Transform parent, string name, string label, Color color, float yPos)
    {
        var go  = new GameObject(name);
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.color = color;
        var item = go.AddComponent<ConnectionItem>();
        var r   = go.GetComponent<RectTransform>();
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
        r.anchoredPosition = new Vector2(0, yPos);
        r.sizeDelta = new Vector2(140, 140);

        // Label de texto
        var lblGO = new GameObject("Label");
        lblGO.transform.SetParent(go.transform, false);
        var tmp = lblGO.AddComponent<TextMeshProUGUI>();
        tmp.text      = label;
        tmp.fontSize  = 18;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color     = Color.black;
        Stretch(lblGO);

        return item;
    }

    /// <summary>
    /// Cria um DraggableItem (Fase 2) com placeholder colorido.
    /// </summary>
    static DraggableItem MakeDraggableItem(Transform parent, string name, string label, Color color, Vector2 pos)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.color = color;
        go.AddComponent<CanvasGroup>();
        var item = go.AddComponent<DraggableItem>();
        var r    = go.GetComponent<RectTransform>();
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
        r.anchoredPosition = pos;
        r.sizeDelta = new Vector2(130, 130);

        var lblGO = new GameObject("Label");
        lblGO.transform.SetParent(go.transform, false);
        var tmp   = lblGO.AddComponent<TextMeshProUGUI>();
        tmp.text      = label;
        tmp.fontSize  = 14;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color     = Color.black;
        Stretch(lblGO);

        return item;
    }

    /// <summary>
    /// Cria um QuizOption (Fase 3) com placeholder colorido.
    /// </summary>
    static QuizOption MakeQuizOption(Transform parent, string name, string label, Color color)
    {
        var go  = new GameObject(name);
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.color = color;
        go.AddComponent<Button>();
        var opt = go.AddComponent<QuizOption>();

        var lblGO = new GameObject("Label");
        lblGO.transform.SetParent(go.transform, false);
        var tmp   = lblGO.AddComponent<TextMeshProUGUI>();
        tmp.text      = label;
        tmp.fontSize  = 20;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color     = Color.white;
        Stretch(lblGO);

        return opt;
    }

    // ═════════════════════════════════════════════════════════════════════════
    // HELPERS — Layout
    // ═════════════════════════════════════════════════════════════════════════

    static void Stretch(GameObject go)
    {
        var r = go.GetComponent<RectTransform>() ?? go.AddComponent<RectTransform>();
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax  = Vector2.zero;
    }

    static void Center(GameObject go, Vector2 pos, Vector2 size)
    {
        var r = go.GetComponent<RectTransform>() ?? go.AddComponent<RectTransform>();
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
        r.pivot     = new Vector2(0.5f, 0.5f);
        r.anchoredPosition = pos;
        r.sizeDelta = size;
    }

    // Overload para GameObjects sem RectTransform próprio ainda
    static void Center(Component comp, Vector2 pos, Vector2 size) => Center(comp.gameObject, pos, size);

    static RectTransform RT(GameObject go)
        => go.GetComponent<RectTransform>() ?? go.AddComponent<RectTransform>();

    // ═════════════════════════════════════════════════════════════════════════
    // HELPERS — SerializedObject
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Define um campo serializado privado via SerializedObject.
    /// Funciona com todos os [SerializeField] dos scripts do jogo.
    /// </summary>
    static void SetF(Object target, string fieldName, Object value)
    {
        var so = new SerializedObject(target);
        var sp = so.FindProperty(fieldName);
        if (sp == null)
        {
            Debug.LogWarning($"[Setup] Campo '{fieldName}' não encontrado em {target.GetType().Name}");
            return;
        }
        sp.objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>
    /// Define um campo enum via SerializedObject (para DropZoneType etc.).
    /// </summary>
    static void SetF(Object target, string fieldName, int enumValue)
    {
        var so = new SerializedObject(target);
        var sp = so.FindProperty(fieldName);
        if (sp == null)
        {
            Debug.LogWarning($"[Setup] Campo enum '{fieldName}' não encontrado em {target.GetType().Name}");
            return;
        }
        sp.enumValueIndex = enumValue;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
#endif
