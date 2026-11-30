using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Singleton persistente ("DontDestroyOnLoad") que administra en tiempo real el volumen de la Música
/// y el volumen de los Sonidos de Personajes / Efectos (SFX) en todo el juego "Grapefall".
/// Guarda y carga ambos valores en PlayerPrefs ("VolumenMusica" y "VolumenSFX") con valor inicial 0.8f,
/// sincroniza automáticamente todos los AudioSource de música y efectos en cada escena y reproduce
/// un sonido procedural suave de prueba ("pop" de corcho) al ajustar la barra de Sonido de Personajes.
/// </summary>
public class GestorAudioJuego : MonoBehaviour
{
    public const string PrefKeyVolumenMusica = "VolumenMusica";
    public const string PrefKeyVolumenSFX = "VolumenSFX";
    public const float VolumenInicialPorDefecto = 0.8f;

    private static GestorAudioJuego instancia;

    public static GestorAudioJuego Instancia => AsegurarInstancia();

    public static float VolumenMusica
    {
        get => PlayerPrefs.GetFloat(PrefKeyVolumenMusica, VolumenInicialPorDefecto);
        set => AsegurarInstancia().EstablecerVolumenMusica(value);
    }

    public static float VolumenSFX
    {
        get => PlayerPrefs.GetFloat(PrefKeyVolumenSFX, VolumenInicialPorDefecto);
        set => AsegurarInstancia().EstablecerVolumenSFX(value, reproducirPrueba: false);
    }

    public static event Action<float> AlCambiarVolumenMusica;
    public static event Action<float> AlCambiarVolumenSFX;

    [Header("Valores Actuales de Volumen (0.0 a 1.0)")]
    [Range(0f, 1f)]
    public float volumenMusicaActual = VolumenInicialPorDefecto;

    [Range(0f, 1f)]
    public float volumenSFXActual = VolumenInicialPorDefecto;

    private AudioSource audioSourcePruebaSFX;
    private AudioClip clipPopCorchoPrueba;
    private float proximoTiempoSonidoPrueba = 0f;
    private float temporizadorSincronizacion = 0f;

    // Registro del volumen base original de cada AudioSource para escalarlo sin perder su mezcla relativa
    private readonly Dictionary<EntityId, float> volumenesBaseAudioSources = new Dictionary<EntityId, float>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void InicializarAlArrancarJuego()
    {
        AsegurarInstancia();
    }

    public static GestorAudioJuego AsegurarInstancia()
    {
        if (instancia != null)
            return instancia;

        instancia = FindAnyObjectByType<GestorAudioJuego>();
        if (instancia == null)
        {
            GameObject go = new GameObject("GestorAudioJuego");
            instancia = go.AddComponent<GestorAudioJuego>();
        }

        return instancia;
    }

    /// <summary>
    /// Devuelve el volumen final de un efecto de sonido (SFX) multiplicado por la preferencia global VolumenSFX.
    /// </summary>
    public static float EscalarVolumenSFX(float volumenBase = 1f)
    {
        return Mathf.Clamp01(volumenBase * VolumenSFX);
    }

    /// <summary>
    /// Devuelve el volumen final de música multiplicado por la preferencia global VolumenMusica.
    /// </summary>
    public static float EscalarVolumenMusica(float volumenBase = 1f)
    {
        return Mathf.Clamp01(volumenBase * VolumenMusica);
    }

