#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Generador y configurador automático de:
/// 1) Sprites circulares y tipo píldora anti-aliased en Assets/Art/UI/:
///    - SpriteCirculoTactil.png
///    - SpriteAroCircularTactil.png
///    - SpritePildoraRedondeada.png
///    - SpriteBordePildora.png
/// 2) Prefab reutilizable Assets/Prefabs/CanvasControlesMovil.prefab (con Joystick Virtual Circular 2D,
///    botones circulares translúcidos CORCHO, SALTAR y botón contextual SÚPER con borde dorado).
/// 3) Instalación y guardado en Nivel1, Nivel2, Nivel3 y Nivel4.
/// 100% compatible con Unity 6.6 (sin GetInstanceID ni FindFirstObjectByType; crea objetos UI con typeof(RectTransform)).
/// </summary>
[InitializeOnLoad]
public static class MobileTouchControlsAutoSetup
{
    public const string MobileCanvasPrefabPath = "Assets/Prefabs/CanvasControlesMovil.prefab";
    private const string CustomTmpFontAssetPath = "Assets/UI/VineyardNarradorTMPFont.asset";

    private const string UiArtFolder = "Assets/Art/UI";
    private const string SpriteCirculoPath = "Assets/Art/UI/SpriteCirculoTactil.png";
    private const string SpriteAroCirculoPath = "Assets/Art/UI/SpriteAroCircularTactil.png";
    private const string SpritePildoraPath = "Assets/Art/UI/SpritePildoraRedondeada.png";
    private const string SpriteBordePildoraPath = "Assets/Art/UI/SpriteBordePildora.png";

    private static readonly string[] PlayableLevelScenes = new string[]
    {
        "Assets/Scenes/Nivel1.unity",
        "Assets/Scenes/nivel1nocompleto.unity",
        "Assets/Scenes/Nivel2.unity",
        "Assets/Scenes/Nivel3.unity",
        "Assets/Scenes/Nivel4.unity"
    };

    private const string SetupPrefKey = "Vineyard_MobileTouchControls_SetupVersion";
    private const int CurrentVersion = 7;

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
        bool needsSprites = !File.Exists(SpriteCirculoPath) || !File.Exists(SpritePildoraPath);

