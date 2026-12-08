using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Controlador principal de la pantalla de título "StartScreen.unity" para Grapefall.
/// - Muestra "pantalla_inicio_final.jpg" en "FondoPantalla" (Stretch-Stretch 0,0,0,0 con Preserve Aspect = true).
/// - Incluye un botón discreto retro 16-bit "⚙ AJUSTES" arriba a la derecha y un panel modal "PanelAjustes"
///   con estética RPG 16-bit color vino (#4A0E24 / marco_dialogo_rpg), 2 barras Slider ("Música" y "Sonido de Personajes")
///   conectadas en tiempo real a GestorAudioJuego (PlayerPrefs persistente) y botones "Atrás" y "Cerrar" (más tecla Escape).
/// - Protege el inicio del juego ("PRESS START") para que NUNCA se dispare por accidente al hacer clic en "Ajustes"
///   ni mientras el PanelAjustes esté abierto.
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class ControladorPantallaInicio : MonoBehaviour
{
    [Header("1. Configuración Visual de Fondo")]
    [Tooltip("Objeto Image 'FondoPantalla' con anclas Stretch-Stretch (0,0,0,0) y Preserve Aspect = true")]
    public Image fondoPantalla;

    [Header("2. Animación y Efectos Visuales (Con Vida)")]
    [Tooltip("Componente AnimacionBotonStart encargado del pulso suave (0.3 a 1.0 cada 0.8s) y parpadeo rápido 5x")]
    public AnimacionBotonStart animacionBotonStart;

    [Tooltip("Botón interactivo sobre 'PRESS START'")]
    public Button botonPressStart;

    [Tooltip("RectTransform opcional del logotipo superior 'GRAPEFALL' para el balanceo vertical Sine Wave (5-8 px)")]
    public RectTransform logoGrapefallRect;

    [Tooltip("Amplitud en píxeles del movimiento flotante vertical (Sine Wave) del logotipo 'GRAPEFALL'")]
    [Range(0f, 14f)]
    public float amplitudFlotacionLogo = 6.5f;

    [Tooltip("Velocidad del movimiento flotante vertical (Sine Wave) del logotipo 'GRAPEFALL'")]
    [Range(0.5f, 4f)]
    public float velocidadFlotacionLogo = 1.65f;

    [Tooltip("Imagen sutil superpuesta sobre los charcos y destellos verdes de acidificación para oscilar su opacidad")]
    public Image destellosAcidosOverlay;

    [Tooltip("Activa las gotas de lluvia ácida 2D semitransparentes cayendo en diagonal sobre la pantalla")]
    public bool activarLluviaAcidaDiagonal = true;

    [Header("3. Sistema de Ajustes de Sonido (Estética RPG 16-Bit Color Vino)")]
    [Tooltip("Botón discreto '⚙ AJUSTES' en la esquina superior derecha")]
    public Button botonAjustes;

    [Tooltip("Objeto raíz del modal 'PanelAjustes' (incluye el fondo oscuro semitransparente y la ventana RPG color vino)")]
    public GameObject panelAjustes;

    [Tooltip("RectTransform de la ventana central de ajustes para verificar clics dentro del modal")]
    public RectTransform ventanaAjustesRect;

    [Tooltip("Slider de 0.0 a 1.0 para el volumen de la Música (valor inicial 0.8)")]
    public Slider sliderMusica;

    [Tooltip("Texto que muestra el porcentaje actual del Slider de Música (ej. '80%')")]
    public TextMeshProUGUI textoPorcentajeMusica;

    [Tooltip("Slider de 0.0 a 1.0 para el volumen de Sonido de Personajes / Efectos (valor inicial 0.8)")]
    public Slider sliderPersonajesSFX;

    [Tooltip("Texto que muestra el porcentaje actual del Slider de Sonido de Personajes (ej. '80%')")]
    public TextMeshProUGUI textoPorcentajePersonajesSFX;

    [Tooltip("Botón inferior izquierdo 'Atrás' dentro de PanelAjustes")]
    public Button botonAtrasAjustes;

    [Tooltip("Botón inferior derecho 'Cerrar' dentro de PanelAjustes")]
    public Button botonCerrarAjustes;

    [Header("4. Interactividad, Transición Iris Wipe y Escena Destino")]
    [Tooltip("Escena de cinemática inicial que se cargará tras el cierre de círculo negro")]
    public string escenaDestino = "Intro_Grapefall";

    [Tooltip("Componente de transición de círculo negro (Iris Wipe de ~1.4 segundos)")]
    public TransicionCirculoNegro transicionCirculoNegro;

    [Tooltip("Duración del cierre de círculo negro (Iris Wipe) en segundos (~1.4s)")]
    public float duracionIrisWipe = 1.4f;

    [Header("5. Banda Sonora Tenebrosa y Tranquila (16-Bit) y SFX")]
    [Tooltip("Generador de música procedural 16-bit misteriosa, tenebrosa y tranquila (~0.20 volumen)")]
    public MusicaInicioProcedural musicaInicio;

    [Tooltip("AudioSource para el efecto de sonido retro al presionar Start o botones UI")]
    public AudioSource sfxAudioSource;

    [Tooltip("Clip de sonido al presionar Start (si está vacío, sintetiza un acorde retro 16-bit de confirmación)")]
    public AudioClip sonidoStart;

    [Range(0f, 1f)]
    public float volumenSonidoStart = 0.85f;

    private bool inicioActivado = false;
    private bool inicializandoSliders = false;
    private float frameUltimoCierreAjustes = -1f;
    private Vector2 posicionBaseLogo;
    private bool tieneLogoBase = false;
    private AudioClip clipConfirmacionProcedural;

    // Sistema ligero de partículas 2D en Canvas para la lluvia ácida diagonal semitransparente
    private RectTransform contenedorLluviaRect;
    private RectTransform[] gotasLluvia;
    private Image[] imagenesGotas;
    private float[] velocidadesGotas;
    private float[] alphasBaseGotas;
    private static Sprite spriteTrazoLluvia;

    public bool EstaPanelAjustesAbierto => panelAjustes != null && panelAjustes.activeSelf;

    private void Awake()
    {
        Time.timeScale = 1f;
        GestorAudioJuego.AsegurarInstancia();
        AsegurarEventSystem();
        AutoVincularReferencias();
        ConstruirUIAjustesEnTiempoDeEjecucionSiFalta();

        Camera cam = Camera.main ?? FindAnyObjectByType<Camera>();
        if (cam != null)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
        }

        if (fondoPantalla != null)
        {
            fondoPantalla.preserveAspect = true;
            RectTransform rt = fondoPantalla.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        if (logoGrapefallRect != null)
        {
            posicionBaseLogo = logoGrapefallRect.anchoredPosition;
            tieneLogoBase = true;
        }

        if (botonPressStart != null)
        {
            botonPressStart.onClick.RemoveListener(AlHacerClicEnBotonPressStart);
            botonPressStart.onClick.AddListener(AlHacerClicEnBotonPressStart);
        }

        ConfigurarEventosDeAjustes();

        if (panelAjustes != null)
        {
            panelAjustes.SetActive(false);
        }

        if (activarLluviaAcidaDiagonal)
        {
            InicializarLluviaAcidaDiagonal2D();
        }
    }

    private void Start()
    {
        SincronizarSlidersDesdeGestorAudio();
    }

    private void Update()
    {
        float t = Time.unscaledTime;

        // 1. Balanceo vertical suave (Sine Wave de ~6.5 píxeles) en el logotipo superior "GRAPEFALL"
        if (logoGrapefallRect != null && tieneLogoBase)
        {
            float offsetY = Mathf.Sin(t * velocidadFlotacionLogo) * amplitudFlotacionLogo;
            logoGrapefallRect.anchoredPosition = posicionBaseLogo + new Vector2(0f, offsetY);
        }

        // 2. Oscilación muy sutil en la opacidad de los destellos verdes de la acidificación
        if (destellosAcidosOverlay != null)
        {
            float alphaAcido = 0.14f + Mathf.Sin(t * 2.3f) * 0.08f + Mathf.Sin(t * 5.1f) * 0.03f;
            destellosAcidosOverlay.color = new Color(0.35f, 1.0f, 0.25f, Mathf.Clamp01(alphaAcido));
        }

        // 3. Animar la lluvia ácida 2D semitransparente cayendo en diagonal
        if (activarLluviaAcidaDiagonal)
        {
            ActualizarLluviaAcidaDiagonal2D(Time.unscaledDeltaTime, t);
        }

        // 4. Si el Panel de Ajustes está abierto, permitir cerrarlo con Escape y bloquear cualquier disparo de PRESS START
        if (EstaPanelAjustesAbierto)
        {
            if (SePresionoEscapeEsteFrame())
            {
                CerrarPanelAjustes();
            }
            return;
        }

        // Evitar que en el mismo fotograma en que se cerró el panel de ajustes se dispare el inicio del juego
        if (Time.unscaledTime - frameUltimoCierreAjustes < 0.12f)
            return;

        // 5. Detectar pulsación para iniciar SOLO si el panel de Ajustes está cerrado y el clic no fue en el botón de Ajustes
        if (!inicioActivado && DetectarEntradaDeInicioSegura())
        {
            ActivarInicioJuego();
        }
    }

    private bool SePresionoEscapeEsteFrame()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            return true;

        if (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame)
            return true;

#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.Escape))
            return true;
#endif
        return false;
    }

    private bool DetectarEntradaDeInicioSegura()
    {
        if (EstaPanelAjustesAbierto)
            return false;

        // A) Teclas explícitas de inicio: Enter o Espacio
        if (Keyboard.current != null)
        {
            if (Keyboard.current.enterKey.wasPressedThisFrame ||
                Keyboard.current.numpadEnterKey.wasPressedThisFrame ||
                Keyboard.current.spaceKey.wasPressedThisFrame)
            {
                return true;
            }
        }

        // B) Mando (Start o botón A / South)
        if (Gamepad.current != null)
        {
            if (Gamepad.current.startButton.wasPressedThisFrame ||
                Gamepad.current.buttonSouth.wasPressedThisFrame)
            {
                return true;
            }
        }

        // C) Toque en pantalla (Android/móvil) o Clic izquierdo: verificar estrictamente que NO sea sobre BotonAjustes ni PanelAjustes
        bool toqueOClic = false;
        Vector2 posPuntero = Vector2.zero;

        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
        {
            toqueOClic = true;
            posPuntero = Touchscreen.current.primaryTouch.position.ReadValue();
        }
        else if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            toqueOClic = true;
            posPuntero = Mouse.current.position.ReadValue();
        }
