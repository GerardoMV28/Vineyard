using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// NPC Guía del Viñedo ("Don Cepa — Viejo Vinicultor") presente en los 4 niveles.
/// - En Niveles 1, 2 y 3 aparece cerca del inicio para explicar al enemigo nuevo del nivel
///   (Uva Merlot, Uva Cab. Sau y Uva Nebbiolo).
/// - En Nivel 4 aparece justo antes de entrar a la arena del Jefe Final para explicar al Wine Monster
///   y recordar los 2 Súpers ([Q] Botella Explosiva y [E] Rayo de Vino Espumoso).
/// - Al acercarte aparece el aviso de interacción y con la tecla [Q] se abre/avanza/cierra un cuadro
///   de diálogo con la imagen real del monstruo y cómo derrotarlo.
/// </summary>
public class GuiaMonstruosNPC : MonoBehaviour
{
    public static bool EstaCercaDeGuiaOAbierto =>
        dialogoAbiertoGlobal || jugadorEnRangoGlobal || (Time.unscaledTime - tiempoUltimoCierreGlobal < 0.25f);

    private static bool dialogoAbiertoGlobal = false;
    private static bool jugadorEnRangoGlobal = false;
    private static float tiempoUltimoCierreGlobal = -10f;
    private static bool listenerRegistrado = false;

    [Serializable]
    public class PaginaDialogo
    {
        public string nombreMonstruo;
        public string etiquetaTipo;
        public Color colorEtiqueta;
        public string texto;
        public Sprite imagenMonstruo;
    }

    [Header("Configuración del NPC")]
    public string nombreNPC = "DON CEPA  —  Guardián del Viñedo";
    public float rangoInteraccion = 3.2f;
    public List<PaginaDialogo> paginas = new List<PaginaDialogo>();

    private SpriteRenderer srNPC;
    private GameObject globoFlotanteObj;
    private SpriteRenderer globoSr;
    private GameObject haloFarolObj;
    private SpriteRenderer haloSr;
    private Transform playerTransform;

    private Vector3 posBaseNPC;
    private Vector3 posBaseGlobo;
    private bool jugadorCerca = false;
    private bool dialogoAbierto = false;
    private int indicePagina = 0;

    // UI creada en el Canvas de la escena
    private GameObject promptInteractObj;
    private GameObject panelDialogoObj;
    private Image imagenRetratoUI;
    private Text textoNombreMonstruoUI;
    private Text textoEtiquetaUI;
    private Image fondoEtiquetaUI;
    private Text textoHablanteUI;
    private Text textoPaginaUI;
    private Text textoCuerpoUI;
    private Text textoBotonAccionUI;