        if (needsVersion || needsPrefab || needsSprites)
        {
            InstallMobileControlsInAllLevels(showDialog: false);
        }
    }

    [MenuItem("Herramientas Vineyard/Instalar Controles Táctiles Móviles (Joystick 2D Circular + Súper) en Nivel 1 a Nivel 4")]
    public static void InstallFromMenu()
    {
        InstallMobileControlsInAllLevels(showDialog: true);
    }

    public static void InstallMobileControlsInAllLevels(bool showDialog)
    {
        EnsureDirectories();

        // 1. Generar/importar los sprites circulares y píldora anti-aliased en Assets/Art/UI/
        GenerateAndImportTouchSprites(
            out Sprite circuloSprite,
            out Sprite aroCirculoSprite,
            out Sprite pildoraSprite,
            out Sprite bordePildoraSprite
        );

        TMP_FontAsset font = LoadBestTmpFont();

        // 2. Crear o actualizar Assets/Prefabs/CanvasControlesMovil.prefab
        GameObject prefabAsset = CreateOrUpdateMobileControlsPrefab(
            font,
            circuloSprite,
            aroCirculoSprite,
            pildoraSprite,
            bordePildoraSprite
        );

        // 3. Recordar escena abierta para restaurarla al finalizar
        Scene initialScene = EditorSceneManager.GetActiveScene();
        string initialScenePath = initialScene.path;
        if (initialScene.isDirty && !string.IsNullOrEmpty(initialScenePath))
        {
            EditorSceneManager.SaveOpenScenes();
        }

        // 4. Instanciar/actualizar CanvasControlesMovil y guardar Nivel1, Nivel2, Nivel3 y Nivel4
        foreach (string scenePath in PlayableLevelScenes)
        {
            if (!File.Exists(scenePath))
                continue;

            Scene scene = (EditorSceneManager.GetActiveScene().path == scenePath)
                ? EditorSceneManager.GetActiveScene()
                : EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

            ConfigureMobileControlsInOpenScene(
                font,
                circuloSprite,
                aroCirculoSprite,
                pildoraSprite,
                bordePildoraSprite,
                prefabAsset
            );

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
                "Grapefall - Controles Táctiles Circulares 2D Instalados",
                "¡Se actualizó 'CanvasControlesMovil.prefab' y se guardaron Nivel 1, Nivel 2, Nivel 3 y Nivel 4!\n\n" +
                "1. Sprites procedurales suavizados guardados en Assets/Art/UI/ (SpriteCirculoTactil, SpriteAroCircularTactil, SpritePildoraRedondeada).\n" +
                "2. Joystick Virtual Circular translúcido (220x220 px + perilla 95x95 px, zona muerta 0.2f) conectado a MovimientoJugador (X) y EscaleraMano (Y).\n" +
                "3. Botones circulares en esquina inferior derecha: CORCHO, SALTAR y los 2 Súpers contextuales independientes (125x125 px, #4A0E24 alpha 0.24 -> 0.50):\n" +
                "   • ESPUMOSO (borde dorado/espumoso -> Rayo de Vino Espumoso)\n" +
                "   • BOTELLA (borde rubí/plateado -> Botella Explosiva)\n" +
                "   Ambos aparecen simultáneamente al cargar 100% y se ocultan al lanzar cualquiera de los dos.\n" +
                "4. Botón tipo píldora 'TÁCTIL: ON/OFF' arriba a la derecha para probar fácilmente en PC.",
                "¡Excelente!"
            );
        }
    }

    private static void EnsureDirectories()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs"))
            AssetDatabase.CreateFolder("Assets", "Prefabs");
        if (!AssetDatabase.IsValidFolder("Assets/Art"))
            AssetDatabase.CreateFolder("Assets", "Art");
        if (!AssetDatabase.IsValidFolder(UiArtFolder))
            AssetDatabase.CreateFolder("Assets/Art", "UI");
    }

    private static void GenerateAndImportTouchSprites(
        out Sprite circuloSprite,
        out Sprite aroCirculoSprite,
        out Sprite pildoraSprite,
        out Sprite bordePildoraSprite)
    {
        SaveTextureAsPngIfNeeded(SpriteCirculoPath, () => ControlesTactilesMovil.CrearTexturaCirculoRelleno(256));
        SaveTextureAsPngIfNeeded(SpriteAroCirculoPath, () => ControlesTactilesMovil.CrearTexturaCirculoAro(256, 0.032f));
        SaveTextureAsPngIfNeeded(SpritePildoraPath, () => ControlesTactilesMovil.CrearTexturaPildora(256, 72, soloBorde: false));
        SaveTextureAsPngIfNeeded(SpriteBordePildoraPath, () => ControlesTactilesMovil.CrearTexturaPildora(256, 72, soloBorde: true));

        ConfigureAntiAliasedUiSprite(SpriteCirculoPath, Vector4.zero);
        ConfigureAntiAliasedUiSprite(SpriteAroCirculoPath, Vector4.zero);
        ConfigureAntiAliasedUiSprite(SpritePildoraPath, new Vector4(36f, 0f, 36f, 0f));
        ConfigureAntiAliasedUiSprite(SpriteBordePildoraPath, new Vector4(36f, 0f, 36f, 0f));

        circuloSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteCirculoPath);
        aroCirculoSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteAroCirculoPath);
        pildoraSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpritePildoraPath);
        bordePildoraSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteBordePildoraPath);
    }

    private static void SaveTextureAsPngIfNeeded(string assetPath, System.Func<Texture2D> generator)
    {
        Texture2D tex = generator();
        if (tex == null)
            return;

        File.WriteAllBytes(assetPath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
    }

    private static void ConfigureAntiAliasedUiSprite(string assetPath, Vector4 border)
    {
        TextureImporter imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (imp == null)
            return;

        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.filterMode = FilterMode.Bilinear;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.mipmapEnabled = false;
        imp.alphaIsTransparency = true;
        imp.spriteBorder = border;
        imp.SaveAndReimport();
    }

    private static GameObject CreateOrUpdateMobileControlsPrefab(
        TMP_FontAsset font,
        Sprite circuloSprite,
        Sprite aroCirculoSprite,
        Sprite pildoraSprite,
        Sprite bordePildoraSprite)
    {
        GameObject root = new GameObject("CanvasControlesMovil", typeof(RectTransform));
        ControlesTactilesMovil ctrl = root.AddComponent<ControlesTactilesMovil>();
        ctrl.spriteCirculoTactil = circuloSprite;
        ctrl.spriteAroCircularTactil = aroCirculoSprite;
        ctrl.spritePildoraRedondeada = pildoraSprite;
        ctrl.spriteBordePildora = bordePildoraSprite;

        ctrl.ConstruirOAutovincularJerarquiaUI();
        ApplyFontToAllLabels(ctrl, font);

        if (ctrl.botonAlternarTactil != null)
        {
            UnityEventTools.RemovePersistentListener(ctrl.botonAlternarTactil.onClick, ctrl.AlternarControlesTactiles);
            UnityEventTools.AddPersistentListener(ctrl.botonAlternarTactil.onClick, ctrl.AlternarControlesTactiles);
        }

        GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, MobileCanvasPrefabPath);
        Object.DestroyImmediate(root);
        return savedPrefab;
    }

    private static void ConfigureMobileControlsInOpenScene(
        TMP_FontAsset font,
        Sprite circuloSprite,
        Sprite aroCirculoSprite,
        Sprite pildoraSprite,
        Sprite bordePildoraSprite,
        GameObject prefabAsset)
    {
        // Recopilar de forma segura cualquier instancia previa antes de destruirla (evita MissingReferenceException)
        ControlesTactilesMovil[] existentes = Object.FindObjectsByType<ControlesTactilesMovil>();
        if (existentes != null && existentes.Length > 0)
        {
            List<GameObject> aDestruir = new List<GameObject>();
            for (int i = 0; i < existentes.Length; i++)
            {
                if (existentes[i] == null)
                    continue;
                if (existentes[i].gameObject != null)
                    aDestruir.Add(existentes[i].gameObject);
            }

            for (int i = 0; i < aDestruir.Count; i++)
            {
                if (aDestruir[i] != null)
                    Object.DestroyImmediate(aDestruir[i]);
            }
        }

        GameObject instanceObj;
        if (prefabAsset != null)
        {
            instanceObj = (GameObject)PrefabUtility.InstantiatePrefab(prefabAsset);
            instanceObj.name = "CanvasControlesMovil";
        }
        else
        {
            instanceObj = new GameObject("CanvasControlesMovil", typeof(RectTransform));
        }

        ControlesTactilesMovil ctrl = instanceObj.GetComponent<ControlesTactilesMovil>();
        if (ctrl == null)
            ctrl = instanceObj.AddComponent<ControlesTactilesMovil>();

        ctrl.spriteCirculoTactil = circuloSprite;
        ctrl.spriteAroCircularTactil = aroCirculoSprite;
        ctrl.spritePildoraRedondeada = pildoraSprite;
        ctrl.spriteBordePildora = bordePildoraSprite;

        ctrl.ConstruirOAutovincularJerarquiaUI();
        ApplyFontToAllLabels(ctrl, font);

        // Conectar con el jugador y su golpe especial (Nivel 4) usando FindAnyObjectByType (Unity 6.6)
        MovimientoJugador playerMove = Object.FindAnyObjectByType<MovimientoJugador>();
        PlayerAttack playerAtk = playerMove != null
            ? playerMove.GetComponent<PlayerAttack>()
            : Object.FindAnyObjectByType<PlayerAttack>();
        JugadorGolpeEspecial playerSpecial = playerMove != null
            ? playerMove.GetComponent<JugadorGolpeEspecial>()
            : Object.FindAnyObjectByType<JugadorGolpeEspecial>();

        ctrl.movimientoJugador = playerMove;
        ctrl.ataqueJugador = playerAtk;
        ctrl.golpeEspecialJugador = playerSpecial;

        if (ctrl.botonAlternarTactil != null)
        {
            UnityEventTools.RemovePersistentListener(ctrl.botonAlternarTactil.onClick, ctrl.AlternarControlesTactiles);
            UnityEventTools.AddPersistentListener(ctrl.botonAlternarTactil.onClick, ctrl.AlternarControlesTactiles);
        }

        EditorUtility.SetDirty(ctrl);
        EditorUtility.SetDirty(instanceObj);
    }

    private static void ApplyFontToAllLabels(ControlesTactilesMovil ctrl, TMP_FontAsset font)
    {
        if (ctrl == null || font == null)
            return;

        TextMeshProUGUI[] texts = ctrl.GetComponentsInChildren<TextMeshProUGUI>(true);
        for (int i = 0; i < texts.Length; i++)
        {
            if (texts[i] != null)
            {
                texts[i].font = font;
            }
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