#if ENABLE_LEGACY_INPUT_MANAGER
        else if (Input.touchCount > 0 && Input.GetTouch(0).phase == UnityEngine.TouchPhase.Began)
        {
            toqueOClic = true;
            posPuntero = Input.GetTouch(0).position;
        }
        else if (Input.GetMouseButtonDown(0))
        {
            toqueOClic = true;
            posPuntero = Input.mousePosition;
        }
#endif

        if (toqueOClic)
        {
            if (EsClicSobreBotonOPanelAjustes(posPuntero))
            {
                return false;
            }
            return true;
        }

#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.Return) ||
            Input.GetKeyDown(KeyCode.KeypadEnter) ||
            Input.GetKeyDown(KeyCode.Space))
        {
            return true;
        }
#endif

        return false;
    }

    /// <summary>
    /// Comprueba si el puntero está encima del botón "Ajustes" o del "PanelAjustes" para que jamás dispare PRESS START por error.
    /// </summary>
    private bool EsClicSobreBotonOPanelAjustes(Vector2 screenPos)
    {
        if (EstaPanelAjustesAbierto)
            return true;

        if (botonAjustes != null && botonAjustes.gameObject.activeInHierarchy)
        {
            RectTransform rtBtn = botonAjustes.GetComponent<RectTransform>();
            if (rtBtn != null && RectTransformUtility.RectangleContainsScreenPoint(rtBtn, screenPos, null))
            {
                return true;
            }
        }

        if (EventSystem.current != null)
        {
            GameObject seleccionado = EventSystem.current.currentSelectedGameObject;
            if (seleccionado != null)
            {
                if (botonAjustes != null && (seleccionado == botonAjustes.gameObject || seleccionado.transform.IsChildOf(botonAjustes.transform)))
                    return true;
                if (panelAjustes != null && (seleccionado == panelAjustes || seleccionado.transform.IsChildOf(panelAjustes.transform)))
                    return true;
            }
        }

        return false;
    }

    private void AlHacerClicEnBotonPressStart()
    {
        if (EstaPanelAjustesAbierto)
            return;

        ActivarInicioJuego();
    }

    // ========================================================================
    // LÓGICA DEL PANEL DE AJUSTES DE SONIDO (ESTÉTICA RPG 16-BIT COLOR VINO)
    // ========================================================================

    private void ConfigurarEventosDeAjustes()
    {
        if (botonAjustes != null)
        {
            botonAjustes.onClick.RemoveListener(AbrirPanelAjustes);
            botonAjustes.onClick.AddListener(AbrirPanelAjustes);
        }

        if (botonAtrasAjustes != null)
        {
            botonAtrasAjustes.onClick.RemoveListener(CerrarPanelAjustes);
            botonAtrasAjustes.onClick.AddListener(CerrarPanelAjustes);
        }

        if (botonCerrarAjustes != null)
        {
            botonCerrarAjustes.onClick.RemoveListener(CerrarPanelAjustes);
            botonCerrarAjustes.onClick.AddListener(CerrarPanelAjustes);
        }

        if (sliderMusica != null)
        {
            sliderMusica.minValue = 0f;
            sliderMusica.maxValue = 1f;
            sliderMusica.onValueChanged.RemoveListener(AlCambiarSliderMusica);
            sliderMusica.onValueChanged.AddListener(AlCambiarSliderMusica);
        }

        if (sliderPersonajesSFX != null)
        {
            sliderPersonajesSFX.minValue = 0f;
            sliderPersonajesSFX.maxValue = 1f;
            sliderPersonajesSFX.onValueChanged.RemoveListener(AlCambiarSliderPersonajesSFX);
            sliderPersonajesSFX.onValueChanged.AddListener(AlCambiarSliderPersonajesSFX);
        }
    }

    public void SincronizarSlidersDesdeGestorAudio()
    {
        inicializandoSliders = true;

        float volMus = GestorAudioJuego.VolumenMusica;
        float volSfx = GestorAudioJuego.VolumenSFX;

        if (sliderMusica != null)
            sliderMusica.SetValueWithoutNotify(volMus);
        if (sliderPersonajesSFX != null)
            sliderPersonajesSFX.SetValueWithoutNotify(volSfx);

        ActualizarTextosPorcentaje(volMus, volSfx);

        inicializandoSliders = false;
    }

    public void AbrirPanelAjustes()
    {
        if (inicioActivado)
            return;

        SincronizarSlidersDesdeGestorAudio();

        if (panelAjustes != null)
        {
            panelAjustes.transform.SetAsLastSibling();
            // Mantener el overlay del Iris Wipe siempre al final por si acaso
            if (transicionCirculoNegro != null)
                transicionCirculoNegro.transform.SetAsLastSibling();

            panelAjustes.SetActive(true);
        }

        if (botonPressStart != null)
        {
            botonPressStart.interactable = false;
        }

        GestorAudioJuego.Instancia.ReproducirSonidoPruebaPopCorcho();
    }

    public void CerrarPanelAjustes()
    {
        frameUltimoCierreAjustes = Time.unscaledTime;

        GestorAudioJuego.Instancia.GuardarCambiosEnDisco();

        if (panelAjustes != null)
        {
            panelAjustes.SetActive(false);
        }

        if (botonPressStart != null && !inicioActivado)
        {
            botonPressStart.interactable = true;
        }

        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }

        GestorAudioJuego.Instancia.ReproducirSonidoPruebaPopCorcho();
    }

    public void AlCambiarSliderMusica(float nuevoValor)
    {
        float v = Mathf.Clamp01(nuevoValor);
        ActualizarTextosPorcentaje(v, sliderPersonajesSFX != null ? sliderPersonajesSFX.value : GestorAudioJuego.VolumenSFX);

        if (inicializandoSliders)
            return;

        GestorAudioJuego.Instancia.EstablecerVolumenMusica(v, guardar: true);

        if (musicaInicio != null)
        {
            musicaInicio.AplicarMultiplicadorVolumenGlobal(v);
        }
    }

    public void AlCambiarSliderPersonajesSFX(float nuevoValor)
    {
        float v = Mathf.Clamp01(nuevoValor);
        ActualizarTextosPorcentaje(sliderMusica != null ? sliderMusica.value : GestorAudioJuego.VolumenMusica, v);

        if (inicializandoSliders)
            return;

        GestorAudioJuego.Instancia.EstablecerVolumenSFX(v, reproducirPrueba: true, guardar: true);
    }

    private void ActualizarTextosPorcentaje(float volMusica, float volSFX)
    {
        if (textoPorcentajeMusica != null)
        {
            textoPorcentajeMusica.text = $"{Mathf.RoundToInt(Mathf.Clamp01(volMusica) * 100f)}%";
        }

        if (textoPorcentajePersonajesSFX != null)
        {
            textoPorcentajePersonajesSFX.text = $"{Mathf.RoundToInt(Mathf.Clamp01(volSFX) * 100f)}%";
        }
    }

    // ========================================================================
    // SECUENCIA DE INICIO DEL JUEGO (PRESS START -> IRIS WIPE -> INTRO_GRAPEFALL)
    // ========================================================================

    public void ActivarInicioJuego()
    {
        if (inicioActivado || EstaPanelAjustesAbierto)
            return;

        // a) Desactivar la interactividad inmediatamente para evitar dobles pulsaciones
        inicioActivado = true;
        if (botonPressStart != null)
            botonPressStart.interactable = false;
        if (botonAjustes != null)
            botonAjustes.interactable = false;

        ReproducirSonidoConfirmacionStart();
        StartCoroutine(SecuenciaInicioRoutine());
    }

    private IEnumerator SecuenciaInicioRoutine()
    {
        if (musicaInicio == null)
        {
            musicaInicio = GetComponent<MusicaInicioProcedural>() ?? FindAnyObjectByType<MusicaInicioProcedural>();
        }

        if (transicionCirculoNegro == null)
        {
            transicionCirculoNegro = TransicionCirculoNegro.ObtenerOCrearEnCanvas(GetComponent<Canvas>());
        }

        float durIris = duracionIrisWipe > 0.2f ? duracionIrisWipe : 1.4f;
        float durParpadeoEstimada = 0.55f;

        if (musicaInicio != null)
        {
            musicaInicio.IniciarFadeOut(durParpadeoEstimada + durIris * 0.9f);
        }

        // b) Hacer que el texto pulsante "PRESS START" parpadee rápidamente 5 veces a alta velocidad
        if (animacionBotonStart != null)
        {
            yield return StartCoroutine(animacionBotonStart.EjecutarParpadeoRapidoRetroRoutine());
        }
        else
        {
            yield return new WaitForSecondsRealtime(0.45f);
        }

        // c) Ejecutar la transición de círculo negro (Iris Wipe) cerrándose desde los bordes hacia el centro (~1.4s)
        bool irisCompletado = false;
        if (transicionCirculoNegro != null)
        {
            transicionCirculoNegro.EjecutarCierreCircular(
                alTerminar: () => { irisCompletado = true; },
                alActualizarProgreso: null,
                duracionPersonalizada: durIris
            );

            while (!irisCompletado)
            {
                yield return null;
            }
        }
        else
        {
            yield return new WaitForSecondsRealtime(durIris);
        }

        if (musicaInicio != null && musicaInicio.audioSourceMusica != null)
        {
            musicaInicio.audioSourceMusica.volume = 0f;
            musicaInicio.audioSourceMusica.Stop();
        }

        // d) Cargar de forma fluida la escena de cinemática inicial: "Intro_Grapefall"
        CargarEscenaIntro();
    }

    private void CargarEscenaIntro()
    {
        TitleScreenOpener.OmitirOpenerEnReinicio = true;
        Time.timeScale = 1f;

        string destino = string.IsNullOrWhiteSpace(escenaDestino) ? "Intro_Grapefall" : escenaDestino.Trim();

        if (Application.CanStreamedLevelBeLoaded(destino))
        {
            SceneManager.LoadScene(destino);
            return;
        }

        if (Application.CanStreamedLevelBeLoaded("Intro_Grapefall"))
        {
            SceneManager.LoadScene("Intro_Grapefall");
            return;
        }

        int siguiente = SceneManager.GetActiveScene().buildIndex + 1;
        if (siguiente >= 0 && siguiente < SceneManager.sceneCountInBuildSettings)
        {
            SceneManager.LoadScene(siguiente);
        }
    }

    private void ReproducirSonidoConfirmacionStart()
    {
        if (sfxAudioSource == null)
        {
            sfxAudioSource = GetComponent<AudioSource>();
        }

        if (sfxAudioSource == null)
            return;

        AudioClip clip = sonidoStart != null ? sonidoStart : ObtenerOCrearSonidoConfirmacionRetro16Bit();
        if (clip != null)
        {
            sfxAudioSource.volume = GestorAudioJuego.VolumenSFX;
            sfxAudioSource.PlayOneShot(clip, volumenSonidoStart);
        }
    }

    private AudioClip ObtenerOCrearSonidoConfirmacionRetro16Bit()
    {
        if (clipConfirmacionProcedural != null)
            return clipConfirmacionProcedural;

        int sampleRate = 44100;
        float duracion = 0.42f;
        int totalSamples = Mathf.RoundToInt(sampleRate * duracion);
        float[] muestras = new float[totalSamples];

        float[] notas = new float[] { 523.25f, 783.99f, 1046.50f };

        for (int i = 0; i < totalSamples; i++)
        {
            float t = (float)i / sampleRate;
            int idxNota = t < 0.07f ? 0 : (t < 0.14f ? 1 : 2);
            float freq = notas[idxNota];

            float env = Mathf.Exp(-6.5f * t);
            float fase = (freq * t) % 1f;
            float triangular = 4f * Mathf.Abs(fase - 0.5f) - 1f;
            float seno = Mathf.Sin(2f * Mathf.PI * freq * t);

            muestras[i] = (seno * 0.6f + triangular * 0.4f) * env * 0.55f;
        }

        clipConfirmacionProcedural = AudioClip.Create("SFX_PressStart_16Bit", totalSamples, 1, sampleRate, false);
        clipConfirmacionProcedural.SetData(muestras, 0);
        return clipConfirmacionProcedural;
    }

    /// <summary>
    /// Respaldo automático en caso de que la escena aún no tuviera los objetos BotonAjustes o PanelAjustes creados.
    /// </summary>
    private void ConstruirUIAjustesEnTiempoDeEjecucionSiFalta()
    {
        if (botonAjustes != null && panelAjustes != null && sliderMusica != null && sliderPersonajesSFX != null)
            return;

        TMP_FontAsset font = TMP_Settings.defaultFontAsset;

        // 1. Botón discreto "⚙ AJUSTES" arriba a la derecha si falta
        if (botonAjustes == null)
        {
            GameObject btnObj = new GameObject("BotonAjustes");
            btnObj.transform.SetParent(transform, false);
            RectTransform rt = btnObj.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-34f, -26f);
            rt.sizeDelta = new Vector2(188f, 50f);

            Image img = btnObj.AddComponent<Image>();
            img.color = new Color(0.29f, 0.055f, 0.141f, 0.96f); // #4A0E24
            Outline outl = btnObj.AddComponent<Outline>();
            outl.effectColor = new Color(0.84f, 0.88f, 0.94f, 0.95f);
            outl.effectDistance = new Vector2(2f, -2f);

            botonAjustes = btnObj.AddComponent<Button>();
            botonAjustes.targetGraphic = img;

            GameObject txtObj = new GameObject("TextoBotonAjustes");
            txtObj.transform.SetParent(btnObj.transform, false);
            RectTransform txtRt = txtObj.AddComponent<RectTransform>();
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.offsetMin = Vector2.zero;
            txtRt.offsetMax = Vector2.zero;

            TextMeshProUGUI tmp = txtObj.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.text = "⚙ AJUSTES";
            tmp.fontSize = 22f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = Color.white;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.raycastTarget = false;
            Shadow sh = txtObj.AddComponent<Shadow>();
            sh.effectColor = Color.black;
            sh.effectDistance = new Vector2(2f, -2f);
        }

        // 2. PanelAjustes modal centrado sobre la pantalla si falta
        if (panelAjustes == null)
        {
            panelAjustes = new GameObject("PanelAjustes");
            panelAjustes.transform.SetParent(transform, false);
            RectTransform backdropRect = panelAjustes.AddComponent<RectTransform>();
            backdropRect.anchorMin = Vector2.zero;
            backdropRect.anchorMax = Vector2.one;
            backdropRect.offsetMin = Vector2.zero;
            backdropRect.offsetMax = Vector2.zero;

            Image backdropImg = panelAjustes.AddComponent<Image>();
            backdropImg.color = new Color(0.03f, 0.01f, 0.05f, 0.78f);
            backdropImg.raycastTarget = true;

            GameObject ventanaObj = new GameObject("VentanaAjustesRPG");
            ventanaObj.transform.SetParent(panelAjustes.transform, false);
            ventanaAjustesRect = ventanaObj.AddComponent<RectTransform>();
            ventanaAjustesRect.anchorMin = new Vector2(0.24f, 0.21f);
            ventanaAjustesRect.anchorMax = new Vector2(0.76f, 0.79f);
            ventanaAjustesRect.offsetMin = Vector2.zero;
            ventanaAjustesRect.offsetMax = Vector2.zero;

            Image ventanaImg = ventanaObj.AddComponent<Image>();
            ventanaImg.color = new Color(0.29f, 0.055f, 0.141f, 0.98f); // #4A0E24
            Outline ventanaOut = ventanaObj.AddComponent<Outline>();
            ventanaOut.effectColor = new Color(0.84f, 0.88f, 0.94f, 0.95f);
            ventanaOut.effectDistance = new Vector2(2.5f, -2.5f);

            // Título "Ajustes"
            GameObject tituloObj = new GameObject("TituloAjustes");
            tituloObj.transform.SetParent(ventanaObj.transform, false);
            RectTransform tituloRect = tituloObj.AddComponent<RectTransform>();
            tituloRect.anchorMin = new Vector2(0.08f, 0.78f);
            tituloRect.anchorMax = new Vector2(0.92f, 0.93f);
            tituloRect.offsetMin = Vector2.zero;
            tituloRect.offsetMax = Vector2.zero;

            TextMeshProUGUI tituloTmp = tituloObj.AddComponent<TextMeshProUGUI>();
            if (font != null) tituloTmp.font = font;
            tituloTmp.text = "Ajustes";
            tituloTmp.color = Color.white;
            tituloTmp.fontSize = 40f;
            tituloTmp.fontStyle = FontStyles.Bold;
            tituloTmp.alignment = TextAlignmentOptions.Center;
            Shadow tituloSh = tituloObj.AddComponent<Shadow>();
            tituloSh.effectColor = Color.black;
            tituloSh.effectDistance = new Vector2(2.5f, -2.5f);

            // Fila 1: Música
            CrearFilaSliderRuntime(
                ventanaObj.transform,
                "FilaMusica",
                "Música",
                new Vector2(0.07f, 0.54f),
                new Vector2(0.93f, 0.72f),
                font,
                out sliderMusica,
                out textoPorcentajeMusica
            );

            // Fila 2: Sonido de Personajes
            CrearFilaSliderRuntime(
                ventanaObj.transform,
                "FilaPersonajesSFX",
                "Sonido de Personajes",
                new Vector2(0.07f, 0.31f),
                new Vector2(0.93f, 0.49f),
                font,
                out sliderPersonajesSFX,
                out textoPorcentajePersonajesSFX
            );

            // Botones "Atrás" y "Cerrar"
            botonAtrasAjustes = CrearBotonRetroRuntime(
                ventanaObj.transform,
                "BotonAtras",
                "◀ ATRÁS",
                new Vector2(0.16f, 0.08f),
                new Vector2(0.45f, 0.21f),
                font
            );

            botonCerrarAjustes = CrearBotonRetroRuntime(
                ventanaObj.transform,
                "BotonCerrar",
                "CERRAR ✕",
                new Vector2(0.55f, 0.08f),
                new Vector2(0.84f, 0.21f),
                font
            );

            panelAjustes.SetActive(false);
        }
    }

    private static void CrearFilaSliderRuntime(
        Transform parent,
        string rowName,
        string labelText,
        Vector2 anchorMin,
        Vector2 anchorMax,
        TMP_FontAsset font,
        out Slider slider,
        out TextMeshProUGUI percentTmp)
    {
        GameObject rowObj = new GameObject(rowName);
        rowObj.transform.SetParent(parent, false);
        RectTransform rowRect = rowObj.AddComponent<RectTransform>();
        rowRect.anchorMin = anchorMin;
        rowRect.anchorMax = anchorMax;
        rowRect.offsetMin = Vector2.zero;
        rowRect.offsetMax = Vector2.zero;

        GameObject labelObj = new GameObject("Etiqueta");
        labelObj.transform.SetParent(rowObj.transform, false);
        RectTransform labelRect = labelObj.AddComponent<RectTransform>();
        labelRect.anchorMin = new Vector2(0f, 0f);
        labelRect.anchorMax = new Vector2(0.40f, 1f);
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;

        TextMeshProUGUI labelTmp = labelObj.AddComponent<TextMeshProUGUI>();
        if (font != null) labelTmp.font = font;
        labelTmp.text = labelText;
        labelTmp.color = Color.white;
        labelTmp.fontSize = 26f;
        labelTmp.fontStyle = FontStyles.Bold;
        labelTmp.alignment = TextAlignmentOptions.MidlineLeft;
        Shadow labelSh = labelObj.AddComponent<Shadow>();
        labelSh.effectColor = Color.black;
        labelSh.effectDistance = new Vector2(2f, -2f);

        GameObject sliderObj = new GameObject("Slider");
        sliderObj.transform.SetParent(rowObj.transform, false);
        RectTransform sliderRect = sliderObj.AddComponent<RectTransform>();
        sliderRect.anchorMin = new Vector2(0.42f, 0.22f);
        sliderRect.anchorMax = new Vector2(0.84f, 0.78f);
        sliderRect.offsetMin = Vector2.zero;
        sliderRect.offsetMax = Vector2.zero;

        GameObject bgObj = new GameObject("Background");
        bgObj.transform.SetParent(sliderObj.transform, false);
        RectTransform bgRect = bgObj.AddComponent<RectTransform>();
        bgRect.anchorMin = new Vector2(0f, 0.20f);
        bgRect.anchorMax = new Vector2(1f, 0.80f);
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;
        Image bgImg = bgObj.AddComponent<Image>();
        bgImg.color = new Color(0.14f, 0.02f, 0.07f, 1f);

        GameObject fillAreaObj = new GameObject("Fill Area");
        fillAreaObj.transform.SetParent(sliderObj.transform, false);
        RectTransform fillAreaRect = fillAreaObj.AddComponent<RectTransform>();
        fillAreaRect.anchorMin = new Vector2(0f, 0.20f);
        fillAreaRect.anchorMax = new Vector2(1f, 0.80f);
        fillAreaRect.offsetMin = new Vector2(4f, 4f);
        fillAreaRect.offsetMax = new Vector2(-4f, -4f);

        GameObject fillObj = new GameObject("Fill");
        fillObj.transform.SetParent(fillAreaObj.transform, false);
        RectTransform fillRect = fillObj.AddComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;
        Image fillImg = fillObj.AddComponent<Image>();
        fillImg.color = new Color(0.92f, 0.68f, 0.24f, 1f);

        GameObject handleAreaObj = new GameObject("Handle Slide Area");
        handleAreaObj.transform.SetParent(sliderObj.transform, false);
        RectTransform handleAreaRect = handleAreaObj.AddComponent<RectTransform>();
        handleAreaRect.anchorMin = Vector2.zero;
        handleAreaRect.anchorMax = Vector2.one;
        handleAreaRect.offsetMin = new Vector2(10f, 0f);
        handleAreaRect.offsetMax = new Vector2(-10f, 0f);

        GameObject handleObj = new GameObject("Handle");
        handleObj.transform.SetParent(handleAreaObj.transform, false);
        RectTransform handleRect = handleObj.AddComponent<RectTransform>();
        handleRect.sizeDelta = new Vector2(22f, 36f);
        Image handleImg = handleObj.AddComponent<Image>();
        handleImg.color = new Color(1f, 0.92f, 0.72f, 1f);

        slider = sliderObj.AddComponent<Slider>();
        slider.fillRect = fillRect;
        slider.handleRect = handleRect;
        slider.targetGraphic = handleImg;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 0.8f;

        GameObject percentObj = new GameObject("TextoPorcentaje");
        percentObj.transform.SetParent(rowObj.transform, false);
        RectTransform percentRect = percentObj.AddComponent<RectTransform>();
        percentRect.anchorMin = new Vector2(0.86f, 0f);
        percentRect.anchorMax = new Vector2(1f, 1f);
        percentRect.offsetMin = Vector2.zero;
        percentRect.offsetMax = Vector2.zero;

        percentTmp = percentObj.AddComponent<TextMeshProUGUI>();
        if (font != null) percentTmp.font = font;
        percentTmp.text = "80%";
        percentTmp.color = new Color(1f, 0.90f, 0.52f, 1f);
        percentTmp.fontSize = 25f;
        percentTmp.fontStyle = FontStyles.Bold;
        percentTmp.alignment = TextAlignmentOptions.MidlineRight;
    }

    private static Button CrearBotonRetroRuntime(
        Transform parent,
        string btnName,
        string labelText,
        Vector2 anchorMin,
        Vector2 anchorMax,
        TMP_FontAsset font)
    {
        GameObject btnObj = new GameObject(btnName);
        btnObj.transform.SetParent(parent, false);
        RectTransform btnRect = btnObj.AddComponent<RectTransform>();
        btnRect.anchorMin = anchorMin;
        btnRect.anchorMax = anchorMax;
        btnRect.offsetMin = Vector2.zero;
        btnRect.offsetMax = Vector2.zero;

        Image btnImg = btnObj.AddComponent<Image>();
        btnImg.color = new Color(0.38f, 0.07f, 0.18f, 1f);
        Outline btnOut = btnObj.AddComponent<Outline>();
        btnOut.effectColor = new Color(0.84f, 0.88f, 0.94f, 0.95f);
        btnOut.effectDistance = new Vector2(2f, -2f);

        Button btn = btnObj.AddComponent<Button>();
        btn.targetGraphic = btnImg;

        GameObject txtObj = new GameObject("Texto");
        txtObj.transform.SetParent(btnObj.transform, false);
        RectTransform txtRect = txtObj.AddComponent<RectTransform>();
        txtRect.anchorMin = Vector2.zero;
        txtRect.anchorMax = Vector2.one;
        txtRect.offsetMin = Vector2.zero;
        txtRect.offsetMax = Vector2.zero;

        TextMeshProUGUI tmp = txtObj.AddComponent<TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        tmp.text = labelText;
        tmp.color = Color.white;
        tmp.fontSize = 23f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        Shadow sh = txtObj.AddComponent<Shadow>();
        sh.effectColor = Color.black;
        sh.effectDistance = new Vector2(2f, -2f);

        return btn;
    }

    private void InicializarLluviaAcidaDiagonal2D()
    {
        Transform padre = fondoPantalla != null ? fondoPantalla.transform : transform;
        Transform existente = padre.Find("LluviaAcidaDiagonal_2D");
        if (existente != null)
        {
            contenedorLluviaRect = existente.GetComponent<RectTransform>();
        }
        else
        {
            GameObject contObj = new GameObject("LluviaAcidaDiagonal_2D");
            contObj.transform.SetParent(padre, false);
            contenedorLluviaRect = contObj.AddComponent<RectTransform>();
            contenedorLluviaRect.anchorMin = Vector2.zero;
            contenedorLluviaRect.anchorMax = Vector2.one;
            contenedorLluviaRect.offsetMin = Vector2.zero;
            contenedorLluviaRect.offsetMax = Vector2.zero;
        }

        if (spriteTrazoLluvia == null)
        {
            Texture2D tex = new Texture2D(4, 32, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point
            };
            for (int y = 0; y < 32; y++)
            {
                float a = Mathf.Sin(((float)y / 31f) * Mathf.PI);
                Color c = new Color(0.55f, 1.0f, 0.38f, a);
                for (int x = 0; x < 4; x++)
                {
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            spriteTrazoLluvia = Sprite.Create(tex, new Rect(0, 0, 4, 32), new Vector2(0.5f, 0.5f), 100f);
        }

        for (int i = contenedorLluviaRect.childCount - 1; i >= 0; i--)
        {
            Destroy(contenedorLluviaRect.GetChild(i).gameObject);
        }

        int cantidadGotas = 26;
        gotasLluvia = new RectTransform[cantidadGotas];
        imagenesGotas = new Image[cantidadGotas];
        velocidadesGotas = new float[cantidadGotas];
        alphasBaseGotas = new float[cantidadGotas];

        for (int i = 0; i < cantidadGotas; i++)
        {
            GameObject gotaObj = new GameObject($"GotaAcida_{i}");
            gotaObj.transform.SetParent(contenedorLluviaRect, false);

            RectTransform rt = gotaObj.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            float largo = 34f + (i % 5) * 11f;
            rt.sizeDelta = new Vector2(2.5f, largo);
            rt.localRotation = Quaternion.Euler(0f, 0f, -24f);

            float posX = -920f + ((i * 173) % 1840);
            float posY = -520f + ((i * 239) % 1040);
            rt.anchoredPosition = new Vector2(posX, posY);

            Image img = gotaObj.AddComponent<Image>();
            img.sprite = spriteTrazoLluvia;
            float alphaBase = 0.14f + (i % 4) * 0.045f;
            img.color = new Color(0.52f, 1.0f, 0.36f, alphaBase);
            img.raycastTarget = false;

            gotasLluvia[i] = rt;
            imagenesGotas[i] = img;
            velocidadesGotas[i] = 280f + (i % 6) * 45f;
            alphasBaseGotas[i] = alphaBase;
        }
    }

    private void ActualizarLluviaAcidaDiagonal2D(float dt, float tiempo)
    {
        if (gotasLluvia == null)
            return;

        Vector2 dirDiagonal = new Vector2(-0.4067f, -0.9135f);

        for (int i = 0; i < gotasLluvia.Length; i++)
        {
            RectTransform rt = gotasLluvia[i];
            if (rt == null)
                continue;

            Vector2 pos = rt.anchoredPosition + dirDiagonal * (velocidadesGotas[i] * dt);

            if (pos.y < -580f || pos.x < -1020f)
            {
                pos.y = 580f + (i % 4) * 25f;
                pos.x = -820f + ((i * 197 + Mathf.RoundToInt(tiempo * 60f)) % 1880);
            }

            rt.anchoredPosition = pos;

            Image img = imagenesGotas[i];
            if (img != null)
            {
                float pulso = alphasBaseGotas[i] * (0.80f + 0.20f * Mathf.Sin(tiempo * 3.5f + i));
                img.color = new Color(0.52f, 1.0f, 0.36f, pulso);
            }
        }
    }

    private void AutoVincularReferencias()
    {
        if (sfxAudioSource == null)
            sfxAudioSource = GetComponent<AudioSource>();

        if (musicaInicio == null)
            musicaInicio = GetComponent<MusicaInicioProcedural>();

        if (fondoPantalla == null)
        {
            Transform t = transform.Find("FondoPantalla");
            if (t != null) fondoPantalla = t.GetComponent<Image>();
        }

        if (logoGrapefallRect == null)
        {
            Transform t = transform.Find("FondoPantalla/LogoGrapefallFlotante") ?? transform.Find("LogoGrapefallFlotante");
            if (t != null) logoGrapefallRect = t.GetComponent<RectTransform>();
        }

        if (destellosAcidosOverlay == null)
        {
            Transform t = transform.Find("FondoPantalla/DestellosAcidosOverlay") ?? transform.Find("DestellosAcidosOverlay");
            if (t != null) destellosAcidosOverlay = t.GetComponent<Image>();
        }

        if (animacionBotonStart == null)
        {
            animacionBotonStart = GetComponentInChildren<AnimacionBotonStart>(true);
        }

        if (botonPressStart == null)
        {
            Transform t = transform.Find("FondoPantalla/BotonPressStart") ?? transform.Find("BotonPressStart");
            if (t != null) botonPressStart = t.GetComponent<Button>();
            if (botonPressStart == null && animacionBotonStart != null)
                botonPressStart = animacionBotonStart.GetComponent<Button>();
        }

        if (botonAjustes == null)
        {
            Transform t = transform.Find("BotonAjustes") ?? transform.Find("FondoPantalla/BotonAjustes");
            if (t != null) botonAjustes = t.GetComponent<Button>();
        }

        if (panelAjustes == null)
        {
            Transform t = transform.Find("PanelAjustes");
            if (t != null) panelAjustes = t.gameObject;
        }

        if (panelAjustes != null)
        {
            if (ventanaAjustesRect == null)
            {
                Transform t = panelAjustes.transform.Find("VentanaAjustesRPG");
                if (t != null) ventanaAjustesRect = t.GetComponent<RectTransform>();
            }

            if (sliderMusica == null)
            {
                Transform t = panelAjustes.transform.Find("VentanaAjustesRPG/FilaMusica/SliderMusica");
                if (t != null) sliderMusica = t.GetComponent<Slider>();
            }

            if (textoPorcentajeMusica == null)
            {
                Transform t = panelAjustes.transform.Find("VentanaAjustesRPG/FilaMusica/TextoPorcentajeMusica");
                if (t != null) textoPorcentajeMusica = t.GetComponent<TextMeshProUGUI>();
            }

            if (sliderPersonajesSFX == null)
            {
                Transform t = panelAjustes.transform.Find("VentanaAjustesRPG/FilaPersonajesSFX/SliderPersonajesSFX");
                if (t != null) sliderPersonajesSFX = t.GetComponent<Slider>();
            }

            if (textoPorcentajePersonajesSFX == null)
            {
                Transform t = panelAjustes.transform.Find("VentanaAjustesRPG/FilaPersonajesSFX/TextoPorcentajePersonajesSFX");
                if (t != null) textoPorcentajePersonajesSFX = t.GetComponent<TextMeshProUGUI>();
            }

            if (botonAtrasAjustes == null)
            {
                Transform t = panelAjustes.transform.Find("VentanaAjustesRPG/BotonAtras");
                if (t != null) botonAtrasAjustes = t.GetComponent<Button>();
            }

            if (botonCerrarAjustes == null)
            {
                Transform t = panelAjustes.transform.Find("VentanaAjustesRPG/BotonCerrar");
                if (t != null) botonCerrarAjustes = t.GetComponent<Button>();
            }
        }

        if (transicionCirculoNegro == null)
        {
            Transform t = transform.Find("TransicionCirculoNegro_Overlay");
            if (t != null) transicionCirculoNegro = t.GetComponent<TransicionCirculoNegro>();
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

    private void OnDestroy()
    {
        if (clipConfirmacionProcedural != null)
        {
            Destroy(clipConfirmacionProcedural);
        }
    }
}