    private static Sprite cachedNpcSprite;
    private static Sprite cachedBubbleIdleSprite;
    private static Sprite cachedBubbleQSprite;
    private static Sprite cachedHaloSprite;
    private static AudioClip cachedTalkClip;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        dialogoAbiertoGlobal = false;
        jugadorEnRangoGlobal = false;
        tiempoUltimoCierreGlobal = -10f;
        listenerRegistrado = false;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void RegistrarAutoSpawn()
    {
        if (!listenerRegistrado)
        {
            listenerRegistrado = true;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        IntentarCrearGuiaEnEscenaActual();
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        dialogoAbiertoGlobal = false;
        jugadorEnRangoGlobal = false;
        IntentarCrearGuiaEnEscenaActual();
    }

    private static void IntentarCrearGuiaEnEscenaActual()
    {
        // Si ya existe un guía colocado manualmente en la escena, no duplicar
        if (FindAnyObjectByType<GuiaMonstruosNPC>() != null)
            return;

        // Solo crear en escenas jugables donde exista el jugador
        MovimientoJugador player = FindAnyObjectByType<MovimientoJugador>();
        if (player == null)
            return;

        string escena = SceneManager.GetActiveScene().name ?? "";
        int nivel = DetectarNumeroNivel(escena);
        if (nivel < 1 || nivel > 4)
            return;

        float targetX;
        float fallbackGroundY;

        switch (nivel)
        {
            case 1:
                // Al inicio del Nivel 1, justo delante del jugador (-32.89, 6.12) sobre suelo y=5
                targetX = -28.5f;
                fallbackGroundY = 5.0f;
                break;
            case 2:
                // Al inicio del Nivel 2, justo delante del jugador (2.5, 1.25) sobre suelo y=0
                targetX = 6.5f;
                fallbackGroundY = 0.0f;
                break;
            case 3:
                // Al inicio del Nivel 3, justo delante del jugador (3.0, 1.4) sobre suelo y=0
                targetX = 6.5f;
                fallbackGroundY = 0.0f;
                break;
            default:
                // En Nivel 4, casi al final justo antes del umbral del Wine Monster (trigger = 216.5)
                targetX = 210.5f;
                fallbackGroundY = 0.0f;
                break;
        }

        float groundY = DetectarAlturaSuelo(targetX, fallbackGroundY);

        GameObject npcObj = new GameObject($"GuiaVinicultor_Nivel{nivel}");
        Sprite npcSprite = ObtenerSpriteNPC();
        float halfHeight = npcSprite != null ? npcSprite.bounds.extents.y : 0.72f;
        npcObj.transform.position = new Vector3(targetX, groundY + halfHeight, 0f);

        SpriteRenderer sr = npcObj.AddComponent<SpriteRenderer>();
        sr.sprite = npcSprite;
        sr.sortingOrder = 3;

        GuiaMonstruosNPC guia = npcObj.AddComponent<GuiaMonstruosNPC>();
        guia.ConfigurarContenidoPorNivel(nivel);
    }

    private static int DetectarNumeroNivel(string escena)
    {
        if (escena.Contains("4")) return 4;
        if (escena.Contains("3")) return 3;
        if (escena.Contains("2")) return 2;
        if (escena.Contains("1")) return 1;

        int idx = SceneManager.GetActiveScene().buildIndex;
        return (idx >= 0 && idx <= 3) ? idx + 1 : 1;
    }

    private static float DetectarAlturaSuelo(float x, float fallbackY)
    {
        int sueloLayer = LayerMask.NameToLayer("Suelo");
        int mask = sueloLayer >= 0 ? (1 << sueloLayer) : ~0;
        RaycastHit2D hit = Physics2D.Raycast(new Vector2(x, fallbackY + 3.5f), Vector2.down, 8f, mask);
        if (hit.collider != null && !hit.collider.isTrigger)
        {
            return hit.point.y;
        }
        return fallbackY;
    }

    private void Awake()
    {
        srNPC = GetComponent<SpriteRenderer>();
        posBaseNPC = transform.position;

        // Halo cálido de farol para que el guía se distinga bien incluso en la cava oscura
        haloFarolObj = new GameObject("HaloGuia");
        haloFarolObj.transform.SetParent(transform, false);
        haloFarolObj.transform.localPosition = new Vector3(0.32f, 0.12f, 0f);
        haloFarolObj.transform.localScale = new Vector3(1.55f, 1.55f, 1f);
        haloSr = haloFarolObj.AddComponent<SpriteRenderer>();
        haloSr.sprite = ObtenerSpriteHalo();
        haloSr.sortingOrder = srNPC != null ? srNPC.sortingOrder - 1 : 2;
        haloSr.color = new Color(1.0f, 0.86f, 0.42f, 0.36f);

        // Globito flotante encima de la cabeza del NPC
        globoFlotanteObj = new GameObject("GloboDialogoNPC");
        globoFlotanteObj.transform.SetParent(transform, false);
        posBaseGlobo = new Vector3(0f, 1.25f, 0f);
        globoFlotanteObj.transform.localPosition = posBaseGlobo;
        globoSr = globoFlotanteObj.AddComponent<SpriteRenderer>();
        globoSr.sprite = ObtenerSpriteGloboIdle();
        globoSr.sortingOrder = 10;
    }

    private void Start()
    {
        BuscarJugador();
        ConstruirUIEnCanvas();
    }

    private void OnDestroy()
    {
        if (dialogoAbierto)
        {
            Time.timeScale = 1f;
            dialogoAbierto = false;
            dialogoAbiertoGlobal = false;
        }
        if (jugadorCerca)
        {
            jugadorCerca = false;
            jugadorEnRangoGlobal = false;
        }
        if (promptInteractObj != null) Destroy(promptInteractObj);
        if (panelDialogoObj != null) Destroy(panelDialogoObj);
    }

    private void Update()
    {
        // Respiración suave del guía y brillo del farol
        float t = Time.unscaledTime;
        if (globoFlotanteObj != null)
        {
            float bob = Mathf.Sin(t * 3.8f) * 0.08f;
            globoFlotanteObj.transform.localPosition = posBaseGlobo + new Vector3(0f, bob, 0f);
        }
        if (haloSr != null)
        {
            float pulse = 0.28f + Mathf.Sin(t * 2.8f) * 0.08f;
            haloSr.color = new Color(1.0f, 0.86f, 0.42f, pulse);
        }

        if (dialogoAbierto)
        {
            // Animación sutil del retrato del monstruo mientras el juego está en pausa
            if (imagenRetratoUI != null)
            {
                float s = 1f + Mathf.Sin(t * 3.4f) * 0.04f;
                imagenRetratoUI.rectTransform.localScale = new Vector3(s, s, 1f);
            }

            if (Keyboard.current != null)
            {
                if (Keyboard.current.qKey.wasPressedThisFrame ||
                    Keyboard.current.enterKey.wasPressedThisFrame ||
                    Keyboard.current.spaceKey.wasPressedThisFrame)
                {
                    AvanzarOCerrarDialogo();
                }
                else if (Keyboard.current.escapeKey.wasPressedThisFrame)
                {
                    CerrarDialogo();
                }
            }
            return;
        }

        // Si hay otra pantalla pausando el juego (portada, Game Over, Nivel Completado), no interferir
        if (Time.timeScale <= 0f)
        {
            if (promptInteractObj != null && promptInteractObj.activeSelf)
                promptInteractObj.SetActive(false);
            return;
        }

        if (playerTransform == null)
            BuscarJugador();

        bool cercaAhora = false;
        if (playerTransform != null)
        {
            float dist = Vector2.Distance(transform.position, playerTransform.position);
            cercaAhora = dist <= rangoInteraccion;

            // Girar hacia el jugador cuando se acerca
            if (srNPC != null && dist <= rangoInteraccion * 2.0f)
            {
                float dx = playerTransform.position.x - transform.position.x;
                if (Mathf.Abs(dx) > 0.15f)
                    srNPC.flipX = dx < 0f;
            }
        }

        if (cercaAhora != jugadorCerca)
        {
            jugadorCerca = cercaAhora;
            jugadorEnRangoGlobal = cercaAhora;

            if (globoSr != null)
                globoSr.sprite = jugadorCerca ? ObtenerSpriteGloboQ() : ObtenerSpriteGloboIdle();

            if (promptInteractObj != null)
                promptInteractObj.SetActive(jugadorCerca);
        }

        if (jugadorCerca && Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame)
        {
            AbrirDialogo();
        }
    }

    public void AbrirDialogo()
    {
        if (paginas == null || paginas.Count == 0)
            return;

        if (panelDialogoObj == null)
            ConstruirUIEnCanvas();

        if (panelDialogoObj == null)
            return;

        dialogoAbierto = true;
        dialogoAbiertoGlobal = true;
        indicePagina = 0;

        if (promptInteractObj != null)
            promptInteractObj.SetActive(false);

        panelDialogoObj.transform.SetAsLastSibling();
        panelDialogoObj.SetActive(true);
        ActualizarPaginaUI();
        ReproducirSonidoDialogo();

        Time.timeScale = 0f;
    }

    public void AvanzarOCerrarDialogo()
    {
        if (!dialogoAbierto) return;

        if (indicePagina + 1 < paginas.Count)
        {
            indicePagina++;
            ActualizarPaginaUI();
            ReproducirSonidoDialogo();
        }
        else
        {
            CerrarDialogo();
        }
    }

    public void CerrarDialogo()
    {
        if (!dialogoAbierto) return;

        dialogoAbierto = false;
        dialogoAbiertoGlobal = false;
        tiempoUltimoCierreGlobal = Time.unscaledTime;

        if (panelDialogoObj != null)
            panelDialogoObj.SetActive(false);

        if (promptInteractObj != null && jugadorCerca)
            promptInteractObj.SetActive(true);

        ReproducirSonidoDialogo();
        Time.timeScale = 1f;
    }

    private void ActualizarPaginaUI()
    {
        if (paginas == null || indicePagina < 0 || indicePagina >= paginas.Count)
            return;

        PaginaDialogo pag = paginas[indicePagina];

        if (textoHablanteUI != null)
            textoHablanteUI.text = nombreNPC;

        if (textoPaginaUI != null)
            textoPaginaUI.text = $"{indicePagina + 1} / {paginas.Count}";

        if (textoNombreMonstruoUI != null)
            textoNombreMonstruoUI.text = pag.nombreMonstruo;

        if (textoEtiquetaUI != null)
            textoEtiquetaUI.text = pag.etiquetaTipo;

        if (fondoEtiquetaUI != null)
            fondoEtiquetaUI.color = pag.colorEtiqueta;

        if (textoCuerpoUI != null)
            textoCuerpoUI.text = pag.texto;

        if (imagenRetratoUI != null)
        {
            imagenRetratoUI.sprite = pag.imagenMonstruo;
            imagenRetratoUI.enabled = pag.imagenMonstruo != null;
            imagenRetratoUI.rectTransform.localScale = Vector3.one;
        }

        if (textoBotonAccionUI != null)
        {
            bool esUltima = (indicePagina + 1 >= paginas.Count);
            textoBotonAccionUI.text = esUltima ? "[Q] CERRAR" : "[Q] SIGUIENTE ▶";
        }
    }

    // =========================================================================
    // CONTENIDO POR NIVEL (MONSTRUO + SPRITE REAL DE LA ESCENA)
    // =========================================================================
    private void ConfigurarContenidoPorNivel(int nivel)
    {
        paginas.Clear();

        if (nivel == 1)
        {
            Sprite sprMerlot = BuscarSpriteMerlot();
            paginas.Add(new PaginaDialogo
            {
                nombreMonstruo = "UVA MERLOT",
                etiquetaTipo = "ATAQUE A DISTANCIA",
                colorEtiqueta = new Color(0.56f, 0.16f, 0.72f, 0.95f),
                imagenMonstruo = sprMerlot,
                texto = "¡Bienvenido al viñedo, guardián!\n\n" +
                        "Aquí te enfrentarás a las <color=#E4A6FF><b>Uvas Merlot</b></color>. Patrullan el camino y, en cuanto te ven cerca, inflan sus cachetes para escupirte <color=#FFE880><b>semillas doradas</b></color>."
            });
            paginas.Add(new PaginaDialogo
            {
                nombreMonstruo = "UVA MERLOT",
                etiquetaTipo = "CONSEJO DE COMBATE",
                colorEtiqueta = new Color(0.20f, 0.58f, 0.34f, 0.95f),
                imagenMonstruo = sprMerlot,
                texto = "• Dispara corchos con <color=#FFE880><b>[Clic Izq.]</b></color> o <color=#FFE880><b>[F]</b></color> para derrotarlas (3 impactos).\n" +
                        "• También puedes <color=#98FFAF><b>saltar sobre su cabeza</b></color> para aplastarlas y rebotar.\n" +
                        "• ¡Derrota a todas las que puedas para sumar puntos hacia la Medalla Final!"
            });
        }
        else if (nivel == 2)
        {
            Sprite sprCabSau = BuscarSpriteCabSau();
            paginas.Add(new PaginaDialogo
            {
                nombreMonstruo = "UVA CAB. SAU",
                etiquetaTipo = "EMBESTIDA FEROZ",
                colorEtiqueta = new Color(0.76f, 0.12f, 0.24f, 0.95f),
                imagenMonstruo = sprCabSau,
                texto = "¡Cuidado en las instalaciones de la bodega!\n\n" +
                        "Las <color=#FF7E94><b>Uvas Cabernet Sauvignon (Cab. Sau)</b></color> caminan tranquilas, pero al verte entran en <color=#FF5A6E><b>Modo Furia</b></color> y embisten corriendo a toda velocidad."
            });
            paginas.Add(new PaginaDialogo
            {
                nombreMonstruo = "UVA CAB. SAU",
                etiquetaTipo = "CONSEJO DE COMBATE",
                colorEtiqueta = new Color(0.20f, 0.58f, 0.34f, 0.95f),
                imagenMonstruo = sprCabSau,
                texto = "• Frena su carga disparando corchos o <color=#98FFAF><b>sáltales encima</b></color> (les hace doble daño).\n" +
                        "• Usa las escaleras con <color=#FFE880><b>[W / ↑]</b></color> para subir a los pisos altos.\n" +
                        "• ¡No caigas en los charcos verdes de ácido fermentado!"
            });
        }
        else if (nivel == 3)
        {
            Sprite sprNebbiolo = BuscarSpriteNebbiolo();
            paginas.Add(new PaginaDialogo
            {
                nombreMonstruo = "UVA NEBBIOLO",
                etiquetaTipo = "EXPLOSIVO TÓXICO",
                colorEtiqueta = new Color(0.32f, 0.64f, 0.14f, 0.95f),
                imagenMonstruo = sprNebbiolo,
                texto = "¡Has llegado a La Cava Subterránea!\n\n" +
                        "Las <color=#B4FF66><b>Uvas Nebbiolo</b></color> son explosivas: si te acercas demasiado se hinchan con gas verde y <color=#9CFF4D><b>EXPLOTAN</b></color> lanzando gotas y dejando charcos de ácido en el piso."
            });
            paginas.Add(new PaginaDialogo
            {
                nombreMonstruo = "UVA NEBBIOLO",
                etiquetaTipo = "ESTRATEGIA EN LA CAVA",
                colorEtiqueta = new Color(0.20f, 0.58f, 0.34f, 0.95f),
                imagenMonstruo = sprNebbiolo,
                texto = "• ¡No les saltes encima! Elimínalas <color=#FFE880><b>desde lejos con corchazos</b></color> antes de que se hinchen.\n" +
                        "• Reúne los <color=#98FFAF><b>5 pedazos de la Botella Sagrada</b></color> para poder cruzar el altar final.\n" +
                        "• Enciende los faroles verdes: son tus <color=#FFE880><b>Checkpoints</b></color>."
            });
        }
        else
        {
            Sprite sprBoss = BuscarSpriteWineMonster();
            paginas.Add(new PaginaDialogo
            {
                nombreMonstruo = "WINE MONSTER",
                etiquetaTipo = "JEFE FINAL • 3000 HP",
                colorEtiqueta = new Color(0.68f, 0.06f, 0.20f, 0.96f),
                imagenMonstruo = sprBoss,
                texto = "¡Alto ahí, campeón! Tras este paso te espera el temible <color=#FF6B85><b>Wine Monster</b></color>.\n\n" +
                        "• <color=#FFE880><b>Fase I:</b></color> Embiste como una ola gigante por el suelo (¡sube a las plataformas para esquivarlo!) e invoca uvas. Cada <color=#98FFAF><b>6 uvas invocadas derrotadas</b></color> aparece un Corazón ♥."
            });
            paginas.Add(new PaginaDialogo
            {
                nombreMonstruo = "WINE MONSTER",
                etiquetaTipo = "FASE II Y TUS 2 SÚPERS",
                colorEtiqueta = new Color(0.84f, 0.56f, 0.10f, 0.96f),
                imagenMonstruo = sprBoss,
                texto = "• <color=#FF6B85><b>Fase II (≤ 50% HP):</b></color> Entra en Furia Carmesí y dispara <color=#FF8899><b>Chorros de Vino</b></color> que alcanzan las plataformas.\n" +
                        "• Al llenar tu barra al <color=#FFE880><b>100%</b></color>, desata tus Súpers:\n" +
                        "  <color=#FFE880><b>[Q / Clic Der.]</b></color> Botella Explosiva  |  <color=#FFF3B0><b>[E]</b></color> Rayo de Vino Espumoso."
            });
        }
    }

    private Sprite BuscarSpriteMerlot()
    {
        MerlotGrapeEnemy e = FindAnyObjectByType<MerlotGrapeEnemy>();
        if (e != null)
        {
            if (e.idleSprites != null && e.idleSprites.Length > 0 && e.idleSprites[0] != null)
                return e.idleSprites[0];
            SpriteRenderer sr = e.GetComponent<SpriteRenderer>();
            if (sr != null && sr.sprite != null) return sr.sprite;
        }
        return null;
    }

    private Sprite BuscarSpriteCabSau()
    {
        EnemigoCabSau e = FindAnyObjectByType<EnemigoCabSau>();
        if (e != null)
        {
            if (e.spriteAlertaFuria != null) return e.spriteAlertaFuria;
            if (e.spritesPatrulla != null && e.spritesPatrulla.Length > 0 && e.spritesPatrulla[0] != null)
                return e.spritesPatrulla[0];
            SpriteRenderer sr = e.GetComponent<SpriteRenderer>();
            if (sr != null && sr.sprite != null) return sr.sprite;
        }
        return null;
    }

    private Sprite BuscarSpriteNebbiolo()
    {
        EnemigoNebbiolo e = FindAnyObjectByType<EnemigoNebbiolo>();
        if (e != null)
        {
            if (e.spriteIdle != null) return e.spriteIdle;
            SpriteRenderer sr = e.GetComponent<SpriteRenderer>();
            if (sr != null && sr.sprite != null) return sr.sprite;
        }
        return null;
    }

    private Sprite BuscarSpriteWineMonster()
    {
        JefeWineMonster boss = FindAnyObjectByType<JefeWineMonster>();
        if (boss != null)
        {
            if (boss.spritesIdleMovimiento != null && boss.spritesIdleMovimiento.Length > 0 && boss.spritesIdleMovimiento[0] != null)
                return boss.spritesIdleMovimiento[0];
            SpriteRenderer sr = boss.GetComponent<SpriteRenderer>();
            if (sr != null && sr.sprite != null) return sr.sprite;
        }
        return null;
    }

    // =========================================================================
    // CONSTRUCCIÓN DE LA INTERFAZ DE DIÁLOGO EN EL CANVAS
    // =========================================================================
    private void ConstruirUIEnCanvas()
    {
        Canvas canvas = FindAnyObjectByType<Canvas>();
        if (canvas == null) return;

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        // 1. Aviso inferior discreto "Presiona [Q] para hablar con Don Cepa"
        promptInteractObj = new GameObject("GuiaPromptInteract", typeof(RectTransform), typeof(Image));
        promptInteractObj.transform.SetParent(canvas.transform, false);

        RectTransform prt = promptInteractObj.GetComponent<RectTransform>();
        prt.anchorMin = new Vector2(0.5f, 0f);
        prt.anchorMax = new Vector2(0.5f, 0f);
        prt.pivot = new Vector2(0.5f, 0f);
        prt.anchoredPosition = new Vector2(0f, 18f);
        prt.sizeDelta = new Vector2(360f, 34f);

        Image pBg = promptInteractObj.GetComponent<Image>();
        pBg.color = new Color(0.12f, 0.04f, 0.14f, 0.88f);
        pBg.raycastTarget = false;

        GameObject pTxtObj = new GameObject("PromptText", typeof(RectTransform), typeof(Text));
        pTxtObj.transform.SetParent(promptInteractObj.transform, false);
        RectTransform ptrt = pTxtObj.GetComponent<RectTransform>();
        ptrt.anchorMin = Vector2.zero;
        ptrt.anchorMax = Vector2.one;
        ptrt.offsetMin = new Vector2(10f, 2f);
        ptrt.offsetMax = new Vector2(-10f, -2f);

        Text pTxt = pTxtObj.GetComponent<Text>();
        pTxt.font = font;
        pTxt.fontStyle = FontStyle.Bold;
        pTxt.alignment = TextAnchor.MiddleCenter;
        pTxt.supportRichText = true;
        pTxt.resizeTextForBestFit = true;
        pTxt.resizeTextMinSize = 10;
        pTxt.resizeTextMaxSize = 14;
        pTxt.color = new Color(0.98f, 0.94f, 0.84f, 1f);
        pTxt.text = "Presiona <color=#FFE468><b>[Q]</b></color> para hablar con Don Cepa";
        pTxt.raycastTarget = false;

        promptInteractObj.SetActive(false);

        // 2. Panel de Diálogo RPG completo con imagen del monstruo
        panelDialogoObj = new GameObject("GuiaDialogoPanel", typeof(RectTransform), typeof(Image));
        panelDialogoObj.transform.SetParent(canvas.transform, false);

        RectTransform panelRt = panelDialogoObj.GetComponent<RectTransform>();
        panelRt.anchorMin = Vector2.zero;
        panelRt.anchorMax = Vector2.one;
        panelRt.offsetMin = Vector2.zero;
        panelRt.offsetMax = Vector2.zero;

        Image dimBg = panelDialogoObj.GetComponent<Image>();
        dimBg.color = new Color(0.03f, 0.01f, 0.05f, 0.56f);

        // Marco exterior dorado
        GameObject borderObj = new GameObject("DialogoMarco", typeof(RectTransform), typeof(Image));
        borderObj.transform.SetParent(panelDialogoObj.transform, false);
        RectTransform brt = borderObj.GetComponent<RectTransform>();
        brt.anchorMin = new Vector2(0.5f, 0.5f);
        brt.anchorMax = new Vector2(0.5f, 0.5f);
        brt.pivot = new Vector2(0.5f, 0.5f);
        brt.anchoredPosition = new Vector2(0f, -10f);
        brt.sizeDelta = new Vector2(710f, 250f);
        borderObj.GetComponent<Image>().color = new Color(0.84f, 0.62f, 0.24f, 1f);

        // Fondo interior vino oscuro
        GameObject innerObj = new GameObject("DialogoFondo", typeof(RectTransform), typeof(Image));
        innerObj.transform.SetParent(borderObj.transform, false);
        RectTransform irt = innerObj.GetComponent<RectTransform>();
        irt.anchorMin = Vector2.zero;
        irt.anchorMax = Vector2.one;
        irt.offsetMin = new Vector2(5f, 5f);
        irt.offsetMax = new Vector2(-5f, -5f);
        innerObj.GetComponent<Image>().color = new Color(0.11f, 0.04f, 0.13f, 0.97f);

        // --- COLUMNA IZQUIERDA: TARJETA DEL MONSTRUO ---
        GameObject cardObj = new GameObject("TarjetaMonstruo", typeof(RectTransform), typeof(Image));
        cardObj.transform.SetParent(innerObj.transform, false);
        RectTransform crt = cardObj.GetComponent<RectTransform>();
        crt.anchorMin = new Vector2(0f, 0f);
        crt.anchorMax = new Vector2(0f, 1f);
        crt.pivot = new Vector2(0f, 0.5f);
        crt.anchoredPosition = new Vector2(14f, 0f);
        crt.sizeDelta = new Vector2(190f, -24f);
        cardObj.GetComponent<Image>().color = new Color(0.18f, 0.08f, 0.22f, 0.95f);

        // Retrato del monstruo (sprite real)
        GameObject portraitObj = new GameObject("RetratoMonstruo", typeof(RectTransform), typeof(Image));
        portraitObj.transform.SetParent(cardObj.transform, false);
        RectTransform portRt = portraitObj.GetComponent<RectTransform>();
        portRt.anchorMin = new Vector2(0.08f, 0.28f);
        portRt.anchorMax = new Vector2(0.92f, 0.94f);
        portRt.offsetMin = Vector2.zero;
        portRt.offsetMax = Vector2.zero;
        imagenRetratoUI = portraitObj.GetComponent<Image>();
        imagenRetratoUI.preserveAspect = true;
        imagenRetratoUI.raycastTarget = false;

        // Nombre del monstruo debajo del retrato
        GameObject mNameObj = new GameObject("NombreMonstruo", typeof(RectTransform), typeof(Text));
        mNameObj.transform.SetParent(cardObj.transform, false);
        RectTransform mnRt = mNameObj.GetComponent<RectTransform>();
        mnRt.anchorMin = new Vector2(0.04f, 0.14f);
        mnRt.anchorMax = new Vector2(0.96f, 0.28f);
        mnRt.offsetMin = Vector2.zero;
        mnRt.offsetMax = Vector2.zero;
        textoNombreMonstruoUI = mNameObj.GetComponent<Text>();
        textoNombreMonstruoUI.font = font;
        textoNombreMonstruoUI.fontStyle = FontStyle.Bold;
        textoNombreMonstruoUI.alignment = TextAnchor.MiddleCenter;
        textoNombreMonstruoUI.resizeTextForBestFit = true;
        textoNombreMonstruoUI.resizeTextMinSize = 11;
        textoNombreMonstruoUI.resizeTextMaxSize = 15;
        textoNombreMonstruoUI.color = new Color(1.0f, 0.90f, 0.45f, 1f);

        // Etiqueta de tipo/peligro
        GameObject tagObj = new GameObject("EtiquetaTipo", typeof(RectTransform), typeof(Image));
        tagObj.transform.SetParent(cardObj.transform, false);
        RectTransform tagRt = tagObj.GetComponent<RectTransform>();
        tagRt.anchorMin = new Vector2(0.06f, 0.03f);
        tagRt.anchorMax = new Vector2(0.94f, 0.14f);
        tagRt.offsetMin = Vector2.zero;
        tagRt.offsetMax = Vector2.zero;
        fondoEtiquetaUI = tagObj.GetComponent<Image>();
        fondoEtiquetaUI.color = new Color(0.55f, 0.15f, 0.65f, 0.95f);

        GameObject tagTxtObj = new GameObject("EtiquetaTexto", typeof(RectTransform), typeof(Text));
        tagTxtObj.transform.SetParent(tagObj.transform, false);
        RectTransform ttRt = tagTxtObj.GetComponent<RectTransform>();
        ttRt.anchorMin = Vector2.zero;
        ttRt.anchorMax = Vector2.one;
        ttRt.offsetMin = new Vector2(4f, 1f);
        ttRt.offsetMax = new Vector2(-4f, -1f);
        textoEtiquetaUI = tagTxtObj.GetComponent<Text>();
        textoEtiquetaUI.font = font;
        textoEtiquetaUI.fontStyle = FontStyle.Bold;
        textoEtiquetaUI.alignment = TextAnchor.MiddleCenter;
        textoEtiquetaUI.resizeTextForBestFit = true;
        textoEtiquetaUI.resizeTextMinSize = 8;
        textoEtiquetaUI.resizeTextMaxSize = 11;
        textoEtiquetaUI.color = Color.white;

        // --- COLUMNA DERECHA: ENCABEZADO + TEXTO + BOTÓN ---
        GameObject rightObj = new GameObject("ColumnaTexto", typeof(RectTransform));
        rightObj.transform.SetParent(innerObj.transform, false);
        RectTransform rrt = rightObj.GetComponent<RectTransform>();
        rrt.anchorMin = Vector2.zero;
        rrt.anchorMax = Vector2.one;
        rrt.offsetMin = new Vector2(218f, 12f);
        rrt.offsetMax = new Vector2(-16f, -12f);

        // Encabezado del hablante
        GameObject spkObj = new GameObject("NombreHablante", typeof(RectTransform), typeof(Text));
        spkObj.transform.SetParent(rightObj.transform, false);
        RectTransform spkRt = spkObj.GetComponent<RectTransform>();
        spkRt.anchorMin = new Vector2(0f, 0.84f);
        spkRt.anchorMax = new Vector2(0.82f, 1f);
        spkRt.offsetMin = Vector2.zero;
        spkRt.offsetMax = Vector2.zero;
        textoHablanteUI = spkObj.GetComponent<Text>();
        textoHablanteUI.font = font;
        textoHablanteUI.fontStyle = FontStyle.Bold;
        textoHablanteUI.alignment = TextAnchor.MiddleLeft;
        textoHablanteUI.resizeTextForBestFit = true;
        textoHablanteUI.resizeTextMinSize = 11;
        textoHablanteUI.resizeTextMaxSize = 15;
        textoHablanteUI.color = new Color(1.0f, 0.85f, 0.42f, 1f);

        // Indicador de página (1 / 2)
        GameObject pgObj = new GameObject("IndicadorPagina", typeof(RectTransform), typeof(Text));
        pgObj.transform.SetParent(rightObj.transform, false);
        RectTransform pgRt = pgObj.GetComponent<RectTransform>();
        pgRt.anchorMin = new Vector2(0.82f, 0.84f);
        pgRt.anchorMax = new Vector2(1f, 1f);
        pgRt.offsetMin = Vector2.zero;
        pgRt.offsetMax = Vector2.zero;
        textoPaginaUI = pgObj.GetComponent<Text>();
        textoPaginaUI.font = font;
        textoPaginaUI.fontStyle = FontStyle.Bold;
        textoPaginaUI.alignment = TextAnchor.MiddleRight;
        textoPaginaUI.fontSize = 13;
        textoPaginaUI.color = new Color(0.82f, 0.76f, 0.88f, 0.9f);

        // Línea divisoria dorada sutil
        GameObject sepObj = new GameObject("LineaDivisoria", typeof(RectTransform), typeof(Image));
        sepObj.transform.SetParent(rightObj.transform, false);
        RectTransform sepRt = sepObj.GetComponent<RectTransform>();
        sepRt.anchorMin = new Vector2(0f, 0.815f);
        sepRt.anchorMax = new Vector2(1f, 0.825f);
        sepRt.offsetMin = Vector2.zero;
        sepRt.offsetMax = Vector2.zero;
        sepObj.GetComponent<Image>().color = new Color(0.84f, 0.62f, 0.24f, 0.55f);

        // Cuerpo principal del diálogo
        GameObject bodyObj = new GameObject("TextoDialogo", typeof(RectTransform), typeof(Text));
        bodyObj.transform.SetParent(rightObj.transform, false);
        RectTransform bodyRt = bodyObj.GetComponent<RectTransform>();
        bodyRt.anchorMin = new Vector2(0f, 0.20f);
        bodyRt.anchorMax = new Vector2(1f, 0.79f);
        bodyRt.offsetMin = Vector2.zero;
        bodyRt.offsetMax = Vector2.zero;
        textoCuerpoUI = bodyObj.GetComponent<Text>();
        textoCuerpoUI.font = font;
        textoCuerpoUI.fontSize = 14;
        textoCuerpoUI.alignment = TextAnchor.UpperLeft;
        textoCuerpoUI.supportRichText = true;
        textoCuerpoUI.resizeTextForBestFit = true;
        textoCuerpoUI.resizeTextMinSize = 11;
        textoCuerpoUI.resizeTextMaxSize = 15;
        textoCuerpoUI.lineSpacing = 1.2f;
        textoCuerpoUI.color = new Color(0.97f, 0.94f, 0.90f, 1f);

        // Pie izquierdo con ayuda de tecla Esc
        GameObject hintObj = new GameObject("HintCerrar", typeof(RectTransform), typeof(Text));
        hintObj.transform.SetParent(rightObj.transform, false);
        RectTransform hintRt = hintObj.GetComponent<RectTransform>();
        hintRt.anchorMin = new Vector2(0f, 0f);
        hintRt.anchorMax = new Vector2(0.55f, 0.16f);
        hintRt.offsetMin = Vector2.zero;
        hintRt.offsetMax = Vector2.zero;
        Text hintTxt = hintObj.GetComponent<Text>();
        hintTxt.font = font;
        hintTxt.fontSize = 11;
        hintTxt.alignment = TextAnchor.MiddleLeft;
        hintTxt.color = new Color(0.75f, 0.70f, 0.80f, 0.85f);
        hintTxt.text = "[Esc] Salir del diálogo";

        // Botón Siguiente / Cerrar (también clickeable con mouse)
        GameObject btnObj = new GameObject("BotonSiguienteDialogo", typeof(RectTransform), typeof(Image), typeof(Button));
        btnObj.transform.SetParent(rightObj.transform, false);
        RectTransform btnRt = btnObj.GetComponent<RectTransform>();
        btnRt.anchorMin = new Vector2(0.58f, 0f);
        btnRt.anchorMax = new Vector2(1f, 0.17f);
        btnRt.offsetMin = Vector2.zero;
        btnRt.offsetMax = Vector2.zero;

        Image btnImg = btnObj.GetComponent<Image>();
        btnImg.color = new Color(0.56f, 0.12f, 0.24f, 1f);

        Button btn = btnObj.GetComponent<Button>();
        btn.onClick.AddListener(AvanzarOCerrarDialogo);

        GameObject btnTxtObj = new GameObject("TextoBoton", typeof(RectTransform), typeof(Text));
        btnTxtObj.transform.SetParent(btnObj.transform, false);
        RectTransform btRt = btnTxtObj.GetComponent<RectTransform>();
        btRt.anchorMin = Vector2.zero;
        btRt.anchorMax = Vector2.one;
        btRt.offsetMin = new Vector2(6f, 2f);
        btRt.offsetMax = new Vector2(-6f, -2f);
        textoBotonAccionUI = btnTxtObj.GetComponent<Text>();
        textoBotonAccionUI.font = font;
        textoBotonAccionUI.fontStyle = FontStyle.Bold;
        textoBotonAccionUI.alignment = TextAnchor.MiddleCenter;
        textoBotonAccionUI.resizeTextForBestFit = true;
        textoBotonAccionUI.resizeTextMinSize = 10;
        textoBotonAccionUI.resizeTextMaxSize = 13;
        textoBotonAccionUI.color = new Color(1.0f, 0.94f, 0.68f, 1f);

        panelDialogoObj.SetActive(false);
    }

    private void BuscarJugador()
    {
        GameObject ch = GameObject.Find("Character");
        if (ch != null)
        {
            playerTransform = ch.transform;
            return;
        }
        MovimientoJugador mov = FindAnyObjectByType<MovimientoJugador>();
        if (mov != null) playerTransform = mov.transform;
    }

    // =========================================================================
    // SPRITES PIXEL-ART DEL MONITO GUÍA ("DON CEPA") Y GLOBOS DE DIÁLOGO
    // =========================================================================
    private static Sprite ObtenerSpriteNPC()
    {
        if (cachedNpcSprite != null) return cachedNpcSprite;

        const int w = 26;
        const int h = 34;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;

        Color clear = Color.clear;
        Color outline = new Color(0.12f, 0.06f, 0.09f, 1f);
        Color hatStraw = new Color(0.84f, 0.65f, 0.30f, 1f);
        Color hatDark = new Color(0.62f, 0.44f, 0.18f, 1f);
        Color hatBand = new Color(0.58f, 0.10f, 0.24f, 1f);
        Color skin = new Color(0.96f, 0.78f, 0.62f, 1f);
        Color beard = new Color(0.95f, 0.94f, 0.96f, 1f);
        Color beardShade = new Color(0.76f, 0.74f, 0.80f, 1f);
        Color vestWine = new Color(0.54f, 0.12f, 0.26f, 1f);
        Color vestDark = new Color(0.36f, 0.07f, 0.18f, 1f);
        Color shirtCream = new Color(0.96f, 0.91f, 0.78f, 1f);
        Color goldButton = new Color(1.0f, 0.84f, 0.24f, 1f);
        Color pants = new Color(0.24f, 0.17f, 0.22f, 1f);
        Color boots = new Color(0.32f, 0.18f, 0.10f, 1f);
        Color staffWood = new Color(0.56f, 0.34f, 0.16f, 1f);
        Color lanternGlow = new Color(1.0f, 0.92f, 0.45f, 1f);

        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                tex.SetPixel(x, y, clear);

        void RectFill(int x0, int y0, int x1, int y1, Color c)
        {
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                    if (x >= 0 && x < w && y >= 0 && y < h)
                        tex.SetPixel(x, y, c);
        }

        // Botas y piernas
        RectFill(6, 1, 10, 4, boots);
        RectFill(13, 1, 17, 4, boots);
        RectFill(7, 5, 10, 9, pants);
        RectFill(13, 5, 16, 9, pants);

        // Torso: chaleco de vinicultor color vino + camisa crema + botones dorados
        RectFill(6, 9, 17, 18, vestWine);
        RectFill(6, 9, 7, 17, vestDark);
        RectFill(10, 10, 13, 18, shirtCream);
        RectFill(11, 12, 12, 12, goldButton);
        RectFill(11, 15, 12, 15, goldButton);
        // Cinturón
        RectFill(6, 9, 17, 10, boots);
        RectFill(11, 9, 12, 10, goldButton);

        // Brazos
        RectFill(4, 12, 6, 16, shirtCream);
        RectFill(17, 12, 19, 16, shirtCream);
        RectFill(19, 13, 20, 15, skin);

        // Cabeza, ojos amigables y barba blanca de sabio
        RectFill(7, 18, 16, 25, skin);
        RectFill(7, 16, 16, 20, beard);
        RectFill(8, 15, 15, 17, beard);
        RectFill(9, 14, 14, 15, beardShade);
        // Ojos
        RectFill(10, 22, 10, 23, outline);
        RectFill(14, 22, 14, 23, outline);

        // Sombrero de viñedo con banda color vino
        RectFill(3, 25, 20, 26, hatDark);
        RectFill(4, 26, 19, 27, hatStraw);
        RectFill(6, 27, 17, 28, hatBand);
        RectFill(7, 29, 16, 31, hatStraw);
        RectFill(8, 32, 15, 32, hatDark);

        // Bastón de madera con farolito dorado en la mano derecha
        RectFill(20, 1, 21, 21, staffWood);
        RectFill(21, 20, 23, 21, staffWood);
        RectFill(21, 16, 24, 19, lanternGlow);
        RectFill(22, 17, 23, 18, Color.white);

        // Contorno automático de 1px alrededor de los píxeles opacos
        Color[,] copy = new Color[w, h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                copy[x, y] = tex.GetPixel(x, y);

        for (int y = 1; y < h - 1; y++)
        {
            for (int x = 1; x < w - 1; x++)
            {
                if (copy[x, y].a > 0.1f) continue;
                bool adj = copy[x - 1, y].a > 0.5f || copy[x + 1, y].a > 0.5f ||
                           copy[x, y - 1].a > 0.5f || copy[x, y + 1].a > 0.5f;
                if (adj) tex.SetPixel(x, y, outline);
            }
        }

        tex.Apply();
        cachedNpcSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 22f);
        return cachedNpcSprite;
    }

    private static Sprite ObtenerSpriteGloboIdle()
    {
        if (cachedBubbleIdleSprite != null) return cachedBubbleIdleSprite;
        cachedBubbleIdleSprite = CrearSpriteGlobo(mostrarQ: false);
        return cachedBubbleIdleSprite;
    }

    private static Sprite ObtenerSpriteGloboQ()
    {
        if (cachedBubbleQSprite != null) return cachedBubbleQSprite;
        cachedBubbleQSprite = CrearSpriteGlobo(mostrarQ: true);
        return cachedBubbleQSprite;
    }

    private static Sprite CrearSpriteGlobo(bool mostrarQ)
    {
        const int w = 22;
        const int h = 18;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;

        Color clear = Color.clear;
        Color outline = new Color(0.14f, 0.05f, 0.12f, 1f);
        Color bg = mostrarQ ? new Color(1.0f, 0.90f, 0.36f, 1f) : new Color(0.98f, 0.95f, 0.88f, 0.95f);
        Color glyph = mostrarQ ? new Color(0.24f, 0.04f, 0.12f, 1f) : new Color(0.42f, 0.16f, 0.36f, 1f);

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                bool body = x >= 2 && x <= 19 && y >= 5 && y <= 15 &&
                            !((x == 2 || x == 19) && (y == 5 || y == 15));
                bool tail = (y == 4 && x >= 9 && x <= 12) || (y == 3 && x >= 10 && x <= 11) || (y == 2 && x == 10);

                if (body || tail)
                {
                    bool edge = (body && (x == 2 || x == 19 || y == 15 || (y == 5 && (x < 9 || x > 12)))) ||
                                (tail && (y == 2 || x == 9 || x == 12));
                    tex.SetPixel(x, y, edge ? outline : bg);
                }
                else
                {
                    tex.SetPixel(x, y, clear);
                }
            }
        }

