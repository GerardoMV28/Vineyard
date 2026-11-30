using System.Collections;
using UnityEngine;

/// <summary>
/// Generador procedural de la banda sonora de la pantalla de título "StartScreen" (16-bit).
/// Sintetiza por código en tiempo de ejecución una melodía misteriosa, tenebrosa y tranquila a la vez
/// (arpegios lentos en Do menor / Sol menor con tensión armónica de sintetizador 16-bit y un pad ambiental
/// nocturno muy suave a volumen bajo ~0.20) que capta el peligro de la lluvia ácida nocturna en el viñedo.
/// Incluye fade-out rápido o sincronizado con la transición de Círculo Negro (Iris Wipe) hacia Intro_Grapefall.
/// </summary>
public class MusicaInicioProcedural : MonoBehaviour
{
    [Header("Configuración de Banda Sonora 16-Bit (Tenebrosa y Tranquila)")]
    [Tooltip("Volumen base de la melodía misteriosa y tranquila (~0.20 recomendado)")]
    [Range(0f, 1f)]
    public float volumenBase = 0.20f;

    [Tooltip("Duración del fade-in suave al abrir la pantalla de inicio")]
    public float duracionFadeIn = 1.4f;

    [Tooltip("Reproducir automáticamente en bucle al iniciar StartScreen")]
    public bool reproducirAlIniciar = true;

    [Tooltip("Clip de audio personalizado opcional (si se deja vacío, genera la melodía 16-bit proceduralmente)")]
    public AudioClip clipPersonalizado;

    [Tooltip("AudioSource dedicado a la música de la pantalla de inicio")]
    public AudioSource audioSourceMusica;

    private AudioClip clipProcedural;
    private bool haciendoFadeOut = false;
    private float factorFadeInActual = 1f;
    private float multiplicadorGlobalMusica = 0.8f;

    public float VolumenEfectivo => volumenBase * multiplicadorGlobalMusica;

    private void Awake()
    {
        multiplicadorGlobalMusica = GestorAudioJuego.VolumenMusica;
        ConfigurarAudioSource();
        if (clipPersonalizado == null)
        {
            GenerarMelodiaTenebrosaTranquila16Bit();
        }
    }

    private void OnEnable()
    {
        GestorAudioJuego.AlCambiarVolumenMusica += AplicarMultiplicadorVolumenGlobal;
    }

    private void OnDisable()
    {
        GestorAudioJuego.AlCambiarVolumenMusica -= AplicarMultiplicadorVolumenGlobal;
    }

    public void AplicarMultiplicadorVolumenGlobal(float nuevoMultiplicador)
    {
        multiplicadorGlobalMusica = Mathf.Clamp01(nuevoMultiplicador);
        if (!haciendoFadeOut && audioSourceMusica != null)
        {
            audioSourceMusica.volume = VolumenEfectivo * factorFadeInActual;
        }
    }

    private void Start()
    {
        AudioClip clipAUsar = clipPersonalizado != null ? clipPersonalizado : clipProcedural;
        if (reproducirAlIniciar && audioSourceMusica != null && clipAUsar != null)
        {
            audioSourceMusica.clip = clipAUsar;
            audioSourceMusica.loop = true;
            audioSourceMusica.volume = 0f;
            audioSourceMusica.Play();
            StartCoroutine(FadeInRoutine());
        }
    }

    private void ConfigurarAudioSource()
    {
        if (audioSourceMusica == null)
        {
            AudioSource[] sources = GetComponents<AudioSource>();
            if (sources != null && sources.Length > 1)
            {
                audioSourceMusica = sources[1];
            }
            else
            {
                audioSourceMusica = gameObject.AddComponent<AudioSource>();
            }
        }

        audioSourceMusica.playOnAwake = false;
        audioSourceMusica.loop = true;
        audioSourceMusica.spatialBlend = 0f;
        audioSourceMusica.priority = 64;
    }

