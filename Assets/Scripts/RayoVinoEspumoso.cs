using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Segundo Súper del Jugador (Tecla [E]): "¡RAYO DE VINO ESPUMOSO!"
/// 1. Mini-animación del personaje agitando enérgicamente una botella de vino espumoso (champagne),
///    acumulando presión y burbujas en el corcho (~0.58s).
/// 2. ¡POP! El corcho sale volando y la botella dispara un potente chorro/rayo continuo de espuma
///    burbujeante (~0.95s) que atraviesa y barre a los enemigos en línea recta e inflige daño
///    constante al Jefe Wine Monster.
/// </summary>
public class RayoVinoEspumoso : MonoBehaviour
{
    public float duracionAgitar = 0.58f;
    public float duracionRayo = 0.95f;
    public float alcanceMaximo = 14.5f;
    public float grosorRayo = 1.05f;
    public float intervaloDano = 0.12f;
    public int danoPorTickJefe = 50;
    public int danoPorTickEnemigo = 4;

    private Transform ownerTransform;
    private SpriteRenderer ownerSr;
    private PlayerAttack ownerAttack;
    private Action alTerminar;

    private GameObject botellaVisual;
    private SpriteRenderer botellaSr;
    private GameObject boquillaFlare;
    private SpriteRenderer flareSr;
    private GameObject rayoVisual;
    private SpriteRenderer rayoSr;

    private Vector3 escalaOriginalJugador;
    private Quaternion rotOriginalJugador;
    private Color colorOriginalJugador;
    private bool ataqueEstabaActivo;
    private bool restaurado = false;

    public static RayoVinoEspumoso Iniciar(
        Transform jugador,
        SpriteRenderer jugadorSr,
        PlayerAttack playerAttack,
        int danoTotalJefe = 400,
        Action onFinished = null)
    {
        GameObject host = new GameObject("RayoVinoEspumoso_Controller");
        host.transform.position = jugador != null ? jugador.position : Vector3.zero;

        RayoVinoEspumoso ctrl = host.AddComponent<RayoVinoEspumoso>();
        ctrl.ownerTransform = jugador;
        ctrl.ownerSr = jugadorSr;
        ctrl.ownerAttack = playerAttack;
        ctrl.danoPorTickJefe = Mathf.Max(25, Mathf.RoundToInt(danoTotalJefe / 8f));
        ctrl.alTerminar = onFinished;
        ctrl.StartCoroutine(ctrl.SecuenciaCompletaRoutine());
        return ctrl;
    }

    private float ObtenerDireccion()
    {
        if (ownerSr != null)
            return ownerSr.flipX ? -1f : 1f;
        return 1f;
    }

    private IEnumerator SecuenciaCompletaRoutine()
    {
        if (ownerTransform == null)
        {
            FinalizarYLimpiar();
            yield break;
        }

        escalaOriginalJugador = ownerTransform.localScale;
        rotOriginalJugador = ownerTransform.localRotation;
        colorOriginalJugador = ownerSr != null ? ownerSr.color : Color.white;

        // Pausar disparo normal durante la animación de agitar y el rayo
        if (ownerAttack != null)
        {
            ataqueEstabaActivo = ownerAttack.enabled;
            ownerAttack.enabled = false;
        }

        // Crear la botella de vino espumoso en manos del jugador
        botellaVisual = new GameObject("BotellaEspumoso_EnMano");
        botellaSr = botellaVisual.AddComponent<SpriteRenderer>();
        botellaSr.sprite = ObtenerSpriteBotellaEspumoso();
        botellaSr.sortingOrder = ownerSr != null ? ownerSr.sortingOrder + 2 : 8;
        botellaVisual.transform.localScale = new Vector3(0.95f, 0.95f, 1f);

        // =====================================================================
        // FASE 1: MINI-ANIMACIÓN AGITANDO LA BOTELLA DE VINO ESPUMOSO (~0.58s)
        // =====================================================================
        AudioClip clipAgitar = ObtenerSonidoAgitarBotella();
        if (clipAgitar != null)
        {
            CorazonVida.ReproducirSonidoPersistente(clipAgitar, ownerTransform.position, 0.9f);
        }

        float t = 0f;
        float bubbleTimer = 0f;

        while (t < duracionAgitar && ownerTransform != null)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / Mathf.Max(0.1f, duracionAgitar));
            float dir = ObtenerDireccion();

