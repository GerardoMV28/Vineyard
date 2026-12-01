using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Habilidades Especiales del Jugador para el Nivel 4:
/// - Se carga al combatir: +14% por cada corchazo acertado y +22% por cada uva invocada derrotada
///   (más carga pasiva suave durante el combate contra el Wine Monster).
/// - Al llegar al 100%, el jugador puede elegir entre DOS Súpers:
///   • [Q] / [R] / [Click Der.] -> BOTELLA EXPLOSIVA: lanza una botella de vino en arco que explota en área (350 HP al Jefe).
///   • [E] -> RAYO DE VINO ESPUMOSO: agita una botella espumosa y dispara un rayo continuo de espuma (~400 HP al Jefe).
/// </summary>
public class JugadorGolpeEspecial : MonoBehaviour
{
    public static JugadorGolpeEspecial Instancia { get; private set; }

    [Header("Configuración de los Súpers")]
    public float cargaMaxima = 100f;
    [Range(0f, 100f)]
    public float cargaActual = 50f;
    public int danoEspecialAlJefe = 350;
    public int danoRayoEspumosoAlJefe = 400;
    public float cooldownDisparo = 0.55f;

    [Header("Referencias HUD")]
    public Slider barraCargaEspecial;
    public Image imagenRellenoBarra;
    public Text textoEstadoEspecial;

    [Header("Audio")]
    public AudioSource audioSource;
    public AudioClip sonidoLanzarSuperCorcho;
    public AudioClip sonidoCargaLista;

    private SpriteRenderer spriteRenderer;
    private PlayerAttack playerAttack;
    private float siguienteDisparoPermitido = 0f;
    private bool yaAvisoListo = false;
    private bool ejecutandoRayoEspumoso = false;
    private Color colorBaseRelleno = new Color(0.95f, 0.72f, 0.16f, 1f);
    private Color colorListoA = new Color(1.0f, 0.92f, 0.25f, 1f);
    private Color colorListoB = new Color(0.35f, 1.0f, 0.68f, 1f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instancia = null;
    }

    /// <summary>
    /// Método estático cómodo para sumar carga desde CorkProjectile o JefeWineMonster.
    /// </summary>
    public static void NotificarCarga(float cantidad)
    {
        if (Instancia != null)
        {
            Instancia.AgregarCarga(cantidad);
        }
    }

    private void Awake()
    {
        Instancia = this;
        spriteRenderer = GetComponent<SpriteRenderer>();
        playerAttack = GetComponent<PlayerAttack>();

        if (audioSource == null) audioSource = GetComponent<AudioSource>();
        if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
    }

    private void Start()
    {
        ActualizarHUD();
    }

    private void Update()
    {
        if (Time.timeScale <= 0f) return;

        // Efecto de brillo vibrante cuando el medidor especial está al 100%
        if (EstaListo())
        {
            if (imagenRellenoBarra != null)
            {
                float pulse = Mathf.PingPong(Time.time * 4.5f, 1f);
                imagenRellenoBarra.color = Color.Lerp(colorListoA, colorListoB, pulse);
            }
        }

        if (EstaListo() && !ejecutandoRayoEspumoso && Time.time >= siguienteDisparoPermitido)
        {
            if (SePresionoTeclaRayoEspumoso())
            {
                DispararRayoEspumoso();
            }
            else if (SePresionoTeclaEspecial())
            {
                DispararSuperCorchazo();
            }
        }
    }

    public bool EstaEjecutandoSuper => ejecutandoRayoEspumoso;

    public bool EstaListo()
    {
        return cargaActual >= cargaMaxima - 0.01f;
    }

    /// <summary>
    /// Ejecuta el Súper Espumoso (Rayo de Vino Espumoso, equivalente a [E]) desde el botón circular táctil "ESPUMOSO".
    /// </summary>
    public bool EjecutarSuperEspumosoDesdeBotonTactil()
    {
        if (Time.timeScale <= 0f || !EstaListo() || ejecutandoRayoEspumoso || Time.time < siguienteDisparoPermitido)
            return false;

        DispararRayoEspumoso();
        return true;
    }

    /// <summary>
    /// Ejecuta el Súper Botella (Botella Explosiva, equivalente a [Q]/[R]/Click Der.) desde el botón circular táctil "BOTELLA".
    /// </summary>
    public bool EjecutarSuperBotellaDesdeBotonTactil()
    {
        if (Time.timeScale <= 0f || !EstaListo() || ejecutandoRayoEspumoso || Time.time < siguienteDisparoPermitido)
            return false;

        DispararSuperCorchazo();
        return true;
    }

    /// <summary>
    /// Respaldo de compatibilidad que dispara el Súper Espumoso.
    /// </summary>
    public void EjecutarSuperDesdeBotonTactil()
    {
        EjecutarSuperEspumosoDesdeBotonTactil();
    }

