using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>
/// Sistema completo de controles táctiles circulares y translúcidos para dispositivos móviles y WebGL en "Grapefall".
/// - Estética redonda con sprites procedurales suavizados (anti-aliasing):
///   * Círculo perfecto (SpriteCirculoTactil) + aro fino luminoso para Joystick, SALTAR, CORCHO y SÚPER.
///   * Píldora redondeada (SpritePildoraRedondeada) para el botón discreto superior "TÁCTIL: ON / OFF".
///   * Fondo interior color vino muy traslúcido (#4A0E24, alpha 0.22 en reposo / 0.48 al presionar) y borde plateado (alpha 0.55).
/// - Esquina inferior izquierda: Joystick Virtual Circular (JoystickTactil.cs, ~220x220 px con perilla ~95x95 px)
///   que devuelve un Vector2 normalizado (X para caminar, Y para subir/bajar escaleras).
/// - Esquina inferior derecha: Botones circulares ergonómicos (~135x135 px):
///   * CORCHO (abajo/izquierda)
///   * SALTAR (arriba/derecha)
///   * SÚPER (arriba/izquierda de SALTAR, borde dorado/espumoso, contextual: oculto hasta que JugadorGolpeEspecial.EstaListo() sea true).
/// - 100% compatible con Unity 6.6 (sin GetInstanceID ni FindFirstObjectByType; crea objetos UI con typeof(RectTransform)).
/// </summary>
public class ControlesTactilesMovil : MonoBehaviour
{
    public const string PrefKeyControlesTactiles = "Vineyard_ControlesTactilesOverride";

    public static ControlesTactilesMovil Instancia { get; private set; }

    /// <summary>
    /// Vector 2D completo (-1 a 1 en X e Y) proveniente del Joystick Virtual Circular (o respaldo de botones).
    /// </summary>
    public static Vector2 DireccionJoystickTactil => Instancia != null ? Instancia.ObtenerDireccionActual() : Vector2.zero;

    /// <summary>
    /// Entrada horizontal continua (-1f a +1f) proveniente del Joystick Virtual Circular.
    /// </summary>
    public static float EntradaHorizontalTactil => DireccionJoystickTactil.x;

    /// <summary>
    /// Entrada vertical continua (-1f a +1f) proveniente del Joystick Virtual Circular (para subir y bajar escaleras).
    /// </summary>
    public static float EntradaVerticalTactil => DireccionJoystickTactil.y;

    /// <summary>
    /// True mientras el jugador mantiene presionado el botón circular de SALTAR.
    /// </summary>
    public static bool ManteniendoSaltoTactil => Instancia != null && Instancia.EstaManteniendoSalto();

    /// <summary>
    /// True mientras el jugador mantiene presionado el botón circular de CORCHO.
    /// </summary>
    public static bool ManteniendoDisparoTactil => Instancia != null && Instancia.EstaManteniendoDisparo();

    /// <summary>
    /// Verifica si el puntero o toque actual cae dentro del área circular del joystick, los tres botones derechos
    /// (CORCHO, SALTAR, SÚPER) o el botón superior "TÁCTIL: ON/OFF", evitando disparos accidentales.
    /// </summary>
    public static bool EstaPunteroSobreBotonTactil()
    {
        if (Instancia == null)
            return false;

        return Instancia.VerificarPunteroSobreUIControles();
    }

    // Sprites procedurales de alta nitidez con anti-aliasing (se pueden asignar desde Assets/Art/UI/ o generarse en runtime)
    private static Sprite cachedCirculoRelleno;
    private static Sprite cachedCirculoAro;
    private static Sprite cachedPildoraRelleno;
    private static Sprite cachedPildoraBorde;

    [Header("Sprites Circulares y Píldora (Opcional - se generan proceduralmente si están vacíos)")]
    public Sprite spriteCirculoTactil;
    public Sprite spriteAroCircularTactil;
    public Sprite spritePildoraRedondeada;
    public Sprite spriteBordePildora;

    [Header("Referencias del Jugador (Autodetectadas con FindAnyObjectByType)")]
    public MovimientoJugador movimientoJugador;
    public PlayerAttack ataqueJugador;
    public JugadorGolpeEspecial golpeEspecialJugador;

    [Header("Contenedor y Botón Discreto de Alternar (Píldora Superior Derecha)")]
    [Tooltip("Panel que agrupa el Joystick y los botones circulares de acción")]
    public GameObject contenedorBotonesAccion;

    [Tooltip("Botón tipo píldora en la esquina superior derecha para activar/desactivar controles táctiles en PC")]
    public Button botonAlternarTactil;

    [Tooltip("Texto dentro del botón discreto de alternar")]
    public TextMeshProUGUI textoBotonAlternar;

    [Header("Esquina Inferior Izquierda - Joystick Virtual Circular (X e Y)")]
    public JoystickTactil joystickMovil;

    [Header("Esquina Inferior Derecha - Botones Circulares de Acción")]
    [Tooltip("Botón circular 'SALTAR' (arriba/derecha)")]
    public BotonTactilMantenido botonSaltar;

    [Tooltip("Botón circular 'CORCHO' (abajo/izquierda)")]
    public BotonTactilMantenido botonDispararCorcho;

    [Tooltip("Botón circular contextual 'ESPUMOSO' (arriba de CORCHO, borde dorado/espumoso -> Rayo de Vino Espumoso)")]
    public BotonTactilMantenido botonSuperEspumoso;

    [Tooltip("Botón circular contextual 'BOTELLA' (a la izquierda de SALTAR, borde rubí/plateado -> Botella Explosiva)")]
    public BotonTactilMantenido botonSuperBotella;

    // Respaldo de compatibilidad por si una escena antigua referenciaba estos campos
    [HideInInspector] public BotonTactilMantenido botonIzquierda;
    [HideInInspector] public BotonTactilMantenido botonDerecha;
    [HideInInspector] public BotonTactilMantenido botonSuperAtaque;