            // Agitación rápida (sube la intensidad al acercarse al ¡POP!)
            float shakeFreq = Mathf.Lerp(28f, 48f, p);
            float shakeWave = Mathf.Sin(t * shakeFreq);
            float shakeWaveY = Mathf.Cos(t * shakeFreq * 1.15f);

            // Mini-animación en el personaje (se inclina y vibra agitando la botella)
            float squash = 1f + shakeWave * (0.06f + 0.05f * p);
            ownerTransform.localScale = new Vector3(
                escalaOriginalJugador.x * squash,
                escalaOriginalJugador.y * (2f - squash),
                escalaOriginalJugador.z
            );
            ownerTransform.localRotation = Quaternion.Euler(0f, 0f, -dir * (5f + shakeWave * 7f));
            if (ownerSr != null)
            {
                float glow = 0.25f * p * (0.5f + 0.5f * shakeWave);
                ownerSr.color = Color.Lerp(colorOriginalJugador, new Color(1f, 0.97f, 0.72f, 1f), glow);
            }

            // Posición y giro rápido de la botella frente al jugador
            Vector3 handOffset = new Vector3(
                dir * (0.54f + shakeWave * 0.10f),
                0.08f + shakeWaveY * 0.14f,
                0f
            );
            botellaVisual.transform.position = ownerTransform.position + handOffset;
            // Inclinada hacia adelante y sacudiéndose vigorosamente
            float baseAngle = dir > 0f ? -58f : 58f;
            botellaVisual.transform.rotation = Quaternion.Euler(0f, 0f, baseAngle + shakeWave * 26f);
            float bottlePop = 0.95f + p * 0.16f + Mathf.Abs(shakeWave) * 0.06f;
            botellaVisual.transform.localScale = new Vector3(bottlePop, bottlePop, 1f);

            // Burbujitas escapando por presión del corcho
            bubbleTimer -= Time.deltaTime;
            if (bubbleTimer <= 0f)
            {
                bubbleTimer = Mathf.Lerp(0.11f, 0.045f, p);
                Vector3 tipPos = botellaVisual.transform.position + new Vector3(dir * 0.36f, 0.22f, 0f);
                EnemyDeathFeedback.SpawnRuntimeGrapeJuiceSplash(
                    tipPos,
                    3,
                    new Color(1.0f, 0.98f, 0.85f, 1f),
                    new Color(0.98f, 0.88f, 0.45f, 1f)
                );
            }