    private void Awake()
    {
        if (instancia != null && instancia != this)
        {
            Destroy(gameObject);
            return;
        }

        instancia = this;
        DontDestroyOnLoad(gameObject);

        volumenMusicaActual = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefKeyVolumenMusica, VolumenInicialPorDefecto));
        volumenSFXActual = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefKeyVolumenSFX, VolumenInicialPorDefecto));

        ConfigurarAudioSourcePrueba();
        SceneManager.sceneLoaded -= AlCargarEscena;
        SceneManager.sceneLoaded += AlCargarEscena;
    }

    private void Start()
    {
        AplicarVolumenesATodaLaEscena();
    }

    private void Update()
    {
        // Sincronizar periódicamente por si se instancian enemigos o proyectiles nuevos en tiempo de ejecución
        temporizadorSincronizacion += Time.unscaledDeltaTime;
        if (temporizadorSincronizacion >= 0.45f)
        {
            temporizadorSincronizacion = 0f;
            SincronizarFuentesDeAudioActivas();
        }
    }

    private void OnDestroy()
    {
        if (instancia == this)
        {
            SceneManager.sceneLoaded -= AlCargarEscena;
        }
        if (clipPopCorchoPrueba != null)
        {
            Destroy(clipPopCorchoPrueba);
        }
    }

    private void AlCargarEscena(Scene escena, LoadSceneMode modo)
    {
        AplicarVolumenesATodaLaEscena();
    }

    public void EstablecerVolumenMusica(float nuevoValor, bool guardar = true)
    {
        volumenMusicaActual = Mathf.Clamp01(nuevoValor);
        if (guardar)
        {
            PlayerPrefs.SetFloat(PrefKeyVolumenMusica, volumenMusicaActual);
        }

        AplicarVolumenMusicaEnEscena();
        AlCambiarVolumenMusica?.Invoke(volumenMusicaActual);
    }

    public void EstablecerVolumenSFX(float nuevoValor, bool reproducirPrueba = true, bool guardar = true)
    {
        volumenSFXActual = Mathf.Clamp01(nuevoValor);
        if (guardar)
        {
            PlayerPrefs.SetFloat(PrefKeyVolumenSFX, volumenSFXActual);
        }

        AplicarVolumenSFXEnEscena();
        AlCambiarVolumenSFX?.Invoke(volumenSFXActual);

        if (reproducirPrueba)
        {
            ReproducirSonidoPruebaPopCorcho();
        }
    }

    public void GuardarCambiosEnDisco()
    {
        PlayerPrefs.SetFloat(PrefKeyVolumenMusica, volumenMusicaActual);
        PlayerPrefs.SetFloat(PrefKeyVolumenSFX, volumenSFXActual);
        PlayerPrefs.Save();
    }

    /// <summary>
    /// Reproduce un breve sonido procedural de prueba ("pop" suave de corcho) al arrastrar la barra
    /// de Sonido de Personajes para que el jugador escuche inmediatamente qué tan fuerte quedó.
    /// </summary>
    public void ReproducirSonidoPruebaPopCorcho()
    {
        if (Time.unscaledTime < proximoTiempoSonidoPrueba)
            return;

        if (volumenSFXActual <= 0.005f)
            return;

        proximoTiempoSonidoPrueba = Time.unscaledTime + 0.11f;

        ConfigurarAudioSourcePrueba();
        if (clipPopCorchoPrueba == null)
        {
            clipPopCorchoPrueba = GenerarClipPopCorchoProcedural();
        }

        if (audioSourcePruebaSFX != null && clipPopCorchoPrueba != null)
        {
            audioSourcePruebaSFX.volume = volumenSFXActual;
            audioSourcePruebaSFX.PlayOneShot(clipPopCorchoPrueba, 0.85f);
        }
    }

    public void AplicarVolumenesATodaLaEscena()
    {
        AplicarVolumenMusicaEnEscena();
        AplicarVolumenSFXEnEscena();
        SincronizarFuentesDeAudioActivas();
    }

    private void AplicarVolumenMusicaEnEscena()
    {
        MusicaInicioProcedural[] musicasInicio = FindObjectsByType<MusicaInicioProcedural>();
        for (int i = 0; i < musicasInicio.Length; i++)
        {
            if (musicasInicio[i] != null)
            {
                musicasInicio[i].AplicarMultiplicadorVolumenGlobal(volumenMusicaActual);
            }
        }

        MusicaCinematicaProcedural[] musicasIntro = FindObjectsByType<MusicaCinematicaProcedural>();
        for (int i = 0; i < musicasIntro.Length; i++)
        {
            if (musicasIntro[i] != null)
            {
                musicasIntro[i].AplicarMultiplicadorVolumenGlobal(volumenMusicaActual);
            }
        }

        TitleScreenOpener[] openers = FindObjectsByType<TitleScreenOpener>();
        for (int i = 0; i < openers.Length; i++)
        {
            if (openers[i] != null && openers[i].musicAudioSource != null)
            {
                openers[i].musicAudioSource.volume = openers[i].volumenMusicaChill * volumenMusicaActual;
            }
        }
    }

    private void AplicarVolumenSFXEnEscena()
    {
        SincronizarFuentesDeAudioActivas();
    }

    private void SincronizarFuentesDeAudioActivas()
    {
        AudioSource[] todasLasFuentes = FindObjectsByType<AudioSource>();

        for (int i = 0; i < todasLasFuentes.Length; i++)
        {
            AudioSource src = todasLasFuentes[i];
            if (src == null || src == audioSourcePruebaSFX)
                continue;

            // Si pertenece a MusicaInicioProcedural o MusicaCinematicaProcedural, ellos mismos gestionan su fade-in/out con el multiplicador
            MusicaInicioProcedural musInicio = src.GetComponent<MusicaInicioProcedural>();
            if (musInicio != null && musInicio.audioSourceMusica == src)
                continue;

            MusicaCinematicaProcedural musIntro = src.GetComponent<MusicaCinematicaProcedural>();
            if (musIntro != null && musIntro.audioSourceMusica == src)
                continue;

            EntityId id = src.GetEntityId();
            bool esMusicaEnBucle = src.loop || src.gameObject.name.IndexOf("Music", StringComparison.OrdinalIgnoreCase) >= 0;

            if (esMusicaEnBucle)
            {
                if (!volumenesBaseAudioSources.TryGetValue(id, out float volBaseMus))
                {
                    volBaseMus = src.volume > 0.01f ? src.volume : 0.25f;
                    volumenesBaseAudioSources[id] = volBaseMus;
                }
                src.volume = Mathf.Clamp01(volBaseMus * volumenMusicaActual);
            }
            else
            {
                // Para todos los AudioSources de SFX (jugador, enemigos Merlot, Cab. Sau, proyectiles, meta, botones):
                // PlayOneShot multiplica su parámetro volumeScale por AudioSource.volume, por lo que ajustar
                // src.volume = volumenSFXActual aplica el ajuste global a todos los efectos automáticamente.
                src.volume = volumenSFXActual;
            }
        }
    }

    private void ConfigurarAudioSourcePrueba()
    {
        if (audioSourcePruebaSFX == null)
        {
            audioSourcePruebaSFX = GetComponent<AudioSource>();
            if (audioSourcePruebaSFX == null)
                audioSourcePruebaSFX = gameObject.AddComponent<AudioSource>();
        }

        audioSourcePruebaSFX.playOnAwake = false;
        audioSourcePruebaSFX.loop = false;
        audioSourcePruebaSFX.spatialBlend = 0f;
        audioSourcePruebaSFX.priority = 32;
    }

    private static AudioClip GenerarClipPopCorchoProcedural()
    {
        int sampleRate = 44100;
        float duracion = 0.12f;
        int totalSamples = Mathf.RoundToInt(sampleRate * duracion);
        float[] muestras = new float[totalSamples];

        float fase = 0f;
        for (int i = 0; i < totalSamples; i++)
        {
            float t = (float)i / sampleRate;
            float p = t / duracion;

            // Barrido rápido ascendente tipo "pop" de descorche (280 Hz -> 760 Hz)
            float freq = Mathf.Lerp(280f, 760f, Mathf.Sqrt(p));
            float ataque = Mathf.Clamp01(t / 0.006f);
            float caida = Mathf.Exp(-26f * t);
            float env = ataque * caida;

            fase += 2f * Mathf.PI * freq / sampleRate;
            float seno = Mathf.Sin(fase);
            float arm2 = Mathf.Sin(fase * 1.9f) * 0.28f;

            muestras[i] = Mathf.Clamp((seno + arm2) * env * 0.72f, -0.95f, 0.95f);
        }

        AudioClip clip = AudioClip.Create("SFX_PopCorchoPrueba_16Bit", totalSamples, 1, sampleRate, false);
        clip.SetData(muestras, 0);
        return clip;
    }
}
