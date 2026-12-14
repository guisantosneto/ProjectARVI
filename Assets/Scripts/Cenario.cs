using UnityEngine;

/// <summary>
/// Monta o cenário do Duck Hunt com os sprites pixel art: relva alta (de onde saem os patos),
/// arbustos, árvores e nuvens.
///
/// Modo AR (realidade mista): a sala real é o fundo (passthrough). Não há chão nem céu virtuais,
/// e o cenário fica num arco à frente do jogador, à escala de uma sala.
/// Modo VR: chão de terra, céu azul do Duck Hunt e cenário à volta, mais longe.
///
/// O cenário fica virado para a direção para onde aponta o objeto Cenario (seta azul, eixo Z).
/// Os sprites ficam virados para o centro, porque o jogador está sempre no meio.
/// </summary>
public class Cenario : MonoBehaviour
{
    [Header("Modo")]
    [Tooltip("Ligado: realidade mista (a sala real é o fundo). Desligado: VR com chão e céu do Duck Hunt.")]
    public bool modoAR = true;
    [Tooltip("Largura do cenário à frente do jogador, em graus. 360 = à volta toda.")]
    [Range(30, 360)] public float anguloCena = 360f;

    [Header("Sprites (Assets/Sprites/Cenario_HUD)")]
    public Sprite relva;
    public Sprite arbusto;
    public Sprite arvore;
    public Sprite[] nuvens;
    [Tooltip("Opcional. Se vazio, usa o mesmo material dos patos (que sabemos que aparece na build).")]
    public Material materialSprites;

    [Header("Relva alta (anel)")]
    public float raioRelva = 3f;          // metros
    public float alturaRelva = 0.7f;
    [Tooltip("Segunda fila de relva, mais atrás, para esconder as emendas entre painéis.")]
    public bool duasFilas = true;
    public float distanciaEntreFilas = 0.25f;
    [Range(0.5f, 1f)] public float sobreposicao = 0.75f; // menor = painéis mais sobrepostos

    [Header("Chão de relva (ilha à volta do jogador)")]
    public bool chaoRelva = true;
    [Tooltip("Tamanho de cada 'pixel' do chão, em metros (estilo pixel art).")]
    public float pixelChao = 0.04f;
    public Color relvaClara = new Color(0.55f, 0.78f, 0.20f);
    public Color relvaMedia = new Color(0.40f, 0.66f, 0.14f);
    public Color relvaEscura = new Color(0.25f, 0.48f, 0.10f);

    [Header("Arbustos")]
    public int numArbustos = 5;
    public Vector2 raioArbustos = new Vector2(3.3f, 3.8f);
    public float alturaArbusto = 1.0f;

    [Header("Árvores")]
    public int numArvores = 3;
    public Vector2 raioArvores = new Vector2(4f, 4.5f);
    public float alturaArvore = 3.2f;

    [Header("Nuvens")]
    [Tooltip("Em AR as nuvens ficariam no teto da sala; por isso vêm desligadas.")]
    public bool nuvensEmAR = false;
    public int numNuvens = 4;
    public float raioNuvens = 8f;
    public Vector2 alturaNuvens = new Vector2(3f, 4f);
    public float larguraNuvem = 2f;

    [Header("Só em VR: chão e céu")]
    public Color corChao = new Color(0.45f, 0.29f, 0.12f);   // terra do Duck Hunt
    public Color corCeu = new Color(0.25f, 0.75f, 1f);        // #3FBFFF

    [Tooltip("Muda a posição aleatória dos arbustos/árvores/nuvens. Mesmo número = mesmo cenário.")]
    public int semente = 7;

    Vector3 centro;
    float direcaoBase; // ângulo (graus) para onde o cenário está virado