            yield return null;
        }

        if (ownerTransform == null)
        {
            FinalizarYLimpiar();
            yield break;
        }

        // Restaurar escala del personaje y apuntar la botella al frente
        ownerTransform.localScale = escalaOriginalJugador;
        ownerTransform.localRotation = rotOriginalJugador;

        // =====================================================================
        // FASE 2: ¡POP! + RAYO CONTINUO DE ESPUMA (~0.95s)
        // =====================================================================
        float dirInicio = ObtenerDireccion();
        Vector3 bocaInicial = ownerTransform.position + new Vector3(dirInicio * 0.88f, 0.10f, 0f);

        AudioClip clipRayo = ObtenerSonidoPopYRayoEspuma();
        if (clipRayo != null)
        {
            CorazonVida.ReproducirSonidoPersistente(clipRayo, bocaInicial, 0.96f);
        }

        // Lanzar el corcho disparado visualmente al abrir la botella
        LanzarCorchoVisual(bocaInicial, dirInicio);

        // Crear destello espumoso en la boca de la botella
        boquillaFlare = new GameObject("Espuma_BoquillaFX");
        flareSr = boquillaFlare.AddComponent<SpriteRenderer>();
        flareSr.sprite = ObtenerSpriteBoquillaEspuma();
        flareSr.sortingOrder = ownerSr != null ? ownerSr.sortingOrder + 4 : 10;

        // Crear el rayo continuo de espuma (4 frames animados burbujeantes)
        Sprite[] framesRayo = ObtenerFramesRayoEspuma();
        rayoVisual = new GameObject("RayoEspuma_Haz");
        rayoSr = rayoVisual.AddComponent<SpriteRenderer>();
        rayoSr.sprite = framesRayo[0];
        rayoSr.sortingOrder = ownerSr != null ? ownerSr.sortingOrder + 3 : 9;

        int sueloLayer = LayerMask.NameToLayer("Suelo");
        int maskSuelo = sueloLayer >= 0 ? (1 << sueloLayer) : 0;

        float elapsed = 0f;
        float tickTimer = 0f;
        float fxTimer = 0f;
        bool yaMostroBannerJefe = false;

        while (elapsed < duracionRayo && ownerTransform != null)
        {
            elapsed += Time.deltaTime;
            float norm = Mathf.Clamp01(elapsed / Mathf.Max(0.1f, duracionRayo));
            float dir = ObtenerDireccion();

            // Retroceso sutil en el personaje mientras dispara el chorro a presión
            float recoilJitter = Mathf.Sin(elapsed * 55f) * 0.04f;
            ownerTransform.localRotation = Quaternion.Euler(0f, 0f, dir * (6f + recoilJitter * 35f));
            if (ownerSr != null)
            {
                ownerSr.color = Color.Lerp(colorOriginalJugador, new Color(1.0f, 0.98f, 0.84f, 1f), 0.35f * (1f - norm));
            }

            // Botella horizontal apuntando al frente con vibración por la presión del chorro
            Vector3 bottlePos = ownerTransform.position + new Vector3(dir * (0.58f - Mathf.Abs(recoilJitter)), 0.08f + recoilJitter * 0.6f, 0f);
            botellaVisual.transform.position = bottlePos;
            botellaVisual.transform.rotation = Quaternion.Euler(0f, 0f, dir > 0f ? -90f : 90f);
            botellaVisual.transform.localScale = new Vector3(1.02f, 1.02f, 1f);

            Vector3 bocaPos = bottlePos + new Vector3(dir * 0.44f, 0.02f, 0f);

            // Detectar si una pared sólida corta el rayo
            float largoActual = alcanceMaximo;
            if (maskSuelo != 0)
            {
                RaycastHit2D wallHit = Physics2D.Raycast(bocaPos, new Vector2(dir, 0f), alcanceMaximo, maskSuelo);
                if (wallHit.collider != null && !wallHit.collider.isTrigger)
                {
                    largoActual = Mathf.Max(1.0f, wallHit.distance);
                }
            }

            // Crecimiento rapidísimo al inicio (0.08s) y estrechamiento elegante al final
            float grow = Mathf.Clamp01(elapsed / 0.08f);
            float fadeOut = norm > 0.80f ? Mathf.Clamp01(1f - (norm - 0.80f) / 0.20f) : 1f;
            float largoAnimado = largoActual * grow;

            // Pulso de grosor de espuma + animación de burbujas a 24 fps
            float widthPulse = (0.90f + Mathf.Sin(elapsed * 42f) * 0.14f) * fadeOut;
            int frameIdx = Mathf.FloorToInt(elapsed * 24f) % framesRayo.Length;
            rayoSr.sprite = framesRayo[frameIdx];
            rayoSr.flipX = dir < 0f;
            rayoSr.color = new Color(1f, 0.99f, 0.92f, Mathf.Clamp01(fadeOut * 1.15f));

            // El sprite base mide 2.0 unidades de ancho x 0.75 de alto (64x24 a 32 PPU)
            float scaleX = Mathf.Max(0.1f, largoAnimado / 2.0f);
            float scaleY = Mathf.Max(0.05f, (grosorRayo / 0.75f) * widthPulse);
            rayoVisual.transform.position = bocaPos + new Vector3(dir * (largoAnimado * 0.5f), 0f, 0f);
            rayoVisual.transform.localScale = new Vector3(scaleX, scaleY, 1f);

            // Boquilla burbujeante en la punta de la botella
            boquillaFlare.transform.position = bocaPos + new Vector3(dir * 0.10f, 0f, 0f);
            float flareScale = (0.95f + Mathf.Sin(elapsed * 48f) * 0.18f) * fadeOut;
            boquillaFlare.transform.localScale = new Vector3(flareScale, flareScale, 1f);
            boquillaFlare.transform.Rotate(0f, 0f, dir * 240f * Time.deltaTime);
            flareSr.color = new Color(1f, 0.98f, 0.86f, fadeOut);

            // Salpicaduras de espuma a lo largo del chorro y en la punta
            fxTimer -= Time.deltaTime;
            if (fxTimer <= 0f)
            {
                fxTimer = 0.065f;
                Vector3 puntaPos = bocaPos + new Vector3(dir * largoAnimado, 0f, 0f);
                EnemyDeathFeedback.SpawnRuntimeGrapeJuiceSplash(
                    puntaPos,
                    5,
                    new Color(1.0f, 0.98f, 0.88f, 1f),
                    new Color(0.98f, 0.86f, 0.40f, 1f)
                );
                Vector3 midPos = bocaPos + new Vector3(dir * (largoAnimado * UnityEngine.Random.Range(0.25f, 0.75f)), UnityEngine.Random.Range(-0.28f, 0.28f), 0f);
                EnemyDeathFeedback.SpawnRuntimeGrapeJuiceSplash(
                    midPos,
                    3,
                    new Color(1.0f, 1.0f, 0.95f, 1f),
                    new Color(0.96f, 0.90f, 0.58f, 1f)
                );
            }

            // Aplicar daño continuo en ticks a todos los enemigos y jefe atravesados por el rayo
            tickTimer -= Time.deltaTime;
            if (tickTimer <= 0f && largoAnimado > 0.4f)
            {
                tickTimer = intervaloDano;
                Vector2 boxCenter = (Vector2)bocaPos + new Vector2(dir * (largoAnimado * 0.5f), 0f);
                Vector2 boxSize = new Vector2(largoAnimado, grosorRayo * 1.15f);
                Collider2D[] hits = Physics2D.OverlapBoxAll(boxCenter, boxSize, 0f);

                HashSet<EntityId> tocadosEnTick = new HashSet<EntityId>();
                for (int i = 0; i < hits.Length; i++)
                {
                    if (hits[i] == null) continue;
                    GameObject go = hits[i].gameObject;
                    if (go == ownerTransform.gameObject) continue;

                    EntityId id = go.GetEntityId();
                    if (!tocadosEnTick.Add(id)) continue;

                    JefeWineMonster boss = go.GetComponent<JefeWineMonster>();
                    if (boss != null && !boss.EstaDerrotado)
                    {
                        boss.RecibirRayoEspumoso(danoPorTickJefe, !yaMostroBannerJefe);
                        yaMostroBannerJefe = true;
                        continue;
                    }

                    MerlotGrapeEnemy merlot = go.GetComponent<MerlotGrapeEnemy>();
                    if (merlot != null)
                    {
                        merlot.TakeDamage(danoPorTickEnemigo);
                        continue;
                    }

                    EnemigoCabSau cabSau = go.GetComponent<EnemigoCabSau>();
                    if (cabSau != null)
                    {
                        cabSau.TakeDamage(danoPorTickEnemigo);
                        continue;
                    }

                    EnemigoNebbiolo nebbiolo = go.GetComponent<EnemigoNebbiolo>();
                    if (nebbiolo != null)
                    {
                        nebbiolo.TakeDamage(danoPorTickEnemigo);
                    }
                }
            }

            yield return null;
        }

        FinalizarYLimpiar();
    }

    private void OnDestroy()
    {
        RestaurarJugadorYLimpiaVisuales();
    }

    private void FinalizarYLimpiar()
    {
        RestaurarJugadorYLimpiaVisuales();
        Action cb = alTerminar;
        alTerminar = null;
        cb?.Invoke();
        Destroy(gameObject);
    }

    private void RestaurarJugadorYLimpiaVisuales()
    {
        if (restaurado) return;
        restaurado = true;

        if (ownerTransform != null)
        {
            ownerTransform.localScale = escalaOriginalJugador;
            ownerTransform.localRotation = rotOriginalJugador;
        }
        if (ownerSr != null)
        {
            ownerSr.color = colorOriginalJugador;
        }
        if (ownerAttack != null)
        {
            ownerAttack.enabled = ataqueEstabaActivo;
        }

        if (botellaVisual != null) Destroy(botellaVisual);
        if (boquillaFlare != null) Destroy(boquillaFlare);
        if (rayoVisual != null) Destroy(rayoVisual);
    }

    // =========================================================================
    // CORCHO SALIENDO DISPARADO AL ABRIR EL VINO ESPUMOSO
    // =========================================================================
    private static void LanzarCorchoVisual(Vector3 pos, float dir)
    {
        GameObject cork = new GameObject("CorchoEspumoso_FX");
        cork.transform.position = pos;
        cork.transform.localScale = new Vector3(0.65f, 0.65f, 1f);

        SpriteRenderer sr = cork.AddComponent<SpriteRenderer>();
        sr.sprite = ObtenerSpriteCorchoRapido();
        sr.sortingOrder = 11;

        CorchoVolandoFX fx = cork.AddComponent<CorchoVolandoFX>();
        fx.velocidad = new Vector2(dir * 16.5f, 4.2f);
        fx.dir = dir;
    }

    private class CorchoVolandoFX : MonoBehaviour
    {
        public Vector2 velocidad;
        public float dir = 1f;
        private float vida = 0.45f;

        private void Update()
        {
            vida -= Time.deltaTime;
            if (vida <= 0f)
            {
                Destroy(gameObject);
                return;
            }
            velocidad.y -= 18f * Time.deltaTime;
            transform.position += (Vector3)(velocidad * Time.deltaTime);
            transform.Rotate(0f, 0f, -dir * 720f * Time.deltaTime);
        }
    }

    // =========================================================================
    // SPRITES PROCEDURALES PIXEL-ART (BOTELLA ESPUMOSO + RAYO DE ESPUMA)
    // =========================================================================
    private static Sprite cachedBotellaEspumoso;
    private static Sprite cachedBoquillaEspuma;
    private static Sprite cachedCorchoRapido;
    private static Sprite[] cachedFramesRayo;

    private static Sprite ObtenerSpriteBotellaEspumoso()
    {
        if (cachedBotellaEspumoso != null) return cachedBotellaEspumoso;

        const int w = 20;
        const int h = 36;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;

        Color clear = Color.clear;
        Color outline = new Color(0.10f, 0.08f, 0.06f, 1f);
        Color glassDark = new Color(0.06f, 0.24f, 0.14f, 1f);
        Color glassMid = new Color(0.11f, 0.42f, 0.22f, 1f);
        Color glassHi = new Color(0.45f, 0.88f, 0.56f, 1f);
        Color foilGold = new Color(1.0f, 0.84f, 0.24f, 1f);
        Color foilLight = new Color(1.0f, 0.96f, 0.68f, 1f);
        Color cork = new Color(0.86f, 0.66f, 0.38f, 1f);
        Color labelWhite = new Color(1.0f, 0.98f, 0.88f, 1f);
        Color foamSpark = new Color(1.0f, 0.99f, 0.92f, 1f);

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                int hw = 0;
                if (y >= 2 && y <= 17) hw = 6;
                else if (y >= 18 && y <= 20) hw = 5;
                else if (y >= 21 && y <= 22) hw = 4;
                else if (y >= 23 && y <= 30) hw = 3;
                else if (y >= 31 && y <= 33) hw = 3; // Corcho de champagne redondeado

                int dx = Mathf.Abs(x - 9);
                bool inside = hw > 0 && dx <= hw;
                if (!inside)
                {
                    tex.SetPixel(x, y, clear);
                    continue;
                }

                bool border = (dx == hw) || (y == 2) || (y == 33);
                if (border)
                    tex.SetPixel(x, y, outline);
                else if (y >= 31)
                    tex.SetPixel(x, y, (x <= 8) ? foamSpark : cork);
                else if (y >= 23)
                    tex.SetPixel(x, y, (x <= 8) ? foilLight : foilGold);
                else if (y >= 8 && y <= 15 && dx <= 4)
                    tex.SetPixel(x, y, (y == 8 || y == 15) ? foilGold : labelWhite);
                else if (x == 9 - hw + 1 && y >= 4 && y <= 21)
                    tex.SetPixel(x, y, glassHi);
                else if (x >= 10 + hw - 2)
                    tex.SetPixel(x, y, glassDark);
                else
                    tex.SetPixel(x, y, glassMid);
            }
        }

        tex.Apply();
        cachedBotellaEspumoso = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 30f);
        return cachedBotellaEspumoso;
    }

    private static Sprite ObtenerSpriteCorchoRapido()
    {
        if (cachedCorchoRapido != null) return cachedCorchoRapido;

        const int w = 12, h = 10;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        Color outline = new Color(0.16f, 0.09f, 0.05f, 1f);
        Color cork = new Color(0.88f, 0.68f, 0.40f, 1f);
        Color hi = new Color(1.0f, 0.92f, 0.68f, 1f);

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                bool inside = x >= 2 && x <= 9 && y >= 2 && y <= 7;
                if (!inside) tex.SetPixel(x, y, Color.clear);
                else if (x == 2 || x == 9 || y == 2 || y == 7) tex.SetPixel(x, y, outline);
                else if (y >= 5) tex.SetPixel(x, y, hi);
                else tex.SetPixel(x, y, cork);
            }
        }
        tex.Apply();
        cachedCorchoRapido = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 28f);
        return cachedCorchoRapido;
    }

    private static Sprite ObtenerSpriteBoquillaEspuma()
    {
        if (cachedBoquillaEspuma != null) return cachedBoquillaEspuma;

        const int size = 32;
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
                float angle = Mathf.Atan2(dy, dx);
                float edge = 0.82f + 0.16f * Mathf.Sin(angle * 7f);

                if (r > edge)
                    tex.SetPixel(x, y, Color.clear);
                else if (r > edge * 0.62f)
                    tex.SetPixel(x, y, new Color(1.0f, 0.92f, 0.54f, 0.78f));
                else
                    tex.SetPixel(x, y, new Color(1.0f, 0.99f, 0.94f, 0.98f));
            }
        }

        tex.Apply();
        cachedBoquillaEspuma = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 28f);
        return cachedBoquillaEspuma;
    }

    private static Sprite[] ObtenerFramesRayoEspuma()
    {
        if (cachedFramesRayo != null && cachedFramesRayo.Length == 4 && cachedFramesRayo[0] != null)
            return cachedFramesRayo;

        const int w = 64;
        const int h = 24;
        cachedFramesRayo = new Sprite[4];

        Color clear = Color.clear;
        Color outerGold = new Color(1.0f, 0.90f, 0.45f, 0.58f);
        Color foamCream = new Color(1.0f, 0.96f, 0.78f, 0.92f);
        Color foamCore = new Color(1.0f, 1.0f, 0.97f, 1.0f);
        Color bubbleRing = new Color(0.95f, 0.84f, 0.46f, 0.88f);

        for (int f = 0; f < 4; f++)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            float shift = f * 16f;

            for (int y = 0; y < h; y++)
            {
                float ny = Mathf.Abs((y - (h - 1) * 0.5f) / ((h - 1) * 0.5f)); // 0 centro, 1 borde
                for (int x = 0; x < w; x++)
                {
                    float sx = (x - shift + w) % w;
                    float waveEdge = 0.86f + 0.13f * Mathf.Sin((sx / w) * Mathf.PI * 6f);
                    float waveCore = 0.48f + 0.10f * Mathf.Cos((sx / w) * Mathf.PI * 8f);

                    if (ny > waveEdge)
                    {
                        tex.SetPixel(x, y, clear);
                    }
                    else if (ny > waveEdge - 0.16f)
                    {
                        // Borde exterior burbujeante dorado-espuma
                        bool froth = ((x + y + f * 3) % 3 == 0);
                        tex.SetPixel(x, y, froth ? foamCream : outerGold);
                    }
                    else if (ny > waveCore)
                    {
                        // Zona intermedia con burbujas en movimiento rápido
                        int bx = (int)sx % 12;
                        int by = y % 7;
                        bool isBubble = (bx == 4 || bx == 5) && (by == 2 || by == 3);
                        tex.SetPixel(x, y, isBubble ? bubbleRing : foamCream);
                    }
                    else
                    {
                        // Núcleo blanco-crema luminoso a alta presión
                        bool streak = ((int)sx % 16 < 6) && (y == h / 2 || y == h / 2 - 1);
                        tex.SetPixel(x, y, streak ? new Color(1f, 0.97f, 0.80f, 1f) : foamCore);
                    }
                }
            }

            tex.Apply();
            cachedFramesRayo[f] = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 32f);
        }

        return cachedFramesRayo;
    }

    // =========================================================================
    // SONIDOS PROCEDURALES: AGITAR BOTELLA + ¡POP! Y RAYO DE ESPUMA
    // =========================================================================
    private static AudioClip cachedShakeClip;
    private static AudioClip cachedBeamClip;

    private static AudioClip ObtenerSonidoAgitarBotella()
    {
        if (cachedShakeClip != null) return cachedShakeClip;

        const int sr = 44100;
        const float dur = 0.58f;
        int n = Mathf.RoundToInt(sr * dur);
        float[] data = new float[n];
        System.Random rng = new System.Random(9012);
        float lp = 0f;

        for (int i = 0; i < n; i++)
        {
            float t = (float)i / sr;
            float p = t / dur;

            // Pulso rítmico de líquido agitándose dentro de la botella (6 sacudidas rápidas)
            float slosh = Mathf.Pow(Mathf.Abs(Mathf.Sin(t * 2f * Mathf.PI * 6.5f)), 1.4f);
            float white = (float)(rng.NextDouble() * 2.0 - 1.0);
            lp += (0.14f + 0.14f * p) * (white - lp);

            // Siseo creciente de presión acumulada en el corcho
            float fizz = (white - lp) * (0.18f + 0.55f * p * p);
            float bottleTone = Mathf.Sin(2f * Mathf.PI * (220f + 160f * p) * t) * slosh * 0.18f;

            float env = Mathf.Clamp01(t / 0.03f) * Mathf.Clamp01((dur - t) / 0.04f);
            data[i] = Mathf.Clamp((lp * slosh * 0.85f + fizz + bottleTone) * env, -0.92f, 0.92f);
        }

        cachedShakeClip = AudioClip.Create("SFX_AgitarEspumoso", n, 1, sr, false);
        cachedShakeClip.SetData(data, 0);
        return cachedShakeClip;
    }

    private static AudioClip ObtenerSonidoPopYRayoEspuma()
    {
        if (cachedBeamClip != null) return cachedBeamClip;

        const int sr = 44100;
        const float dur = 1.02f;
        int n = Mathf.RoundToInt(sr * dur);
        float[] data = new float[n];
        System.Random rng = new System.Random(9055);
        float lp = 0f;
        float phasePop = 0f;
        float phaseBeam = 0f;

        for (int i = 0; i < n; i++)
        {
            float t = (float)i / sr;

            // 1. ¡POP! característico de botella de champagne (primeros 0.09s)
            float fPop = 420f * Mathf.Exp(-t * 36f) + 120f;
            phasePop += 2f * Mathf.PI * fPop / sr;
            float pop = Mathf.Sin(phasePop) * Mathf.Exp(-t * 28f) * 0.95f;

            // 2. Chorro continuo efervescente de espuma a presión (0.04s -> 1.0s)
            float beamEnv = Mathf.Clamp01((t - 0.02f) / 0.05f) * Mathf.Clamp01((dur - t) / 0.16f);
            float white = (float)(rng.NextDouble() * 2.0 - 1.0);
            lp += 0.22f * (white - lp);

            // Efervescencia intensa (ruido agudo + burbujeo rápido)
            float fizz = (white - lp * 0.55f) * (0.68f + 0.16f * Mathf.Sin(t * 2f * Mathf.PI * 34f));

            // Cuerpo energético tipo rayo láser burbujeante
            float fLaser = 190f + 45f * Mathf.Sin(t * 2f * Mathf.PI * 16f);
            phaseBeam += 2f * Mathf.PI * fLaser / sr;
            float beamCore = (Mathf.Sin(phaseBeam) * 0.30f + Mathf.Sin(phaseBeam * 2.5f) * 0.16f);

            float val = pop + (fizz * 0.62f + beamCore) * beamEnv;
            data[i] = Mathf.Clamp(val * 0.85f, -0.95f, 0.95f);
        }

        cachedBeamClip = AudioClip.Create("SFX_PopYRayoEspuma", n, 1, sr, false);
        cachedBeamClip.SetData(data, 0);
        return cachedBeamClip;
    }
}
