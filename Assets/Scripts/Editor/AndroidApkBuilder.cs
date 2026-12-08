#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Herramienta de compilación a un clic para generar "Grapefall.apk" (Android nativo 64-bit)
/// directamente desde Unity 6.6:
/// - Configura Product Name ("Grapefall"), Package Name ("com.gerardomv.grapefall"), orientación horizontal (Landscape),
///   IL2CPP + ARM64, Min SDK 24 (Android 7.0+) y modo APK (no AAB) listo para instalar en cualquier celular.
/// - Genera automáticamente un ícono cuadrado de alta calidad (512x512) a partir de pantalla_inicio_final.jpg.
/// - Verifica si el módulo "Android Build Support" está instalado en Unity Hub y guía al usuario si falta.
/// </summary>
public static class AndroidApkBuilder
{
    private const string IconOutputPath = "Assets/Art/UI/IconoApp_Grapefall.png";
    private const string SourceTitleArtPath = "Assets/Art/UI/pantalla_inicio_final.jpg";
    private const string LegacyTitleArtPath = "Assets/UI/pantalla_inicio_final.jpg";

    [MenuItem("Herramientas Vineyard/Android/1. Preparar Configuración Android + Ícono de App")]
    public static void ConfigurarProyectoParaAndroidMenu()
    {
        AplicarConfiguracionAndroid();
        EditorUtility.DisplayDialog(
            "Grapefall - Proyecto Listo para Android",
            "Se aplicaron todos los ajustes de Android:\n\n" +
            "• Nombre de la App: Grapefall\n" +
            "• Package Name: com.gerardomv.grapefall\n" +
            "• Orientación: Horizontal (Auto-Rotation Landscape Left / Right)\n" +
            "• Arquitectura: IL2CPP + ARM64 (compatible con Android 7.0 a Android 15+)\n" +
            "• Formato: APK directo instalable (Build App Bundle desactivado)\n" +
            "• Ícono generado en: Assets/Art/UI/IconoApp_Grapefall.png",
            "¡Entendido!"
        );
    }

    [MenuItem("Herramientas Vineyard/Android/2. Compilar Grapefall.apk (Listo para Instalar)")]
    public static void CompilarApkDesdeMenu()
    {
        CompilarApkInterno(pedirRuta: true, rutaDirecta: null, modoBatch: false);
    }

    /// <summary>
    /// Punto de entrada sin interfaz para compilar Grapefall.apk directamente en el Escritorio desde línea de comandos:
    /// Unity.exe -batchmode -quit -projectPath ... -executeMethod AndroidApkBuilder.CompilarApkAlEscritorioBatch
    /// </summary>
    public static void CompilarApkAlEscritorioBatch()
    {
        string desktopPath = System.Environment.GetFolderPath(System.Environment.SpecialFolder.Desktop);
        string apkPath = Path.Combine(desktopPath, "Grapefall.apk");
        bool ok = CompilarApkInterno(pedirRuta: false, rutaDirecta: apkPath, modoBatch: true);
        EditorApplication.Exit(ok ? 0 : 1);
    }

    private static bool CompilarApkInterno(bool pedirRuta, string rutaDirecta, bool modoBatch)
    {
        // 1. Comprobar que Android Build Support esté instalado en el Editor actual
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
        {
            string msg = "Tu editor Unity " + Application.unityVersion + " aún no tiene instalado el módulo 'Android Build Support'.";
            if (modoBatch)
                Debug.LogError("[AndroidApkBuilder] " + msg);
            else
                EditorUtility.DisplayDialog(
                    "Falta 'Android Build Support' en Unity Hub",
                    msg + "\n\n1. Abre Unity Hub -> Installs -> engrane (⚙) -> Add modules.\n" +
                    "2. Marca 'Android Build Support' + 'OpenJDK' + 'Android SDK & NDK Tools'.\n" +
                    "3. Instala y reinicia Unity.",
                    "Entendido"
                );
            return false;
        }

        // 2. Aplicar configuración recomendada de Android y generar ícono
        AplicarConfiguracionAndroid();

        // 3. Recopilar escenas habilitadas en Build Profiles
        List<string> scenes = new List<string>();
        foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes)
        {
            if (s.enabled && !string.IsNullOrEmpty(s.path) && File.Exists(s.path))
            {
                scenes.Add(s.path);
            }
        }