    void Start()
    {
        Random.State antes = Random.state;
        Random.InitState(semente);

        // Materiais por defeito ou criados por código podem ser retirados da build e aparecer a rosa:
        // todo o cenário usa o material dos patos, que já vai na build.
        if (!materialSprites)
        {
            DuckSpawner spawner = FindAnyObjectByType<DuckSpawner>();
            if (spawner && spawner.duckPrefab)
            {
                var patoSr = spawner.duckPrefab.GetComponentInChildren<SpriteRenderer>(true);
                if (patoSr) materialSprites = patoSr.sharedMaterial;
            }
        }

        centro = transform.position;
        Vector3 f = transform.forward; f.y = 0;
        direcaoBase = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;

        if (relva) CriarRelva();
        if (chaoRelva) CriarChaoRelva();
        if (arbusto) Espalhar(arbusto, numArbustos, raioArbustos, alturaArbusto, "Arbusto");
        if (arvore) Espalhar(arvore, numArvores, raioArvores, alturaArvore, "Arvore");
        if (nuvens != null && nuvens.Length > 0 && (!modoAR || nuvensEmAR)) CriarNuvens();

        if (modoAR) FundoTransparente();
        else { CriarChao(); PintarCeu(); }

        Random.state = antes;
    }

    // ---------- ângulos dentro do arco do cenário ----------

    /// <summary>Ângulo (graus) do elemento i de n, espalhado pelo arco à frente.</summary>
    float AnguloNoArco(float t) // t entre 0 e 1
    {
        if (anguloCena >= 359f) return direcaoBase + t * 360f;
        return direcaoBase - anguloCena * 0.5f + t * anguloCena;
    }

    Vector3 PontoNoChao(float anguloGraus, float raio, float y = 0f)
    {
        float a = anguloGraus * Mathf.Deg2Rad;
        return centro + new Vector3(Mathf.Sin(a) * raio, y, Mathf.Cos(a) * raio);
    }

    // ---------- peças ----------

    void CriarRelva()
    {
        CriarFilaRelva(raioRelva, 0f, 1f);
        // a segunda fila fica mais atrás, desencontrada meio painel, e um pouco mais alta
        if (duasFilas) CriarFilaRelva(raioRelva + distanciaEntreFilas, 0.5f, 1.15f);
    }

    void CriarFilaRelva(float raio, float desencontro, float fatorAltura)
    {
        float alturaFila = alturaRelva * fatorAltura;
        float largura = alturaFila * relva.bounds.size.x / relva.bounds.size.y;
        float comprimentoArco = 2f * Mathf.PI * raio * (anguloCena / 360f);
        int n = Mathf.Max(2, Mathf.CeilToInt(comprimentoArco / (largura * sobreposicao)));
        for (int i = 0; i < n; i++)
        {
            float t = (i + desencontro + (anguloCena >= 359f ? 0f : 0.5f)) / n;
            float r = raio + Random.Range(-0.05f, 0.05f);           // pequenas irregularidades
            float h = alturaFila * Random.Range(0.85f, 1.2f);         // alturas variadas
            SpriteRenderer sr = CriarSprite(relva, PontoNoChao(AnguloNoArco(t), r), h, "Relva");
            sr.flipX = Random.value < 0.5f;                            // evita padrões repetidos
        }
    }

