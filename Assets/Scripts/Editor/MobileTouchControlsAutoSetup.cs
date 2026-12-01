#if UNITY_EDITOR
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Creador y configurador automático del Prefab "Assets/Prefabs/CanvasControlesMovil.prefab"
/// y su instancia "CanvasControlesMovil" en todas las escenas jugables:
/// Nivel1.unity (y nivel1nocompleto.unity si existe), Nivel2.unity, Nivel3.unity y Nivel4.unity.
/// 100% compatible con Unity 6.6 (usa FindAnyObjectByType, sin GetInstanceID).
/// </summary>
[InitializeOnLoad]
public static class MobileTouchControlsAutoSetup
{
    public const string MobileCanvasPrefabPath = "Assets/Prefabs/CanvasControlesMovil.prefab";
    private const string BadgeSpritePath = "Assets/Art/Cinematics/Intro/badge_siguiente_rpg16bit.png";
    private const string CustomTmpFontAssetPath = "Assets/UI/VineyardNarradorTMPFont.asset";

    private static readonly string[] PlayableLevelScenes = new string[]
    {
        "Assets/Scenes/Nivel1.unity",
        "Assets/Scenes/nivel1nocompleto.unity",
        "Assets/Scenes/Nivel2.unity",
        "Assets/Scenes/Nivel3.unity",
        "Assets/Scenes/Nivel4.unity"
    };

    private const string SetupPrefKey = "Vineyard_MobileTouchControls_SetupVersion";
    private const int CurrentVersion = 2;

    static MobileTouchControlsAutoSetup()
    {
        EditorApplication.delayCall += RunAutoSetupIfNeeded;
    }

    private static void RunAutoSetupIfNeeded()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        bool needsVersion = EditorPrefs.GetInt(SetupPrefKey, 0) < CurrentVersion;
        bool needsPrefab = !File.Exists(MobileCanvasPrefabPath);

