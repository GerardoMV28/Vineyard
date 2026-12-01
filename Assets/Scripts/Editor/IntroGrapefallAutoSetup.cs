#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Generador y actualizador no destructivo de:
/// 1) Escena de Pantalla de Título "StartScreen" (Assets/Scenes/StartScreen.unity) con ControladorPantallaInicio,
///    AnimacionBotonStart, MusicaInicioProcedural, lluvia ácida 2D diagonal, destellos ácidos y balanceo Sine Wave en el logo.
/// 2) Escena de Cinemática Inicial "Intro_Grapefall" (Assets/Scenes/Intro_Grapefall.unity) con únicamente sus 3 primeras diapositivas.
/// </summary>
[InitializeOnLoad]
public static class IntroGrapefallAutoSetup
{
    public const string StartScreenScenePath = "Assets/Scenes/StartScreen.unity";
    public const string IntroScenePath = "Assets/Scenes/Intro_Grapefall.unity";
    private const string LegacyIntroNivel2ScenePath = "Assets/Scenes/Intro_Nivel2.unity";
    private const string Nivel1ScenePath = "Assets/Scenes/Nivel1.unity";
    private const string Nivel1LegacyScenePath = "Assets/Scenes/nivel1nocompleto.unity";
    private const string Nivel2ScenePath = "Assets/Scenes/Nivel2.unity";
    private const string Nivel3ScenePath = "Assets/Scenes/Nivel3.unity";
    private const string Nivel4ScenePath = "Assets/Scenes/Nivel4.unity";
    private const string CustomTmpFontAssetPath = "Assets/UI/VineyardNarradorTMPFont.asset";

    private const string ArtUiFolder = "Assets/Art/UI";
    private const string StartBgArtUiPath = "Assets/Art/UI/pantalla_inicio_final.jpg";
    private const string StartBgLegacyUiPath = "Assets/UI/pantalla_inicio_final.jpg";
    private const string StartPressSlicePath = "Assets/Art/UI/pantalla_inicio_press_start_slice.png";
    private const string StartLogoSlicePath = "Assets/Art/UI/pantalla_inicio_logo_grapefall_slice.png";
    private const string StartAcidGlowSpritePath = "Assets/Art/UI/pantalla_inicio_destellos_acidos.png";

    private const string CinematicsIntroFolder = "Assets/Art/Cinematics/Intro";
    private const string LegacyCinematicasNivel2Folder = "Assets/Art/Cinematicas/Nivel2";
    private const string LegacyCinematicasRootFolder = "Assets/Art/Cinematicas";
    private const string LegacyCinematicsNivel2AltFolder = "Assets/Art/Cinematics/Nivel2";
    private const string RpgDialogFrameJpgPath = "Assets/Art/Cinematics/Intro/marco_dialogo_rpg.jpg";
    private const string RpgBadgeSpritePath = "Assets/Art/Cinematics/Intro/badge_siguiente_rpg16bit.png";
    private const string IrisWipePrefabPath = "Assets/Prefabs/TransicionCirculoNegro.prefab";

    private const string SetupPrefKey = "Vineyard_IntroGrapefall_SetupVersion";
    private const int CurrentVersion = 9;

    private static readonly string[] DefaultSlideSpriteGuids = new string[]
    {
        "a0e6c14abcb3f724b8b4e306f4b0a15c",
        "e8e383a0c6785e44fb57125e9d409453",
        "6b2788cdbccd6a342bda75e7b9a18aa1"
    };

    static IntroGrapefallAutoSetup()
    {
        EditorApplication.delayCall += RunAutoSetupIfNeeded;
    }

    private static void RunAutoSetupIfNeeded()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        CleanupLegacyIntroNivel2Assets();

        bool needsVersion = EditorPrefs.GetInt(SetupPrefKey, 0) < CurrentVersion;
        bool needsStart = !File.Exists(StartScreenScenePath);
        bool needsIntro = !File.Exists(IntroScenePath);