    private bool controlesActivos = false;
    private bool saltoSolicitadoBuffer = false;
    private bool disparoSolicitadoBuffer = false;
    private int ultimoFrameAlternar = -1;
    private Vector3 escalaBaseBotonEspumoso = Vector3.one;
    private Vector3 escalaBaseBotonBotella = Vector3.one;

    public bool ControlesActivos => controlesActivos;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void RegistrarAutoInstanciaEnNiveles()
    {
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= AlCargarEscenaJugable;
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += AlCargarEscenaJugable;
        AsegurarControlesEnEscenaSiEsJugable(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
    }

    private static void AlCargarEscenaJugable(UnityEngine.SceneManagement.Scene escena, UnityEngine.SceneManagement.LoadSceneMode modo)
    {
        AsegurarControlesEnEscenaSiEsJugable(escena);
    }

    public static void AsegurarControlesEnEscenaSiEsJugable(UnityEngine.SceneManagement.Scene escena)
    {
        string nombre = escena.name ?? string.Empty;
        if (string.IsNullOrEmpty(nombre) ||
            nombre.IndexOf("Intro", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
            nombre.IndexOf("Start", System.StringComparison.OrdinalIgnoreCase) >= 0)
        {
            return;
        }

        if (FindAnyObjectByType<ControlesTactilesMovil>() != null)
            return;

        if (FindAnyObjectByType<MovimientoJugador>() != null)
        {
            GameObject canvasMovil = new GameObject("CanvasControlesMovil", typeof(RectTransform));
            canvasMovil.AddComponent<ControlesTactilesMovil>();
        }
    }

    private void Awake()
    {
        Instancia = this;
        AsegurarEventSystem();
        AsegurarSpritesProcedurales();
        ConstruirOAutovincularJerarquiaUI();
        BuscarJugadorSiFalta();

        if (botonSuperEspumoso != null)
        {
            escalaBaseBotonEspumoso = botonSuperEspumoso.transform.localScale;
            if (escalaBaseBotonEspumoso.sqrMagnitude < 0.01f)
                escalaBaseBotonEspumoso = Vector3.one;
            botonSuperEspumoso.gameObject.SetActive(false);
        }

        if (botonSuperBotella != null)
        {
            escalaBaseBotonBotella = botonSuperBotella.transform.localScale;
            if (escalaBaseBotonBotella.sqrMagnitude < 0.01f)
                escalaBaseBotonBotella = Vector3.one;
            botonSuperBotella.gameObject.SetActive(false);
        }

        bool esMovilDetectado = DetectarDispositivoMovilOWebGLMovil();

        if (esMovilDetectado)
        {
            EstablecerControlesActivos(true, guardarPreferencia: false);
        }
        else
        {
            bool guardadoEnPC = PlayerPrefs.GetInt(PrefKeyControlesTactiles, 0) == 1;
            EstablecerControlesActivos(guardadoEnPC, guardarPreferencia: false);
        }
    }

    private void OnEnable()
    {
        Instancia = this;
        SuscribirEventosBotones();
    }

    private void OnDisable()
    {
        DesuscribirEventosBotones();
        if (Instancia == this)
        {
            Instancia = null;
        }
    }

    private void Update()
    {
        if (movimientoJugador == null || ataqueJugador == null || golpeEspecialJugador == null)
        {
            BuscarJugadorSiFalta();
        }

        // Activar automáticamente en WebGL táctil en cuanto se reciba el primer toque
        if (!controlesActivos && Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
        {
            EstablecerControlesActivos(true, guardarPreferencia: false);
        }

        // Enviar la dirección 2D (X e Y para escaleras) y salto sostenido a MovimientoJugador
        if (movimientoJugador != null)
        {
            Vector2 dir = ObtenerDireccionActual();
            movimientoJugador.EstablecerEntradaTactil2D(dir);
            movimientoJugador.EstablecerManteniendoSaltoTactil(EstaManteniendoSalto());
        }

        // Comportamiento dinámico/contextual del botón SÚPER (aparece al 100% con pulso dorado y se oculta al lanzarlo)
        ActualizarBotonSuperContextual();
    }

    private void ActualizarBotonSuperContextual()
    {
        JugadorGolpeEspecial especial = golpeEspecialJugador != null ? golpeEspecialJugador : JugadorGolpeEspecial.Instancia;
        bool mostrarSupers = controlesActivos &&
                             especial != null &&
                             especial.EstaListo() &&
                             !especial.EstaEjecutandoSuper;

        ActualizarVisibilidadYPulsoSuper(
            botonSuperEspumoso,
            mostrarSupers,
            escalaBaseBotonEspumoso,
            new Color(1.0f, 0.84f, 0.25f, 1f),
            new Color(1.0f, 0.98f, 0.72f, 1f),
            desfasePulso: 0f
        );

        ActualizarVisibilidadYPulsoSuper(
            botonSuperBotella,
            mostrarSupers,
            escalaBaseBotonBotella,
            new Color(0.92f, 0.20f, 0.38f, 1f),
            new Color(0.95f, 0.92f, 0.98f, 1f),
            desfasePulso: 0.9f
        );
    }

    private static void ActualizarVisibilidadYPulsoSuper(
        BotonTactilMantenido boton,
        bool mostrar,
        Vector3 escalaBase,
        Color colorBordeA,
        Color colorBordeB,
        float desfasePulso)
    {
        if (boton == null)
            return;

        if (boton.gameObject.activeSelf != mostrar)
        {
            if (!mostrar)
                boton.LiberarBoton();

            boton.gameObject.SetActive(mostrar);
        }

        if (mostrar && !boton.estaPresionado)
        {
            float t = Time.unscaledTime;
            float pulsoEscala = 1f + Mathf.Sin(t * 5.0f + desfasePulso) * 0.052f;
            boton.transform.localScale = escalaBase * pulsoEscala;

            if (boton.graficoBorde != null)
            {
                float onda = (Mathf.Sin(t * 5.8f + desfasePulso) + 1f) * 0.5f;
                float alpha = Mathf.Lerp(0.58f, 0.95f, onda);
                Color c = Color.Lerp(colorBordeA, colorBordeB, onda);
                c.a = alpha;
                boton.graficoBorde.color = c;
            }
        }
    }

    private void OcultarAmbosBotonesSuper()
    {
        if (botonSuperEspumoso != null)
        {
            botonSuperEspumoso.LiberarBoton();
            botonSuperEspumoso.gameObject.SetActive(false);
        }

        if (botonSuperBotella != null)
        {
            botonSuperBotella.LiberarBoton();
            botonSuperBotella.gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// Detecta si el juego corre en celular/tablet nativo o en un navegador móvil WebGL.
    /// </summary>
    public static bool DetectarDispositivoMovilOWebGLMovil()
    {
        if (Application.isMobilePlatform)
            return true;

        if (SystemInfo.deviceType == DeviceType.Handheld)
            return true;

        if (Touchscreen.current != null)
            return true;

#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.touchSupported && Application.platform == RuntimePlatform.WebGLPlayer)
            return true;
#endif

        if (Application.platform == RuntimePlatform.WebGLPlayer && Screen.width <= 1024)
            return true;

        return false;
    }

    public void AlternarControlesTactiles()
    {
        // Evita doble invocación en el mismo frame (ej. si hubiera un listener persistente y otro en runtime)
        if (Time.frameCount == ultimoFrameAlternar)
            return;

        ultimoFrameAlternar = Time.frameCount;
        EstablecerControlesActivos(!controlesActivos, guardarPreferencia: true);
    }

    public void EstablecerControlesActivos(bool activos, bool guardarPreferencia = true)
    {
        controlesActivos = activos;

        if (guardarPreferencia)
        {
            PlayerPrefs.SetInt(PrefKeyControlesTactiles, controlesActivos ? 1 : 0);
            PlayerPrefs.Save();
        }

        if (contenedorBotonesAccion != null)
        {
            contenedorBotonesAccion.SetActive(controlesActivos);
        }

        if (!controlesActivos)
        {
            if (joystickMovil != null) joystickMovil.ReiniciarJoystick();
            if (botonSaltar != null) botonSaltar.LiberarBoton();
            if (botonDispararCorcho != null) botonDispararCorcho.LiberarBoton();
            OcultarAmbosBotonesSuper();

            if (movimientoJugador != null)
            {
                movimientoJugador.EstablecerEntradaTactil2D(Vector2.zero);
                movimientoJugador.EstablecerManteniendoSaltoTactil(false);
            }
        }
        else
        {
            ActualizarBotonSuperContextual();
        }

        ActualizarTextoBotonAlternar();
    }

    private void ActualizarTextoBotonAlternar()
    {
        if (textoBotonAlternar != null)
        {
            textoBotonAlternar.text = controlesActivos
                ? "TÁCTIL: ON"
                : "TÁCTIL: OFF";
        }

        if (botonAlternarTactil != null)
        {
            Image img = botonAlternarTactil.GetComponent<Image>();
            if (img != null)
            {
                img.color = controlesActivos
                    ? new Color(0.29f, 0.055f, 0.141f, 0.44f)
                    : new Color(0.29f, 0.055f, 0.141f, 0.22f);
            }
        }
    }

    public Vector2 ObtenerDireccionActual()
    {
        if (!controlesActivos)
            return Vector2.zero;

        if (joystickMovil != null)
            return joystickMovil.DireccionTactil;

        float h = 0f;
        if (botonIzquierda != null && botonIzquierda.estaPresionado) h -= 1f;
        if (botonDerecha != null && botonDerecha.estaPresionado) h += 1f;
        return new Vector2(Mathf.Clamp(h, -1f, 1f), 0f);
    }

    public bool EstaManteniendoSalto()
    {
        return controlesActivos && botonSaltar != null && botonSaltar.estaPresionado;
    }

    public bool EstaManteniendoDisparo()
    {
        return controlesActivos && botonDispararCorcho != null && botonDispararCorcho.estaPresionado;
    }

    public static bool ConsumirSaltoTactilPulsado()
    {
        if (Instancia == null || !Instancia.controlesActivos)
            return false;

        bool pulsado = Instancia.saltoSolicitadoBuffer ||
                       (Instancia.botonSaltar != null && Instancia.botonSaltar.PulsadoEsteFrame);
        Instancia.saltoSolicitadoBuffer = false;
        return pulsado;
    }

    public static bool ConsumirDisparoTactilPulsado()
    {
        if (Instancia == null || !Instancia.controlesActivos)
            return false;

        bool pulsado = Instancia.disparoSolicitadoBuffer ||
                       (Instancia.botonDispararCorcho != null && Instancia.botonDispararCorcho.PulsadoEsteFrame);
        Instancia.disparoSolicitadoBuffer = false;
        return pulsado;
    }

    private void SuscribirEventosBotones()
    {
        DesuscribirEventosBotones();

        if (botonAlternarTactil != null)
        {
            // Solo añadir el listener en tiempo de ejecución si no hay ya uno persistente conectado en el Inspector/Prefab
            bool yaTienePersistente = false;
            int count = botonAlternarTactil.onClick.GetPersistentEventCount();
            for (int i = 0; i < count; i++)
            {
                if (botonAlternarTactil.onClick.GetPersistentMethodName(i) == nameof(AlternarControlesTactiles))
                {
                    yaTienePersistente = true;
                    break;
                }
            }

            botonAlternarTactil.onClick.RemoveListener(AlternarControlesTactiles);
            if (!yaTienePersistente)
            {
                botonAlternarTactil.onClick.AddListener(AlternarControlesTactiles);
            }
        }

        if (botonSaltar != null)
        {
            botonSaltar.AlPresionar += AlPresionarBotonSaltar;
        }

        if (botonDispararCorcho != null)
        {
            botonDispararCorcho.AlPresionar += AlPresionarBotonDisparar;
        }

        if (botonSuperEspumoso != null)
        {
            botonSuperEspumoso.AlPresionar += AlPresionarBotonSuperEspumoso;
        }

        if (botonSuperBotella != null)
        {
            botonSuperBotella.AlPresionar += AlPresionarBotonSuperBotella;
        }
    }

    private void DesuscribirEventosBotones()
    {
        if (botonSaltar != null)
            botonSaltar.AlPresionar -= AlPresionarBotonSaltar;

        if (botonDispararCorcho != null)
            botonDispararCorcho.AlPresionar -= AlPresionarBotonDisparar;

        if (botonSuperEspumoso != null)
            botonSuperEspumoso.AlPresionar -= AlPresionarBotonSuperEspumoso;

        if (botonSuperBotella != null)
            botonSuperBotella.AlPresionar -= AlPresionarBotonSuperBotella;
    }

    private void AlPresionarBotonSaltar()
    {
        if (!controlesActivos)
            return;

        saltoSolicitadoBuffer = true;
        if (movimientoJugador == null)
            BuscarJugadorSiFalta();

        if (movimientoJugador != null)
        {
            movimientoJugador.SolicitarSaltoTactil();
        }
    }

    private void AlPresionarBotonDisparar()
    {
        if (!controlesActivos)
            return;

        disparoSolicitadoBuffer = true;
        if (ataqueJugador == null)
            BuscarJugadorSiFalta();

        if (ataqueJugador != null)
        {
            ataqueJugador.DispararDesdeBotonTactil();
        }
    }

    private void AlPresionarBotonSuperEspumoso()
    {
        if (!controlesActivos)
            return;

        JugadorGolpeEspecial especial = golpeEspecialJugador != null ? golpeEspecialJugador : JugadorGolpeEspecial.Instancia;
        if (especial == null)
        {
            BuscarJugadorSiFalta();
            especial = golpeEspecialJugador;
        }

        if (especial != null && especial.EjecutarSuperEspumosoDesdeBotonTactil())
        {
            // Ocultar ambos botones simultáneamente al consumir la carga
            OcultarAmbosBotonesSuper();
        }
    }

    private void AlPresionarBotonSuperBotella()
    {
        if (!controlesActivos)
            return;

        JugadorGolpeEspecial especial = golpeEspecialJugador != null ? golpeEspecialJugador : JugadorGolpeEspecial.Instancia;
        if (especial == null)
        {
            BuscarJugadorSiFalta();
            especial = golpeEspecialJugador;
        }

        if (especial != null && especial.EjecutarSuperBotellaDesdeBotonTactil())
        {
            // Ocultar ambos botones simultáneamente al consumir la carga
            OcultarAmbosBotonesSuper();
        }
    }

    /// <summary>
    /// Verifica el área circular del joystick, de los cuatro botones derechos (CORCHO, SALTAR, ESPUMOSO, BOTELLA)
    /// y de la píldora superior "TÁCTIL: ON/OFF" para evitar disparos normales accidentales al tocarlos.
    /// </summary>
    private bool VerificarPunteroSobreUIControles()
    {
        Vector2 screenPos = Vector2.zero;
        bool hayPosicion = false;

        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed)
        {
            screenPos = Touchscreen.current.primaryTouch.position.ReadValue();
            hayPosicion = true;
        }
        else if (Mouse.current != null)
        {
            screenPos = Mouse.current.position.ReadValue();
            hayPosicion = true;
        }

        if (!hayPosicion)
            return false;

        if (botonAlternarTactil != null && botonAlternarTactil.gameObject.activeInHierarchy)
        {
            RectTransform rt = botonAlternarTactil.GetComponent<RectTransform>();
            if (rt != null && RectTransformUtility.RectangleContainsScreenPoint(rt, screenPos, null))
                return true;
        }

        if (!controlesActivos)
            return false;

        if (joystickMovil != null && (joystickMovil.EstaActivo || joystickMovil.ContienePuntoEnCirculo(screenPos)))
            return true;

        if (botonSaltar != null && botonSaltar.ContienePuntoEnCirculo(screenPos))
            return true;

        if (botonDispararCorcho != null && botonDispararCorcho.ContienePuntoEnCirculo(screenPos))
            return true;

        if (botonSuperEspumoso != null && botonSuperEspumoso.gameObject.activeInHierarchy && botonSuperEspumoso.ContienePuntoEnCirculo(screenPos))
            return true;

        if (botonSuperBotella != null && botonSuperBotella.gameObject.activeInHierarchy && botonSuperBotella.ContienePuntoEnCirculo(screenPos))
            return true;

        return false;
    }

    private void BuscarJugadorSiFalta()
    {
        if (movimientoJugador == null)
        {
            movimientoJugador = FindAnyObjectByType<MovimientoJugador>();
        }

        if (ataqueJugador == null)
        {
            if (movimientoJugador != null)
                ataqueJugador = movimientoJugador.GetComponent<PlayerAttack>();
            if (ataqueJugador == null)
                ataqueJugador = FindAnyObjectByType<PlayerAttack>();
        }

        if (golpeEspecialJugador == null)
        {
            if (movimientoJugador != null)
                golpeEspecialJugador = movimientoJugador.GetComponent<JugadorGolpeEspecial>();
            if (golpeEspecialJugador == null)
                golpeEspecialJugador = JugadorGolpeEspecial.Instancia ?? FindAnyObjectByType<JugadorGolpeEspecial>();
        }
    }

    private void AsegurarEventSystem()
    {
        if (FindAnyObjectByType<EventSystem>() == null)
        {
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();
        }
    }

    // ========================================================================
    // GENERACIÓN DE SPRITES PROCEDURALES ANTI-ALIASED (CÍRCULO Y PÍLDORA)
    // ========================================================================
    public void AsegurarSpritesProcedurales()
    {
        if (spriteCirculoTactil == null)
            spriteCirculoTactil = ObtenerOCrearSpriteCirculoRelleno();

        if (spriteAroCircularTactil == null)
            spriteAroCircularTactil = ObtenerOCrearSpriteCirculoAro();

        if (spritePildoraRedondeada == null)
            spritePildoraRedondeada = ObtenerOCrearSpritePildoraRelleno();

        if (spriteBordePildora == null)
            spriteBordePildora = ObtenerOCrearSpritePildoraBorde();
    }

    public static Texture2D CrearTexturaCirculoRelleno(int size = 256)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };

        float centro = (size - 1) * 0.5f;
        float radio = size * 0.47f;
        float aa = 2.0f;

        Color32[] pixeles = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            float dy = y - centro;
            int row = y * size;
            for (int x = 0; x < size; x++)
            {
                float dx = x - centro;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = Mathf.Clamp01((radio - dist) / aa);
                byte a = (byte)Mathf.RoundToInt(alpha * 255f);
                pixeles[row + x] = new Color32(255, 255, 255, a);
            }
        }

        tex.SetPixels32(pixeles);
        tex.Apply(false);
        return tex;
    }

    public static Texture2D CrearTexturaCirculoAro(int size = 256, float grosorRelativo = 0.032f)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };

