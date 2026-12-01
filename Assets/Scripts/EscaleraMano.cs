using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Permite al jugador ("Player") subir y bajar por las escaleras de mano de las instalaciones
/// usando teclado (W/S, Flechas Arriba/Abajo, Espacio) o el eje vertical (Y) del Joystick Virtual Circular
/// en dispositivos móviles y WebGL.
/// </summary>
[RequireComponent(typeof(BoxCollider2D))]
public class EscaleraMano : MonoBehaviour
{
    [Tooltip("Velocidad vertical al subir por la escalera de mano")]
    public float velocidadSubida = 5.5f;

    private void Awake()
    {
        BoxCollider2D col = GetComponent<BoxCollider2D>();
        if (col != null)
        {
            col.isTrigger = true;
        }
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (other == null) return;

        MovimientoJugador movJugador = other.GetComponent<MovimientoJugador>();
        if (!other.CompareTag("Player") && movJugador == null)
            return;

        Rigidbody2D rb = other.GetComponent<Rigidbody2D>();
        if (rb == null) return;

        float vertical = movJugador != null ? movJugador.MovimientoVertical : 0f;

        // Respaldo directo de teclado y joystick táctil por si el componente no tiene MovimientoJugador
        if (Mathf.Abs(vertical) < 0.05f)
        {
            float vTeclado = 0f;
            if (Keyboard.current != null)
            {
                if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed)
                    vTeclado = 1f;
                else if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed)
                    vTeclado = -1f;
            }
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Mathf.Abs(vTeclado) < 0.01f)
                vTeclado = Input.GetAxisRaw("Vertical");
#endif
            vertical = Mathf.Clamp(vTeclado + ControlesTactilesMovil.EntradaVerticalTactil, -1f, 1f);
        }

        bool subirPorSalto = (Keyboard.current != null && Keyboard.current.spaceKey.isPressed) ||
                             ControlesTactilesMovil.ManteniendoSaltoTactil;

        if (vertical > 0.2f || subirPorSalto)
        {
            float factor = vertical > 0.2f ? Mathf.Clamp(vertical, 0.55f, 1f) : 1f;
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, velocidadSubida * factor);
        }
        else if (vertical < -0.2f)
        {
            float factor = Mathf.Clamp(Mathf.Abs(vertical), 0.55f, 1f);
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, -velocidadSubida * 0.75f * factor);
        }
    }
}
