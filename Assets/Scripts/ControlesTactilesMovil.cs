using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>
/// Sistema completo de controles táctiles en pantalla para dispositivos móviles y WebGL móvil en "Grapefall".
/// - Detecta automáticamente si se ejecuta en celular/tablet (Application.isMobilePlatform), navegador móvil WebGL
///   (SystemInfo.deviceType == DeviceType.Handheld / Touchscreen.current / Input.touchSupported) o en cuanto recibe un toque.
/// - Incluye un botón discreto en la esquina superior derecha ("TÁCTIL: ON / OFF") para activarlo/desactivarlo y probarlo fácilmente en PC.
/// - Estética 16-bit color vino (#4A0E24, alpha ~0.65) con borde plateado claro:
///   * Esquina inferior izquierda: Botón Izquierda (<) y Botón Derecha (>) amplios y separados.
///   * Esquina inferior derecha: Botón Disparar Corcho (abajo/izquierda) y Botón Saltar (arriba/derecha).
/// - Se conecta directamente con MovimientoJugador.cs y PlayerAttack.cs sin romper los controles de teclado/ratón en PC.
/// </summary>
public class ControlesTactilesMovil : MonoBehaviour
{
    public const string PrefKeyControlesTactiles = "Vineyard_ControlesTactilesOverride";

    public static ControlesTactilesMovil Instancia { get; private set; }

    /// <summary>
    /// Entrada horizontal continua (-1f, 0f o +1f) proveniente de los botones táctiles "<" y ">".
    /// </summary>
    public static float EntradaHorizontalTactil => Instancia != null ? Instancia.ObtenerHorizontalActual() : 0f;

    /// <summary>
    /// True mientras el jugador mantiene presionado el botón táctil de Saltar.
    /// </summary>
    public static bool ManteniendoSaltoTactil => Instancia != null && Instancia.EstaManteniendoSalto();

    /// <summary>
    /// True mientras el jugador mantiene presionado el botón táctil de Disparar Corcho.
    /// </summary>
    public static bool ManteniendoDisparoTactil => Instancia != null && Instancia.EstaManteniendoDisparo();

    /// <summary>
    /// Verifica si el puntero o toque actual está sobre cualquiera de los botones del CanvasControlesMovil
    /// (para evitar que un clic sobre "<", ">" o "Saltar" dispare un corcho por accidente con Mouse.leftButton).
    /// </summary>
    public static bool EstaPunteroSobreBotonTactil()
    {
        if (Instancia == null)
            return false;

        return Instancia.VerificarPunteroSobreUIControles();
    }

    [Header("Referencias del Jugador (Se autodetectan con FindAnyObjectByType)")]
    public MovimientoJugador movimientoJugador;
    public PlayerAttack ataqueJugador;

    [Header("Contenedor y Botón de Alternar (PC / Móvil WebGL)")]
    [Tooltip("Panel que agrupa los 4 botones de acción táctil (Izquierda, Derecha, Saltar, Corcho)")]
    public GameObject contenedorBotonesAccion;

    [Tooltip("Botón discreto en la esquina superior derecha para activar/desactivar controles táctiles en PC")]
    public Button botonAlternarTactil;

    [Tooltip("Texto dentro del botón discreto de alternar")]
    public TextMeshProUGUI textoBotonAlternar;

    [Header("Botones Táctiles Mantenidos (Estética 16-Bit Color Vino)")]
    [Tooltip("Botón '<' en la esquina inferior izquierda")]
    public BotonTactilMantenido botonIzquierda;

    [Tooltip("Botón '>' en la esquina inferior izquierda")]
    public BotonTactilMantenido botonDerecha;

    [Tooltip("Botón 'SALTAR' en la esquina inferior derecha (arriba/derecha)")]
    public BotonTactilMantenido botonSaltar;

    [Tooltip("Botón 'CORCHO' en la esquina inferior derecha (abajo/izquierda)")]
    public BotonTactilMantenido botonDispararCorcho;

    private bool controlesActivos = false;
    private bool saltoSolicitadoBuffer = false;
    private bool disparoSolicitadoBuffer = false;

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