        float centro = (size - 1) * 0.5f;
        float radioExt = size * 0.475f;
        float grosor = Mathf.Max(3.5f, size * grosorRelativo);
        float radioInt = radioExt - grosor;
        float aa = 1.8f;

        Color32[] pixeles = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            float dy = y - centro;
            int row = y * size;
            for (int x = 0; x < size; x++)
            {
                float dx = x - centro;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);

                float bordeExterno = Mathf.Clamp01((radioExt - dist) / aa);
                float bordeInterno = Mathf.Clamp01((dist - radioInt) / aa);
                float alpha = bordeExterno * bordeInterno;

                byte a = (byte)Mathf.RoundToInt(alpha * 255f);
                pixeles[row + x] = new Color32(255, 255, 255, a);
            }
        }

        tex.SetPixels32(pixeles);
        tex.Apply(false);
        return tex;
    }

    public static Texture2D CrearTexturaPildora(int width = 256, int height = 72, bool soloBorde = false)
    {
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };

        float halfH = height * 0.5f;
        float radioExt = halfH - 2.5f;
        float grosor = 3.5f;
        float radioInt = radioExt - grosor;
        float leftCenterX = halfH;
        float rightCenterX = width - halfH;
        float centerY = (height - 1) * 0.5f;
        float aa = 1.6f;

        Color32[] pixeles = new Color32[width * height];
        for (int y = 0; y < height; y++)
        {
            float dy = y - centerY;
            int row = y * width;
            for (int x = 0; x < width; x++)
            {
                float clampedX = Mathf.Clamp(x, leftCenterX, rightCenterX);
                float dx = x - clampedX;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);

                float alpha;
                if (soloBorde)
                {
                    float ext = Mathf.Clamp01((radioExt - dist) / aa);
                    float intr = Mathf.Clamp01((dist - radioInt) / aa);
                    alpha = ext * intr;
                }
                else
                {
                    alpha = Mathf.Clamp01((radioExt - dist) / aa);
                }

                byte a = (byte)Mathf.RoundToInt(alpha * 255f);
                pixeles[row + x] = new Color32(255, 255, 255, a);
            }
        }

        tex.SetPixels32(pixeles);
        tex.Apply(false);
        return tex;
    }

    private static Sprite ObtenerOCrearSpriteCirculoRelleno()
    {
        if (cachedCirculoRelleno == null)
        {
            Texture2D tex = CrearTexturaCirculoRelleno(256);
            cachedCirculoRelleno = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        }
        return cachedCirculoRelleno;
    }

    private static Sprite ObtenerOCrearSpriteCirculoAro()
    {
        if (cachedCirculoAro == null)
        {
            Texture2D tex = CrearTexturaCirculoAro(256, 0.032f);
            cachedCirculoAro = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        }
        return cachedCirculoAro;
    }

    private static Sprite ObtenerOCrearSpritePildoraRelleno()
    {
        if (cachedPildoraRelleno == null)
        {
            Texture2D tex = CrearTexturaPildora(256, 72, soloBorde: false);
            cachedPildoraRelleno = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(36f, 0f, 36f, 0f));
        }
        return cachedPildoraRelleno;
    }

    private static Sprite ObtenerOCrearSpritePildoraBorde()
    {
        if (cachedPildoraBorde == null)
        {
            Texture2D tex = CrearTexturaPildora(256, 72, soloBorde: true);
            cachedPildoraBorde = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(36f, 0f, 36f, 0f));
        }
        return cachedPildoraBorde;
    }

    // ========================================================================
    // CONSTRUCCIÓN DE LA JERARQUÍA UI (SIEMPRE CON typeof(RectTransform))
    // ========================================================================
    public void ConstruirOAutovincularJerarquiaUI()
    {
        AsegurarSpritesProcedurales();

        Canvas canvas = ObtenerOAgregar<Canvas>(gameObject);
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 45; // Sin tapar el HUD superior ni Game Over / Nivel Completado

        CanvasScaler scaler = ObtenerOAgregar<CanvasScaler>(gameObject);
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        ObtenerOAgregar<GraphicRaycaster>(gameObject);

        TMP_FontAsset font = TMP_Settings.defaultFontAsset;

        // Colores base 16-bit color vino translúcido + bordes finos luminosos
        Color colorVinoTranslucido = new Color(0.29f, 0.055f, 0.141f, 0.22f);  // #4A0E24 alpha 0.22
        Color colorBordePlateado = new Color(0.88f, 0.92f, 0.98f, 0.55f);       // Plateado fino alpha 0.55
        Color colorBordeDoradoSuper = new Color(1.0f, 0.85f, 0.28f, 0.72f);     // Dorado espumoso para SÚPER
        Color colorTextoSemitransparente = new Color(1f, 1f, 1f, 0.86f);

        // 1. Botón discreto tipo PÍLDORA ("TÁCTIL: ON / OFF") en la esquina superior derecha
        GameObject toggleObj = BuscarOCrearHijoUI(transform, "BotonAlternarControlesTactiles", out RectTransform toggleRect);
        toggleObj.transform.SetAsLastSibling();
        toggleRect.anchorMin = new Vector2(1f, 1f);
        toggleRect.anchorMax = new Vector2(1f, 1f);
        toggleRect.pivot = new Vector2(1f, 1f);
        toggleRect.anchoredPosition = new Vector2(-24f, -20f);
        toggleRect.sizeDelta = new Vector2(184f, 48f);

        // Limpiar Outline rectangular antiguo si existiera
        Outline oldToggleOutline = toggleObj.GetComponent<Outline>();
        if (oldToggleOutline != null)
        {
            if (Application.isPlaying) Destroy(oldToggleOutline);
            else DestroyImmediate(oldToggleOutline);
        }

        Image toggleImg = ObtenerOAgregar<Image>(toggleObj);
        toggleImg.sprite = spritePildoraRedondeada;
        toggleImg.type = Image.Type.Sliced;
        toggleImg.color = colorVinoTranslucido;
        toggleImg.raycastTarget = true;

        GameObject toggleBordeObj = BuscarOCrearHijoUI(toggleObj.transform, "BordePildora", out RectTransform toggleBordeRect);
        toggleBordeRect.anchorMin = Vector2.zero;
        toggleBordeRect.anchorMax = Vector2.one;
        toggleBordeRect.offsetMin = Vector2.zero;
        toggleBordeRect.offsetMax = Vector2.zero;
        Image toggleBordeImg = ObtenerOAgregar<Image>(toggleBordeObj);
        toggleBordeImg.sprite = spriteBordePildora;
        toggleBordeImg.type = Image.Type.Sliced;
        toggleBordeImg.color = colorBordePlateado;
        toggleBordeImg.raycastTarget = false;

        botonAlternarTactil = ObtenerOAgregar<Button>(toggleObj);
        botonAlternarTactil.targetGraphic = toggleImg;

        GameObject toggleTxtObj = BuscarOCrearHijoUI(toggleObj.transform, "Texto", out RectTransform toggleTxtRect);
        toggleTxtRect.anchorMin = Vector2.zero;
        toggleTxtRect.anchorMax = Vector2.one;
        toggleTxtRect.offsetMin = Vector2.zero;
        toggleTxtRect.offsetMax = Vector2.zero;

        textoBotonAlternar = ObtenerOAgregar<TextMeshProUGUI>(toggleTxtObj);
        if (font != null) textoBotonAlternar.font = font;
        textoBotonAlternar.text = "TÁCTIL: OFF";
        textoBotonAlternar.fontSize = 18f;
        textoBotonAlternar.fontStyle = FontStyles.Bold;
        textoBotonAlternar.color = colorTextoSemitransparente;
        textoBotonAlternar.alignment = TextAlignmentOptions.Center;
        textoBotonAlternar.raycastTarget = false;

        Outline toggleTxtOut = ObtenerOAgregar<Outline>(toggleTxtObj);
        toggleTxtOut.effectColor = new Color(0f, 0f, 0f, 0.85f);
        toggleTxtOut.effectDistance = new Vector2(1.2f, -1.2f);

        // 2. Contenedor principal de los controles de acción (antes del botón de alternar para que la píldora siempre quede encima)
        contenedorBotonesAccion = BuscarOCrearHijoUI(transform, "ContenedorBotonesAccion", out RectTransform contRect);
        contenedorBotonesAccion.transform.SetAsFirstSibling();
        contRect.anchorMin = Vector2.zero;
        contRect.anchorMax = Vector2.one;
        contRect.offsetMin = Vector2.zero;
        contRect.offsetMax = Vector2.zero;

        Transform contTrans = contenedorBotonesAccion.transform;

        // Eliminar los antiguos botones rectangulares BotonIzquierda / BotonDerecha si existían en escenas previas
        EliminarHijoSeguro(contTrans, "BotonIzquierda");
        EliminarHijoSeguro(contTrans, "BotonDerecha");
        botonIzquierda = null;
        botonDerecha = null;

        // 3. Esquina inferior izquierda: Joystick Virtual Circular (~220x220 px con perilla central ~95x95 px)
        joystickMovil = CrearOConfigurarJoystickCircular(
            contTrans,
            colorVinoTranslucido,
            colorBordePlateado
        );

        // Eliminar el botón único anterior si existía en escenas previas
        EliminarHijoSeguro(contTrans, "BotonSuperAtaque");
        botonSuperAtaque = null;

        // 4. Esquina inferior derecha: Botones Circulares de Acción (arco ergonómico para el pulgar derecho)
        //    • CORCHO: abajo a la izquierda del pulgar derecho (~135x135 px)
        botonDispararCorcho = CrearOConfigurarBotonCircular(
            contTrans,
            "BotonDispararCorcho",
            "CORCHO",
            22f,
            new Vector2(-218f, 48f),
            new Vector2(135f, 135f),
            colorVinoTranslucido,
            colorBordePlateado,
            colorTextoSemitransparente,
            font
        );

        //    • SALTAR: arriba a la derecha del pulgar derecho (~135x135 px)
        botonSaltar = CrearOConfigurarBotonCircular(
            contTrans,
            "BotonSaltar",
            "SALTAR",
            22f,
            new Vector2(-48f, 118f),
            new Vector2(135f, 135f),
            colorVinoTranslucido,
            colorBordePlateado,
            colorTextoSemitransparente,
            font
        );

        // Dos botones circulares contextuales (~125x125 px, #4A0E24 alpha 0.24 en reposo -> 0.50 al pulsar)
        Color colorFondoSuper = new Color(0.29f, 0.055f, 0.141f, 0.24f);      // #4A0E24 alpha 0.24
        Color colorBordeEspumoso = new Color(1.0f, 0.88f, 0.36f, 0.78f);       // Dorado / espumoso claro
        Color colorBordeBotella = new Color(0.94f, 0.28f, 0.46f, 0.78f);       // Rubí / plateado luminoso

        //    • Botón 1 — ESPUMOSO: arriba de CORCHO (ejecuta el Súper Espumoso / Rayo de Vino Espumoso)
        botonSuperEspumoso = CrearOConfigurarBotonCircular(
            contTrans,
            "BotonSuperEspumoso",
            "ESPUMOSO",
            19f,
            new Vector2(-236f, 212f),
            new Vector2(125f, 125f),
            colorFondoSuper,
            colorBordeEspumoso,
            new Color(1.0f, 0.97f, 0.78f, 0.94f),
            font
        );
        if (botonSuperEspumoso != null)
        {
            botonSuperEspumoso.alphaNormal = 0.24f;
            botonSuperEspumoso.alphaPresionado = 0.50f;
            botonSuperEspumoso.alphaBordeNormal = 0.78f;
            botonSuperEspumoso.alphaBordePresionado = 1.0f;
            botonSuperEspumoso.gameObject.SetActive(false);
        }

        //    • Botón 2 — BOTELLA: en arco arriba/izquierda de SALTAR sin encimarse con ESPUMOSO, CORCHO ni SALTAR
        botonSuperBotella = CrearOConfigurarBotonCircular(
            contTrans,
            "BotonSuperBotella",
            "BOTELLA",
            20f,
            new Vector2(-78f, 276f),
            new Vector2(125f, 125f),
            colorFondoSuper,
            colorBordeBotella,
            new Color(1.0f, 0.90f, 0.94f, 0.94f),
            font
        );
        if (botonSuperBotella != null)
        {
            botonSuperBotella.alphaNormal = 0.24f;
            botonSuperBotella.alphaPresionado = 0.50f;
            botonSuperBotella.alphaBordeNormal = 0.78f;
            botonSuperBotella.alphaBordePresionado = 1.0f;
            botonSuperBotella.gameObject.SetActive(false);
        }
    }

    private JoystickTactil CrearOConfigurarJoystickCircular(
        Transform parent,
        Color colorRellenoVino,
        Color colorBordePlateado)
    {
        GameObject joyObj = BuscarOCrearHijoUI(parent, "JoystickVirtualCircular", out RectTransform aroRect);
        aroRect.anchorMin = new Vector2(0f, 0f);
        aroRect.anchorMax = new Vector2(0f, 0f);
        aroRect.pivot = new Vector2(0.5f, 0.5f);
        aroRect.anchoredPosition = new Vector2(174f, 162f);
        aroRect.sizeDelta = new Vector2(220f, 220f);

        Image aroImg = ObtenerOAgregar<Image>(joyObj);
        aroImg.sprite = spriteCirculoTactil;
        aroImg.type = Image.Type.Simple;
        aroImg.preserveAspect = true;
        aroImg.color = colorRellenoVino; // #4A0E24 alpha 0.22
        aroImg.raycastTarget = true;

        // Aro exterior fino luminoso/plateado (alpha 0.55)
        GameObject bordeAroObj = BuscarOCrearHijoUI(joyObj.transform, "BordeAroExterior", out RectTransform bordeAroRect);
        bordeAroRect.anchorMin = Vector2.zero;
        bordeAroRect.anchorMax = Vector2.one;
        bordeAroRect.offsetMin = Vector2.zero;
        bordeAroRect.offsetMax = Vector2.zero;
        Image bordeAroImg = ObtenerOAgregar<Image>(bordeAroObj);
        bordeAroImg.sprite = spriteAroCircularTactil;
        bordeAroImg.preserveAspect = true;
        bordeAroImg.color = colorBordePlateado;
        bordeAroImg.raycastTarget = false;

        // Guías direccionales muy tenues (▲ ▼ ◄ ►) dentro del aro para indicar movimiento 2D y escaleras
        CrearGuiaDireccional(joyObj.transform, "GuiaArriba", "▲", new Vector2(0f, 80f));
        CrearGuiaDireccional(joyObj.transform, "GuiaAbajo", "▼", new Vector2(0f, -80f));
        CrearGuiaDireccional(joyObj.transform, "GuiaIzquierda", "◄", new Vector2(-80f, 0f));
        CrearGuiaDireccional(joyObj.transform, "GuiaDerecha", "►", new Vector2(80f, 0f));

        // Perilla central arrastrable (~95x95 px)
        GameObject perillaObj = BuscarOCrearHijoUI(joyObj.transform, "PerillaCentral", out RectTransform perillaRect);
        perillaRect.anchorMin = new Vector2(0.5f, 0.5f);
        perillaRect.anchorMax = new Vector2(0.5f, 0.5f);
        perillaRect.pivot = new Vector2(0.5f, 0.5f);
        perillaRect.anchoredPosition = Vector2.zero;
        perillaRect.sizeDelta = new Vector2(95f, 95f);

        Image perillaImg = ObtenerOAgregar<Image>(perillaObj);
        perillaImg.sprite = spriteCirculoTactil;
        perillaImg.preserveAspect = true;
        perillaImg.color = new Color(0.42f, 0.09f, 0.21f, 0.34f);
        perillaImg.raycastTarget = false;

        GameObject bordePerillaObj = BuscarOCrearHijoUI(perillaObj.transform, "BordePerilla", out RectTransform bordePerillaRect);
        bordePerillaRect.anchorMin = Vector2.zero;
        bordePerillaRect.anchorMax = Vector2.one;
        bordePerillaRect.offsetMin = Vector2.zero;
        bordePerillaRect.offsetMax = Vector2.zero;
        Image bordePerillaImg = ObtenerOAgregar<Image>(bordePerillaObj);
        bordePerillaImg.sprite = spriteAroCircularTactil;
        bordePerillaImg.preserveAspect = true;
        bordePerillaImg.color = new Color(0.92f, 0.95f, 1.0f, 0.65f);
        bordePerillaImg.raycastTarget = false;

        JoystickTactil joy = ObtenerOAgregar<JoystickTactil>(joyObj);
        joy.aroExterior = aroRect;
        joy.perillaCentral = perillaRect;
        joy.imagenAroExterior = aroImg;
        joy.imagenPerillaCentral = perillaImg;
        joy.radioMaximoArrastre = 66f;
        joy.zonaMuerta = 0.2f;
        joy.velocidadRetornoCentro = 18f;
        joy.alphaAroReposo = 0.22f;
        joy.alphaAroActivo = 0.48f;
        joy.alphaPerillaReposo = 0.34f;
        joy.alphaPerillaActiva = 0.62f;

        return joy;
    }

    private static void CrearGuiaDireccional(Transform parent, string nombre, string simbolo, Vector2 pos)
    {
        GameObject obj = BuscarOCrearHijoUI(parent, nombre, out RectTransform rt);
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(28f, 28f);

        TextMeshProUGUI tmp = ObtenerOAgregar<TextMeshProUGUI>(obj);
        if (TMP_Settings.defaultFontAsset != null) tmp.font = TMP_Settings.defaultFontAsset;
        tmp.text = simbolo;
        tmp.fontSize = 16f;
        tmp.color = new Color(1f, 1f, 1f, 0.32f);
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;
    }

    private BotonTactilMantenido CrearOConfigurarBotonCircular(
        Transform parent,
        string nombre,
        string textoEtiqueta,
        float tamanoFuente,
        Vector2 anchoredPos,
        Vector2 sizeDelta,
        Color colorRelleno,
        Color colorBorde,
        Color colorTexto,
        TMP_FontAsset font)
    {
        GameObject btnObj = BuscarOCrearHijoUI(parent, nombre, out RectTransform rt);
        rt.anchorMin = new Vector2(1f, 0f);
        rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(1f, 0f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = sizeDelta;

        // Quitar Outline/Shadow cuadrados heredados de la versión rectangular anterior
        Outline oldOut = btnObj.GetComponent<Outline>();
        if (oldOut != null)
        {
            if (Application.isPlaying) Destroy(oldOut);
            else DestroyImmediate(oldOut);
        }
        Shadow oldSh = btnObj.GetComponent<Shadow>();
        if (oldSh != null)
        {
            if (Application.isPlaying) Destroy(oldSh);
            else DestroyImmediate(oldSh);
        }

        // Fondo circular translúcido (#4A0E24, alpha = 0.22f)
        Image img = ObtenerOAgregar<Image>(btnObj);
        img.sprite = spriteCirculoTactil;
        img.type = Image.Type.Simple;
        img.preserveAspect = true;
        img.color = colorRelleno;
        img.raycastTarget = true;

        // Aro fino luminoso/plateado (alpha = 0.55f) o dorado para SÚPER
        GameObject bordeObj = BuscarOCrearHijoUI(btnObj.transform, "BordeCircular", out RectTransform bordeRect);
        bordeRect.anchorMin = Vector2.zero;
        bordeRect.anchorMax = Vector2.one;
        bordeRect.offsetMin = Vector2.zero;
        bordeRect.offsetMax = Vector2.zero;

        Image bordeImg = ObtenerOAgregar<Image>(bordeObj);
        bordeImg.sprite = spriteAroCircularTactil;
        bordeImg.type = Image.Type.Simple;
        bordeImg.preserveAspect = true;
        bordeImg.color = colorBorde;
        bordeImg.raycastTarget = false;

        BotonTactilMantenido mantenido = ObtenerOAgregar<BotonTactilMantenido>(btnObj);
        mantenido.graficoBoton = img;
        mantenido.graficoBorde = bordeImg;
        mantenido.alphaNormal = colorRelleno.a;
        mantenido.alphaPresionado = 0.48f;
        mantenido.alphaBordeNormal = colorBorde.a;
        mantenido.alphaBordePresionado = 0.94f;
        mantenido.escalaPresionado = 0.92f;

        GameObject txtObj = BuscarOCrearHijoUI(btnObj.transform, "Texto", out RectTransform txtRect);
        txtRect.anchorMin = Vector2.zero;
        txtRect.anchorMax = Vector2.one;
        txtRect.offsetMin = new Vector2(10f, 10f);
        txtRect.offsetMax = new Vector2(-10f, -10f);

        TextMeshProUGUI tmp = ObtenerOAgregar<TextMeshProUGUI>(txtObj);
        if (font != null) tmp.font = font;
        tmp.text = textoEtiqueta;
        tmp.fontSize = tamanoFuente;
        tmp.enableAutoSizing = true;
        tmp.fontSizeMin = 14f;
        tmp.fontSizeMax = tamanoFuente;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = colorTexto;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;

        Outline txtOut = ObtenerOAgregar<Outline>(txtObj);
        txtOut.effectColor = new Color(0f, 0f, 0f, 0.88f);
        txtOut.effectDistance = new Vector2(1.4f, -1.4f);

        return mantenido;
    }

    private static void EliminarHijoSeguro(Transform parent, string childName)
    {
        if (parent == null)
            return;

        Transform t = parent.Find(childName);
        if (t == null || t.gameObject == null)
            return;

        GameObject go = t.gameObject;
        if (Application.isPlaying)
            Destroy(go);
        else
            DestroyImmediate(go);
    }

    /// <summary>
    /// Busca un hijo por nombre o lo crea directamente CON typeof(RectTransform) desde su nacimiento.
    /// </summary>
    private static GameObject BuscarOCrearHijoUI(Transform parent, string childName, out RectTransform rectTransform)
    {
        if (parent != null)
        {
            Transform existing = parent.Find(childName);
            if (existing != null && existing.gameObject != null)
            {
                GameObject existingGo = existing.gameObject;
                rectTransform = existingGo.GetComponent<RectTransform>();
                if (rectTransform == null)
                {
                    rectTransform = existingGo.AddComponent<RectTransform>();
                }
                return existingGo;
            }
        }

        GameObject go = new GameObject(childName, typeof(RectTransform));
        rectTransform = go.GetComponent<RectTransform>();
        if (parent != null)
        {
            rectTransform.SetParent(parent, false);
        }
        return go;
    }

    private static T ObtenerOAgregar<T>(GameObject obj) where T : Component
    {
        if (obj == null)
            return null;

        T c = obj.GetComponent<T>();
        if (c == null)
            c = obj.AddComponent<T>();
        return c;
    }
}
