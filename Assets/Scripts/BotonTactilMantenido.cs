using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Componente para botones táctiles de acción continua o pulsación instantánea en pantalla
/// (Izquierda, Derecha, Saltar, Disparar Corcho).
/// Implementa IPointerDownHandler, IPointerUpHandler e IPointerExitHandler para que sostener el dedo
/// envíe señal continua sin trabarse jamás si el jugador desliza el pulgar fuera del botón.
/// </summary>
public class BotonTactilMantenido : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    [Header("Estado del Botón Táctil")]
    [Tooltip("Indica si el jugador mantiene presionado actualmente este botón")]
    public bool estaPresionado = false;

    [Tooltip("Gráfico del botón para darle retroalimentación visual al presionarlo")]
    public Graphic graficoBoton;

    [Tooltip("Escala del botón cuando está presionado")]
    public float escalaPresionado = 0.92f;

    [Tooltip("Opacidad normal del botón (estética 16-bit semitransparente ~0.65)")]
    [Range(0.2f, 1f)]
    public float alphaNormal = 0.65f;

    [Tooltip("Opacidad cuando el botón está siendo presionado")]
    [Range(0.2f, 1f)]
    public float alphaPresionado = 0.92f;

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

        escalaOriginal = transform.localScale;
        if (escalaOriginal.sqrMagnitude < 0.01f)
            escalaOriginal = Vector3.one;

        AplicarEstadoVisual(false);
    }

    private void LateUpdate()
    {
        // Limpiar el flag de flanco de subida al final de cada frame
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
        // Si el dedo se desliza fuera del área del botón, se libera de inmediato para no quedar trabado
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

    private void AplicarEstadoVisual(bool presionado)
    {
        transform.localScale = presionado ? (escalaOriginal * escalaPresionado) : escalaOriginal;

        if (graficoBoton != null)
        {
            Color c = graficoBoton.color;
            c.a = presionado ? alphaPresionado : alphaNormal;
            graficoBoton.color = c;
        }
    }
}
