using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Componente para botones táctiles circulares translúcidos en pantalla (`SALTAR`, `CORCHO`, `SÚPER`).
/// Implementa IPointerDownHandler, IPointerUpHandler e IPointerExitHandler para evitar que el botón
/// se quede trabado si el pulgar se desliza fuera del área circular, y maneja el relleno translúcido
/// (#4A0E24, alpha 0.22 en reposo -> 0.48 al presionar) separado del borde fino luminoso (alpha ~0.55).
/// </summary>
public class BotonTactilMantenido : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    [Header("Estado del Botón Táctil")]
    [Tooltip("Indica si el jugador mantiene presionado actualmente este botón")]
    public bool estaPresionado = false;

    [Tooltip("Gráfico del relleno interior translúcido del botón")]
    public Graphic graficoBoton;

    [Tooltip("Gráfico opcional del borde fino luminoso/plateado (o dorado para el botón SÚPER)")]
    public Graphic graficoBorde;

    [Tooltip("Escala del botón cuando está presionado")]
    public float escalaPresionado = 0.92f;

    [Tooltip("Opacidad normal del relleno interior (0.22f muy translúcido para no tapar el escenario)")]
    [Range(0.05f, 1f)]
    public float alphaNormal = 0.22f;

    [Tooltip("Opacidad del relleno interior al presionar (0.48f)")]
    [Range(0.1f, 1f)]
    public float alphaPresionado = 0.48f;

    [Tooltip("Opacidad normal del borde fino luminoso (0.55f)")]
    [Range(0.1f, 1f)]
    public float alphaBordeNormal = 0.55f;

    [Tooltip("Opacidad del borde fino al presionar")]
    [Range(0.1f, 1f)]
    public float alphaBordePresionado = 0.92f;

    public event Action AlPresionar;
    public event Action AlSoltar;

    private bool pulsadoEsteFrame = false;
    private int pointerIdActivo = int.MinValue;
    private Vector3 escalaOriginal = Vector3.one;

    public bool PulsadoEsteFrame => pulsadoEsteFrame;

    private void Awake()
    {
        if (graficoBoton == null)
            graficoBoton = GetComponent<Graphic>();

        if (graficoBorde == null)
        {
            Transform b = transform.Find("BordeCircular");
            if (b != null) graficoBorde = b.GetComponent<Graphic>();
        }

        escalaOriginal = transform.localScale;
        if (escalaOriginal.sqrMagnitude < 0.01f)
            escalaOriginal = Vector3.one;

        AplicarEstadoVisual(false);
    }

    private void LateUpdate()
    {
        pulsadoEsteFrame = false;
    }

    private void OnDisable()
    {
        LiberarBoton();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        pointerIdActivo = eventData != null ? eventData.pointerId : -1;
        bool estabaPresionado = estaPresionado;
        estaPresionado = true;
        pulsadoEsteFrame = true;

        AplicarEstadoVisual(true);

        if (!estabaPresionado)
        {
            AlPresionar?.Invoke();
        }
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (eventData != null && pointerIdActivo != int.MinValue && eventData.pointerId != pointerIdActivo)
            return;

        LiberarBoton();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (estaPresionado)
        {
            LiberarBoton();
        }
    }

    public void LiberarBoton()
    {
        bool estabaPresionado = estaPresionado;
        estaPresionado = false;
        pulsadoEsteFrame = false;
        pointerIdActivo = int.MinValue;

        AplicarEstadoVisual(false);

        if (estabaPresionado)
        {
            AlSoltar?.Invoke();
        }
    }

    /// <summary>
    /// Comprueba si una coordenada de pantalla cae dentro del área circular del botón.
    /// </summary>
    public bool ContienePuntoEnCirculo(Vector2 screenPos, Camera uiCamera = null)
    {
        if (!gameObject.activeInHierarchy)
            return false;

        RectTransform rt = GetComponent<RectTransform>();
        if (rt == null)
            return false;

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, screenPos, uiCamera, out Vector2 localPoint))
            return false;

        float radio = Mathf.Max(rt.rect.width, rt.rect.height) * 0.54f;
        return localPoint.sqrMagnitude <= (radio * radio);
    }

    private void AplicarEstadoVisual(bool presionado)
    {
        transform.localScale = presionado ? (escalaOriginal * escalaPresionado) : escalaOriginal;

        if (graficoBoton != null)
        {
            Color c = graficoBoton.color;
            c.a = presionado ? alphaPresionado : alphaNormal;
            graficoBoton.color = c;
        }

        if (graficoBorde != null)
        {
            Color cb = graficoBorde.color;
            cb.a = presionado ? alphaBordePresionado : alphaBordeNormal;
            graficoBorde.color = cb;
        }
    }
}