        if (scenes.Count == 0)
        {
            Debug.LogError("[AndroidApkBuilder] No se encontraron escenas activas en Build Profiles.");
            if (!modoBatch)
            {
                EditorUtility.DisplayDialog(
                    "Sin escenas en Build Profiles",
                    "No se encontraron escenas activas en Build Profiles (Scene List).",
                    "Aceptar"
                );
            }
            return false;
        }

        // 4. Determinar ruta destino del APK
        string apkPath = rutaDirecta;
        if (pedirRuta || string.IsNullOrEmpty(apkPath))
        {
            string defaultFolder = System.Environment.GetFolderPath(System.Environment.SpecialFolder.Desktop);
            apkPath = EditorUtility.SaveFilePanel(
                "Guardar Grapefall.apk",
                defaultFolder,
                "Grapefall.apk",
                "apk"
            );
            if (string.IsNullOrEmpty(apkPath))
                return false;
        }

        // 5. Cambiar a plataforma Android si estamos en otra (Windows / WebGL)
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
        {
            bool switched = EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            if (!switched)
            {
                Debug.LogError("[AndroidApkBuilder] No se pudo cambiar al Build Target Android.");
                if (!modoBatch)
                {
                    EditorUtility.DisplayDialog(
                        "No se pudo cambiar a Android",
                        "Unity no pudo cambiar al Build Target Android. Revisa la Consola para ver el detalle.",
                        "Aceptar"
                    );
                }
                return false;
            }
        }

        // Asegurar APK directo (no .aab)
        EditorUserBuildSettings.buildAppBundle = false;