        if (!mostrarQ)
        {
            // Tres puntitos "..."
            int[] xs = { 6, 10, 14 };
            foreach (int px in xs)
            {
                tex.SetPixel(px, 10, glyph);
                tex.SetPixel(px + 1, 10, glyph);
                tex.SetPixel(px, 9, glyph);
                tex.SetPixel(px + 1, 9, glyph);
            }
        }
        else
        {
            // Letra "Q" en pixel art bien legible en el centro
            string[] qArt =
            {
                ".XXXX.",
                "XX..XX",
                "XX..XX",
                "XX.XXX",
                "XX..XX",
                ".XXXX.",
                "....XX",
            };
            for (int r = 0; r < qArt.Length; r++)
            {
                int py = 13 - r;
                for (int c = 0; c < qArt[r].Length; c++)
                {
                    if (qArt[r][c] == 'X')
                        tex.SetPixel(8 + c, py, glyph);
                }
            }
        }

        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 26f);
    }

    private static Sprite ObtenerSpriteHalo()
    {
        if (cachedHaloSprite != null) return cachedHaloSprite;
        const int size = 32;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float half = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - half + 0.5f) / half;
                float dy = (y - half + 0.5f) / half;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(1f - r);
                tex.SetPixel(x, y, new Color(1f, 0.92f, 0.55f, a * a));
            }
        }
        tex.Apply();
        cachedHaloSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 24f);
        return cachedHaloSprite;
    }

    private static void ReproducirSonidoDialogo()
    {
        if (cachedTalkClip == null)
        {
            const int sr = 44100;
            const float dur = 0.085f;
            int n = Mathf.RoundToInt(sr * dur);
            float[] data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / sr;
                float f = 520f + 220f * (t / dur);
                float env = Mathf.Clamp01(t / 0.008f) * Mathf.Exp(-t * 32f);
                data[i] = Mathf.Sin(2f * Mathf.PI * f * t) * env * 0.35f;
            }
            cachedTalkClip = AudioClip.Create("SFX_DialogoGuia", n, 1, sr, false);
            cachedTalkClip.SetData(data, 0);
        }

        GameObject temp = new GameObject("SFX_GuiaUI");
        AudioSource src = temp.AddComponent<AudioSource>();
        src.clip = cachedTalkClip;
        src.volume = 0.65f;
        src.spatialBlend = 0f;
        src.ignoreListenerPause = true;
        src.Play();
        Destroy(temp, 0.15f);
    }
}