    /// <summary>Ilha de relva em pixel art, redonda, à volta do jogador (até ao anel de relva alta).</summary>
    void CriarChaoRelva()
    {
        float raio = raioRelva + (duasFilas ? distanciaEntreFilas : 0f) + 0.1f;
        int lado = Mathf.Clamp(Mathf.CeilToInt(2f * raio / pixelChao), 16, 512);
        var tex = new Texture2D(lado, lado, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;              // píxeis nítidos
        tex.wrapMode = TextureWrapMode.Clamp;

        var px = new Color[lado * lado];
        float c = (lado - 1) * 0.5f;
        for (int y = 0; y < lado; y++)
            for (int x = 0; x < lado; x++)
            {
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c; // 0 no centro, 1 na borda
                if (d > 1f) { px[y * lado + x] = Color.clear; continue; }
                // tufos: ruído com manchas maiores (Perlin) e pontos soltos
                float manchas = Mathf.PerlinNoise(x * 0.12f + semente, y * 0.12f);
                float r = Random.value;
                Color cor = manchas > 0.6f ? relvaClara : manchas < 0.35f ? relvaEscura : relvaMedia;
                if (r < 0.08f) cor = relvaClara;        // pontos claros (folhas ao sol)
                else if (r < 0.14f) cor = relvaEscura;  // pontos escuros
                px[y * lado + x] = cor;
            }
        tex.SetPixels(px);
        tex.Apply();

        Sprite s = Sprite.Create(tex, new Rect(0, 0, lado, lado), new Vector2(0.5f, 0.5f), lado / (2f * raio));
        var chao = new GameObject("ChaoRelva");
        chao.transform.SetParent(transform, false);
        chao.transform.position = centro + Vector3.up * 0.005f; // um milímetro acima do chão real
        chao.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        var sr = chao.AddComponent<SpriteRenderer>();
        sr.sprite = s;
        if (materialSprites) sr.sharedMaterial = materialSprites;
    }

    void Espalhar(Sprite sprite, int quantos, Vector2 raio, float altura, string nome)
    {
        for (int i = 0; i < quantos; i++)
        {
            float t = (i + Random.Range(0.2f, 0.8f)) / quantos;
            float r = Random.Range(raio.x, raio.y);
            float h = altura * Random.Range(0.9f, 1.1f);
            CriarSprite(sprite, PontoNoChao(AnguloNoArco(t), r), h, nome);
        }
    }

    void CriarNuvens()
    {
        for (int i = 0; i < numNuvens; i++)
        {
            Sprite s = nuvens[Random.Range(0, nuvens.Length)];
            if (!s) continue;
            float t = (i + Random.Range(0.1f, 0.9f)) / numNuvens;
            Vector3 pos = PontoNoChao(AnguloNoArco(t), raioNuvens, Random.Range(alturaNuvens.x, alturaNuvens.y));
            float altura = larguraNuvem * s.bounds.size.y / s.bounds.size.x; // nas nuvens dá-se a largura
            CriarSprite(s, pos, altura, "Nuvem", false);
        }
    }

    /// <summary>Cria um sprite com a altura pedida em metros, assente no chão, virado para o centro.</summary>
    SpriteRenderer CriarSprite(Sprite sprite, Vector3 pos, float alturaMetros, string nome, bool assenteNoChao = true)
    {
        var go = new GameObject(nome);
        go.transform.SetParent(transform, true);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        if (materialSprites) sr.sharedMaterial = materialSprites;

        // escala para a altura pedida, seja qual for o Pixels Per Unit do sprite
        float escala = alturaMetros / sprite.bounds.size.y;
        go.transform.localScale = Vector3.one * escala;

        // sobe o sprite para a base ficar no chão (o pivot costuma ser o centro)
        if (assenteNoChao) pos.y += (sprite.bounds.size.y * 0.5f - sprite.bounds.center.y) * escala;
        go.transform.position = pos;

        Vector3 paraFora = pos - centro; paraFora.y = 0;
        if (paraFora.sqrMagnitude > 0.001f) go.transform.rotation = Quaternion.LookRotation(paraFora, Vector3.up);
        return sr;
    }

    // ---------- fundo ----------

    /// <summary>AR: fundo transparente, para se ver a sala real (passthrough).</summary>
    void FundoTransparente()
    {
        foreach (Camera cam in FindObjectsByType<Camera>(FindObjectsSortMode.None))
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0, 0, 0, 0);
        }
    }

    /// <summary>VR: céu azul do Duck Hunt.</summary>
    void PintarCeu()
    {
        foreach (Camera cam in FindObjectsByType<Camera>(FindObjectsSortMode.None))
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = corCeu;
        }
    }

    /// <summary>VR: chão de terra (um sprite branco pintado, para não depender de materiais por defeito).</summary>
    void CriarChao()
    {
        var tex = new Texture2D(4, 4);
        var px = new Color[16];
        for (int i = 0; i < px.Length; i++) px[i] = Color.white;
        tex.SetPixels(px);
        tex.Apply();
        Sprite branco = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);

        var chao = new GameObject("Chao");
        chao.transform.SetParent(transform, false);
        chao.transform.position = centro - Vector3.up * 0.005f; // por baixo da ilha de relva
        chao.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        chao.transform.localScale = new Vector3(80f, 80f, 1f);
        var sr = chao.AddComponent<SpriteRenderer>();
        sr.sprite = branco;
        sr.color = corChao;
        if (materialSprites) sr.sharedMaterial = materialSprites;
    }
}