        // Si la escena tiene un MovimientoJugador (es decir, Nivel1, Nivel2, Nivel3 o Nivel4) y aún no tiene el Canvas, lo instancia al vuelo
        if (FindAnyObjectByType<MovimientoJugador>() != null)
        {
            GameObject canvasMovil = new GameObject("CanvasControlesMovil");
            canvasMovil.AddComponent<ControlesTactilesMovil>();
        }
    }

    private void Awake()
    {
        Instancia = this;
        AsegurarEventSystem();
        ConstruirOAutovincularJerarquiaUI();
        BuscarJugadorSiFalta();

        bool esMovilDetectado = DetectarDispositivoMovilOWebGLMovil();

        // Si estamos en móvil real o navegador móvil WebGL, activarlos siempre por defecto;
        // en PC, respetar si el usuario los activó con el botón "Controles Táctiles On/Off"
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
        if (movimientoJugador == null || ataqueJugador == null)
        {
            BuscarJugadorSiFalta();
        }

        // Si en WebGL el jugador toca la pantalla por primera vez en un dispositivo táctil, activar los controles automáticamente
        if (!controlesActivos && Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
        {
            EstablecerControlesActivos(true, guardarPreferencia: false);
        }

        // Enviar la entrada táctil directamente a MovimientoJugador si está presente
        if (movimientoJugador != null)
        {
            float h = ObtenerHorizontalActual();
            movimientoJugador.EstablecerEntradaTactilHorizontal(h);
            movimientoJugador.EstablecerManteniendoSaltoTactil(EstaManteniendoSalto());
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

        // En WebGL móvil, a menudo el ancho de pantalla o la orientación reportan pantalla táctil portátil
        if (Application.platform == RuntimePlatform.WebGLPlayer && Screen.width <= 1024)
            return true;

        return false;
    }

    public void AlternarControlesTactiles()
    {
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
            if (botonIzquierda != null) botonIzquierda.LiberarBoton();
            if (botonDerecha != null) botonDerecha.LiberarBoton();
            if (botonSaltar != null) botonSaltar.LiberarBoton();
            if (botonDispararCorcho != null) botonDispararCorcho.LiberarBoton();

            if (movimientoJugador != null)
            {
                movimientoJugador.EstablecerEntradaTactilHorizontal(0f);
                movimientoJugador.EstablecerManteniendoSaltoTactil(false);
            }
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
                    ? new Color(0.38f, 0.08f, 0.19f, 0.85f)
                    : new Color(0.22f, 0.05f, 0.11f, 0.60f);
            }
        }
    }

    public float ObtenerHorizontalActual()
    {
        if (!controlesActivos)
            return 0f;

        float h = 0f;
        if (botonIzquierda != null && botonIzquierda.estaPresionado)
            h -= 1f;
        if (botonDerecha != null && botonDerecha.estaPresionado)
            h += 1f;

        return Mathf.Clamp(h, -1f, 1f);
    }

    public bool EstaManteniendoSalto()
    {
        return controlesActivos && botonSaltar != null && botonSaltar.estaPresionado;
    }

    public bool EstaManteniendoDisparo()
    {
        return controlesActivos && botonDispararCorcho != null && botonDispararCorcho.estaPresionado;
    }

    /// <summary>
    /// Consume la solicitud de salto táctil si fue pulsado en este frame.
    /// </summary>
    public static bool ConsumirSaltoTactilPulsado()
    {
        if (Instancia == null || !Instancia.controlesActivos)
            return false;

        bool pulsado = Instancia.saltoSolicitadoBuffer ||
                       (Instancia.botonSaltar != null && Instancia.botonSaltar.PulsadoEsteFrame);
        Instancia.saltoSolicitadoBuffer = false;
        return pulsado;
    }

    /// <summary>
    /// Consume la solicitud de disparo táctil si fue pulsado en este frame.
    /// </summary>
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
            botonAlternarTactil.onClick.RemoveListener(AlternarControlesTactiles);
            botonAlternarTactil.onClick.AddListener(AlternarControlesTactiles);
        }

        if (botonSaltar != null)
        {
            botonSaltar.AlPresionar += AlPresionarBotonSaltar;
        }

        if (botonDispararCorcho != null)
        {
            botonDispararCorcho.AlPresionar += AlPresionarBotonDisparar;
        }
    }

    private void DesuscribirEventosBotones()
    {
        if (botonSaltar != null)
        {
            botonSaltar.AlPresionar -= AlPresionarBotonSaltar;
        }

        if (botonDispararCorcho != null)
        {
            botonDispararCorcho.AlPresionar -= AlPresionarBotonDisparar;
        }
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

        if (ContienePunto(botonIzquierda, screenPos) ||
            ContienePunto(botonDerecha, screenPos) ||
            ContienePunto(botonSaltar, screenPos) ||
            ContienePunto(botonDispararCorcho, screenPos))
        {
            return true;
        }

        return false;
    }

    private static bool ContienePunto(Component comp, Vector2 screenPos)
    {
        if (comp == null || !comp.gameObject.activeInHierarchy)
            return false;

        RectTransform rt = comp.GetComponent<RectTransform>();
        return rt != null && RectTransformUtility.RectangleContainsScreenPoint(rt, screenPos, null);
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

    /// <summary>
    /// Construye o vincula la interfaz visual de los controles móviles con estética 16-bit color vino (#4A0E24)
    /// y borde plateado claro si algún elemento falta en la jerarquía.
    /// </summary>
    public void ConstruirOAutovincularJerarquiaUI()
    {
        Canvas canvas = GetComponent<Canvas>();
        if (canvas == null)
            canvas = gameObject.AddComponent<Canvas>();

        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        // SortingOrder 45 para estar encima del escenario pero sin tapar GameOverPanel ni LevelCompletePanel
        canvas.sortingOrder = 45;

        CanvasScaler scaler = GetComponent<CanvasScaler>();
        if (scaler == null)
            scaler = gameObject.AddComponent<CanvasScaler>();

        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        if (GetComponent<GraphicRaycaster>() == null)
            gameObject.AddComponent<GraphicRaycaster>();

        TMP_FontAsset font = TMP_Settings.defaultFontAsset;

        // 1. Botón discreto de alternar ("TÁCTIL: ON / OFF") en la esquina superior derecha
        Transform toggleTrans = transform.Find("BotonAlternarControlesTactiles");
        if (toggleTrans == null)
        {
            GameObject toggleObj = new GameObject("BotonAlternarControlesTactiles");
            toggleObj.transform.SetParent(transform, false);
            toggleTrans = toggleObj.transform;
        }

        RectTransform toggleRect = ObtenerOAgregar<RectTransform>(toggleTrans.gameObject);
        toggleRect.anchorMin = new Vector2(1f, 1f);
        toggleRect.anchorMax = new Vector2(1f, 1f);
        toggleRect.pivot = new Vector2(1f, 1f);
        toggleRect.anchoredPosition = new Vector2(-24f, -20f);
        toggleRect.sizeDelta = new Vector2(178f, 44f);

        Image toggleImg = ObtenerOAgregar<Image>(toggleTrans.gameObject);
        toggleImg.color = new Color(0.29f, 0.055f, 0.141f, 0.72f); // #4A0E24 semitransparente
        toggleImg.raycastTarget = true;

        Outline toggleOut = ObtenerOAgregar<Outline>(toggleTrans.gameObject);
        toggleOut.effectColor = new Color(0.84f, 0.88f, 0.94f, 0.88f);
        toggleOut.effectDistance = new Vector2(2f, -2f);

        botonAlternarTactil = ObtenerOAgregar<Button>(toggleTrans.gameObject);
        botonAlternarTactil.targetGraphic = toggleImg;

        Transform toggleTxtTrans = toggleTrans.Find("Texto");
        if (toggleTxtTrans == null)
        {
            GameObject txtObj = new GameObject("Texto");
            txtObj.transform.SetParent(toggleTrans, false);
            toggleTxtTrans = txtObj.transform;
        }
        RectTransform toggleTxtRect = ObtenerOAgregar<RectTransform>(toggleTxtTrans.gameObject);
        toggleTxtRect.anchorMin = Vector2.zero;
        toggleTxtRect.anchorMax = Vector2.one;
        toggleTxtRect.offsetMin = Vector2.zero;
        toggleTxtRect.offsetMax = Vector2.zero;

        textoBotonAlternar = ObtenerOAgregar<TextMeshProUGUI>(toggleTxtTrans.gameObject);
        if (font != null) textoBotonAlternar.font = font;
        textoBotonAlternar.text = "TÁCTIL: OFF";
        textoBotonAlternar.fontSize = 19f;
        textoBotonAlternar.fontStyle = FontStyles.Bold;
        textoBotonAlternar.color = Color.white;
        textoBotonAlternar.alignment = TextAlignmentOptions.Center;
        textoBotonAlternar.raycastTarget = false;

        Shadow toggleShadow = ObtenerOAgregar<Shadow>(toggleTxtTrans.gameObject);
        toggleShadow.effectColor = Color.black;
        toggleShadow.effectDistance = new Vector2(1.5f, -1.5f);

        // 2. Contenedor de los 4 botones de acción táctil
        Transform contTrans = transform.Find("ContenedorBotonesAccion");
        if (contTrans == null)
        {
            GameObject contObj = new GameObject("ContenedorBotonesAccion");
            contObj.transform.SetParent(transform, false);
            contTrans = contObj.transform;
        }
        contenedorBotonesAccion = contTrans.gameObject;
        RectTransform contRect = ObtenerOAgregar<RectTransform>(contenedorBotonesAccion);
        contRect.anchorMin = Vector2.zero;
        contRect.anchorMax = Vector2.one;
        contRect.offsetMin = Vector2.zero;
        contRect.offsetMax = Vector2.zero;

        // Esquina inferior izquierda: Izquierda (<) y Derecha (>) lado a lado con buena separación
        botonIzquierda = CrearOConfigurarBotonAccion(
            contTrans,
            "BotonIzquierda",
            "<",
            58f,
            new Vector2(0f, 0f),
            new Vector2(0f, 0f),
            new Vector2(54f, 48f),
            new Vector2(156f, 146f),
            font
        );

        botonDerecha = CrearOConfigurarBotonAccion(
            contTrans,
            "BotonDerecha",
            ">",
            58f,
            new Vector2(0f, 0f),
            new Vector2(0f, 0f),
            new Vector2(246f, 48f),
            new Vector2(156f, 146f),
            font
        );

        // Esquina inferior derecha: Disparar Corcho (abajo/izquierda) y Saltar (arriba/derecha)
        botonDispararCorcho = CrearOConfigurarBotonAccion(
            contTrans,
            "BotonDispararCorcho",
            "CORCHO",
            28f,
            new Vector2(1f, 0f),
            new Vector2(1f, 0f),
            new Vector2(-248f, 48f),
            new Vector2(168f, 146f),
            font
        );

        botonSaltar = CrearOConfigurarBotonAccion(
            contTrans,
            "BotonSaltar",
            "SALTAR",
            28f,
            new Vector2(1f, 0f),
            new Vector2(1f, 0f),
            new Vector2(-54f, 142f),
            new Vector2(168f, 146f),
            font
        );
    }

    private static BotonTactilMantenido CrearOConfigurarBotonAccion(
        Transform parent,
        string nombre,
        string textoEtiqueta,
        float tamanoFuente,
        Vector2 anchor,
        Vector2 pivot,
        Vector2 anchoredPos,
        Vector2 sizeDelta,
        TMP_FontAsset font)
    {
        Transform btnTrans = parent.Find(nombre);
        if (btnTrans == null)
        {
            GameObject btnObj = new GameObject(nombre);
            btnObj.transform.SetParent(parent, false);
            btnTrans = btnObj.transform;
        }

        RectTransform rt = ObtenerOAgregar<RectTransform>(btnTrans.gameObject);
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = sizeDelta;

        // Fondo color vino #4A0E24 con alpha ~0.65 y Raycast Target = true
        Image img = ObtenerOAgregar<Image>(btnTrans.gameObject);
        img.color = new Color(0.29f, 0.055f, 0.141f, 0.65f);
        img.raycastTarget = true;

        // Doble borde plateado claro / sombra retro 16-bit
        Outline outl = ObtenerOAgregar<Outline>(btnTrans.gameObject);
        outl.effectColor = new Color(0.86f, 0.90f, 0.96f, 0.90f);
        outl.effectDistance = new Vector2(2.5f, -2.5f);

        Shadow shBtn = ObtenerOAgregar<Shadow>(btnTrans.gameObject);
        shBtn.effectColor = new Color(0.05f, 0.01f, 0.03f, 0.85f);
        shBtn.effectDistance = new Vector2(4f, -4f);

        BotonTactilMantenido mantenido = ObtenerOAgregar<BotonTactilMantenido>(btnTrans.gameObject);
        mantenido.graficoBoton = img;
        mantenido.alphaNormal = 0.65f;
        mantenido.alphaPresionado = 0.92f;
        mantenido.escalaPresionado = 0.93f;

        Transform txtTrans = btnTrans.Find("Texto");
        if (txtTrans == null)
        {
            GameObject txtObj = new GameObject("Texto");
            txtObj.transform.SetParent(btnTrans, false);
            txtTrans = txtObj.transform;
        }

        RectTransform txtRect = ObtenerOAgregar<RectTransform>(txtTrans.gameObject);
        txtRect.anchorMin = Vector2.zero;
        txtRect.anchorMax = Vector2.one;
        txtRect.offsetMin = new Vector2(8f, 8f);
        txtRect.offsetMax = new Vector2(-8f, -8f);

        TextMeshProUGUI tmp = ObtenerOAgregar<TextMeshProUGUI>(txtTrans.gameObject);
        if (font != null) tmp.font = font;
        tmp.text = textoEtiqueta;
        tmp.fontSize = tamanoFuente;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = Color.white;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;

        Outline txtOut = ObtenerOAgregar<Outline>(txtTrans.gameObject);
        txtOut.effectColor = Color.black;
        txtOut.effectDistance = new Vector2(2f, -2f);

        return mantenido;
    }

    private static T ObtenerOAgregar<T>(GameObject obj) where T : Component
    {
        T c = obj.GetComponent<T>();
        if (c == null)
            c = obj.AddComponent<T>();
        return c;
    }
}