    /// <summary>
    /// Sintetiza un bucle de 16 segundos en estilo 16-bit nocturno (SNES / Castlevania / Chrono Trigger oscuro):
    /// - Pad ambiental profundo y tranquilo en Do menor / Labmaj7#11 / Fm9 / G7b9
    /// - Arpegios lentos y menores de sintetizador 16-bit con intervalos de segunda menor y quinta disminuida
    ///   que evocan las gotas de lluvia ácida cayendo en la penumbra del viñedo.
    /// </summary>
    private void GenerarMelodiaTenebrosaTranquila16Bit()
    {
        if (clipProcedural != null)
            return;

        int sampleRate = 44100;
        float duracionLoop = 16.0f; // 4 compases lentos de 4.0s cada uno
        int totalSamples = Mathf.RoundToInt(sampleRate * duracionLoop);
        float[] muestras = new float[totalSamples];

        // Progresión menor misteriosa, oscura pero serena (Cm(add9) -> Abmaj7(#11) -> Fm9 -> G7(b9))
        float[][] acordes = new float[][]
        {
            new float[] { 130.81f, 155.56f, 196.00f, 293.66f }, // Cm(add9)    (C3, Eb3, G3, D4)
            new float[] { 103.83f, 155.56f, 196.00f, 293.66f }, // Abmaj7(#11) (Ab2, Eb3, G3, D4)
            new float[] { 87.31f,  130.81f, 155.56f, 261.63f }, // Fm7         (F2, C3, Eb3, C4)
            new float[] { 98.00f,  146.83f, 185.00f, 233.08f }  // Gm(b6)/Gdim (G2, D3, F#3, Bb3)
        };

        // Arpegio lento e hipnótico de sintetizador 16-bit (32 notas de 0.5s cada una)
        float[] notasArpegio = new float[]
        {
            // Compás 1: Cm(add9) - Silencio nocturno en el viñedo
            261.63f, 311.13f, 392.00f, 587.33f, 523.25f, 392.00f, 311.13f, 293.66f,
            // Compás 2: Abmaj7(#11) - Nubes verdes de lluvia ácida en el horizonte
            207.65f, 311.13f, 392.00f, 587.33f, 523.25f, 466.16f, 392.00f, 311.13f,
            // Compás 3: Fm9 - El ácido gotea sobre las barricas y las cepas
            174.61f, 261.63f, 311.13f, 523.25f, 466.16f, 392.00f, 311.13f, 261.63f,
            // Compás 4: G7(b9) - Tensión misteriosa que regresa suavemente a Do menor
            196.00f, 293.66f, 369.99f, 415.30f, 392.00f, 369.99f, 293.66f, 246.94f
        };

        int muestrasPorCompas = Mathf.RoundToInt(4.0f * sampleRate);

        // 1. Pad Ambiental Nocturno 16-Bit (Onda triangular + sinusoidal desafinada suavemente con LFO lento)
        for (int c = 0; c < 4; c++)
        {
            int inicioCompas = c * muestrasPorCompas;
            float[] acorde = acordes[c];

            for (int i = 0; i < muestrasPorCompas && (inicioCompas + i) < totalSamples; i++)
            {
                float t = (float)i / sampleRate;
                float envolvente = Mathf.Sin(((float)i / muestrasPorCompas) * Mathf.PI);

                float sumaPad = 0f;
                for (int n = 0; n < acorde.Length; n++)
                {
                    float freq = acorde[n];
                    // Ligero vibrato oscuro de cinta / chip SPC700
                    float mod = 1f + Mathf.Sin(2f * Mathf.PI * 2.2f * t + n * 1.3f) * 0.0022f;
                    float fase = (freq * mod * t) % 1f;
                    float triangular = 4f * Mathf.Abs(fase - 0.5f) - 1f;
                    float seno = Mathf.Sin(2f * Mathf.PI * freq * mod * t);
                    sumaPad += (seno * 0.72f + triangular * 0.28f) * 0.085f;
                }

                // Sub-drone grave muy tenue en la raíz para atmósfera nocturna tenebrosa
                float subFreq = acorde[0] * 0.5f;
                float subDrone = Mathf.Sin(2f * Mathf.PI * subFreq * t) * 0.075f;

                muestras[inicioCompas + i] += (sumaPad + subDrone) * envolvente;
            }
        }

        // 2. Arpegios Lentos y Menores de Sintetizador 16-Bit (Cristalinos/oscuros con eco espacial)
        float pasoNota = 0.5f;
        float duracionNota = 1.65f;
        for (int k = 0; k < notasArpegio.Length; k++)
        {
            float freq = notasArpegio[k];
            int inicioNota = Mathf.RoundToInt(k * pasoNota * sampleRate);
            int largoNota = Mathf.RoundToInt(duracionNota * sampleRate);

            for (int i = 0; i < largoNota; i++)
            {
                int idx = (inicioNota + i) % totalSamples;
                float t = (float)i / sampleRate;

                float ataque = Mathf.Clamp01(t / 0.030f);
                float caida = Mathf.Exp(-2.75f * t);
                float env = ataque * caida;

                float fase = (freq * t) % 1f;
                float triangular = 4f * Mathf.Abs(fase - 0.5f) - 1f;
                float fundamental = Mathf.Sin(2f * Mathf.PI * freq * t);
                // Armónico de quinta/octava tenue tipo FM 16-bit
                float armonicoOscuro = Mathf.Sin(2f * Mathf.PI * (freq * 2f) * t) * 0.18f * Mathf.Exp(-4.8f * t);

                float muestraNota = (fundamental * 0.62f + triangular * 0.38f + armonicoOscuro) * env * 0.20f;

                // Cuantización suave de 12-16 bits para textura retro auténtica
                muestraNota = Mathf.Round(muestraNota * 2048f) / 2048f;

                muestras[idx] += muestraNota;

                // Doble eco nocturno (375 ms y 750 ms) para sensación de amplitud en el viñedo
                int idxEco1 = (idx + Mathf.RoundToInt(0.375f * sampleRate)) % totalSamples;
                int idxEco2 = (idx + Mathf.RoundToInt(0.750f * sampleRate)) % totalSamples;
                muestras[idxEco1] += muestraNota * 0.36f;
                muestras[idxEco2] += muestraNota * 0.16f;
            }
        }

        // Filtro paso-bajo cálido para que nunca sature y suene profundo y envolvente
        float estadoFiltro = 0f;
        const float corte = 0.26f;
        for (int i = 0; i < totalSamples; i++)
        {
            estadoFiltro += corte * (muestras[i] - estadoFiltro);
            muestras[i] = Mathf.Clamp(estadoFiltro, -0.92f, 0.92f);
        }

        clipProcedural = AudioClip.Create("Grapefall_StartScreen_EerieCalm16Bit", totalSamples, 1, sampleRate, false);
        clipProcedural.SetData(muestras, 0);
    }

