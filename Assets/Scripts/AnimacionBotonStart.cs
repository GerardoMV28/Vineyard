using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Controla el efecto de parpadeo suave y constante ("pulsante") del texto/imagen "PRESS START"
/// en la pantalla de título (alternando su opacidad entre 0.3 y 1.0 cada 0.8 segundos para invitar
/// al jugador a presionar), y ejecuta el parpadeo rápido retro de 5 destellos a alta velocidad
/// cuando el jugador activa el inicio del juego.
/// </summary>
public class AnimacionBotonStart : MonoBehaviour
{
    [Header("Configuración de Pulso Suave (En Espera)")]
    [Tooltip("Opacidad mínima durante el pulso suave (0.3 recomendado)")]
    [Range(0f, 1f)]
    public float opacidadMinima = 0.30f;

    [Tooltip("Opacidad máxima durante el pulso suave (1.0 recomendado)")]
    [Range(0f, 1f)]
    public float opacidadMaxima = 1.00f;

    [Tooltip("Tiempo en segundos para alternar entre opacidad mínima y máxima (0.8s recomendado)")]
    [Range(0.2f, 2.5f)]
    public float intervaloAlternancia = 0.80f;

    [Header("Parpadeo Rápido Retro al Presionar Start")]
    [Tooltip("Cantidad de parpadeos rápidos al confirmar inicio (5 veces estilo clásico retro)")]
    public int cantidadParpadeosRapidos = 5;

    [Tooltip("Duración de cada encendido/apagado del parpadeo rápido en segundos")]
    public float semiPeriodoParpadeoRapido = 0.055f;

    [Header("Referencias Opcionales (Se autodetectan si están vacías)")]
    public CanvasGroup canvasGroup;
    public Graphic graficoObjetivo;
    public TextMeshProUGUI textoTMP;

    private bool enParpadeoRapido = false;
    private float tiempoAcumulado = 0f;

    private void Awake()
    {
        AutodetectarReferencias();
    }

    private void AutodetectarReferencias()
    {
        if (canvasGroup == null)
            canvasGroup = GetComponent<CanvasGroup>();

        if (textoTMP == null)
            textoTMP = GetComponent<TextMeshProUGUI>() ?? GetComponentInChildren<TextMeshProUGUI>();

        if (graficoObjetivo == null)
        {
            if (textoTMP != null)
                graficoObjetivo = textoTMP;
            else
                graficoObjetivo = GetComponent<Graphic>();
        }
    }

    private void Update()
    {
        if (enParpadeoRapido)
            return;

        tiempoAcumulado += Time.unscaledDeltaTime;

        // Alterna suavemente de opacidadMinima (0.3) a opacidadMaxima (1.0) cada 0.8 segundos
        float duracionMediaOnda = Mathf.Max(0.15f, intervaloAlternancia);
        float fase = (tiempoAcumulado / duracionMediaOnda) * Mathf.PI;
        float factor = (Mathf.Cos(fase) * -0.5f) + 0.5f; // Oscila suavemente 0 -> 1 -> 0 cada 2 * intervaloAlternancia

        float alphaActual = Mathf.Lerp(opacidadMinima, opacidadMaxima, factor);
        AplicarOpacidad(alphaActual);
    }

    /// <summary>
    /// Ejecuta el parpadeo clásico retro de 5 destellos a alta velocidad al presionar Start.
    /// </summary>
    public IEnumerator EjecutarParpadeoRapidoRetroRoutine()
    {
        AutodetectarReferencias();
        enParpadeoRapido = true;

        int repeticiones = Mathf.Max(1, cantidadParpadeosRapidos);
        float pausa = Mathf.Max(0.025f, semiPeriodoParpadeoRapido);

        for (int i = 0; i < repeticiones; i++)
        {
            // Apagar / atenuar drásticamente
            AplicarOpacidad(0.08f);
            yield return new WaitForSecondsRealtime(pausa);

            // Encender al máximo con brillo intenso
            AplicarOpacidad(1.0f);
            yield return new WaitForSecondsRealtime(pausa);
        }

        AplicarOpacidad(1.0f);
    }

    public void AplicarOpacidad(float alpha)
    {
        float a = Mathf.Clamp01(alpha);

        if (canvasGroup != null)
        {
            canvasGroup.alpha = a;
        }

        if (graficoObjetivo != null)
        {
            Color c = graficoObjetivo.color;
            c.a = a;
            graficoObjetivo.color = c;
        }
    }
}
