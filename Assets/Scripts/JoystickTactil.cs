using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Joystick virtual circular transparente (ejes X y Y) para movimiento 2D completo en móviles y WebGL,
/// permitiendo caminar izquierda/derecha y subir/bajar escaleras inclinando la perilla hacia arriba o abajo.
/// Implementa IPointerDownHandler, IDragHandler e IPointerUpHandler con zona muerta configurable (0.2f)
/// y retorno suave al centro al soltar el dedo.
/// </summary>
public class JoystickTactil : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    [Header("Referencias del Joystick Circular")]
    [Tooltip("RectTransform del aro exterior del joystick (~220x220 px)")]
    public RectTransform aroExterior;

    [Tooltip("RectTransform de la perilla central arrastrable (~95x95 px)")]
    public RectTransform perillaCentral;

    [Tooltip("Imagen del aro exterior para cambiar su opacidad al interactuar")]
    public Image imagenAroExterior;

    [Tooltip("Imagen de la perilla central para cambiar su opacidad al interactuar")]
    public Image imagenPerillaCentral;

    [Header("Configuración de Respuesta y Zona Muerta")]
    [Tooltip("Distancia máxima en píxeles que puede desplazarse la perilla desde el centro")]
    public float radioMaximoArrastre = 66f;

    [Tooltip("Zona muerta radial (0.2f por defecto) para evitar movimientos involuntarios")]
    [Range(0f, 0.5f)]
    public float zonaMuerta = 0.2f;

    [Tooltip("Velocidad con la que la perilla regresa suavemente al centro al soltar")]
    public float velocidadRetornoCentro = 18f;

    [Header("Opacidad Translúcida (Estética Color Vino 16-Bit)")]
    [Range(0.05f, 1f)]
    public float alphaAroReposo = 0.22f;

    [Range(0.05f, 1f)]
    public float alphaAroActivo = 0.48f;

    [Range(0.05f, 1f)]
    public float alphaPerillaReposo = 0.34f;

    [Range(0.05f, 1f)]
    public float alphaPerillaActiva = 0.62f;

    private Vector2 direccionTactil = Vector2.zero;
    private Vector2 posicionObjetivoPerilla = Vector2.zero;
    private bool estaArrastrando = false;
    private int pointerIdActivo = int.MinValue;

    /// <summary>
    /// Vector normalizado (x e y entre -1 y 1) con zona muerta aplicada.
    /// </summary>
    public Vector2 DireccionTactil => direccionTactil;

    /// <summary>
    /// True mientras el usuario mantiene el dedo o puntero sobre el joystick.
    /// </summary>
    public bool EstaActivo => estaArrastrando;

    private void Awake()
    {
        if (aroExterior == null)
            aroExterior = GetComponent<RectTransform>();
        if (imagenAroExterior == null)
            imagenAroExterior = GetComponent<Image>();

        if (perillaCentral == null)
        {
            Transform p = transform.Find("PerillaCentral");
            if (p != null) perillaCentral = p.GetComponent<RectTransform>();
        }
        if (imagenPerillaCentral == null && perillaCentral != null)
        {
            imagenPerillaCentral = perillaCentral.GetComponent<Image>();
        }

        AplicarOpacidadVisual(false);
    }

    private void OnDisable()
    {
        ReiniciarJoystick();
    }

    private void Update()
    {
        if (perillaCentral == null)
            return;

        if (!estaArrastrando)
        {
            // Retorno suave al centro al soltar el dedo
            perillaCentral.anchoredPosition = Vector2.Lerp(
                perillaCentral.anchoredPosition,
                Vector2.zero,
                Time.unscaledDeltaTime * velocidadRetornoCentro
            );

            if (perillaCentral.anchoredPosition.sqrMagnitude < 0.25f)
            {
                perillaCentral.anchoredPosition = Vector2.zero;
            }
        }
        else
        {
            perillaCentral.anchoredPosition = posicionObjetivoPerilla;
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData == null)
            return;

        pointerIdActivo = eventData.pointerId;
        estaArrastrando = true;
        AplicarOpacidadVisual(true);
        ProcesarPosicionPuntero(eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (eventData == null)
            return;

        if (pointerIdActivo != int.MinValue && eventData.pointerId != pointerIdActivo)
            return;

        estaArrastrando = true;
        ProcesarPosicionPuntero(eventData);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (eventData != null && pointerIdActivo != int.MinValue && eventData.pointerId != pointerIdActivo)
            return;

        ReiniciarJoystick();
    }

    public void ReiniciarJoystick()
    {
        estaArrastrando = false;
        pointerIdActivo = int.MinValue;
        direccionTactil = Vector2.zero;
        posicionObjetivoPerilla = Vector2.zero;
        AplicarOpacidadVisual(false);
    }

    /// <summary>
    /// Verifica si una coordenada de pantalla cae dentro del área circular del joystick.
    /// </summary>
    public bool ContienePuntoEnCirculo(Vector2 screenPos, Camera uiCamera = null)
    {
        if (aroExterior == null || !gameObject.activeInHierarchy)
            return false;

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(aroExterior, screenPos, uiCamera, out Vector2 localPoint))
            return false;

        float radio = Mathf.Max(aroExterior.rect.width, aroExterior.rect.height) * 0.55f;
        return localPoint.sqrMagnitude <= (radio * radio);
    }

    private void ProcesarPosicionPuntero(PointerEventData eventData)
    {
        if (aroExterior == null)
            return;

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                aroExterior,
                eventData.position,
                eventData.pressEventCamera,
                out Vector2 localPoint))
        {
            return;
        }

        float radioEfectivo = radioMaximoArrastre > 5f
            ? radioMaximoArrastre
            : Mathf.Max(40f, aroExterior.rect.width * 0.32f);

        Vector2 vectorNormalizado = localPoint / radioEfectivo;
        if (vectorNormalizado.magnitude > 1f)
        {
            vectorNormalizado = vectorNormalizado.normalized;
        }

        posicionObjetivoPerilla = vectorNormalizado * radioEfectivo;

        if (perillaCentral != null)
        {
            perillaCentral.anchoredPosition = posicionObjetivoPerilla;
        }

        // Aplicar zona muerta radial (0.2f) reescalando suavemente de [zonaMuerta..1] a [0..1]
        float mag = vectorNormalizado.magnitude;
        if (mag < zonaMuerta)
        {
            direccionTactil = Vector2.zero;
        }
        else
        {
            float reescalado = Mathf.Clamp01((mag - zonaMuerta) / Mathf.Max(0.01f, 1f - zonaMuerta));
            direccionTactil = vectorNormalizado.normalized * reescalado;
        }
    }

    private void AplicarOpacidadVisual(bool activo)
    {
        if (imagenAroExterior != null)
        {
            Color c = imagenAroExterior.color;
            c.a = activo ? alphaAroActivo : alphaAroReposo;
            imagenAroExterior.color = c;
        }

        if (imagenPerillaCentral != null)
        {
            Color c = imagenPerillaCentral.color;
            c.a = activo ? alphaPerillaActiva : alphaPerillaReposo;
            imagenPerillaCentral.color = c;
        }
    }
}