    public void AgregarCarga(float cantidad)
    {
        if (cantidad <= 0f || ejecutandoRayoEspumoso) return;

        bool estabaListo = EstaListo();
        cargaActual = Mathf.Clamp(cargaActual + cantidad, 0f, cargaMaxima);

        if (!estabaListo && EstaListo() && !yaAvisoListo)
        {
            yaAvisoListo = true;
            if (sonidoCargaLista != null && audioSource != null)
            {
                audioSource.volume = GestorAudioJuego.VolumenSFX;
                audioSource.PlayOneShot(sonidoCargaLista, 0.85f);
            }

            JefeWineMonster boss = JefeWineMonster.Instancia;
            if (boss != null && !boss.EstaDerrotado)
            {
                boss.MostrarMensajeBanner("★ ¡SÚPER LISTO! [Q] Botella Explosiva  |  [E] Rayo Espumoso ★", 3.4f);
            }
        }

        ActualizarHUD();
    }

    private bool SePresionoTeclaEspecial()
    {
        if (Keyboard.current != null)
        {
            // Si el jugador está hablando o cerca del NPC guía, [Q] se reserva para el diálogo
            if (Keyboard.current.qKey.wasPressedThisFrame && !GuiaMonstruosNPC.EstaCercaDeGuiaOAbierto)
                return true;

            if (Keyboard.current.rKey.wasPressedThisFrame)
                return true;
        }

        if (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame && !GuiaMonstruosNPC.EstaCercaDeGuiaOAbierto)
        {
            return true;
        }

        return false;
    }

    private bool SePresionoTeclaRayoEspumoso()
    {
        return Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
    }

    private void DispararSuperCorchazo()
    {
        cargaActual = 0f;
        yaAvisoListo = false;
        siguienteDisparoPermitido = Time.time + cooldownDisparo;

        float dir = 1f;
        if (spriteRenderer != null)
            dir = spriteRenderer.flipX ? -1f : 1f;

        Vector3 spawnPos = (playerAttack != null && playerAttack.firePoint != null)
            ? playerAttack.firePoint.position
            : transform.position + new Vector3(dir * 0.85f, 0.12f, 0f);

        SuperCorchazoProyectil.CrearYLanzar(spawnPos, dir, danoEspecialAlJefe);

        if (sonidoLanzarSuperCorcho != null && audioSource != null)
        {
            audioSource.volume = GestorAudioJuego.VolumenSFX;
            audioSource.PlayOneShot(sonidoLanzarSuperCorcho, 0.95f);
        }

        // Destello dorado de lanzamiento
        EnemyDeathFeedback.SpawnRuntimeGrapeJuiceSplash(
            spawnPos,
            16,
            new Color(1.0f, 0.88f, 0.25f, 1f),
            new Color(0.40f, 1.0f, 0.68f, 1f)
        );

        StartCoroutine(RetrocesoEspecialRoutine(dir));
        ActualizarHUD();
    }

    private void DispararRayoEspumoso()
    {
        cargaActual = 0f;
        yaAvisoListo = false;
        ejecutandoRayoEspumoso = true;
        siguienteDisparoPermitido = Time.time + cooldownDisparo;

        RayoVinoEspumoso.Iniciar(
            transform,
            spriteRenderer,
            playerAttack,
            danoRayoEspumosoAlJefe,
            () =>
            {
                ejecutandoRayoEspumoso = false;
                siguienteDisparoPermitido = Time.time + 0.25f;
                ActualizarHUD();
            }
        );

        ActualizarHUD();
    }

    private IEnumerator RetrocesoEspecialRoutine(float dir)
    {
        if (spriteRenderer != null)
        {
            Color prev = spriteRenderer.color;
            spriteRenderer.color = new Color(1.0f, 0.95f, 0.60f, 1f);
            yield return new WaitForSeconds(0.12f);
            spriteRenderer.color = prev;
        }
    }

    private void ActualizarHUD()
    {
        if (barraCargaEspecial != null)
        {
            barraCargaEspecial.maxValue = cargaMaxima;
            barraCargaEspecial.value = cargaActual;
        }

        if (imagenRellenoBarra != null && !EstaListo())
        {
            imagenRellenoBarra.color = colorBaseRelleno;
        }

        if (textoEstadoEspecial != null)
        {
            textoEstadoEspecial.resizeTextForBestFit = true;
            textoEstadoEspecial.resizeTextMinSize = 9;
            textoEstadoEspecial.resizeTextMaxSize = 12;

            if (ejecutandoRayoEspumoso)
            {
                textoEstadoEspecial.text = "★ ¡RAYO DE VINO ESPUMOSO! ★";
                textoEstadoEspecial.color = new Color(1.0f, 0.98f, 0.80f, 1f);
            }
            else if (EstaListo())
            {
                textoEstadoEspecial.text = "★ SÚPER: [Q] Botella | [E] Espumoso ★";
                textoEstadoEspecial.color = new Color(1.0f, 0.96f, 0.45f, 1f);
            }
            else
            {
                int pct = Mathf.FloorToInt((cargaActual / Mathf.Max(1f, cargaMaxima)) * 100f);
                textoEstadoEspecial.text = $"SÚPER VINO: {pct}%  ([Q] Botella / [E] Espuma)";
                textoEstadoEspecial.color = new Color(0.95f, 0.88f, 0.72f, 1f);
            }
        }
    }
}
