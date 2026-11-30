using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Proyectil especial "¡BOTELLA EXPLOSIVA DE RESERVA!" del jugador.
/// - Lanza una botella de vino girando en arco que explota al impactar con cualquier enemigo,
///   con el Jefe Final (JefeWineMonster) o contra paredes/suelo.
/// - La explosión en área derrota al instante a uvas normales/invocadas cercanas e inflige
///   350 HP de daño masivo al Wine Monster, con estallido de vidrio, onda expansiva y salpicadura de vino.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class SuperCorchazoProyectil : MonoBehaviour
{
    public float velocidad = 14.0f;
    public float impulsoVertical = 4.6f;
    public float escalaGravedad = 1.65f;
    public float velocidadGiro = 560f;
    public float distanciaMaxima = 18.0f;
    public float radioExplosion = 3.15f;
    public int danoJefe = 350;
    public int danoEnemigoNormal = 10;

    private Rigidbody2D rb;
    private SpriteRenderer sr;
    private float direccion = 1f;
    private Vector3 posicionInicio;
    private bool haExplotado = false;
    private float trailTimer = 0f;

    public static SuperCorchazoProyectil CrearYLanzar(Vector3 posicion, float dir, int danoAlJefe = 350)
    {
        GameObject obj = new GameObject("BotellaExplosiva_Proyectil");
        obj.transform.position = posicion;
        obj.transform.localScale = new Vector3(1.05f, 1.05f, 1f);

        SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
        sr.sprite = ObtenerSpriteBotellaVino();
        sr.sortingOrder = 7;

        Rigidbody2D rb = obj.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = 1.65f;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        BoxCollider2D col = obj.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(0.58f, 0.92f);

        SuperCorchazoProyectil proj = obj.AddComponent<SuperCorchazoProyectil>();
        proj.danoJefe = danoAlJefe;
        proj.Lanzar(dir);
        return proj;
    }

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();
        posicionInicio = transform.position;
    }

    public void Lanzar(float dir)
    {
        direccion = dir >= 0f ? 1f : -1f;
        posicionInicio = transform.position;
        if (rb != null)
        {
            rb.gravityScale = escalaGravedad;
            rb.linearVelocity = new Vector2(direccion * velocidad, impulsoVertical);
        }
        Destroy(gameObject, 3.0f);
    }

    private void Update()
    {
        if (haExplotado) return;

        // Giro dinámico de la botella lanzada en el aire
        transform.Rotate(0f, 0f, -direccion * velocidadGiro * Time.deltaTime);

        // Estela de gotas de vino y destellos dorados mientras vuela
        trailTimer -= Time.deltaTime;
        if (trailTimer <= 0f)
        {
            trailTimer = 0.055f;
            EnemyDeathFeedback.SpawnRuntimeGrapeJuiceSplash(
                transform.position,
                3,
                new Color(0.82f, 0.10f, 0.24f, 1f),
                new Color(1.0f, 0.86f, 0.28f, 1f)
            );
        }

        if (Vector2.Distance(posicionInicio, transform.position) >= distanciaMaxima)
        {
            Explotar(null);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (haExplotado || other == null) return;

        GameObject go = other.gameObject;

        // Ignorar al jugador y otros proyectiles aliados
        if (go.CompareTag("Player") ||
            go.GetComponent<MovimientoJugador>() != null ||
            go.GetComponent<CorkProjectile>() != null ||
            go.GetComponent<SuperCorchazoProyectil>() != null)
        {
            return;
        }

        // 1. Impacto contra cualquier enemigo o el Jefe Wine Monster -> ¡Explotar!
        bool esEnemigo = go.CompareTag("Enemy") ||
                         go.GetComponent<JefeWineMonster>() != null ||
                         go.GetComponent<MerlotGrapeEnemy>() != null ||
                         go.GetComponent<EnemigoCabSau>() != null ||
                         go.GetComponent<EnemigoNebbiolo>() != null;

        if (esEnemigo)
        {
            Explotar(go);
            return;
        }

        // 2. Impacto contra pared, plataforma o suelo sólido -> ¡Explotar!
        int sueloLayer = LayerMask.NameToLayer("Suelo");
        if (!other.isTrigger || go.layer == sueloLayer || go.CompareTag("Ground") || go.CompareTag("Obstacle"))
        {
            if (!other.isTrigger)
            {
                Explotar(null);
            }
        }
    }

    private void Explotar(GameObject impactoDirecto)
    {
        if (haExplotado) return;
        haExplotado = true;

        Vector3 centro = transform.position;
        HashSet<EntityId> golpeados = new HashSet<EntityId>();
        bool golpeoAlJefe = false;

        // Aplicar daño directo primero (garantiza impacto aunque el collider sea grande)
        if (impactoDirecto != null)
        {
            golpeoAlJefe |= AplicarDanoObjetivo(impactoDirecto, golpeados);
        }

        // Daño expansivo en área (AoE) a todos los enemigos y jefe dentro del radio de la explosión
        Collider2D[] alcanzados = Physics2D.OverlapCircleAll(centro, radioExplosion);
        for (int i = 0; i < alcanzados.Length; i++)
        {
            if (alcanzados[i] == null) continue;
            golpeoAlJefe |= AplicarDanoObjetivo(alcanzados[i].gameObject, golpeados);
        }

        // Sonido de botella rompiéndose + explosión
        AudioClip clipExplosion = ObtenerSonidoExplosionBotella();
        if (clipExplosion != null)
        {
            CorazonVida.ReproducirSonidoPersistente(clipExplosion, centro, golpeoAlJefe ? 1.0f : 0.90f);
        }

        // Efecto visual 1: Onda expansiva luminosa
        CrearOndaExpansivaVisual(centro, golpeoAlJefe ? 3.8f : 3.0f);

        // Efecto visual 2: Estallido de vino tinto + chispas doradas
        EnemyDeathFeedback.SpawnRuntimeGrapeJuiceSplash(
            centro,
            golpeoAlJefe ? 36 : 26,
            new Color(0.84f, 0.08f, 0.22f, 1f),
            new Color(1.0f, 0.85f, 0.24f, 1f)
        );

        // Efecto visual 3: Fragmentos de vidrio esmeralda de la botella
        EnemyDeathFeedback.SpawnRuntimeGrapeJuiceSplash(
            centro,
            18,
            new Color(0.32f, 0.88f, 0.56f, 1f),
            new Color(0.92f, 1.0f, 0.94f, 1f)
        );

        Destroy(gameObject);
    }

    private bool AplicarDanoObjetivo(GameObject objetivo, HashSet<EntityId> golpeados)
    {
        if (objetivo == null) return false;

        EntityId id = objetivo.GetEntityId();
        if (!golpeados.Add(id))
            return false;

        JefeWineMonster boss = objetivo.GetComponent<JefeWineMonster>();
        if (boss != null)
        {
            boss.RecibirSuperCorchazo(danoJefe);
            return true;
        }

        MerlotGrapeEnemy merlot = objetivo.GetComponent<MerlotGrapeEnemy>();
        if (merlot != null)
        {
            merlot.TakeDamage(danoEnemigoNormal);
            return false;
        }

        EnemigoCabSau cabSau = objetivo.GetComponent<EnemigoCabSau>();
        if (cabSau != null)
        {
            cabSau.TakeDamage(danoEnemigoNormal);
            return false;
        }

        EnemigoNebbiolo nebbiolo = objetivo.GetComponent<EnemigoNebbiolo>();
        if (nebbiolo != null)
        {
            nebbiolo.TakeDamage(danoEnemigoNormal);
            return false;
        }

        return false;
    }

    // =========================================================================
    // ONDA EXPANSIVA VISUAL AL EXPLOTAR LA BOTELLA
    // =========================================================================
    private static Sprite cachedExplosionRingSprite;

    private static void CrearOndaExpansivaVisual(Vector3 centro, float escalaFinal)
    {
        GameObject fx = new GameObject("ExplosionBotella_OndaFX");
        fx.transform.position = centro;
        fx.transform.localScale = new Vector3(0.45f, 0.45f, 1f);

        SpriteRenderer fxSr = fx.AddComponent<SpriteRenderer>();
        fxSr.sprite = ObtenerSpriteOndaExplosion();
        fxSr.sortingOrder = 9;
        fxSr.color = new Color(1.0f, 0.88f, 0.38f, 0.95f);

        OndaExplosionAnim anim = fx.AddComponent<OndaExplosionAnim>();
        anim.escalaFinal = escalaFinal;
    }

    private class OndaExplosionAnim : MonoBehaviour
    {
        public float escalaFinal = 3.2f;
        private SpriteRenderer sr;

        private IEnumerator Start()
        {
            sr = GetComponent<SpriteRenderer>();
            Vector3 startScale = new Vector3(0.45f, 0.45f, 1f);
            Vector3 endScale = new Vector3(escalaFinal, escalaFinal, 1f);
            Color cStart = new Color(1.0f, 0.92f, 0.45f, 0.95f);
            Color cMid = new Color(0.95f, 0.18f, 0.28f, 0.80f);
            Color cEnd = new Color(0.65f, 0.05f, 0.18f, 0f);

            float dur = 0.24f;
            float t = 0f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float p = Mathf.Clamp01(t / dur);
                float ease = 1f - Mathf.Pow(1f - p, 2.4f);
                transform.localScale = Vector3.Lerp(startScale, endScale, ease);
                if (sr != null)
                {
                    sr.color = p < 0.45f
                        ? Color.Lerp(cStart, cMid, p / 0.45f)
                        : Color.Lerp(cMid, cEnd, (p - 0.45f) / 0.55f);
                }
                yield return null;
            }
            Destroy(gameObject);
        }
    }

    private static Sprite ObtenerSpriteOndaExplosion()
    {
        if (cachedExplosionRingSprite != null) return cachedExplosionRingSprite;

        const int size = 48;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        float half = size * 0.5f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - half + 0.5f) / half;
                float dy = (y - half + 0.5f) / half;
                float r = Mathf.Sqrt(dx * dx + dy * dy);

                if (r > 1f)
                {
                    tex.SetPixel(x, y, Color.clear);
                }
                else if (r > 0.72f)
                {
                    float a = Mathf.Clamp01((1f - r) / 0.28f);
                    tex.SetPixel(x, y, new Color(1f, 0.95f, 0.65f, a));
                }
                else if (r > 0.42f)
                {
                    tex.SetPixel(x, y, new Color(1f, 0.55f, 0.25f, 0.65f));
                }
                else
                {
                    tex.SetPixel(x, y, new Color(1f, 0.96f, 0.80f, 0.45f * (1f - r / 0.42f)));
                }
            }
        }

        tex.Apply();
        cachedExplosionRingSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 24f);
        return cachedExplosionRingSprite;
    }

    // =========================================================================
    // SPRITE PIXEL-ART DE LA BOTELLA DE VINO EXPLOSIVA (20x34)
    // =========================================================================
    private static Sprite cachedWineBottleSprite;

    private static Sprite ObtenerSpriteBotellaVino()
    {
        if (cachedWineBottleSprite != null) return cachedWineBottleSprite;

        const int w = 20;
        const int h = 34;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;

        Color clear = new Color(0, 0, 0, 0);
        Color aura = new Color(1.0f, 0.86f, 0.30f, 0.42f);
        Color outline = new Color(0.11f, 0.06f, 0.09f, 1f);
        Color cork = new Color(0.84f, 0.62f, 0.34f, 1f);
        Color foilGold = new Color(1.0f, 0.82f, 0.22f, 1f);
        Color glassDark = new Color(0.08f, 0.28f, 0.16f, 1f);
        Color glassMid = new Color(0.14f, 0.46f, 0.26f, 1f);
        Color glassLight = new Color(0.45f, 0.92f, 0.62f, 1f);
        Color wineGlow = new Color(0.82f, 0.12f, 0.26f, 1f);
        Color labelCream = new Color(0.98f, 0.92f, 0.72f, 1f);
        Color labelGold = new Color(0.92f, 0.68f, 0.16f, 1f);

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                // Determinar semiancho de la botella según la altura y (0 = fondo, 33 = corcho)
                int halfWidth = 0;
                if (y >= 3 && y <= 17) halfWidth = 6;       // Cuerpo principal
                else if (y == 18 || y == 19) halfWidth = 5; // Hombro inferior
                else if (y == 20 || y == 21) halfWidth = 4; // Hombro superior
                else if (y >= 22 && y <= 28) halfWidth = 3; // Cuello
                else if (y == 29 || y == 30) halfWidth = 3; // Labio del cuello
                else if (y >= 31 && y <= 32) halfWidth = 2; // Corcho sobresaliendo

                int dx = Mathf.Abs(x - 9);
                bool inside = halfWidth > 0 && dx <= halfWidth;

                if (inside)
                {
                    bool isBorder = (dx == halfWidth) || (y == 3) || (y == 32);
                    if (isBorder)
                    {
                        tex.SetPixel(x, y, outline);
                    }
                    else if (y >= 30)
                    {
                        // Corcho en la boca
                        tex.SetPixel(x, y, cork);
                    }
                    else if (y >= 26)
                    {
                        // Cápsula dorada en el cuello
                        tex.SetPixel(x, y, (x <= 8) ? labelCream : foilGold);
                    }
                    else if (y >= 8 && y <= 14 && dx <= 4)
                    {
                        // Etiqueta elegante crema con emblema rubí/dorado
                        if (y == 8 || y == 14)
                            tex.SetPixel(x, y, labelGold);
                        else if (y >= 10 && y <= 12 && dx <= 1)
                            tex.SetPixel(x, y, wineGlow);
                        else
                            tex.SetPixel(x, y, labelCream);
                    }
                    else
                    {
                        // Vidrio verde esmeralda con reflejo y brillo interior de vino tinto
                        if (x == 9 - halfWidth + 1 && y >= 5 && y <= 24)
                            tex.SetPixel(x, y, glassLight);
                        else if (x >= 10 + halfWidth - 2)
                            tex.SetPixel(x, y, glassDark);
                        else if (y >= 5 && y <= 16 && dx <= 2)
                            tex.SetPixel(x, y, wineGlow);
                        else
                            tex.SetPixel(x, y, glassMid);
                    }
                }
                else
                {
                    // Aura dorada sutil alrededor para que destaque en vuelo
                    bool nearBottle = halfWidth > 0 && dx == halfWidth + 1 && (y % 2 == 0);
                    tex.SetPixel(x, y, nearBottle ? aura : clear);
                }
            }
        }

        tex.Apply();
        cachedWineBottleSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 28f);
        return cachedWineBottleSprite;
    }

    // =========================================================================
    // SONIDO PROCEDURAL: BOTELLA ROMPIÉNDOSE + EXPLOSIÓN POTENTE
    // =========================================================================
    private static AudioClip cachedBottleExplosionClip;

    private static AudioClip ObtenerSonidoExplosionBotella()
    {
        if (cachedBottleExplosionClip != null) return cachedBottleExplosionClip;

        const int sampleRate = 44100;
        const float duration = 0.62f;
        int sampleCount = Mathf.RoundToInt(sampleRate * duration);
        float[] samples = new float[sampleCount];

        System.Random rng = new System.Random(4207);
        float phaseBoom = 0f;
        float lp = 0f;

        // Múltiples frecuencias agudas metálicas/cristalinas para el estallido de vidrio
        float[] shardFreqs = { 2650f, 3420f, 4180f, 5120f, 6340f, 7480f };
        float[] shardDelays = { 0.00f, 0.015f, 0.032f, 0.055f, 0.085f, 0.12f };

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;

            // 1. Golpe explosivo grave (sub-boom)
            float fBoom = 135f * Mathf.Exp(-t * 11f) + 34f;
            phaseBoom += 2f * Mathf.PI * fBoom / sampleRate;
            float boom = Mathf.Sin(phaseBoom) * Mathf.Exp(-t * 6.5f) * 0.82f;

            // 2. Estallido de líquido y presión (ruido filtrado)
            float white = (float)(rng.NextDouble() * 2.0 - 1.0);
            lp += 0.18f * (white - lp);
            float blast = lp * Mathf.Exp(-t * 5.2f) * 0.90f;

            // 3. Tintineo y rotura de cristales de la botella
            float glass = 0f;
            for (int k = 0; k < shardFreqs.Length; k++)
            {
                float dt = t - shardDelays[k];
                if (dt > 0f)
                {
                    glass += Mathf.Sin(2f * Mathf.PI * shardFreqs[k] * dt) * Mathf.Exp(-dt * (22f + k * 4f)) * 0.18f;
                }
            }
            glass += (white - lp) * Mathf.Exp(-t * 14f) * 0.35f;

            float val = (boom + blast + glass) * 0.78f;
            samples[i] = Mathf.Clamp(val, -0.95f, 0.95f);
        }

        cachedBottleExplosionClip = AudioClip.Create("SFX_BotellaExplosiva", sampleCount, 1, sampleRate, false);
        cachedBottleExplosionClip.SetData(samples, 0);
        return cachedBottleExplosionClip;
    }
}