    private IEnumerator FadeInRoutine()
    {
        float t = 0f;
        float dur = Mathf.Max(0.1f, duracionFadeIn);
        factorFadeInActual = 0f;

        while (t < dur && !haciendoFadeOut)
        {
            t += Time.unscaledDeltaTime;
            factorFadeInActual = Mathf.Clamp01(t / dur);
            if (audioSourceMusica != null)
            {
                audioSourceMusica.volume = Mathf.Lerp(0f, VolumenEfectivo, factorFadeInActual);
            }
            yield return null;
        }

        factorFadeInActual = 1f;
        if (!haciendoFadeOut && audioSourceMusica != null)
        {
            audioSourceMusica.volume = VolumenEfectivo;
        }
    }

    /// <summary>
    /// Atenúa el volumen de la música en tiempo real según el progreso normalizado (0 a 1).
    /// </summary>
    public void ActualizarFadeOutConProgreso(float progreso01)
    {
        haciendoFadeOut = true;
        if (audioSourceMusica != null)
        {
            float p = Mathf.Clamp01(progreso01);
            audioSourceMusica.volume = Mathf.Lerp(VolumenEfectivo, 0f, p);
            if (p >= 0.99f && audioSourceMusica.isPlaying)
            {
                audioSourceMusica.Stop();
            }
        }
    }

    /// <summary>
    /// Inicia un fade-out rápido de la música al presionar Start y detiene el AudioSource al completarse.
    /// </summary>
    public void IniciarFadeOut(float duracion = 1.4f)
    {
        if (!gameObject.activeInHierarchy)
            return;

        haciendoFadeOut = true;
        StopAllCoroutines();
        StartCoroutine(FadeOutRoutine(duracion));
    }

    private IEnumerator FadeOutRoutine(float duracion)
    {
        if (audioSourceMusica == null)
            yield break;

        float volInicial = audioSourceMusica.volume;
        float t = 0f;
        float dur = Mathf.Max(0.1f, duracion);

        while (t < dur)
        {
            t += Time.unscaledDeltaTime;
            if (audioSourceMusica != null)
            {
                audioSourceMusica.volume = Mathf.Lerp(volInicial, 0f, Mathf.Clamp01(t / dur));
            }
            yield return null;
        }

        if (audioSourceMusica != null)
        {
            audioSourceMusica.volume = 0f;
            audioSourceMusica.Stop();
        }
    }

    private void OnDestroy()
    {
        if (clipProcedural != null)
        {
            Destroy(clipProcedural);
        }
    }
}