        Debug.Log($"[AndroidApkBuilder] Iniciando compilación de {apkPath} con {scenes.Count} escenas...");

        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = scenes.ToArray(),
            locationPathName = apkPath,
            target = BuildTarget.Android,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result == BuildResult.Succeeded)
        {
            float sizeMb = report.summary.totalSize / (1024f * 1024f);
            Debug.Log($"[AndroidApkBuilder] ¡Grapefall.apk generado con éxito en {apkPath} ({sizeMb:F1} MB)!");
            if (!modoBatch)
            {
                EditorUtility.RevealInFinder(apkPath);
                EditorUtility.DisplayDialog(
                    "¡Grapefall.apk Generado con Éxito!",
                    $"Archivo listo para instalar:\n{apkPath}\n\n" +
                    $"Tamaño aproximado: {sizeMb:F1} MB\n\n" +
                    "Cómo instalarlo en tu celular Android:\n" +
                    "1. Pasa Grapefall.apk a tu teléfono (USB, Google Drive o WhatsApp como documento).\n" +
                    "2. Toca el archivo y permite 'Instalar apps desconocidas' si Android lo solicita.\n" +
                    "3. ¡Listo! Los controles táctiles circulares se activarán automáticamente al abrirlo.",
                    "¡Genial!"
                );
            }
            return true;
        }
        else
        {
            Debug.LogError($"[AndroidApkBuilder] Error al compilar Grapefall.apk: {report.summary.result} (Errores: {report.summary.totalErrors})");
            if (!modoBatch)
            {
                EditorUtility.DisplayDialog(
                    "Error al compilar Grapefall.apk",
                    $"La compilación terminó con estado: {report.summary.result}.\nRevisa la Consola de Unity para ver el error exacto.",
                    "Revisar Consola"
                );
            }
            return false;
        }
    }

    public static void AplicarConfiguracionAndroid()
    {
        PlayerSettings.companyName = "GerardoMV";
        PlayerSettings.productName = "Grapefall";
        PlayerSettings.bundleVersion = "1.0";
        PlayerSettings.Android.bundleVersionCode = 1;

        NamedBuildTarget androidTarget = NamedBuildTarget.Android;
        PlayerSettings.SetApplicationIdentifier(androidTarget, "com.gerardomv.grapefall");
        PlayerSettings.SetScriptingBackend(androidTarget, ScriptingImplementation.IL2CPP);

        // ARM64 obligatorio en celulares modernos (y compatible con casi todo dispositivo desde Android 7+)
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;

        // Bloquear orientación en horizontal (Landscape Left / Right) ideal para juego de plataformas 2D
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
        PlayerSettings.Android.startInFullscreen = true;
        PlayerSettings.Android.renderOutsideSafeArea = true;

        // Acelerar significativamente la compilación IL2CPP ARM64 y reducir tamaño del APK
        PlayerSettings.SetIl2CppCodeGeneration(androidTarget, Il2CppCodeGeneration.OptimizeSize);
        PlayerSettings.SetIl2CppCompilerConfiguration(androidTarget, Il2CppCompilerConfiguration.Release);
        PlayerSettings.SetManagedStrippingLevel(androidTarget, ManagedStrippingLevel.Medium);

        // Formato APK instalable directo
        EditorUserBuildSettings.buildAppBundle = false;

        // Generar y asignar ícono 512x512 desde pantalla_inicio_final.jpg
        Texture2D iconTex = CrearOActualizarIconoApp();
        if (iconTex != null)
        {
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new Texture2D[] { iconTex }, IconKind.Any);
            PlayerSettings.SetIcons(androidTarget, new Texture2D[] { iconTex }, IconKind.Any);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    private static Texture2D CrearOActualizarIconoApp()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Art"))
            AssetDatabase.CreateFolder("Assets", "Art");
        if (!AssetDatabase.IsValidFolder("Assets/Art/UI"))
            AssetDatabase.CreateFolder("Assets/Art", "UI");

        string sourcePath = File.Exists(SourceTitleArtPath) ? SourceTitleArtPath : LegacyTitleArtPath;
        if (!File.Exists(IconOutputPath) && File.Exists(sourcePath))
        {
            TextureImporter srcImp = AssetImporter.GetAtPath(sourcePath) as TextureImporter;
            bool wasReadable = srcImp != null && srcImp.isReadable;
            if (srcImp != null && !wasReadable)
            {
                srcImp.isReadable = true;
                srcImp.SaveAndReimport();
            }

            Texture2D src = AssetDatabase.LoadAssetAtPath<Texture2D>(sourcePath);
            if (src != null)
            {
                // Recorte cuadrado centrado de la portada (priorizando el logo GRAPEFALL y el viñedo)
                int cropSize = Mathf.Min(src.width, src.height);
                int startX = (src.width - cropSize) / 2;
                int startY = (src.height - cropSize) / 2;

                Texture2D icon = new Texture2D(512, 512, TextureFormat.RGBA32, false);
                for (int y = 0; y < 512; y++)
                {
                    float sy = startY + (y / 511f) * (cropSize - 1);
                    for (int x = 0; x < 512; x++)
                    {
                        float sx = startX + (x / 511f) * (cropSize - 1);
                        Color c = src.GetPixelBilinear(sx / src.width, sy / src.height);
                        icon.SetPixel(x, y, c);
                    }
                }
                icon.Apply();
                File.WriteAllBytes(IconOutputPath, icon.EncodeToPNG());
                Object.DestroyImmediate(icon);
                AssetDatabase.ImportAsset(IconOutputPath, ImportAssetOptions.ForceSynchronousImport);
            }
        }

        TextureImporter iconImp = AssetImporter.GetAtPath(IconOutputPath) as TextureImporter;
        if (iconImp != null)
        {
            iconImp.textureType = TextureImporterType.Default;
            iconImp.mipmapEnabled = false;
            iconImp.textureCompression = TextureImporterCompression.Uncompressed;
            iconImp.maxTextureSize = 512;
            iconImp.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Texture2D>(IconOutputPath);
    }
}
#endif
