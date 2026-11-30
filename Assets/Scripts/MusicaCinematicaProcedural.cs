using System.Collections;
using UnityEngine;

/// <summary>
/// Generador ligero de música ambiental procedural de 16 bits para la cinemática "Intro_Grapefall".
/// Sintetiza por código en tiempo de ejecución una melodía tenue, misteriosa y nostálgica estilo RPG 16-bit
/// (acorde al viñedo al anochecer) en bucle suave a volumen bajo (~0.18), y realiza fade-out sincronizado
/// con la transición de Círculo Negro (Iris Wipe) antes de cargar el Nivel 1.
/// </summary>
public class MusicaCinematicaProcedural : MonoBehaviour
{
    [Header("Configuración de Audio Procedural 16-Bit")]
    [Tooltip("Volumen base de la melodía ambiental tenue (~0.18 recomendado)")]
    [Range(0f, 1f)]
    public float volumenBase = 0.18f;

    [Tooltip("Duración del fade-in suave al comenzar la cinemática")]
    public float duracionFadeIn = 1.2f;

    [Tooltip("Reproducir automáticamente al iniciar la escena Intro_Grapefall")]
    public bool reproducirAlIniciar = true;

    [Tooltip("AudioSource dedicado a la música ambiental procedural")]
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
        GenerarMelodia16Bit();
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
        if (reproducirAlIniciar && audioSourceMusica != null && clipProcedural != null)
        {
            audioSourceMusica.clip = clipProcedural;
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
            // Buscar un AudioSource propio o crear uno dedicado para no interferir con los SFX de clic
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
    /// Sintetiza un bucle musical de 16 segundos en estilo RPG 16-bit (SNES / Final Fantasy VI):
    /// Pad de onda triangular filtrada en Re menor crepuscular (Dm9 -> Bbmaj7 -> Gm7 -> A7sus4)
    /// acompañado de un arpegio nostálgico de caja de música / arpa 16-bit con eco suave.
    /// </summary>
    private void GenerarMelodia16Bit()
    {
        if (clipProcedural != null)
            return;

        int sampleRate = 44100;
        float duracionLoop = 16.0f; // 4 compases de 4.0s cada uno
        int totalSamples = Mathf.RoundToInt(sampleRate * duracionLoop);
        float[] muestras = new float[totalSamples];

        // Acordes misteriosos y nostálgicos en Re menor (Dm -> Bbmaj7 -> Gm7 -> A7)
        float[][] acordes = new float[][]
        {
            new float[] { 146.83f, 174.61f, 220.00f, 329.63f }, // Dm9   (D3, F3, A3, E4)
            new float[] { 116.54f, 174.61f, 220.00f, 293.66f }, // Bbmaj7(Bb2, F3, A3, D4)
            new float[] { 98.00f,  146.83f, 174.61f, 261.63f }, // Gm7   (G2, D3, F3, C4)
            new float[] { 110.00f, 164.81f, 220.00f, 277.18f }  // A7    (A2, E3, A3, C#4)
        };

        // Arpegio lento y misterioso (32 notas de 0.5s cada una)
        float[] notasArpegio = new float[]
        {
            // Compás 1 (Dm9 - Tarde tranquila en el viñedo)
            293.66f, 349.23f, 440.00f, 659.25f, 587.33f, 440.00f, 523.25f, 349.23f,
            // Compás 2 (Bbmaj7 - El cielo se oscurece)
            233.08f, 349.23f, 440.00f, 587.33f, 523.25f, 440.00f, 349.23f, 293.66f,
            // Compás 3 (Gm7 - Lluvia ácida sobre el cultivo)
            196.00f, 293.66f, 349.23f, 523.25f, 440.00f, 349.23f, 293.66f, 233.08f,
            // Compás 4 (A7 - Misterio y despertar de la plaga)
            220.00f, 329.63f, 440.00f, 554.37f, 587.33f, 554.37f, 440.00f, 329.63f
        };

        // 1. Capa de Pad 16-bit (Onda triangular suave + sub-bajo cálido)
        int muestrasPorCompas = Mathf.RoundToInt(4.0f * sampleRate);
        for (int c = 0; c < 4; c++)
        {
            int inicioCompas = c * muestrasPorCompas;
            float[] acorde = acordes[c];

            for (int i = 0; i < muestrasPorCompas && (inicioCompas + i) < totalSamples; i++)
            {
                float t = (float)i / sampleRate;
                float envolventeCompas = Mathf.Sin(((float)i / muestrasPorCompas) * Mathf.PI);

                float sumaPad = 0f;
                for (int n = 0; n < acorde.Length; n++)
                {
                    float freq = acorde[n];
                    float vibrato = 1f + Mathf.Sin(2f * Mathf.PI * 3.0f * t + n) * 0.0018f;
                    float fase = (freq * vibrato * t) % 1f;
                    // Onda triangular suave típica de chips de 16 bits
                    float triangular = 4f * Mathf.Abs(fase - 0.5f) - 1f;
                    float seno = Mathf.Sin(2f * Mathf.PI * freq * vibrato * t);
                    sumaPad += (triangular * 0.35f + seno * 0.65f) * 0.09f;
                }

                // Sub-bajo suave de la nota raíz
                sumaPad += Mathf.Sin(2f * Mathf.PI * (acorde[0] * 0.5f) * t) * 0.07f;
                muestras[inicioCompas + i] += sumaPad * envolventeCompas;
            }
        }

        // 2. Capa de Arpegio 16-bit (Timbre de arpa/campana chiptune suave con eco de 375ms)
        float pasoNota = 0.5f;
        float duracionNota = 1.45f;
        for (int k = 0; k < notasArpegio.Length; k++)
        {
            float freq = notasArpegio[k];
            int inicioNota = Mathf.RoundToInt(k * pasoNota * sampleRate);
            int largoNota = Mathf.RoundToInt(duracionNota * sampleRate);

            for (int i = 0; i < largoNota; i++)
            {
                int idx = (inicioNota + i) % totalSamples;
                float t = (float)i / sampleRate;

                float ataque = Mathf.Clamp01(t / 0.022f);
                float caida = Mathf.Exp(-3.1f * t);
                float env = ataque * caida;

                // Combinación de onda triangular + pulso suave 25% filtrado + 2º armónico
                float fase = (freq * t) % 1f;
                float triangular = 4f * Mathf.Abs(fase - 0.5f) - 1f;
                float fundamental = Mathf.Sin(2f * Mathf.PI * freq * t);
                float armonico2 = Mathf.Sin(2f * Mathf.PI * (freq * 2f) * t) * 0.22f * Mathf.Exp(-5.5f * t);

                float muestraNota = (fundamental * 0.65f + triangular * 0.35f + armonico2) * env * 0.22f;

                // Cuantización sutil a escalones de 12-16 bits para carácter retro auténtico
                muestraNota = Mathf.Round(muestraNota * 2048f) / 2048f;

                muestras[idx] += muestraNota;

                // Eco nostálgico a 375 ms
                int idxEco = (idx + Mathf.RoundToInt(0.375f * sampleRate)) % totalSamples;
                muestras[idxEco] += muestraNota * 0.34f;
            }
        }

        // Filtro paso-bajo ligero de un polo para darle calidez nocturna y evitar frecuencias estridentes
        float estadoFiltro = 0f;
        const float factorSuavizado = 0.32f;
        for (int i = 0; i < totalSamples; i++)
        {
            estadoFiltro += factorSuavizado * (muestras[i] - estadoFiltro);
            muestras[i] = Mathf.Clamp(estadoFiltro, -0.95f, 0.95f);
        }

        clipProcedural = AudioClip.Create("Grapefall_Intro16Bit_Ambient", totalSamples, 1, sampleRate, false);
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
    /// Llamado en cada fotograma del Iris Wipe (0..1) para atenuar la música exactamente al ritmo del círculo negro.
    /// </summary>
    public void ActualizarFadeOutConProgreso(float progreso01)
    {
        haciendoFadeOut = true;
        if (audioSourceMusica != null)
        {
            audioSourceMusica.volume = Mathf.Lerp(VolumenEfectivo, 0f, Mathf.Clamp01(progreso01));
        }
    }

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
            audioSourceMusica.volume = Mathf.Lerp(volInicial, 0f, Mathf.Clamp01(t / dur));
            yield return null;
        }

        audioSourceMusica.volume = 0f;
        audioSourceMusica.Stop();
    }

    private void OnDestroy()
    {
        if (clipProcedural != null)
        {
            Destroy(clipProcedural);
        }
    }
}
