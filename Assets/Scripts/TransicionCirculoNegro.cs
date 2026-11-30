using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Componente y Prefab reutilizable de transición de Círculo Negro (Iris Wipe) en UI.
/// Genera por código una textura circular procedural (16:9 pixel-art) en un Overlay sobre todo el Canvas
/// y cierra el círculo negro desde los bordes hacia el centro durante ~1.4 segundos antes de cambiar de escena.
/// Puede utilizarse tanto al finalizar Intro_Grapefall como al pasar del Nivel 1 al Nivel 2.
/// </summary>
public class TransicionCirculoNegro : MonoBehaviour
{
    private const int TexWidth = 320;
    private const int TexHeight = 180;

    [Header("Configuración del Iris Wipe (Círculo Negro)")]
    [Tooltip("Duración en segundos del cierre circular desde los bordes hasta quedar totalmente negro")]
    public float duracionCierre = 1.4f;

    [Tooltip("Color del cierre circular (Negro puro por defecto)")]
    public Color colorCirculo = Color.black;

    [Tooltip("Imagen UI en modo Overlay que muestra la textura circular procedural")]
    public Image imagenOverlay;

    private Texture2D texturaIris;
    private Sprite spriteIris;
    private Color32[] bufferPixeles;
    private float[] mapaDistancias;
    private bool enTransicion = false;

    public bool EnTransicion => enTransicion;

    private void Awake()
    {
        InicializarTexturaProcedural();
    }

    /// <summary>
    /// Crea o reutiliza una instancia de TransicionCirculoNegro en el Canvas activo y ejecuta
    /// el cierre circular antes de cargar la escena indicada por nombre.
    /// </summary>
    public static TransicionCirculoNegro ObtenerOCrearEnCanvas(Canvas canvasDestino = null)
    {
        TransicionCirculoNegro existente = FindAnyObjectByType<TransicionCirculoNegro>();
        if (existente != null)
            return existente;

        if (canvasDestino == null)
            canvasDestino = FindAnyObjectByType<Canvas>();

        if (canvasDestino == null)
        {
            GameObject canvasObj = new GameObject("IrisWipeCanvas");
            canvasDestino = canvasObj.AddComponent<Canvas>();
            canvasDestino.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasDestino.sortingOrder = 999;
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObj.AddComponent<GraphicRaycaster>();
        }

        GameObject overlayObj = new GameObject("TransicionCirculoNegro_Overlay");
        overlayObj.transform.SetParent(canvasDestino.transform, false);
        overlayObj.transform.SetAsLastSibling();

        RectTransform rt = overlayObj.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        Image img = overlayObj.AddComponent<Image>();
        img.raycastTarget = false;
        img.color = Color.white;

        TransicionCirculoNegro iris = overlayObj.AddComponent<TransicionCirculoNegro>();
        iris.imagenOverlay = img;
        iris.InicializarTexturaProcedural();
        return iris;
    }

    public void InicializarTexturaProcedural()
    {
        if (imagenOverlay == null)
            imagenOverlay = GetComponent<Image>();
        if (imagenOverlay == null)
            imagenOverlay = gameObject.AddComponent<Image>();

        if (texturaIris != null && mapaDistancias != null && bufferPixeles != null)
            return;

        texturaIris = new Texture2D(TexWidth, TexHeight, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };

        spriteIris = Sprite.Create(
            texturaIris,
            new Rect(0, 0, TexWidth, TexHeight),
            new Vector2(0.5f, 0.5f),
            100f
        );

        imagenOverlay.sprite = spriteIris;
        imagenOverlay.type = Image.Type.Simple;
        imagenOverlay.preserveAspect = false;
        imagenOverlay.raycastTarget = false;

        int total = TexWidth * TexHeight;
        bufferPixeles = new Color32[total];
        mapaDistancias = new float[total];

        float cx = TexWidth * 0.5f;
        float cy = TexHeight * 0.5f;
        float maxCornerDist = Mathf.Sqrt(cx * cx + cy * cy);

        for (int y = 0; y < TexHeight; y++)
        {
            float dy = y + 0.5f - cy;
            int rowOffset = y * TexWidth;
            for (int x = 0; x < TexWidth; x++)
            {
                float dx = x + 0.5f - cx;
                // Distancia euclidiana exacta para que la abertura sea un círculo perfecto en pantalla 16:9
                float dist = Mathf.Sqrt(dx * dx + dy * dy) / maxCornerDist;
                mapaDistancias[rowOffset + x] = dist;
                bufferPixeles[rowOffset + x] = new Color32(0, 0, 0, 0);
            }
        }

        texturaIris.SetPixels32(bufferPixeles);
        texturaIris.Apply(false);
        imagenOverlay.enabled = false;
    }

