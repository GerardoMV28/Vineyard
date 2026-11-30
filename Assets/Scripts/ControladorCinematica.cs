using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;
using UnityEngine.UI;

/// <summary>
/// Controlador de la cinemática inicial "Intro_Grapefall" (3 diapositivas).
/// Mantiene siempre la proporción original de las ilustraciones (Preserve Aspect = true),
/// reproduce música ambiental procedural de 16 bits y ejecuta la transición final de Círculo Negro
/// (Iris Wipe de ~1.4s) antes de cargar "nivel1nocompleto".
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class ControladorCinematica : MonoBehaviour
{
    public const string TextoDiapositiva1 =
        "Un día en el viñedo... Era una tarde tranquila en plena temporada de cosecha, con las vides listas para recogerse.";

    public const string TextoDiapositiva2 =
        "De repente, el cielo se oscureció y comenzó a caer una extraña lluvia ácida sobre todo el cultivo.";

    public const string TextoDiapositiva3 =
        "El ácido corrompió la cosecha. ¡La primera uva mutante despertó y, al verte, comenzó a disparar semillas!";

    [Serializable]
    public class DiapositivaCinematica
    {
        [Tooltip("Arrastra aquí el Sprite / ilustración de esta diapositiva")]
        public Sprite imagen;

        [TextArea(2, 5)]
        [Tooltip("Texto narrativo que se mostrará en TextoNarrador")]
        public string texto;

        [Tooltip("Efecto de sonido o ambiente opcional al entrar en esta diapositiva")]
        public AudioClip audioDiapositiva;

        [HideInInspector]
        public bool cajaDialogoEnParteSuperior = false;
    }

    [Header("Referencias UI de la Cinemática")]
    [Tooltip("UI Image superior/central con Preserve Aspect = true para no deformar las ilustraciones")]
    public Image imagenDiapositiva;

    [Tooltip("Panel estilo RPG 16-bit color vino que contiene el texto y el botón Siguiente")]
    public GameObject cajaDialogo;

    [Tooltip("Componente TextMeshProUGUI (TextoNarrador) en color blanco puro (#FFFFFF) con sombra/contorno negro")]
    public TextMeshProUGUI textoNarrador;

    [Tooltip("Botón 'Siguiente' estilizado como badge retro en la esquina inferior derecha de CajaDialogo")]
    public Button botonSiguiente;

    [Tooltip("Texto dentro de BotonSiguiente")]
    public TextMeshProUGUI textoBotonSiguiente;

    [Tooltip("Botón discreto 'Saltar >>' arriba a la derecha")]
    public Button botonSaltar;

    [Header("Configuración de Diapositivas y Destino")]
    [Tooltip("Nombre de la escena que se cargará al finalizar o saltar la cinemática")]
    public string escenaDestino = "nivel1nocompleto";

    [Tooltip("Lista de las 3 diapositivas de la cinemática inicial")]
    public DiapositivaCinematica[] diapositivas = new DiapositivaCinematica[]
    {
        new DiapositivaCinematica { texto = TextoDiapositiva1 },
        new DiapositivaCinematica { texto = TextoDiapositiva2 },
        new DiapositivaCinematica { texto = TextoDiapositiva3 }
    };

    [Header("Ritmo Pausado, Escritura y Fundido")]
    [Tooltip("Activa el efecto de máquina de escribir progresivo en TextoNarrador")]
    public bool usarEfectoEscritura = true;

    [FormerlySerializedAs("velocidadEscritura")]
    [Tooltip("Segundos entre cada letra del texto narrativo (0.045f para ritmo pausado estilo RPG 16-bit)")]
    [Range(0.01f, 0.10f)]
    public float velocidadTexto = 0.045f;

    [Tooltip("Duración del fundido suave (0.45s) al cambiar de imagen entre diapositivas")]
    [Range(0.10f, 1.0f)]
    public float duracionFundidoImagen = 0.45f;

    [Tooltip("Pausa breve en segundos antes de permitir avanzar a la siguiente diapositiva")]
    [Range(0.15f, 1.2f)]
    public float pausaAntesDeAvanzar = 0.45f;

    [Header("Transición Circular (Iris Wipe) y Música Procedural 16-Bit")]
    [Tooltip("Componente reutilizable de transición de círculo negro cerrándose hacia el centro")]
    public TransicionCirculoNegro transicionCirculoNegro;

    [Tooltip("Duración del cierre de círculo negro (Iris Wipe) antes de cargar la escena destino (~1.4s)")]
    public float duracionIrisWipe = 1.4f;

    [Tooltip("Generador de música ambiental tenue procedural de 16 bits")]
    public MusicaCinematicaProcedural musicaProcedural;

    [Header("Audio SFX")]
    [Tooltip("AudioSource del Canvas para efectos de cambio de diapositiva")]
    public AudioSource audioSource;

    [Tooltip("Sonido opcional al pulsar 'Siguiente' o 'Saltar >>'")]
    public AudioClip sonidoClicBoton;

    [Range(0f, 1f)]
    public float volumenEfectos = 0.75f;

    private int indiceActual = 0;
    private bool cargandoEscena = false;
    private bool escribiendoTexto = false;
    private float tiempoPermitirInteraccion = 0f;
    private string textoCompletoActual = string.Empty;
    private Coroutine rutinaEscritura;
    private Coroutine rutinaTransicionDiapositiva;

    private void Reset()
    {
        InicializarDiapositivasPorDefecto();
        AutoVincularReferenciasUI();
    }

    private void Awake()
    {
        Time.timeScale = 1f;
        AsegurarEventSystem();
        AutoVincularReferenciasUI();
        AsegurarFuenteTMP();

        if (imagenDiapositiva != null)
        {
            imagenDiapositiva.preserveAspect = true;
        }

        if (diapositivas == null || diapositivas.Length == 0)
        {
            InicializarDiapositivasPorDefecto();
        }
        else if (diapositivas.Length > 3)
        {
            // Conservar únicamente las 3 primeras diapositivas (Element 0, Element 1 y Element 2)
            DiapositivaCinematica[] recortadas = new DiapositivaCinematica[3];
            for (int i = 0; i < 3; i++)
            {
                recortadas[i] = diapositivas[i];
            }
            diapositivas = recortadas;
        }

        if (velocidadTexto < 0.03f)
            velocidadTexto = 0.045f;
        if (duracionFundidoImagen < 0.3f)
            duracionFundidoImagen = 0.45f;

        if (botonSiguiente != null)
        {
            botonSiguiente.onClick.RemoveListener(AlPresionarSiguiente);
            botonSiguiente.onClick.AddListener(AlPresionarSiguiente);
        }

        if (botonSaltar != null)
        {
            botonSaltar.onClick.RemoveListener(SaltarCinematica);
            botonSaltar.onClick.AddListener(SaltarCinematica);
        }
    }

    private void Start()
    {
        indiceActual = 0;
        MostrarDiapositiva(indiceActual, esPrimeraDiapositiva: true);
    }

    /// <summary>
    /// Conectado al botón "BotonSiguiente" abajo a la derecha dentro de CajaDialogo.
    /// </summary>
    public void AlPresionarSiguiente()
    {
        if (cargandoEscena)
            return;

        if (Time.unscaledTime < tiempoPermitirInteraccion)
            return;

        ReproducirSonidoClic();

        // Si el efecto de máquina de escribir sigue en curso, completar el texto actual y dar una pausa breve
        if (escribiendoTexto && textoNarrador != null)
        {
            if (rutinaEscritura != null)
                StopCoroutine(rutinaEscritura);

            escribiendoTexto = false;
            textoNarrador.text = textoCompletoActual;
            textoNarrador.maxVisibleCharacters = int.MaxValue;
            tiempoPermitirInteraccion = Time.unscaledTime + Mathf.Max(0.25f, pausaAntesDeAvanzar * 0.75f);
            return;
        }

        if (diapositivas == null || diapositivas.Length == 0)
        {
            IniciarTransicionIrisYCargar();
            return;
        }

        indiceActual++;

        if (indiceActual < diapositivas.Length)
        {
            MostrarDiapositiva(indiceActual, esPrimeraDiapositiva: false);
        }
        else
        {
            IniciarTransicionIrisYCargar();
        }
    }

    /// <summary>
    /// Conectado al botón discreto "BotonSaltar" ("Saltar >>") arriba a la derecha.
    /// </summary>
    public void SaltarCinematica()
    {
        if (cargandoEscena)
            return;

        ReproducirSonidoClic();
        IniciarTransicionIrisYCargar();
    }

    private void MostrarDiapositiva(int indice, bool esPrimeraDiapositiva)
    {
        if (diapositivas == null || indice < 0 || indice >= diapositivas.Length)
            return;

        tiempoPermitirInteraccion = Time.unscaledTime + pausaAntesDeAvanzar;

        if (rutinaTransicionDiapositiva != null)
            StopCoroutine(rutinaTransicionDiapositiva);

        rutinaTransicionDiapositiva = StartCoroutine(TransicionDiapositivaRoutine(indice, esPrimeraDiapositiva));
    }

    private IEnumerator TransicionDiapositivaRoutine(int indice, bool esPrimeraDiapositiva)
    {
        DiapositivaCinematica actual = diapositivas[indice];
        float durFundido = Mathf.Max(0.15f, duracionFundidoImagen);

        if (textoBotonSiguiente != null)
        {
            bool esUltima = (indice == diapositivas.Length - 1);
            textoBotonSiguiente.text = esUltima ? "COMENZAR ▶" : "SIGUIENTE ▶";
        }

        // Si venimos de una diapositiva anterior y hay imagen asignada, hacer un suave fade-out hacia negro antes de revelar la nueva
        if (!esPrimeraDiapositiva && imagenDiapositiva != null && imagenDiapositiva.sprite != null)
        {
            if (rutinaEscritura != null)
                StopCoroutine(rutinaEscritura);
            if (textoNarrador != null)
                textoNarrador.text = string.Empty;

            float mitadFundido = durFundido * 0.45f;
            float tOut = 0f;
            Color colorInicial = imagenDiapositiva.color;
            while (tOut < mitadFundido)
            {
                tOut += Time.unscaledDeltaTime;
                float p = Mathf.Clamp01(tOut / mitadFundido);
                imagenDiapositiva.color = Color.Lerp(colorInicial, new Color(0.15f, 0.12f, 0.18f, 0f), p);
                yield return null;
            }
        }

        ActualizarLayoutParaDiapositiva();

        // 1. Asignar el Sprite de la diapositiva actual conservando su proporción (Preserve Aspect = true)
        if (imagenDiapositiva != null)
        {
            imagenDiapositiva.preserveAspect = true;

            if (actual.imagen != null)
            {
                imagenDiapositiva.sprite = actual.imagen;
                StartCoroutine(AnimarFundidoEntradaImagenRoutine(durFundido));
            }
            else
            {
                imagenDiapositiva.sprite = null;
                imagenDiapositiva.color = new Color(0.08f, 0.04f, 0.11f, 1f);
            }
        }

        // 2. Reproducir audio específico de la diapositiva si fue asignado
        if (actual.audioDiapositiva != null && audioSource != null)
        {
            audioSource.PlayOneShot(actual.audioDiapositiva, volumenEfectos);
        }

        // 3. Iniciar escritura pausada (velocidadTexto = 0.045f) en TextoNarrador
        textoCompletoActual = actual.texto ?? string.Empty;
        if (textoNarrador != null)
        {
            if (rutinaEscritura != null)
                StopCoroutine(rutinaEscritura);

            if (usarEfectoEscritura && gameObject.activeInHierarchy && velocidadTexto > 0f)
            {
                rutinaEscritura = StartCoroutine(EscribirTextoRoutine(textoCompletoActual));
            }
            else
            {
                escribiendoTexto = false;
                textoNarrador.maxVisibleCharacters = int.MaxValue;
                textoNarrador.text = textoCompletoActual;
            }
        }
    }

    private void ActualizarLayoutParaDiapositiva()
    {
        if (cajaDialogo != null)
        {
            RectTransform dialogRect = cajaDialogo.GetComponent<RectTransform>();
            if (dialogRect != null)
            {
                dialogRect.anchorMin = new Vector2(0.06f, 0.04f);
                dialogRect.anchorMax = new Vector2(0.94f, 0.25f);
                dialogRect.offsetMin = Vector2.zero;
                dialogRect.offsetMax = Vector2.zero;
            }
        }

        if (imagenDiapositiva != null)
        {
            imagenDiapositiva.preserveAspect = true;
            RectTransform imgRect = imagenDiapositiva.rectTransform;
            if (imgRect != null)
            {
                imgRect.anchorMin = new Vector2(0.04f, 0.27f);
                imgRect.anchorMax = new Vector2(0.96f, 0.94f);
                imgRect.offsetMin = Vector2.zero;
                imgRect.offsetMax = Vector2.zero;
            }
        }
    }

    private IEnumerator AnimarFundidoEntradaImagenRoutine(float duracion)
    {
        if (imagenDiapositiva == null)
            yield break;

        float t = 0f;
        float dur = Mathf.Max(0.1f, duracion);
        while (t < dur)
        {
            t += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(t / dur);
            float smooth = p * p * (3f - 2f * p);
            imagenDiapositiva.color = new Color(1f, 1f, 1f, smooth);
            yield return null;
        }

        imagenDiapositiva.color = Color.white;
    }

    private IEnumerator EscribirTextoRoutine(string textoCompleto)
    {
        if (textoNarrador == null)
            yield break;

        escribiendoTexto = true;
        textoNarrador.text = textoCompleto;
        textoNarrador.ForceMeshUpdate();

        int totalCaracteres = textoNarrador.textInfo.characterCount;
        if (totalCaracteres <= 0)
            totalCaracteres = textoCompleto.Length;

        textoNarrador.maxVisibleCharacters = 0;

        yield return new WaitForSecondsRealtime(0.12f);

        for (int i = 1; i <= totalCaracteres; i++)
        {
            textoNarrador.maxVisibleCharacters = i;
            yield return new WaitForSecondsRealtime(velocidadTexto);
        }

        textoNarrador.maxVisibleCharacters = int.MaxValue;
        escribiendoTexto = false;
        tiempoPermitirInteraccion = Mathf.Max(tiempoPermitirInteraccion, Time.unscaledTime + pausaAntesDeAvanzar * 0.6f);
    }

    private void IniciarTransicionIrisYCargar()
    {
        if (cargandoEscena)
            return;

        cargandoEscena = true;
        escribiendoTexto = false;

        if (rutinaEscritura != null)
            StopCoroutine(rutinaEscritura);
        if (rutinaTransicionDiapositiva != null)
            StopCoroutine(rutinaTransicionDiapositiva);

        if (botonSiguiente != null)
            botonSiguiente.interactable = false;
        if (botonSaltar != null)
            botonSaltar.interactable = false;

        if (transicionCirculoNegro == null)
        {
            transicionCirculoNegro = TransicionCirculoNegro.ObtenerOCrearEnCanvas(GetComponent<Canvas>());
        }

        if (musicaProcedural == null)
        {
            musicaProcedural = GetComponent<MusicaCinematicaProcedural>() ?? FindAnyObjectByType<MusicaCinematicaProcedural>();
        }

        float durIris = duracionIrisWipe > 0.2f ? duracionIrisWipe : 1.4f;

        if (transicionCirculoNegro != null)
        {
            transicionCirculoNegro.EjecutarCierreCircular(
                alTerminar: CargarEscenaDestinoDirecto,
                alActualizarProgreso: (progreso) =>
                {
                    if (musicaProcedural != null)
                    {
                        musicaProcedural.ActualizarFadeOutConProgreso(progreso);
                    }
                },
                duracionPersonalizada: durIris
            );
        }
        else
        {
            if (musicaProcedural != null)
                musicaProcedural.IniciarFadeOut(durIris);
            CargarEscenaDestinoDirecto();
        }
    }

    private void CargarEscenaDestinoDirecto()
    {
        TitleScreenOpener.OmitirOpenerEnReinicio = true;
        Time.timeScale = 1f;

        string destino = string.IsNullOrWhiteSpace(escenaDestino) ? "nivel1nocompleto" : escenaDestino.Trim();

        if (Application.CanStreamedLevelBeLoaded(destino))
        {
            SceneManager.LoadScene(destino);
            return;
        }

        if (destino == "nivel1nocompleto" && Application.CanStreamedLevelBeLoaded("Nivel1"))
        {
            SceneManager.LoadScene("Nivel1");
            return;
        }

        int nextIdx = SceneManager.GetActiveScene().buildIndex + 1;
        if (nextIdx >= 0 && nextIdx < SceneManager.sceneCountInBuildSettings)
        {
            SceneManager.LoadScene(nextIdx);
        }
        else
        {
            Debug.LogWarning($"[ControladorCinematica] No se pudo encontrar la escena '{destino}' en Build Profiles.");
            cargandoEscena = false;
        }
    }

    private void ReproducirSonidoClic()
    {
        if (sonidoClicBoton != null && audioSource != null)
        {
            audioSource.volume = GestorAudioJuego.VolumenSFX;
            audioSource.PlayOneShot(sonidoClicBoton, volumenEfectos);
        }
    }

    public void InicializarDiapositivasPorDefecto()
    {
        Sprite s0 = (diapositivas != null && diapositivas.Length > 0) ? diapositivas[0]?.imagen : null;
        Sprite s1 = (diapositivas != null && diapositivas.Length > 1) ? diapositivas[1]?.imagen : null;
        Sprite s2 = (diapositivas != null && diapositivas.Length > 2) ? diapositivas[2]?.imagen : null;

        diapositivas = new DiapositivaCinematica[]
        {
            new DiapositivaCinematica
            {
                imagen = s0,
                texto = TextoDiapositiva1
            },
            new DiapositivaCinematica
            {
                imagen = s1,
                texto = TextoDiapositiva2
            },
            new DiapositivaCinematica
            {
                imagen = s2,
                texto = TextoDiapositiva3
            }
        };

        if (string.IsNullOrWhiteSpace(escenaDestino))
        {
            escenaDestino = "nivel1nocompleto";
        }
    }

    private void AutoVincularReferenciasUI()
    {
        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        if (musicaProcedural == null)
            musicaProcedural = GetComponent<MusicaCinematicaProcedural>();

        if (imagenDiapositiva == null)
        {
            Transform t = transform.Find("ImagenDiapositiva");
            if (t != null) imagenDiapositiva = t.GetComponent<Image>();
        }

        if (cajaDialogo == null)
        {
            Transform t = transform.Find("CajaDialogo");
            if (t != null) cajaDialogo = t.gameObject;
        }

        if (textoNarrador == null)
        {
            Transform t = transform.Find("CajaDialogo/TextoNarrador") ?? transform.Find("TextoNarrador");
            if (t != null) textoNarrador = t.GetComponent<TextMeshProUGUI>();
        }

        if (botonSiguiente == null)
        {
            Transform t = transform.Find("CajaDialogo/BotonSiguiente") ?? transform.Find("BotonSiguiente");
            if (t != null) botonSiguiente = t.GetComponent<Button>();
        }

        if (botonSiguiente != null && textoBotonSiguiente == null)
        {
            textoBotonSiguiente = botonSiguiente.GetComponentInChildren<TextMeshProUGUI>();
        }

        if (botonSaltar == null)
        {
            Transform t = transform.Find("BotonSaltar");
            if (t != null) botonSaltar = t.GetComponent<Button>();
        }

        if (transicionCirculoNegro == null)
        {
            Transform t = transform.Find("TransicionCirculoNegro_Overlay");
            if (t != null) transicionCirculoNegro = t.GetComponent<TransicionCirculoNegro>();
        }
    }

    private void AsegurarFuenteTMP()
    {
        TMP_FontAsset fallbackFont = TMP_Settings.defaultFontAsset;
        if (fallbackFont == null)
        {
            Font legacyFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (legacyFont != null)
            {
                fallbackFont = TMP_FontAsset.CreateFontAsset(legacyFont);
            }
        }

        if (fallbackFont == null)
            return;

        TextMeshProUGUI[] todosLosTextos = GetComponentsInChildren<TextMeshProUGUI>(true);
        for (int i = 0; i < todosLosTextos.Length; i++)
        {
            if (todosLosTextos[i] != null && todosLosTextos[i].font == null)
            {
                todosLosTextos[i].font = fallbackFont;
            }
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
}