        if (needsVersion || needsStart || needsIntro)
        {
            BuildAllStartAndIntroScenes(openSceneAtEnd: StartScreenScenePath, showDialog: false);
        }
    }

    [MenuItem("Herramientas Vineyard/Construir Escena StartScreen (Pantalla de Título - pantalla_inicio_final.jpg)")]
    public static void BuildStartScreenFromMenu()
    {
        BuildAllStartAndIntroScenes(openSceneAtEnd: StartScreenScenePath, showDialog: true);
    }

    [MenuItem("Herramientas Vineyard/Abrir Escena StartScreen")]
    public static void OpenStartScreenMenu()
    {
        if (!File.Exists(StartScreenScenePath))
        {
            BuildAllStartAndIntroScenes(openSceneAtEnd: StartScreenScenePath, showDialog: false);
            return;
        }

        EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
        EditorSceneManager.OpenScene(StartScreenScenePath, OpenSceneMode.Single);
    }

    [MenuItem("Herramientas Vineyard/Construir Escena Intro_Grapefall (Cinemática Inicial - 3 Diapositivas)")]
    public static void BuildFromMenu()
    {
        BuildAllStartAndIntroScenes(openSceneAtEnd: IntroScenePath, showDialog: true);
    }

    [MenuItem("Herramientas Vineyard/Abrir Escena Intro_Grapefall")]
    public static void OpenIntroSceneMenu()
    {
        if (!File.Exists(IntroScenePath))
        {
            BuildAllStartAndIntroScenes(openSceneAtEnd: IntroScenePath, showDialog: false);
            return;
        }

        EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
        EditorSceneManager.OpenScene(IntroScenePath, OpenSceneMode.Single);
    }

    public static void BuildIntroGrapefallSceneAndFlow(bool openIntroAtEnd, bool showDialog)
    {
        BuildAllStartAndIntroScenes(openIntroAtEnd ? IntroScenePath : StartScreenScenePath, showDialog);
    }

    public static void BuildAllStartAndIntroScenes(string openSceneAtEnd, bool showDialog)
    {
        EnsureDirectories();
        CleanupLegacyIntroNivel2Assets();

        TMP_FontAsset tmpFont = GetOrCreateValidTmpFontAsset();
        Sprite rpgDialogSprite = ConfigureOrCreateRpgDialogFrameSprite();
        Sprite rpgBadgeSprite = CreateOrLoadRetroBadgeSprite();

        CreateOrUpdateIrisWipePrefab();

        Scene initialActiveScene = EditorSceneManager.GetActiveScene();
        string initialScenePath = initialActiveScene.path;
        if (initialActiveScene.isDirty && !string.IsNullOrEmpty(initialScenePath) && initialScenePath != LegacyIntroNivel2ScenePath)
        {
            EditorSceneManager.SaveOpenScenes();
        }

        // 1. Actualizar o construir StartScreen.unity con pantalla_inicio_final.jpg + BotonAjustes + PanelAjustes RPG 16-bit
        BuildOrUpdateStartScreenScene(tmpFont, rpgDialogSprite, rpgBadgeSprite, out GameObject startCanvasObj);

        // 2. Actualizar Intro_Grapefall.unity con las 3 primeras diapositivas
        BuildOrUpdateIntroGrapefallScene(tmpFont, rpgDialogSprite, rpgBadgeSprite, out GameObject introCanvasObj);

        // 3. Registrar StartScreen -> Intro_Grapefall -> Nivel1 -> Nivel2 -> Nivel3 -> Nivel4 en Build Profiles
        RegisterIntroInBuildSettings();

        EditorPrefs.SetInt(SetupPrefKey, CurrentVersion);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        string sceneToOpen = !string.IsNullOrEmpty(openSceneAtEnd) ? openSceneAtEnd : StartScreenScenePath;
        if (File.Exists(sceneToOpen) && EditorSceneManager.GetActiveScene().path != sceneToOpen)
        {
            EditorSceneManager.OpenScene(sceneToOpen, OpenSceneMode.Single);
        }

        if (showDialog)
        {
            EditorUtility.DisplayDialog(
                "Grapefall - StartScreen.unity Actualizada",
                "¡La escena 'StartScreen.unity' y 'ControladorPantallaInicio.cs' están listos!\n\n" +
                "1. FondoPantalla configurado con 'pantalla_inicio_final.jpg' (Sprite 2D and UI, Point filter, Compression: None, Stretch-Stretch 0,0,0,0 y Preserve Aspect = true sobre cámara negra).\n" +
                "2. Animación con vida: 'AnimacionBotonStart.cs' alternando opacidad (0.3 a 1.0 cada 0.8s) en PRESS START, balanceo Sine Wave en el logo GRAPEFALL, lluvia ácida 2D diagonal semitransparente y destellos verdes oscilantes.\n" +
                "3. Interactividad completa (Enter, Espacio, Clic izquierdo o Mando): desactiva dobles pulsaciones, parpadea 5 veces rápido, atenúa la música, ejecuta el cierre de círculo negro (~1.4s) y carga 'Intro_Grapefall'.\n" +
                "4. Banda sonora tenebrosa y tranquila de 16 bits ('MusicaInicioProcedural.cs', volumen ~0.20) con fade-out completo.",
                "¡Excelente!"
            );
        }
    }

    // ========================================================================
    // CONSTRUCCIÓN Y ACTUALIZACIÓN DE STARTSCREEN.UNITY (CON SISTEMA DE AJUSTES)
    // ========================================================================
    private static void BuildOrUpdateStartScreenScene(
        TMP_FontAsset tmpFont,
        Sprite rpgDialogSprite,
        Sprite rpgBadgeSprite,
        out GameObject canvasObj)
    {
        ConfigureAndPrepareStartScreenSprites(
            out Sprite bgSprite,
            out Sprite pressStartSliceSprite,
            out Sprite logoSliceSprite,
            out Sprite acidGlowSprite
        );

        Scene activeScene = EditorSceneManager.GetActiveScene();
        Scene startScene;
        if (activeScene.path == StartScreenScenePath || activeScene.name == "StartScreen")
        {
            startScene = activeScene;
        }
        else if (File.Exists(StartScreenScenePath))
        {
            startScene = EditorSceneManager.OpenScene(StartScreenScenePath, OpenSceneMode.Single);
        }
        else
        {
            startScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        GameObject strayEnemies = GameObject.Find("Enemigos_Nivel1");
        if (strayEnemies != null)
        {
            Object.DestroyImmediate(strayEnemies);
        }

        // 1. Cámara Principal 2D con fondo negro
        Camera cam = Camera.main ?? Object.FindAnyObjectByType<Camera>();
        if (cam == null)
        {
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            camObj.transform.position = new Vector3(0f, 0f, -10f);
            cam = camObj.AddComponent<Camera>();
            camObj.AddComponent<AudioListener>();
        }
        cam.orthographic = true;
        cam.orthographicSize = 5f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;

        // 2. EventSystem
        if (Object.FindAnyObjectByType<EventSystem>() == null)
        {
            GameObject esObj = new GameObject("EventSystem");
            esObj.AddComponent<EventSystem>();
            esObj.AddComponent<InputSystemUIInputModule>();
        }

        // 3. Canvas (1920x1080)
        Canvas canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas == null)
        {
            canvasObj = new GameObject("Canvas");
            canvas = canvasObj.AddComponent<Canvas>();
        }
        else
        {
            canvasObj = canvas.gameObject;
            canvasObj.name = "Canvas";
        }

        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = GetOrAddComponent<CanvasScaler>(canvasObj);
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        GetOrAddComponent<GraphicRaycaster>(canvasObj);

        // 2 AudioSources en el Canvas: [0] SFX de confirmación Start, [1] MusicaInicioProcedural
        AudioSource[] audioSources = canvasObj.GetComponents<AudioSource>();
        AudioSource sfxAudio = audioSources.Length > 0 ? audioSources[0] : canvasObj.AddComponent<AudioSource>();
        sfxAudio.playOnAwake = false;
        sfxAudio.loop = false;
        sfxAudio.spatialBlend = 0f;
        sfxAudio.volume = 0.85f;

        AudioSource bgmAudio = audioSources.Length > 1 ? audioSources[1] : canvasObj.AddComponent<AudioSource>();
        bgmAudio.playOnAwake = false;
        bgmAudio.loop = true;
        bgmAudio.spatialBlend = 0f;
        bgmAudio.volume = 0.20f;

        // 4. FondoNegro detrás de FondoPantalla
        GameObject bgBlackObj = FindOrCreateChild(canvasObj.transform, "FondoNegro");
        bgBlackObj.transform.SetSiblingIndex(0);
        RectTransform bgBlackRect = GetOrAddComponent<RectTransform>(bgBlackObj);
        bgBlackRect.anchorMin = Vector2.zero;
        bgBlackRect.anchorMax = Vector2.one;
        bgBlackRect.offsetMin = Vector2.zero;
        bgBlackRect.offsetMax = Vector2.zero;
        Image bgBlackImg = GetOrAddComponent<Image>(bgBlackObj);
        bgBlackImg.color = Color.black;
        bgBlackImg.raycastTarget = false;

        // 5. FondoPantalla (anclas Stretch-Stretch en 0,0,0,0 con Preserve Aspect = true)
        GameObject fondoObj = FindOrCreateChild(canvasObj.transform, "FondoPantalla");
        fondoObj.transform.SetSiblingIndex(1);
        RectTransform fondoRect = GetOrAddComponent<RectTransform>(fondoObj);
        fondoRect.anchorMin = Vector2.zero;
        fondoRect.anchorMax = Vector2.one;
        fondoRect.offsetMin = Vector2.zero;
        fondoRect.offsetMax = Vector2.zero;

        Image fondoImg = GetOrAddComponent<Image>(fondoObj);
        fondoImg.sprite = bgSprite;
        fondoImg.color = Color.white;
        fondoImg.preserveAspect = true;
        fondoImg.raycastTarget = true;

        // 6. DestellosAcidosOverlay (oscilación sutil en la opacidad de los charcos verdes de acidificación)
        GameObject acidObj = FindOrCreateChild(fondoObj.transform, "DestellosAcidosOverlay");
        RectTransform acidRect = GetOrAddComponent<RectTransform>(acidObj);
        acidRect.anchorMin = new Vector2(0.06f, 0.10f);
        acidRect.anchorMax = new Vector2(0.48f, 0.26f);
        acidRect.offsetMin = Vector2.zero;
        acidRect.offsetMax = Vector2.zero;
        Image acidImg = GetOrAddComponent<Image>(acidObj);
        acidImg.sprite = acidGlowSprite;
        acidImg.color = new Color(0.35f, 1.0f, 0.25f, 0.16f);
        acidImg.raycastTarget = false;

        // 7. LogoGrapefallFlotante (recorte exacto del gran logotipo GRAPEFALL con balanceo Sine Wave de ~6.5 px)
        GameObject logoObj = FindOrCreateChild(fondoObj.transform, "LogoGrapefallFlotante");
        RectTransform logoRect = GetOrAddComponent<RectTransform>(logoObj);
        logoRect.anchorMin = new Vector2(0.130f, 0.560f);
        logoRect.anchorMax = new Vector2(0.875f, 0.945f);
        logoRect.offsetMin = Vector2.zero;
        logoRect.offsetMax = Vector2.zero;
        logoRect.anchoredPosition = Vector2.zero;
        Image logoImg = GetOrAddComponent<Image>(logoObj);
        if (logoSliceSprite != null)
        {
            logoImg.sprite = logoSliceSprite;
            logoImg.color = Color.white;
            logoImg.preserveAspect = true;
        }
        else
        {
            logoImg.color = new Color(1f, 1f, 1f, 0f);
        }
        logoImg.raycastTarget = false;

        // 8. BotonPressStart con AnimacionBotonStart.cs (opacidad 0.3 a 1.0 cada 0.8s y parpadeo rápido 5x)
        GameObject pressObj = FindOrCreateChild(fondoObj.transform, "BotonPressStart");
        RectTransform pressRect = GetOrAddComponent<RectTransform>(pressObj);
        pressRect.anchorMin = new Vector2(0.385f, 0.024f);
        pressRect.anchorMax = new Vector2(0.615f, 0.088f);
        pressRect.offsetMin = Vector2.zero;
        pressRect.offsetMax = Vector2.zero;

        CanvasGroup pressCg = GetOrAddComponent<CanvasGroup>(pressObj);
        pressCg.alpha = 1f;

        Image pressImg = GetOrAddComponent<Image>(pressObj);
        if (pressStartSliceSprite != null)
        {
            pressImg.sprite = pressStartSliceSprite;
            pressImg.color = Color.white;
            pressImg.preserveAspect = true;
        }
        else
        {
            pressImg.color = new Color(1f, 0.88f, 0.36f, 1f);
        }
        pressImg.raycastTarget = true;

        Button pressBtn = GetOrAddComponent<Button>(pressObj);
        pressBtn.targetGraphic = pressImg;

        AnimacionBotonStart animStart = GetOrAddComponent<AnimacionBotonStart>(pressObj);
        animStart.opacidadMinima = 0.30f;
        animStart.opacidadMaxima = 1.00f;
        animStart.intervaloAlternancia = 0.80f;
        animStart.cantidadParpadeosRapidos = 5;
        animStart.semiPeriodoParpadeoRapido = 0.055f;
        animStart.canvasGroup = pressCg;
        animStart.graficoObjetivo = pressImg;

        // 9. BotonAjustes discreto en la esquina superior derecha (estética RPG 16-bit color vino #4A0E24 + borde plateado)
        GameObject settingsBtnObj = FindOrCreateChild(canvasObj.transform, "BotonAjustes");
        settingsBtnObj.transform.SetSiblingIndex(2);
        RectTransform settingsBtnRect = GetOrAddComponent<RectTransform>(settingsBtnObj);
        settingsBtnRect.anchorMin = new Vector2(1f, 1f);
        settingsBtnRect.anchorMax = new Vector2(1f, 1f);
        settingsBtnRect.pivot = new Vector2(1f, 1f);
        settingsBtnRect.anchoredPosition = new Vector2(-34f, -26f);
        settingsBtnRect.sizeDelta = new Vector2(188f, 50f);

        Image settingsBtnImg = GetOrAddComponent<Image>(settingsBtnObj);
        if (rpgBadgeSprite != null)
        {
            settingsBtnImg.sprite = rpgBadgeSprite;
            settingsBtnImg.type = Image.Type.Sliced;
            settingsBtnImg.color = Color.white;
        }
        else
        {
            settingsBtnImg.color = new Color(0.29f, 0.055f, 0.141f, 0.96f); // #4A0E24
        }

        Outline settingsBtnOutline = GetOrAddComponent<Outline>(settingsBtnObj);
        settingsBtnOutline.effectColor = new Color(0.84f, 0.88f, 0.94f, 0.95f);
        settingsBtnOutline.effectDistance = new Vector2(2f, -2f);

        Button settingsBtn = GetOrAddComponent<Button>(settingsBtnObj);
        settingsBtn.targetGraphic = settingsBtnImg;
        ColorBlock settingsCb = settingsBtn.colors;
        settingsCb.normalColor = Color.white;
        settingsCb.highlightedColor = new Color(1f, 0.94f, 0.80f, 1f);
        settingsCb.pressedColor = new Color(0.82f, 0.70f, 0.62f, 1f);
        settingsBtn.colors = settingsCb;

        GameObject settingsTxtObj = FindOrCreateChild(settingsBtnObj.transform, "TextoBotonAjustes");
        RectTransform settingsTxtRect = GetOrAddComponent<RectTransform>(settingsTxtObj);
        settingsTxtRect.anchorMin = Vector2.zero;
        settingsTxtRect.anchorMax = Vector2.one;
        settingsTxtRect.offsetMin = Vector2.zero;
        settingsTxtRect.offsetMax = Vector2.zero;

        TextMeshProUGUI settingsTmp = GetOrAddComponent<TextMeshProUGUI>(settingsTxtObj);
        if (tmpFont != null)
            settingsTmp.font = tmpFont;
        settingsTmp.text = "⚙ AJUSTES";
        settingsTmp.color = Color.white;
        settingsTmp.fontSize = 22f;
        settingsTmp.fontStyle = FontStyles.Bold;
        settingsTmp.alignment = TextAlignmentOptions.Center;
        settingsTmp.raycastTarget = false;

        Shadow settingsTxtShadow = GetOrAddComponent<Shadow>(settingsTxtObj);
        settingsTxtShadow.effectColor = Color.black;
        settingsTxtShadow.effectDistance = new Vector2(2f, -2f);

        // 10. PanelAjustes modal centrado sobre la pantalla (Estética RPG 16-bit Color Vino, desactivado por defecto)
        BuildOrUpdateSettingsModalUI(
            canvasObj.transform,
            tmpFont,
            rpgDialogSprite,
            rpgBadgeSprite,
            out GameObject panelAjustesObj,
            out RectTransform ventanaAjustesRect,
            out Slider sliderMusica,
            out TextMeshProUGUI textoPorcentajeMusica,
            out Slider sliderPersonajesSFX,
            out TextMeshProUGUI textoPorcentajePersonajesSFX,
            out Button botonAtrasAjustes,
            out Button botonCerrarAjustes
        );
        panelAjustesObj.transform.SetSiblingIndex(3);
        panelAjustesObj.SetActive(false);

        // 11. TransicionCirculoNegro_Overlay (Iris Wipe de ~1.4s al final del Canvas)
        GameObject irisObj = FindOrCreateChild(canvasObj.transform, "TransicionCirculoNegro_Overlay");
        irisObj.transform.SetAsLastSibling();
        RectTransform irisRect = GetOrAddComponent<RectTransform>(irisObj);
        irisRect.anchorMin = Vector2.zero;
        irisRect.anchorMax = Vector2.one;
        irisRect.offsetMin = Vector2.zero;
        irisRect.offsetMax = Vector2.zero;

        Image irisImg = GetOrAddComponent<Image>(irisObj);
        irisImg.color = Color.white;
        irisImg.raycastTarget = false;
        irisImg.enabled = false;

        TransicionCirculoNegro irisComp = GetOrAddComponent<TransicionCirculoNegro>(irisObj);
        irisComp.imagenOverlay = irisImg;
        irisComp.duracionCierre = 1.4f;
        irisComp.colorCirculo = Color.black;

        // 12. MusicaInicioProcedural (melodía 16-bit tenebrosa y tranquila a volumen ~0.20)
        MusicaInicioProcedural musicaComp = GetOrAddComponent<MusicaInicioProcedural>(canvasObj);
        musicaComp.audioSourceMusica = bgmAudio;
        musicaComp.volumenBase = 0.20f;
        musicaComp.duracionFadeIn = 1.4f;
        musicaComp.reproducirAlIniciar = true;

        // 13. ControladorPantallaInicio en el Canvas
        ControladorPantallaInicio controlador = GetOrAddComponent<ControladorPantallaInicio>(canvasObj);
        controlador.fondoPantalla = fondoImg;
        controlador.animacionBotonStart = animStart;
        controlador.botonPressStart = pressBtn;
        controlador.logoGrapefallRect = logoRect;
        controlador.amplitudFlotacionLogo = 6.5f;
        controlador.velocidadFlotacionLogo = 1.65f;
        controlador.destellosAcidosOverlay = acidImg;
        controlador.activarLluviaAcidaDiagonal = true;
        controlador.botonAjustes = settingsBtn;
        controlador.panelAjustes = panelAjustesObj;
        controlador.ventanaAjustesRect = ventanaAjustesRect;
        controlador.sliderMusica = sliderMusica;
        controlador.textoPorcentajeMusica = textoPorcentajeMusica;
        controlador.sliderPersonajesSFX = sliderPersonajesSFX;
        controlador.textoPorcentajePersonajesSFX = textoPorcentajePersonajesSFX;
        controlador.botonAtrasAjustes = botonAtrasAjustes;
        controlador.botonCerrarAjustes = botonCerrarAjustes;
        controlador.escenaDestino = "Intro_Grapefall";
        controlador.transicionCirculoNegro = irisComp;
        controlador.duracionIrisWipe = 1.4f;
        controlador.musicaInicio = musicaComp;
        controlador.sfxAudioSource = sfxAudio;
        controlador.sonidoStart = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX_MetaVictoria.wav")
                                  ?? AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX_LanzarCorcho.wav");
        controlador.volumenSonidoStart = 0.85f;

        UnityEventTools.RemovePersistentListener(pressBtn.onClick, controlador.ActivarInicioJuego);
        UnityEventTools.AddPersistentListener(pressBtn.onClick, controlador.ActivarInicioJuego);

        UnityEventTools.RemovePersistentListener(settingsBtn.onClick, controlador.AbrirPanelAjustes);
        UnityEventTools.AddPersistentListener(settingsBtn.onClick, controlador.AbrirPanelAjustes);

        UnityEventTools.RemovePersistentListener(botonAtrasAjustes.onClick, controlador.CerrarPanelAjustes);
        UnityEventTools.AddPersistentListener(botonAtrasAjustes.onClick, controlador.CerrarPanelAjustes);

        UnityEventTools.RemovePersistentListener(botonCerrarAjustes.onClick, controlador.CerrarPanelAjustes);
        UnityEventTools.AddPersistentListener(botonCerrarAjustes.onClick, controlador.CerrarPanelAjustes);

        UnityEngine.Events.UnityAction<float> musicaAction = controlador.AlCambiarSliderMusica;
        UnityEventTools.RemovePersistentListener(sliderMusica.onValueChanged, musicaAction);
        UnityEventTools.AddPersistentListener(sliderMusica.onValueChanged, musicaAction);

        UnityEngine.Events.UnityAction<float> sfxAction = controlador.AlCambiarSliderPersonajesSFX;
        UnityEventTools.RemovePersistentListener(sliderPersonajesSFX.onValueChanged, sfxAction);
        UnityEventTools.AddPersistentListener(sliderPersonajesSFX.onValueChanged, sfxAction);

        EditorUtility.SetDirty(animStart);
        EditorUtility.SetDirty(irisComp);
        EditorUtility.SetDirty(musicaComp);
        EditorUtility.SetDirty(controlador);
        EditorUtility.SetDirty(canvasObj);

        EditorSceneManager.MarkSceneDirty(startScene);
        EditorSceneManager.SaveScene(startScene, StartScreenScenePath);
    }

    private static void BuildOrUpdateSettingsModalUI(
        Transform canvasTransform,
        TMP_FontAsset tmpFont,
        Sprite rpgDialogSprite,
        Sprite rpgBadgeSprite,
        out GameObject panelAjustesObj,
        out RectTransform ventanaRect,
        out Slider sliderMusica,
        out TextMeshProUGUI textoPorcentajeMusica,
        out Slider sliderPersonajesSFX,
        out TextMeshProUGUI textoPorcentajePersonajesSFX,
        out Button botonAtras,
        out Button botonCerrar)
    {
        // Backdrop oscuro semitransparente que bloquea clics hacia la pantalla de título mientras está abierto
        panelAjustesObj = FindOrCreateChild(canvasTransform, "PanelAjustes");
        RectTransform backdropRect = GetOrAddComponent<RectTransform>(panelAjustesObj);
        backdropRect.anchorMin = Vector2.zero;
        backdropRect.anchorMax = Vector2.one;
        backdropRect.offsetMin = Vector2.zero;
        backdropRect.offsetMax = Vector2.zero;

        Image backdropImg = GetOrAddComponent<Image>(panelAjustesObj);
        backdropImg.color = new Color(0.03f, 0.01f, 0.05f, 0.78f);
        backdropImg.raycastTarget = true;

        // Ventana central estilo RPG 16-bit color vino (#4A0E24) con doble borde plateado
        GameObject ventanaObj = FindOrCreateChild(panelAjustesObj.transform, "VentanaAjustesRPG");
        ventanaRect = GetOrAddComponent<RectTransform>(ventanaObj);
        ventanaRect.anchorMin = new Vector2(0.24f, 0.21f);
        ventanaRect.anchorMax = new Vector2(0.76f, 0.79f);
        ventanaRect.offsetMin = Vector2.zero;
        ventanaRect.offsetMax = Vector2.zero;

        Image ventanaImg = GetOrAddComponent<Image>(ventanaObj);
        if (rpgDialogSprite != null)
        {
            ventanaImg.sprite = rpgDialogSprite;
            ventanaImg.color = Color.white;
            ventanaImg.type = (rpgDialogSprite.border.sqrMagnitude > 0.1f) ? Image.Type.Sliced : Image.Type.Simple;
        }
        else
        {
            ventanaImg.color = new Color(0.29f, 0.055f, 0.141f, 0.98f); // #4A0E24
        }

        Outline ventanaOutline = GetOrAddComponent<Outline>(ventanaObj);
        ventanaOutline.effectColor = new Color(0.84f, 0.88f, 0.94f, 0.95f);
        ventanaOutline.effectDistance = new Vector2(2.5f, -2.5f);

        Shadow ventanaShadow = GetOrAddComponent<Shadow>(ventanaObj);
        ventanaShadow.effectColor = new Color(0f, 0f, 0f, 0.90f);
        ventanaShadow.effectDistance = new Vector2(6f, -6f);

        // Título superior: "Ajustes"
        GameObject tituloObj = FindOrCreateChild(ventanaObj.transform, "TituloAjustes");
        RectTransform tituloRect = GetOrAddComponent<RectTransform>(tituloObj);
        tituloRect.anchorMin = new Vector2(0.08f, 0.78f);
        tituloRect.anchorMax = new Vector2(0.92f, 0.93f);
        tituloRect.offsetMin = Vector2.zero;
        tituloRect.offsetMax = Vector2.zero;

        TextMeshProUGUI tituloTmp = GetOrAddComponent<TextMeshProUGUI>(tituloObj);
        if (tmpFont != null)
            tituloTmp.font = tmpFont;
        tituloTmp.text = "Ajustes";
        tituloTmp.color = Color.white;
        tituloTmp.fontSize = 42f;
        tituloTmp.fontStyle = FontStyles.Bold;
        tituloTmp.alignment = TextAlignmentOptions.Center;
        tituloTmp.raycastTarget = false;

        Outline tituloOut = GetOrAddComponent<Outline>(tituloObj);
        tituloOut.effectColor = Color.black;
        tituloOut.effectDistance = new Vector2(2f, -2f);

        Shadow tituloSh = GetOrAddComponent<Shadow>(tituloObj);
        tituloSh.effectColor = Color.black;
        tituloSh.effectDistance = new Vector2(3f, -3f);

        // Barra 1: "Música" (Slider 0.0 a 1.0, valor inicial 0.8)
        BuildOrUpdateRetroVolumeSliderRow(
            ventanaObj.transform,
            "FilaMusica",
            "Música",
            "SliderMusica",
            "TextoPorcentajeMusica",
            new Vector2(0.07f, 0.54f),
            new Vector2(0.93f, 0.72f),
            tmpFont,
            rpgBadgeSprite,
            out sliderMusica,
            out textoPorcentajeMusica
        );

        // Barra 2: "Sonido de Personajes" (Slider 0.0 a 1.0, valor inicial 0.8)
        BuildOrUpdateRetroVolumeSliderRow(
            ventanaObj.transform,
            "FilaPersonajesSFX",
            "Sonido de Personajes",
            "SliderPersonajesSFX",
            "TextoPorcentajePersonajesSFX",
            new Vector2(0.07f, 0.31f),
            new Vector2(0.93f, 0.49f),
            tmpFont,
            rpgBadgeSprite,
            out sliderPersonajesSFX,
            out textoPorcentajePersonajesSFX
        );

        // Botones inferiores: "Atrás" y "Cerrar"
        botonAtras = BuildOrUpdateRetroSettingsButton(
            ventanaObj.transform,
            "BotonAtras",
            "◀ ATRÁS",
            new Vector2(0.16f, 0.08f),
            new Vector2(0.45f, 0.21f),
            tmpFont,
            rpgBadgeSprite
        );

        botonCerrar = BuildOrUpdateRetroSettingsButton(
            ventanaObj.transform,
            "BotonCerrar",
            "CERRAR ✕",
            new Vector2(0.55f, 0.08f),
            new Vector2(0.84f, 0.21f),
            tmpFont,
            rpgBadgeSprite
        );
    }

    private static void BuildOrUpdateRetroVolumeSliderRow(
        Transform parent,
        string rowName,
        string labelText,
        string sliderName,
        string percentName,
        Vector2 anchorMin,
        Vector2 anchorMax,
        TMP_FontAsset tmpFont,
        Sprite rpgBadgeSprite,
        out Slider slider,
        out TextMeshProUGUI percentTmp)
    {
        GameObject rowObj = FindOrCreateChild(parent, rowName);
        RectTransform rowRect = GetOrAddComponent<RectTransform>(rowObj);
        rowRect.anchorMin = anchorMin;
        rowRect.anchorMax = anchorMax;
        rowRect.offsetMin = Vector2.zero;
        rowRect.offsetMax = Vector2.zero;

        // Etiqueta a la izquierda
        GameObject labelObj = FindOrCreateChild(rowObj.transform, "Etiqueta");
        RectTransform labelRect = GetOrAddComponent<RectTransform>(labelObj);
        labelRect.anchorMin = new Vector2(0f, 0f);
        labelRect.anchorMax = new Vector2(0.40f, 1f);
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;

        TextMeshProUGUI labelTmp = GetOrAddComponent<TextMeshProUGUI>(labelObj);
        if (tmpFont != null)
            labelTmp.font = tmpFont;
        labelTmp.text = labelText;
        labelTmp.color = Color.white;
        labelTmp.fontSize = 27f;
        labelTmp.enableAutoSizing = true;
        labelTmp.fontSizeMin = 18f;
        labelTmp.fontSizeMax = 28f;
        labelTmp.fontStyle = FontStyles.Bold;
        labelTmp.alignment = TextAlignmentOptions.MidlineLeft;
        labelTmp.raycastTarget = false;

        Shadow labelSh = GetOrAddComponent<Shadow>(labelObj);
        labelSh.effectColor = Color.black;
        labelSh.effectDistance = new Vector2(2f, -2f);

        // Slider estilizado en el centro
        GameObject sliderObj = FindOrCreateChild(rowObj.transform, sliderName);
        RectTransform sliderRect = GetOrAddComponent<RectTransform>(sliderObj);
        sliderRect.anchorMin = new Vector2(0.42f, 0.22f);
        sliderRect.anchorMax = new Vector2(0.84f, 0.78f);
        sliderRect.offsetMin = Vector2.zero;
        sliderRect.offsetMax = Vector2.zero;

        // Background del Slider (carril vino oscuro con borde plateado)
        GameObject bgObj = FindOrCreateChild(sliderObj.transform, "Background");
        RectTransform bgRect = GetOrAddComponent<RectTransform>(bgObj);
        bgRect.anchorMin = new Vector2(0f, 0.20f);
        bgRect.anchorMax = new Vector2(1f, 0.80f);
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;

        Image bgImg = GetOrAddComponent<Image>(bgObj);
        bgImg.color = new Color(0.14f, 0.02f, 0.07f, 1f);
        Outline bgOut = GetOrAddComponent<Outline>(bgObj);
        bgOut.effectColor = new Color(0.75f, 0.80f, 0.88f, 0.90f);
        bgOut.effectDistance = new Vector2(1.5f, -1.5f);

        // Fill Area
        GameObject fillAreaObj = FindOrCreateChild(sliderObj.transform, "Fill Area");
        RectTransform fillAreaRect = GetOrAddComponent<RectTransform>(fillAreaObj);
        fillAreaRect.anchorMin = new Vector2(0f, 0.20f);
        fillAreaRect.anchorMax = new Vector2(1f, 0.80f);
        fillAreaRect.offsetMin = new Vector2(4f, 4f);
        fillAreaRect.offsetMax = new Vector2(-4f, -4f);

        GameObject fillObj = FindOrCreateChild(fillAreaObj.transform, "Fill");
        RectTransform fillRect = GetOrAddComponent<RectTransform>(fillObj);
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;

        Image fillImg = GetOrAddComponent<Image>(fillObj);
        // Relleno color vino brillante / dorado cálido
        fillImg.color = new Color(0.92f, 0.68f, 0.24f, 1f);

        // Handle Slide Area
        GameObject handleAreaObj = FindOrCreateChild(sliderObj.transform, "Handle Slide Area");
        RectTransform handleAreaRect = GetOrAddComponent<RectTransform>(handleAreaObj);
        handleAreaRect.anchorMin = Vector2.zero;
        handleAreaRect.anchorMax = Vector2.one;
        handleAreaRect.offsetMin = new Vector2(10f, 0f);
        handleAreaRect.offsetMax = new Vector2(-10f, 0f);

        GameObject handleObj = FindOrCreateChild(handleAreaObj.transform, "Handle");
        RectTransform handleRect = GetOrAddComponent<RectTransform>(handleObj);
        handleRect.sizeDelta = new Vector2(22f, 36f);

        Image handleImg = GetOrAddComponent<Image>(handleObj);
        if (rpgBadgeSprite != null)
        {
            handleImg.sprite = rpgBadgeSprite;
            handleImg.type = Image.Type.Sliced;
            handleImg.color = new Color(1f, 0.92f, 0.72f, 1f);
        }
        else
        {
            handleImg.color = new Color(0.95f, 0.95f, 0.98f, 1f);
        }

        slider = GetOrAddComponent<Slider>(sliderObj);
        slider.fillRect = fillRect;
        slider.handleRect = handleRect;
        slider.targetGraphic = handleImg;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 0.8f;

        // Texto de porcentaje a la derecha ("80%")
        GameObject percentObj = FindOrCreateChild(rowObj.transform, percentName);
        RectTransform percentRect = GetOrAddComponent<RectTransform>(percentObj);
        percentRect.anchorMin = new Vector2(0.86f, 0f);
        percentRect.anchorMax = new Vector2(1f, 1f);
        percentRect.offsetMin = Vector2.zero;
        percentRect.offsetMax = Vector2.zero;

        percentTmp = GetOrAddComponent<TextMeshProUGUI>(percentObj);
        if (tmpFont != null)
            percentTmp.font = tmpFont;
        percentTmp.text = "80%";
        percentTmp.color = new Color(1f, 0.90f, 0.52f, 1f);
        percentTmp.fontSize = 26f;
        percentTmp.fontStyle = FontStyles.Bold;
        percentTmp.alignment = TextAlignmentOptions.MidlineRight;
        percentTmp.raycastTarget = false;

        Shadow percentSh = GetOrAddComponent<Shadow>(percentObj);
        percentSh.effectColor = Color.black;
        percentSh.effectDistance = new Vector2(2f, -2f);
    }

    private static Button BuildOrUpdateRetroSettingsButton(
        Transform parent,
        string btnName,
        string labelText,
        Vector2 anchorMin,
        Vector2 anchorMax,
        TMP_FontAsset tmpFont,
        Sprite rpgBadgeSprite)
    {
        GameObject btnObj = FindOrCreateChild(parent, btnName);
        RectTransform btnRect = GetOrAddComponent<RectTransform>(btnObj);
        btnRect.anchorMin = anchorMin;
        btnRect.anchorMax = anchorMax;
        btnRect.offsetMin = Vector2.zero;
        btnRect.offsetMax = Vector2.zero;

        Image btnImg = GetOrAddComponent<Image>(btnObj);
        if (rpgBadgeSprite != null)
        {
            btnImg.sprite = rpgBadgeSprite;
            btnImg.type = Image.Type.Sliced;
            btnImg.color = Color.white;
        }
        else
        {
            btnImg.color = new Color(0.38f, 0.07f, 0.18f, 1f);
        }

        Outline btnOut = GetOrAddComponent<Outline>(btnObj);
        btnOut.effectColor = new Color(0.82f, 0.86f, 0.94f, 0.95f);
        btnOut.effectDistance = new Vector2(2f, -2f);

        Button btn = GetOrAddComponent<Button>(btnObj);
        btn.targetGraphic = btnImg;
        ColorBlock cb = btn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1f, 0.92f, 0.78f, 1f);
        cb.pressedColor = new Color(0.82f, 0.68f, 0.62f, 1f);
        btn.colors = cb;

        GameObject txtObj = FindOrCreateChild(btnObj.transform, "Texto");
        RectTransform txtRect = GetOrAddComponent<RectTransform>(txtObj);
        txtRect.anchorMin = Vector2.zero;
        txtRect.anchorMax = Vector2.one;
        txtRect.offsetMin = Vector2.zero;
        txtRect.offsetMax = Vector2.zero;

        TextMeshProUGUI tmp = GetOrAddComponent<TextMeshProUGUI>(txtObj);
        if (tmpFont != null)
            tmp.font = tmpFont;
        tmp.text = labelText;
        tmp.color = Color.white;
        tmp.fontSize = 24f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;

        Shadow sh = GetOrAddComponent<Shadow>(txtObj);
        sh.effectColor = Color.black;
        sh.effectDistance = new Vector2(2f, -2f);

        return btn;
    }

    /// <summary>
    /// Asegura que "pantalla_inicio_final.jpg" esté tanto en Assets/Art/UI/ como en Assets/UI/,
    /// configurada como Sprite (2D and UI), Single, Filter Mode: Point (no filter), Compression: None,
    /// y extrae los recortes con bordes suavizados del texto "PRESS START" y del logo "GRAPEFALL"
    /// para animarlos sin perder el pixel-art original.
    /// </summary>
    private static void ConfigureAndPrepareStartScreenSprites(
        out Sprite bgSprite,
        out Sprite pressStartSliceSprite,
        out Sprite logoSliceSprite,
        out Sprite acidGlowSprite)
    {
        if (!File.Exists(StartBgArtUiPath) && File.Exists(StartBgLegacyUiPath))
        {
            File.Copy(StartBgLegacyUiPath, StartBgArtUiPath, overwrite: true);
            AssetDatabase.ImportAsset(StartBgArtUiPath, ImportAssetOptions.ForceSynchronousImport);
        }
        else if (File.Exists(StartBgArtUiPath) && !File.Exists(StartBgLegacyUiPath))
        {
            File.Copy(StartBgArtUiPath, StartBgLegacyUiPath, overwrite: true);
            AssetDatabase.ImportAsset(StartBgLegacyUiPath, ImportAssetOptions.ForceSynchronousImport);
        }

        ConfigurePointUncompressedSprite(StartBgLegacyUiPath, isReadable: true);
        ConfigurePointUncompressedSprite(StartBgArtUiPath, isReadable: true);

        string activeBgPath = File.Exists(StartBgArtUiPath) ? StartBgArtUiPath : StartBgLegacyUiPath;
        bgSprite = AssetDatabase.LoadAssetAtPath<Sprite>(activeBgPath);
        if (bgSprite == null && File.Exists(StartBgLegacyUiPath))
        {
            bgSprite = AssetDatabase.LoadAssetAtPath<Sprite>(StartBgLegacyUiPath);
        }

        Texture2D fullTex = AssetDatabase.LoadAssetAtPath<Texture2D>(activeBgPath);

        // 1. Extraer el recorte exacto de "PRESS START" (X: 0.385..0.615, Y: 0.024..0.088)
        if (!File.Exists(StartPressSlicePath) && fullTex != null)
        {
            CreateSoftEdgeSlicePng(fullTex, 0.385f, 0.615f, 0.024f, 0.088f, 12f, 10f, StartPressSlicePath);
        }
        ConfigurePointUncompressedSprite(StartPressSlicePath, isReadable: false);
        pressStartSliceSprite = AssetDatabase.LoadAssetAtPath<Sprite>(StartPressSlicePath);

        // 2. Extraer el recorte del logotipo superior "GRAPEFALL" (X: 0.130..0.875, Y: 0.560..0.945)
        if (!File.Exists(StartLogoSlicePath) && fullTex != null)
        {
            CreateSoftEdgeSlicePng(fullTex, 0.130f, 0.875f, 0.560f, 0.945f, 26f, 22f, StartLogoSlicePath);
        }
        ConfigurePointUncompressedSprite(StartLogoSlicePath, isReadable: false);
        logoSliceSprite = AssetDatabase.LoadAssetAtPath<Sprite>(StartLogoSlicePath);

        // 3. Crear sprite de resplandor verde suave para los charcos de lluvia ácida
        if (!File.Exists(StartAcidGlowSpritePath))
        {
            int w = 128;
            int h = 64;
            Texture2D glowTex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            {
                float ny = (y / (float)(h - 1)) * 2f - 1f;
                for (int x = 0; x < w; x++)
                {
                    float nx = (x / (float)(w - 1)) * 2f - 1f;
                    float d = Mathf.Sqrt(nx * nx + ny * ny);
                    float a = Mathf.Pow(Mathf.Clamp01(1f - d), 2.0f);
                    glowTex.SetPixel(x, y, new Color(0.42f, 1.0f, 0.28f, a));
                }
            }
            glowTex.Apply();
            File.WriteAllBytes(StartAcidGlowSpritePath, glowTex.EncodeToPNG());
            Object.DestroyImmediate(glowTex);
            AssetDatabase.ImportAsset(StartAcidGlowSpritePath, ImportAssetOptions.ForceSynchronousImport);
        }
        ConfigurePointUncompressedSprite(StartAcidGlowSpritePath, isReadable: false);
        acidGlowSprite = AssetDatabase.LoadAssetAtPath<Sprite>(StartAcidGlowSpritePath);
    }

    private static void CreateSoftEdgeSlicePng(
        Texture2D fullTex,
        float normMinX,
        float normMaxX,
        float normMinY,
        float normMaxY,
        float featherX,
        float featherY,
        string outputPath)
    {
        int w = fullTex.width;
        int h = fullTex.height;

        int startX = Mathf.Clamp(Mathf.RoundToInt(w * normMinX), 0, w - 1);
        int endX = Mathf.Clamp(Mathf.RoundToInt(w * normMaxX), startX + 1, w);
        int startY = Mathf.Clamp(Mathf.RoundToInt(h * normMinY), 0, h - 1);
        int endY = Mathf.Clamp(Mathf.RoundToInt(h * normMaxY), startY + 1, h);

        int sliceW = endX - startX;
        int sliceH = endY - startY;

        Color[] pixels = fullTex.GetPixels(startX, startY, sliceW, sliceH);
        for (int py = 0; py < sliceH; py++)
        {
            float edgeY = Mathf.Min(py / featherY, (sliceH - 1 - py) / featherY);
            for (int px = 0; px < sliceW; px++)
            {
                float edgeX = Mathf.Min(px / featherX, (sliceW - 1 - px) / featherX);
                float fade = Mathf.Clamp01(Mathf.Min(edgeX, edgeY));
                int idx = py * sliceW + px;
                Color c = pixels[idx];
                c.a = fade;
                pixels[idx] = c;
            }
        }

        Texture2D sliceTex = new Texture2D(sliceW, sliceH, TextureFormat.RGBA32, false);
        sliceTex.SetPixels(pixels);
        sliceTex.Apply();

        File.WriteAllBytes(outputPath, sliceTex.EncodeToPNG());
        Object.DestroyImmediate(sliceTex);
        AssetDatabase.ImportAsset(outputPath, ImportAssetOptions.ForceSynchronousImport);
    }

    public static void ConfigurePointUncompressedSprite(string path, bool isReadable)
    {
        if (string.IsNullOrEmpty(path) || !File.Exists(path))
            return;

        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null)
            return;

        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.filterMode = FilterMode.Point; // Point (no filter)
        imp.textureCompression = TextureImporterCompression.Uncompressed; // Compression: None
        imp.maxTextureSize = 4096;
        imp.mipmapEnabled = false;
        imp.alphaIsTransparency = true;
        imp.npotScale = TextureImporterNPOTScale.None;
        imp.isReadable = isReadable;

        TextureImporterPlatformSettings defaultPlatform = imp.GetDefaultPlatformTextureSettings();
        defaultPlatform.maxTextureSize = 4096;
        defaultPlatform.textureCompression = TextureImporterCompression.Uncompressed;
        defaultPlatform.compressionQuality = 100;
        imp.SetPlatformTextureSettings(defaultPlatform);

        TextureImporterPlatformSettings standalonePlatform = imp.GetPlatformTextureSettings("Standalone");
        if (standalonePlatform != null)
        {
            standalonePlatform.overridden = true;
            standalonePlatform.maxTextureSize = 4096;
            standalonePlatform.textureCompression = TextureImporterCompression.Uncompressed;
            standalonePlatform.compressionQuality = 100;
            imp.SetPlatformTextureSettings(standalonePlatform);
        }

        imp.SaveAndReimport();
    }

    // ========================================================================
    // LIMPIEZA DE INTRO_NIVEL2 Y CONSTRUCCIÓN DE INTRO_GRAPEFALL (3 DIAPOSITIVAS)
    // ========================================================================
    public static void CleanupLegacyIntroNivel2Assets()
    {
        bool anyDeleted = false;

        Scene activeScene = EditorSceneManager.GetActiveScene();
        if (activeScene.path == LegacyIntroNivel2ScenePath || activeScene.name == "Intro_Nivel2")
        {
            if (File.Exists(StartScreenScenePath))
            {
                EditorSceneManager.OpenScene(StartScreenScenePath, OpenSceneMode.Single);
            }
            else if (File.Exists(IntroScenePath))
            {
                EditorSceneManager.OpenScene(IntroScenePath, OpenSceneMode.Single);
            }
        }

        if (AssetDatabase.LoadMainAssetAtPath(LegacyIntroNivel2ScenePath) != null || File.Exists(LegacyIntroNivel2ScenePath))
        {
            if (!AssetDatabase.DeleteAsset(LegacyIntroNivel2ScenePath))
            {
                if (File.Exists(LegacyIntroNivel2ScenePath))
                    File.Delete(LegacyIntroNivel2ScenePath);
                if (File.Exists(LegacyIntroNivel2ScenePath + ".meta"))
                    File.Delete(LegacyIntroNivel2ScenePath + ".meta");
            }
            anyDeleted = true;
        }
        else if (File.Exists(LegacyIntroNivel2ScenePath + ".meta"))
        {
            File.Delete(LegacyIntroNivel2ScenePath + ".meta");
            anyDeleted = true;
        }

        if (AssetDatabase.IsValidFolder(LegacyCinematicasNivel2Folder) || Directory.Exists(LegacyCinematicasNivel2Folder))
        {
            if (!AssetDatabase.DeleteAsset(LegacyCinematicasNivel2Folder))
            {
                if (Directory.Exists(LegacyCinematicasNivel2Folder))
                    Directory.Delete(LegacyCinematicasNivel2Folder, true);
                if (File.Exists(LegacyCinematicasNivel2Folder + ".meta"))
                    File.Delete(LegacyCinematicasNivel2Folder + ".meta");
            }
            anyDeleted = true;
        }

        if (AssetDatabase.IsValidFolder(LegacyCinematicasRootFolder) || Directory.Exists(LegacyCinematicasRootFolder))
        {
            if (!AssetDatabase.DeleteAsset(LegacyCinematicasRootFolder))
            {
                if (Directory.Exists(LegacyCinematicasRootFolder))
                    Directory.Delete(LegacyCinematicasRootFolder, true);
                if (File.Exists(LegacyCinematicasRootFolder + ".meta"))
                    File.Delete(LegacyCinematicasRootFolder + ".meta");
            }
            anyDeleted = true;
        }

        if (AssetDatabase.IsValidFolder(LegacyCinematicsNivel2AltFolder) || Directory.Exists(LegacyCinematicsNivel2AltFolder))
        {
            if (!AssetDatabase.DeleteAsset(LegacyCinematicsNivel2AltFolder))
            {
                if (Directory.Exists(LegacyCinematicsNivel2AltFolder))
                    Directory.Delete(LegacyCinematicsNivel2AltFolder, true);
                if (File.Exists(LegacyCinematicsNivel2AltFolder + ".meta"))
                    File.Delete(LegacyCinematicsNivel2AltFolder + ".meta");
            }
            anyDeleted = true;
        }

        if (anyDeleted)
        {
            RegisterIntroInBuildSettings();
            AssetDatabase.Refresh();
        }
    }

    private static void BuildOrUpdateIntroGrapefallScene(
        TMP_FontAsset tmpFont,
        Sprite rpgDialogSprite,
        Sprite rpgBadgeSprite,
        out GameObject canvasObj)
    {
        Scene activeScene = EditorSceneManager.GetActiveScene();
        Scene introScene;
        if (activeScene.path == IntroScenePath || activeScene.name == "Intro_Grapefall")
        {
            introScene = activeScene;
        }
        else if (File.Exists(IntroScenePath))
        {
            introScene = EditorSceneManager.OpenScene(IntroScenePath, OpenSceneMode.Single);
        }
        else
        {
            introScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        GameObject strayEnemies = GameObject.Find("Enemigos_Nivel1");
        if (strayEnemies != null)
        {
            Object.DestroyImmediate(strayEnemies);
        }

        ControladorCinematica existingController = Object.FindAnyObjectByType<ControladorCinematica>();
        Sprite[] preservedSprites = new Sprite[3];
        AudioClip[] preservedAudio = new AudioClip[3];

        if (existingController != null && existingController.diapositivas != null)
        {
            for (int i = 0; i < Mathf.Min(3, existingController.diapositivas.Length); i++)
            {
                if (existingController.diapositivas[i] != null)
                {
                    preservedSprites[i] = existingController.diapositivas[i].imagen;
                    preservedAudio[i] = existingController.diapositivas[i].audioDiapositiva;
                }
            }
        }

        for (int i = 0; i < 3; i++)
        {
            if (preservedSprites[i] == null && i < DefaultSlideSpriteGuids.Length)
            {
                string spritePath = AssetDatabase.GUIDToAssetPath(DefaultSlideSpriteGuids[i]);
                if (!string.IsNullOrEmpty(spritePath))
                {
                    preservedSprites[i] = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
                }
            }
        }

        ControladorCinematica.DiapositivaCinematica[] slides = new ControladorCinematica.DiapositivaCinematica[]
        {
            new ControladorCinematica.DiapositivaCinematica
            {
                imagen = preservedSprites[0],
                texto = ControladorCinematica.TextoDiapositiva1,
                audioDiapositiva = preservedAudio[0]
            },
            new ControladorCinematica.DiapositivaCinematica
            {
                imagen = preservedSprites[1],
                texto = ControladorCinematica.TextoDiapositiva2,
                audioDiapositiva = preservedAudio[1]
            },
            new ControladorCinematica.DiapositivaCinematica
            {
                imagen = preservedSprites[2],
                texto = ControladorCinematica.TextoDiapositiva3,
                audioDiapositiva = preservedAudio[2]
            }
        };

        UpgradeCinematicSceneHierarchyInPlace(
            tmpFont,
            rpgDialogSprite,
            rpgBadgeSprite,
            slides,
            escenaDestino: "nivel1nocompleto",
            out canvasObj
        );

        EditorSceneManager.MarkSceneDirty(introScene);
        EditorSceneManager.SaveScene(introScene, IntroScenePath);
    }

    private static void UpgradeCinematicSceneHierarchyInPlace(
        TMP_FontAsset tmpFont,
        Sprite rpgDialogSprite,
        Sprite rpgBadgeSprite,
        ControladorCinematica.DiapositivaCinematica[] slides,
        string escenaDestino,
        out GameObject canvasObj)
    {
        Camera cam = Camera.main ?? Object.FindAnyObjectByType<Camera>();
        if (cam == null)
        {
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            camObj.transform.position = new Vector3(0f, 0f, -10f);
            cam = camObj.AddComponent<Camera>();
            camObj.AddComponent<AudioListener>();
        }
        cam.orthographic = true;
        cam.orthographicSize = 5f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;

        if (Object.FindAnyObjectByType<EventSystem>() == null)
        {
            GameObject esObj = new GameObject("EventSystem");
            esObj.AddComponent<EventSystem>();
            esObj.AddComponent<InputSystemUIInputModule>();
        }

        Canvas canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas == null)
        {
            canvasObj = new GameObject("Canvas");
            canvas = canvasObj.AddComponent<Canvas>();
        }
        else
        {
            canvasObj = canvas.gameObject;
            canvasObj.name = "Canvas";
        }

        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = GetOrAddComponent<CanvasScaler>(canvasObj);
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        GetOrAddComponent<GraphicRaycaster>(canvasObj);

        AudioSource[] audioSources = canvasObj.GetComponents<AudioSource>();
        AudioSource sfxAudio = audioSources.Length > 0 ? audioSources[0] : canvasObj.AddComponent<AudioSource>();
        sfxAudio.playOnAwake = false;
        sfxAudio.loop = false;
        sfxAudio.spatialBlend = 0f;
        sfxAudio.volume = 0.75f;

        AudioSource bgmAudio = audioSources.Length > 1 ? audioSources[1] : canvasObj.AddComponent<AudioSource>();
        bgmAudio.playOnAwake = false;
        bgmAudio.loop = true;
        bgmAudio.spatialBlend = 0f;
        bgmAudio.volume = 0.18f;

        GameObject bgObj = FindOrCreateChild(canvasObj.transform, "FondoNegro");
        bgObj.transform.SetSiblingIndex(0);
        RectTransform bgRect = GetOrAddComponent<RectTransform>(bgObj);
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;
        Image bgImg = GetOrAddComponent<Image>(bgObj);
        bgImg.color = Color.black;
        bgImg.raycastTarget = false;

        GameObject slideObj = FindOrCreateChild(canvasObj.transform, "ImagenDiapositiva");
        slideObj.transform.SetSiblingIndex(1);
        RectTransform slideRect = GetOrAddComponent<RectTransform>(slideObj);
        slideRect.anchorMin = new Vector2(0.04f, 0.27f);
        slideRect.anchorMax = new Vector2(0.96f, 0.94f);
        slideRect.offsetMin = Vector2.zero;
        slideRect.offsetMax = Vector2.zero;

        Image slideImg = GetOrAddComponent<Image>(slideObj);
        slideImg.preserveAspect = true;
        if (slides != null && slides.Length > 0 && slides[0] != null && slides[0].imagen != null)
        {
            slideImg.sprite = slides[0].imagen;
            slideImg.color = Color.white;
        }
        else if (slideImg.sprite == null)
        {
            slideImg.color = new Color(0.08f, 0.04f, 0.11f, 1f);
        }
        slideImg.raycastTarget = false;

        GameObject dialogObj = FindOrCreateChild(canvasObj.transform, "CajaDialogo");
        dialogObj.transform.SetSiblingIndex(2);
        RectTransform dialogRect = GetOrAddComponent<RectTransform>(dialogObj);
        dialogRect.anchorMin = new Vector2(0.06f, 0.04f);
        dialogRect.anchorMax = new Vector2(0.94f, 0.25f);
        dialogRect.offsetMin = Vector2.zero;
        dialogRect.offsetMax = Vector2.zero;

        Image dialogImg = GetOrAddComponent<Image>(dialogObj);
        if (rpgDialogSprite != null)
        {
            dialogImg.sprite = rpgDialogSprite;
            dialogImg.color = Color.white;
            dialogImg.type = (rpgDialogSprite.border.sqrMagnitude > 0.1f) ? Image.Type.Sliced : Image.Type.Simple;
            dialogImg.pixelsPerUnitMultiplier = 1f;
        }
        else
        {
            dialogImg.color = new Color(0.29f, 0.055f, 0.141f, 0.98f);
        }

        Outline dialogOutline = GetOrAddComponent<Outline>(dialogObj);
        dialogOutline.effectColor = new Color(0.78f, 0.82f, 0.88f, 0.90f);
        dialogOutline.effectDistance = new Vector2(2f, -2f);

        GameObject narratorObj = FindOrCreateChild(dialogObj.transform, "TextoNarrador");
        RectTransform narratorRect = GetOrAddComponent<RectTransform>(narratorObj);
        narratorRect.anchorMin = new Vector2(0f, 0f);
        narratorRect.anchorMax = new Vector2(1f, 1f);
        narratorRect.offsetMin = new Vector2(52f, 28f);
        narratorRect.offsetMax = new Vector2(-265f, -28f);

        TextMeshProUGUI narratorTmp = GetOrAddComponent<TextMeshProUGUI>(narratorObj);
        if (tmpFont != null)
            narratorTmp.font = tmpFont;
        narratorTmp.text = (slides != null && slides.Length > 0 && slides[0] != null)
            ? slides[0].texto
            : ControladorCinematica.TextoDiapositiva1;
        narratorTmp.color = Color.white;
        narratorTmp.fontSize = 33f;
        narratorTmp.enableAutoSizing = true;
        narratorTmp.fontSizeMin = 22f;
        narratorTmp.fontSizeMax = 35f;
        narratorTmp.fontStyle = FontStyles.Bold;
        narratorTmp.alignment = TextAlignmentOptions.TopLeft;
        narratorTmp.textWrappingMode = TextWrappingModes.Normal;
        narratorTmp.raycastTarget = false;

        Outline narratorOutline = GetOrAddComponent<Outline>(narratorObj);
        narratorOutline.effectColor = new Color(0f, 0f, 0f, 0.96f);
        narratorOutline.effectDistance = new Vector2(2f, -2f);

        Shadow narratorShadow = GetOrAddComponent<Shadow>(narratorObj);
        narratorShadow.effectColor = new Color(0f, 0f, 0f, 0.98f);
        narratorShadow.effectDistance = new Vector2(2.5f, -2.5f);

        GameObject nextBtnObj = FindOrCreateChild(dialogObj.transform, "BotonSiguiente");
        RectTransform nextBtnRect = GetOrAddComponent<RectTransform>(nextBtnObj);
        nextBtnRect.anchorMin = new Vector2(1f, 0f);
        nextBtnRect.anchorMax = new Vector2(1f, 0f);
        nextBtnRect.pivot = new Vector2(1f, 0f);
        nextBtnRect.anchoredPosition = new Vector2(-28f, 20f);
        nextBtnRect.sizeDelta = new Vector2(215f, 52f);

        Image nextBtnImg = GetOrAddComponent<Image>(nextBtnObj);
        if (rpgBadgeSprite != null)
        {
            nextBtnImg.sprite = rpgBadgeSprite;
            nextBtnImg.type = Image.Type.Sliced;
            nextBtnImg.color = Color.white;
        }
        else
        {
            nextBtnImg.color = new Color(0.42f, 0.08f, 0.19f, 1f);
        }

        Outline nextBtnOutline = GetOrAddComponent<Outline>(nextBtnObj);
        nextBtnOutline.effectColor = new Color(0.10f, 0.04f, 0.08f, 0.95f);
        nextBtnOutline.effectDistance = new Vector2(2f, -2f);

        Button nextBtn = GetOrAddComponent<Button>(nextBtnObj);
        nextBtn.targetGraphic = nextBtnImg;
        ColorBlock nextCb = nextBtn.colors;
        nextCb.normalColor = Color.white;
        nextCb.highlightedColor = new Color(1f, 0.92f, 0.80f, 1f);
        nextCb.pressedColor = new Color(0.82f, 0.68f, 0.74f, 1f);
        nextBtn.colors = nextCb;

        GameObject nextTxtObj = FindOrCreateChild(nextBtnObj.transform, "TextoBotonSiguiente");
        RectTransform nextTxtRect = GetOrAddComponent<RectTransform>(nextTxtObj);
        nextTxtRect.anchorMin = Vector2.zero;
        nextTxtRect.anchorMax = Vector2.one;
        nextTxtRect.offsetMin = Vector2.zero;
        nextTxtRect.offsetMax = Vector2.zero;

        TextMeshProUGUI nextTmp = GetOrAddComponent<TextMeshProUGUI>(nextTxtObj);
        if (tmpFont != null)
            nextTmp.font = tmpFont;
        nextTmp.text = "SIGUIENTE ▶";
        nextTmp.color = Color.white;
        nextTmp.fontSize = 23f;
        nextTmp.fontStyle = FontStyles.Bold;
        nextTmp.alignment = TextAlignmentOptions.Center;
        nextTmp.raycastTarget = false;

        Shadow nextTxtShadow = GetOrAddComponent<Shadow>(nextTxtObj);
        nextTxtShadow.effectColor = Color.black;
        nextTxtShadow.effectDistance = new Vector2(2f, -2f);

        GameObject skipBtnObj = FindOrCreateChild(canvasObj.transform, "BotonSaltar");
        skipBtnObj.transform.SetSiblingIndex(3);
        RectTransform skipBtnRect = GetOrAddComponent<RectTransform>(skipBtnObj);
        skipBtnRect.anchorMin = new Vector2(1f, 1f);
        skipBtnRect.anchorMax = new Vector2(1f, 1f);
        skipBtnRect.pivot = new Vector2(1f, 1f);
        skipBtnRect.anchoredPosition = new Vector2(-36f, -28f);
        skipBtnRect.sizeDelta = new Vector2(175f, 46f);

        Image skipBtnImg = GetOrAddComponent<Image>(skipBtnObj);
        if (rpgBadgeSprite != null)
        {
            skipBtnImg.sprite = rpgBadgeSprite;
            skipBtnImg.type = Image.Type.Sliced;
            skipBtnImg.color = new Color(1f, 1f, 1f, 0.82f);
        }
        else
        {
            skipBtnImg.color = new Color(0.22f, 0.06f, 0.12f, 0.78f);
        }

        Outline skipOutline = GetOrAddComponent<Outline>(skipBtnObj);
        skipOutline.effectColor = new Color(0f, 0f, 0f, 0.85f);
        skipOutline.effectDistance = new Vector2(1.5f, -1.5f);

        Button skipBtn = GetOrAddComponent<Button>(skipBtnObj);
        skipBtn.targetGraphic = skipBtnImg;
        ColorBlock skipCb = skipBtn.colors;
        skipCb.normalColor = Color.white;
        skipCb.highlightedColor = new Color(1f, 0.94f, 0.82f, 1f);
        skipCb.pressedColor = new Color(0.82f, 0.72f, 0.58f, 1f);
        skipBtn.colors = skipCb;

        GameObject skipTxtObj = FindOrCreateChild(skipBtnObj.transform, "TextoBotonSaltar");
        RectTransform skipTxtRect = GetOrAddComponent<RectTransform>(skipTxtObj);
        skipTxtRect.anchorMin = Vector2.zero;
        skipTxtRect.anchorMax = Vector2.one;
        skipTxtRect.offsetMin = Vector2.zero;
        skipTxtRect.offsetMax = Vector2.zero;

        TextMeshProUGUI skipTmp = GetOrAddComponent<TextMeshProUGUI>(skipTxtObj);
        if (tmpFont != null)
            skipTmp.font = tmpFont;
        skipTmp.text = "Saltar >>";
        skipTmp.color = Color.white;
        skipTmp.fontSize = 21f;
        skipTmp.fontStyle = FontStyles.Bold;
        skipTmp.alignment = TextAlignmentOptions.Center;
        skipTmp.raycastTarget = false;

        Shadow skipTxtShadow = GetOrAddComponent<Shadow>(skipTxtObj);
        skipTxtShadow.effectColor = Color.black;
        skipTxtShadow.effectDistance = new Vector2(2f, -2f);

        GameObject irisObj = FindOrCreateChild(canvasObj.transform, "TransicionCirculoNegro_Overlay");
        irisObj.transform.SetAsLastSibling();
        RectTransform irisRect = GetOrAddComponent<RectTransform>(irisObj);
        irisRect.anchorMin = Vector2.zero;
        irisRect.anchorMax = Vector2.one;
        irisRect.offsetMin = Vector2.zero;
        irisRect.offsetMax = Vector2.zero;

        Image irisImg = GetOrAddComponent<Image>(irisObj);
        irisImg.color = Color.white;
        irisImg.raycastTarget = false;
        irisImg.enabled = false;

        TransicionCirculoNegro irisComp = GetOrAddComponent<TransicionCirculoNegro>(irisObj);
        irisComp.imagenOverlay = irisImg;
        irisComp.duracionCierre = 1.4f;
        irisComp.colorCirculo = Color.black;

        MusicaCinematicaProcedural musicaComp = GetOrAddComponent<MusicaCinematicaProcedural>(canvasObj);
        musicaComp.audioSourceMusica = bgmAudio;
        musicaComp.volumenBase = 0.18f;
        musicaComp.duracionFadeIn = 1.2f;
        musicaComp.reproducirAlIniciar = true;

        ControladorCinematica controlador = GetOrAddComponent<ControladorCinematica>(canvasObj);
        controlador.imagenDiapositiva = slideImg;
        controlador.cajaDialogo = dialogObj;
        controlador.textoNarrador = narratorTmp;
        controlador.botonSiguiente = nextBtn;
        controlador.textoBotonSiguiente = nextTmp;
        controlador.botonSaltar = skipBtn;
        controlador.audioSource = sfxAudio;
        controlador.sonidoClicBoton = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX_LanzarCorcho.wav");
        controlador.escenaDestino = escenaDestino;
        controlador.usarEfectoEscritura = true;
        controlador.velocidadTexto = 0.045f;
        controlador.duracionFundidoImagen = 0.45f;
        controlador.pausaAntesDeAvanzar = 0.45f;
        controlador.transicionCirculoNegro = irisComp;
        controlador.duracionIrisWipe = 1.4f;
        controlador.musicaProcedural = musicaComp;
        controlador.diapositivas = slides;

        UnityEventTools.RemovePersistentListener(nextBtn.onClick, controlador.AlPresionarSiguiente);
        UnityEventTools.AddPersistentListener(nextBtn.onClick, controlador.AlPresionarSiguiente);

        UnityEventTools.RemovePersistentListener(skipBtn.onClick, controlador.SaltarCinematica);
        UnityEventTools.AddPersistentListener(skipBtn.onClick, controlador.SaltarCinematica);

        EditorUtility.SetDirty(irisComp);
        EditorUtility.SetDirty(musicaComp);
        EditorUtility.SetDirty(controlador);
        EditorUtility.SetDirty(canvasObj);
    }

    private static void EnsureDirectories()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
            AssetDatabase.CreateFolder("Assets", "Scenes");
        if (!AssetDatabase.IsValidFolder("Assets/UI"))
            AssetDatabase.CreateFolder("Assets", "UI");
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs"))
            AssetDatabase.CreateFolder("Assets", "Prefabs");
        if (!AssetDatabase.IsValidFolder("Assets/Art"))
            AssetDatabase.CreateFolder("Assets", "Art");
        if (!AssetDatabase.IsValidFolder(ArtUiFolder))
            AssetDatabase.CreateFolder("Assets/Art", "UI");
        if (!AssetDatabase.IsValidFolder("Assets/Art/Cinematics"))
            AssetDatabase.CreateFolder("Assets/Art", "Cinematics");
        if (!AssetDatabase.IsValidFolder(CinematicsIntroFolder))
            AssetDatabase.CreateFolder("Assets/Art/Cinematics", "Intro");
    }

    private static Sprite ConfigureOrCreateRpgDialogFrameSprite()
    {
        bool existedBefore = File.Exists(RpgDialogFrameJpgPath);

        if (!existedBefore)
        {
            int w = 256;
            int h = 64;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);

            Color wineTop = new Color(0.36f, 0.08f, 0.19f, 1f);
            Color wineMid = new Color(0.29f, 0.055f, 0.141f, 1f);
            Color wineBottom = new Color(0.16f, 0.025f, 0.08f, 1f);

            Color darkEdge = new Color(0.08f, 0.06f, 0.10f, 1f);
            Color silverBright = new Color(0.92f, 0.94f, 0.98f, 1f);
            Color silverMid = new Color(0.68f, 0.72f, 0.80f, 1f);
            Color silverDark = new Color(0.38f, 0.42f, 0.50f, 1f);
            Color grooveWine = new Color(0.22f, 0.04f, 0.11f, 1f);

            for (int y = 0; y < h; y++)
            {
                float ty = (float)y / (h - 1);
                Color interiorWine = ty > 0.5f
                    ? Color.Lerp(wineMid, wineTop, (ty - 0.5f) * 2f)
                    : Color.Lerp(wineBottom, wineMid, ty * 2f);

                for (int x = 0; x < w; x++)
                {
                    int dx = Mathf.Min(x, w - 1 - x);
                    int dy = Mathf.Min(y, h - 1 - y);
                    int dMin = Mathf.Min(dx, dy);

                    int cornerDist = dx + dy;
                    if (cornerDist < 4)
                    {
                        tex.SetPixel(x, y, darkEdge);
                        continue;
                    }

                    if (dMin == 0 || cornerDist == 4)
                    {
                        tex.SetPixel(x, y, darkEdge);
                    }
                    else if (dMin == 1 || cornerDist == 5)
                    {
                        bool topLeft = (y >= h / 2 || x < w / 2);
                        tex.SetPixel(x, y, topLeft ? silverBright : silverMid);
                    }
                    else if (dMin == 2)
                    {
                        tex.SetPixel(x, y, silverMid);
                    }
                    else if (dMin == 3)
                    {
                        tex.SetPixel(x, y, silverDark);
                    }
                    else if (dMin == 4)
                    {
                        tex.SetPixel(x, y, grooveWine);
                    }
                    else if (dMin == 5)
                    {
                        bool topLeft = (y >= h / 2);
                        tex.SetPixel(x, y, topLeft ? silverBright : silverMid);
                    }
                    else if (dMin == 6)
                    {
                        tex.SetPixel(x, y, darkEdge);
                    }
                    else
                    {
                        Color c = interiorWine;
                        if (((x + y) & 1) == 0)
                        {
                            c = new Color(
                                Mathf.Clamp01(c.r + 0.015f),
                                Mathf.Clamp01(c.g + 0.008f),
                                Mathf.Clamp01(c.b + 0.012f),
                                1f
                            );
                        }
                        tex.SetPixel(x, y, c);
                    }
                }
            }

            tex.Apply();
            File.WriteAllBytes(RpgDialogFrameJpgPath, tex.EncodeToJPG(100));
            Object.DestroyImmediate(tex);
        }

        AssetDatabase.ImportAsset(RpgDialogFrameJpgPath, ImportAssetOptions.ForceSynchronousImport);

        TextureImporter importer = AssetImporter.GetAtPath(RpgDialogFrameJpgPath) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            if (!existedBefore)
            {
                importer.spriteBorder = new Vector4(10f, 10f, 10f, 10f);
            }

            TextureImporterPlatformSettings platform = importer.GetDefaultPlatformTextureSettings();
            platform.textureCompression = TextureImporterCompression.Uncompressed;
            platform.maxTextureSize = 4096;
            importer.SetPlatformTextureSettings(platform);

            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(RpgDialogFrameJpgPath);
    }

    private static Sprite CreateOrLoadRetroBadgeSprite()
    {
        if (!File.Exists(RpgBadgeSpritePath))
        {
            int w = 64;
            int h = 24;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);

            Color clear = new Color(0f, 0f, 0f, 0f);
            Color darkBorder = new Color(0.07f, 0.03f, 0.08f, 1f);
            Color silverBright = new Color(0.92f, 0.94f, 0.98f, 1f);
            Color silverShadow = new Color(0.52f, 0.56f, 0.66f, 1f);
            Color badgeFillTop = new Color(0.45f, 0.11f, 0.23f, 1f);
            Color badgeFillBottom = new Color(0.28f, 0.05f, 0.14f, 1f);

            for (int y = 0; y < h; y++)
            {
                Color fill = Color.Lerp(badgeFillBottom, badgeFillTop, (float)y / (h - 1));
                for (int x = 0; x < w; x++)
                {
                    int dx = Mathf.Min(x, w - 1 - x);
                    int dy = Mathf.Min(y, h - 1 - y);
                    int dMin = Mathf.Min(dx, dy);

                    if (dx + dy < 2)
                    {
                        tex.SetPixel(x, y, clear);
                    }
                    else if (dMin == 0 || dx + dy == 2)
                    {
                        tex.SetPixel(x, y, darkBorder);
                    }
                    else if (dMin == 1)
                    {
                        tex.SetPixel(x, y, (y >= h / 2 || x < 3) ? silverBright : silverShadow);
                    }
                    else if (dMin == 2)
                    {
                        tex.SetPixel(x, y, darkBorder);
                    }
                    else
                    {
                        tex.SetPixel(x, y, fill);
                    }
                }
            }

            tex.Apply();
            File.WriteAllBytes(RpgBadgeSpritePath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        AssetDatabase.ImportAsset(RpgBadgeSpritePath, ImportAssetOptions.ForceSynchronousImport);

        TextureImporter importer = AssetImporter.GetAtPath(RpgBadgeSpritePath) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.spriteBorder = new Vector4(6f, 6f, 6f, 6f);
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(RpgBadgeSpritePath);
    }

    private static void CreateOrUpdateIrisWipePrefab()
    {
        GameObject temp = new GameObject("TransicionCirculoNegro");
        RectTransform rt = temp.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        Image img = temp.AddComponent<Image>();
        img.color = Color.white;
        img.raycastTarget = false;
        img.enabled = false;

        TransicionCirculoNegro iris = temp.AddComponent<TransicionCirculoNegro>();
        iris.imagenOverlay = img;
        iris.duracionCierre = 1.4f;
        iris.colorCirculo = Color.black;

        PrefabUtility.SaveAsPrefabAsset(temp, IrisWipePrefabPath);
        Object.DestroyImmediate(temp);
    }

    private static GameObject FindOrCreateChild(Transform parent, string childName)
    {
        if (parent != null)
        {
            Transform existing = parent.Find(childName);
            if (existing != null && existing.gameObject != null)
                return existing.gameObject;
        }

        GameObject child = new GameObject(childName, typeof(RectTransform));
        if (parent != null)
        {
            child.transform.SetParent(parent, false);
        }
        return child;
    }

    private static T GetOrAddComponent<T>(GameObject obj) where T : Component
    {
        T comp = obj.GetComponent<T>();
        if (comp == null)
            comp = obj.AddComponent<T>();
        return comp;
    }

    private static TMP_FontAsset GetOrCreateValidTmpFontAsset()
    {
        if (TMP_Settings.defaultFontAsset != null)
            return TMP_Settings.defaultFontAsset;

        TMP_FontAsset liberation = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        if (liberation != null)
            return liberation;

        TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(CustomTmpFontAssetPath);
        if (existing != null)
            return existing;

        Font legacyFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (legacyFont == null)
            return null;

        TMP_FontAsset createdFont = TMP_FontAsset.CreateFontAsset(legacyFont);
        if (createdFont != null)
        {
            createdFont.name = "VineyardNarradorTMPFont";
            AssetDatabase.CreateAsset(createdFont, CustomTmpFontAssetPath);

            if (createdFont.atlasTexture != null)
            {
                createdFont.atlasTexture.name = "VineyardNarradorTMPFont Atlas";
                AssetDatabase.AddObjectToAsset(createdFont.atlasTexture, createdFont);
            }

            if (createdFont.material != null)
            {
                createdFont.material.name = "VineyardNarradorTMPFont Material";
                AssetDatabase.AddObjectToAsset(createdFont.material, createdFont);
            }

            EditorUtility.SetDirty(createdFont);
            AssetDatabase.SaveAssets();
        }

        return createdFont;
    }

    public static void RegisterIntroInBuildSettings()
    {
        string[] orderedScenePaths = new string[]
        {
            StartScreenScenePath,
            IntroScenePath,
            Nivel1ScenePath,
            Nivel1LegacyScenePath,
            Nivel2ScenePath,
            Nivel3ScenePath,
            Nivel4ScenePath
        };

        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>();
        foreach (string path in orderedScenePaths)
        {
            if (File.Exists(path) && !scenes.Exists(s => s.path == path))
            {
                scenes.Add(new EditorBuildSettingsScene(path, true));
            }
        }

        foreach (EditorBuildSettingsScene existing in EditorBuildSettings.scenes)
        {
            if (existing.path == LegacyIntroNivel2ScenePath)
                continue;

            if (File.Exists(existing.path) && !scenes.Exists(s => s.path == existing.path))
            {
                scenes.Add(new EditorBuildSettingsScene(existing.path, true));
            }
        }

        EditorBuildSettings.scenes = scenes.ToArray();
    }
}

/// <summary>
/// Configura automáticamente pantalla_inicio_final.jpg como Sprite (2D and UI), Single,
/// Filter Mode: Point (no filter) y Compression: None apenas se importe en Assets/Art/UI/ o Assets/UI/.
/// </summary>
public class StartScreenTexturePostprocessor : AssetPostprocessor
{
    private void OnPreprocessTexture()
    {
        if (string.IsNullOrEmpty(assetPath))
            return;

        string normalized = assetPath.Replace('\\', '/');
        if (!normalized.Contains("pantalla_inicio_final"))
            return;

        TextureImporter importer = assetImporter as TextureImporter;
        if (importer == null)
            return;

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.maxTextureSize = 4096;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.npotScale = TextureImporterNPOTScale.None;

        TextureImporterPlatformSettings platform = importer.GetDefaultPlatformTextureSettings();
        platform.textureCompression = TextureImporterCompression.Uncompressed;
        platform.maxTextureSize = 4096;
        importer.SetPlatformTextureSettings(platform);
    }
}
#endif