        if (needsVersion || needsPrefab)
        {
            InstallMobileControlsInAllLevels(showDialog: false);
        }
    }

    [MenuItem("Herramientas Vineyard/Instalar Controles Táctiles Móviles (WebGL) en Nivel 1 a Nivel 4")]
    public static void InstallFromMenu()
    {
        InstallMobileControlsInAllLevels(showDialog: true);
    }

    public static void InstallMobileControlsInAllLevels(bool showDialog)
    {
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs"))
            AssetDatabase.CreateFolder("Assets", "Prefabs");

        TMP_FontAsset font = LoadBestTmpFont();
        Sprite badgeSprite = AssetDatabase.LoadAssetAtPath<Sprite>(BadgeSpritePath);

        // 1. Crear o actualizar el Prefab reutilizable Assets/Prefabs/CanvasControlesMovil.prefab
        GameObject prefabAsset = CreateOrUpdateMobileControlsPrefab(font, badgeSprite);

        // 2. Recordar la escena abierta actualmente para restaurarla al terminar
        Scene initialScene = EditorSceneManager.GetActiveScene();
        string initialScenePath = initialScene.path;
        if (initialScene.isDirty && !string.IsNullOrEmpty(initialScenePath))
        {
            EditorSceneManager.SaveOpenScenes();
        }

        // 3. Recorrer Nivel1, Nivel2, Nivel3 y Nivel4, instanciar/actualizar CanvasControlesMovil y guardar cada escena
        foreach (string scenePath in PlayableLevelScenes)
        {
            if (!File.Exists(scenePath))
                continue;

            Scene scene = (EditorSceneManager.GetActiveScene().path == scenePath)
                ? EditorSceneManager.GetActiveScene()
                : EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

            ConfigureMobileControlsInOpenScene(font, badgeSprite, prefabAsset);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        EditorPrefs.SetInt(SetupPrefKey, CurrentVersion);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        if (!string.IsNullOrEmpty(initialScenePath) &&
            File.Exists(initialScenePath) &&
            EditorSceneManager.GetActiveScene().path != initialScenePath)
        {
            EditorSceneManager.OpenScene(initialScenePath, OpenSceneMode.Single);
        }

        if (showDialog)
        {
            EditorUtility.DisplayDialog(
                "Grapefall - Controles Táctiles Móviles (WebGL) Instalados",
                "¡Se instaló y guardó 'CanvasControlesMovil' en Nivel 1, Nivel 2, Nivel 3 y Nivel 4!\n\n" +
                "• Prefab creado en: Assets/Prefabs/CanvasControlesMovil.prefab\n" +
                "• Esquina inferior izquierda: Botones '<' (Izquierda) y '>' (Derecha) con IPointerDown/Up/Exit.\n" +
                "• Esquina inferior derecha: Botones 'CORCHO' (abajo/izquierda) y 'SALTAR' (arriba/derecha).\n" +
                "• Esquina superior derecha: Botón discreto 'TÁCTIL: ON/OFF' para probarlo en PC.\n" +
                "• Estética 16-bit color vino (#4A0E24, alpha ~0.65) con borde plateado claro.",
                "¡Excelente!"
            );
        }
    }

    private static GameObject CreateOrUpdateMobileControlsPrefab(TMP_FontAsset font, Sprite badgeSprite)
    {
        GameObject root = new GameObject("CanvasControlesMovil");
        ControlesTactilesMovil ctrl = root.AddComponent<ControlesTactilesMovil>();
        ctrl.ConstruirOAutovincularJerarquiaUI();

        ApplyRetroStyleAndFont(ctrl, font, badgeSprite);

        UnityEventTools.RemovePersistentListener(ctrl.botonAlternarTactil.onClick, ctrl.AlternarControlesTactiles);
        UnityEventTools.AddPersistentListener(ctrl.botonAlternarTactil.onClick, ctrl.AlternarControlesTactiles);

        GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, MobileCanvasPrefabPath);
        Object.DestroyImmediate(root);
        return savedPrefab;
    }

    private static void ConfigureMobileControlsInOpenScene(TMP_FontAsset font, Sprite badgeSprite, GameObject prefabAsset)
    {
        ControlesTactilesMovil existing = Object.FindAnyObjectByType<ControlesTactilesMovil>();
        GameObject instanceObj;

        if (existing != null)
        {
            instanceObj = existing.gameObject;
            instanceObj.name = "CanvasControlesMovil";
        }
        else if (prefabAsset != null)
        {
            instanceObj = (GameObject)PrefabUtility.InstantiatePrefab(prefabAsset);
            instanceObj.name = "CanvasControlesMovil";
        }
        else
        {
            instanceObj = new GameObject("CanvasControlesMovil");
        }

        ControlesTactilesMovil ctrl = instanceObj.GetComponent<ControlesTactilesMovil>();
        if (ctrl == null)
            ctrl = instanceObj.AddComponent<ControlesTactilesMovil>();

        ctrl.ConstruirOAutovincularJerarquiaUI();
        ApplyRetroStyleAndFont(ctrl, font, badgeSprite);

        // Conectar con el jugador de la escena usando FindAnyObjectByType (Unity 6.6)
        MovimientoJugador playerMove = Object.FindAnyObjectByType<MovimientoJugador>();
        PlayerAttack playerAtk = playerMove != null
            ? playerMove.GetComponent<PlayerAttack>()
            : Object.FindAnyObjectByType<PlayerAttack>();

        ctrl.movimientoJugador = playerMove;
        ctrl.ataqueJugador = playerAtk;

        if (ctrl.botonAlternarTactil != null)
        {
            UnityEventTools.RemovePersistentListener(ctrl.botonAlternarTactil.onClick, ctrl.AlternarControlesTactiles);
            UnityEventTools.AddPersistentListener(ctrl.botonAlternarTactil.onClick, ctrl.AlternarControlesTactiles);
        }

        EditorUtility.SetDirty(ctrl);
        EditorUtility.SetDirty(instanceObj);
    }

    private static void ApplyRetroStyleAndFont(ControlesTactilesMovil ctrl, TMP_FontAsset font, Sprite badgeSprite)
    {
        if (ctrl == null)
            return;

        if (badgeSprite != null)
        {
            ApplySpriteToButton(ctrl.botonIzquierda, badgeSprite, 0.65f);
            ApplySpriteToButton(ctrl.botonDerecha, badgeSprite, 0.65f);
            ApplySpriteToButton(ctrl.botonSaltar, badgeSprite, 0.65f);
            ApplySpriteToButton(ctrl.botonDispararCorcho, badgeSprite, 0.65f);

            if (ctrl.botonAlternarTactil != null)
            {
                Image toggleImg = ctrl.botonAlternarTactil.GetComponent<Image>();
                if (toggleImg != null)
                {
                    toggleImg.sprite = badgeSprite;
                    toggleImg.type = Image.Type.Sliced;
                    toggleImg.color = new Color(1f, 1f, 1f, 0.72f);
                }
            }
        }

        if (font != null)
        {
            TextMeshProUGUI[] texts = ctrl.GetComponentsInChildren<TextMeshProUGUI>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                if (texts[i] != null)
                {
                    texts[i].font = font;
                }
            }
        }
    }

    private static void ApplySpriteToButton(BotonTactilMantenido btn, Sprite sprite, float alpha)
    {
        if (btn == null || sprite == null)
            return;

        Image img = btn.GetComponent<Image>();
        if (img != null)
        {
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
            img.color = new Color(1f, 1f, 1f, alpha);
            img.raycastTarget = true;
            btn.graficoBoton = img;
        }
    }

    private static TMP_FontAsset LoadBestTmpFont()
    {
        if (TMP_Settings.defaultFontAsset != null)
            return TMP_Settings.defaultFontAsset;

        TMP_FontAsset custom = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(CustomTmpFontAssetPath);
        if (custom != null)
            return custom;

        return Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
    }
}
#endif