    /// <summary>
    /// Ejecuta la animación de cierre de círculo negro (Iris Wipe) durante duracionCierre (~1.4s).
    /// Permite sincronizar un callback por fotograma (por ejemplo, fade-out del audio) y una acción final.
    /// </summary>
    public void EjecutarCierreCircular(Action alTerminar, Action<float> alActualizarProgreso = null, float duracionPersonalizada = -1f)
    {
        if (!gameObject.activeInHierarchy)
            gameObject.SetActive(true);

        transform.SetAsLastSibling();
        float dur = duracionPersonalizada > 0f ? duracionPersonalizada : duracionCierre;

        StopAllCoroutines();
        StartCoroutine(CierreCircularRoutine(dur, alTerminar, alActualizarProgreso));
    }

    private IEnumerator CierreCircularRoutine(float duracion, Action alTerminar, Action<float> alActualizarProgreso)
    {
        enTransicion = true;
        InicializarTexturaProcedural();

        imagenOverlay.enabled = true;
        imagenOverlay.raycastTarget = true; // Bloquea clics adicionales durante la transición

        float tiempo = 0f;
        float dur = Mathf.Max(0.2f, duracion);

        while (tiempo < dur)
        {
            tiempo += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(tiempo / dur);
            // Curva cinematográfica SmoothStep
            float smooth = p * p * (3f - 2f * p);

            // El radio del círculo transparente se reduce desde las esquinas (1.05) hasta cerrarse en el centro (-0.02)
            float radioAbierto = Mathf.Lerp(1.04f, -0.02f, smooth);
            ActualizarMascaraCircular(radioAbierto);

            alActualizarProgreso?.Invoke(p);
            yield return null;
        }

        // Asegurar pantalla 100% negra al finalizar el círculo
        ActualizarMascaraCircular(-1f);
        alActualizarProgreso?.Invoke(1f);

        yield return new WaitForSecondsRealtime(0.08f);

        enTransicion = false;
        alTerminar?.Invoke();
    }

    private void ActualizarMascaraCircular(float radioNormalizado)
    {
        if (texturaIris == null || bufferPixeles == null || mapaDistancias == null)
            return;

        Color32 opaco = (Color32)colorCirculo;
        opaco.a = 255;
        Color32 bordeSuave = new Color32(opaco.r, opaco.g, opaco.b, 180);
        Color32 transparente = new Color32(0, 0, 0, 0);

        float grosorBorde = 0.015f;
        int total = bufferPixeles.Length;

        for (int i = 0; i < total; i++)
        {
            float d = mapaDistancias[i];
            if (d >= radioNormalizado)
            {
                bufferPixeles[i] = opaco;
            }
            else if (d >= radioNormalizado - grosorBorde)
            {
                bufferPixeles[i] = bordeSuave;
            }
            else
            {
                bufferPixeles[i] = transparente;
            }
        }

        texturaIris.SetPixels32(bufferPixeles);
        texturaIris.Apply(false);
    }

    private void OnDestroy()
    {
        if (spriteIris != null)
            Destroy(spriteIris);
        if (texturaIris != null)
            Destroy(texturaIris);
    }
}
