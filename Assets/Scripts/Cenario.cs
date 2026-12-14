using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Monta à volta do jogador o cenário do Duck Hunt, com os sprites pixel art:
/// chão de terra, anel de relva alta (de onde saem os patos), arbustos, árvores e nuvens,
/// e o céu azul do jogo original. Tudo é criado ao arrancar; afina-se no Inspector.
/// Os sprites ficam virados para o centro, porque o jogador está sempre no meio.
/// </summary>
public class Cenario : MonoBehaviour
{
    [Header("Sprites (Assets/Sprites/Cenario_HUD)")]
    public Sprite relva;
    public Sprite arbusto;
    public Sprite arvore;
    public Sprite[] nuvens;

    [Tooltip("Opcional: material para os sprites. Se vazio, usa o mesmo material dos patos (que sabemos que aparece na build).")]
    public Material materialSprites;

    [Header("Relva: anel à volta do jogador")]
    public float raioRelva = 6f;          // metros
    public float alturaRelva = 1.1f;      // metros

    [Header("Arbustos")]
    public int numArbustos = 6;
    public Vector2 raioArbustos = new Vector2(7f, 9f);
    public float alturaArbusto = 1.6f;

    [Header("Árvores")]
    public int numArvores = 5;
    public Vector2 raioArvores = new Vector2(10f, 14f);
    public float alturaArvore = 5f;

    [Header("Nuvens")]
    public int numNuvens = 8;
    public float raioNuvens = 30f;
    public Vector2 alturaNuvens = new Vector2(9f, 14f);
    public float larguraNuvem = 6f;

    [Header("Chão e céu")]
    public bool criarChao = true;
    public Color corChao = new Color(0.45f, 0.29f, 0.12f);   // terra do Duck Hunt
    [Tooltip("Pinta o fundo da câmara com o azul do Duck Hunt. Desliga se usares passthrough (realidade mista).")]
    public bool ceuAzul = true;
    public Color corCeu = new Color(0.25f, 0.75f, 1f);        // #3FBFFF

    [Tooltip("Muda as posições aleatórias das árvores/arbustos/nuvens. Mesmo número = mesmo cenário.")]
    public int semente = 7;

    void Start()
    {
        Random.State antes = Random.state;
        Random.InitState(semente);

        // Materiais por defeito ou criados por código podem ser retirados da build e aparecer a rosa.
        // Por isso todo o cenário usa o material dos patos, que já vai na build.
        if (!materialSprites)
        {
            DuckSpawner spawner = FindAnyObjectByType<DuckSpawner>();
            if (spawner && spawner.duckPrefab)
            {
                var patoSr = spawner.duckPrefab.GetComponentInChildren<SpriteRenderer>(true);
                if (patoSr) materialSprites = patoSr.sharedMaterial;
            }
        }

        Vector3 centro = transform.position;
        if (criarChao) CriarChao(centro);
        if (relva) CriarAnelRelva(centro);
        if (arbusto) Espalhar(arbusto, numArbustos, raioArbustos, alturaArbusto, centro, 0f, "Arbusto");
        if (arvore) Espalhar(arvore, numArvores, raioArvores, alturaArvore, centro, 0f, "Arvore");
        if (nuvens != null && nuvens.Length > 0) CriarNuvens(centro);
        if (ceuAzul) PintarCeu();

        Random.state = antes;
    }

    // ---------- peças ----------

    void CriarChao(Vector3 centro)
    {
        // O chão é um sprite branco de 1 x 1, pintado com a cor da terra e deitado no chão.
        // (Um plano 3D usaria o material por defeito, que pode faltar na build.)
        var tex = new Texture2D(4, 4);
        var px = new Color[16];
        for (int i = 0; i < px.Length; i++) px[i] = Color.white;
        tex.SetPixels(px);
        tex.Apply();
        Sprite branco = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f); // 1 unidade

        var chao = new GameObject("Chao");
        chao.transform.SetParent(transform, false);
        chao.transform.position = centro;
        chao.transform.rotation = Quaternion.Euler(90f, 0f, 0f); // deitado, virado para cima
        chao.transform.localScale = new Vector3(80f, 80f, 1f);   // 80 x 80 m
        var sr = chao.AddComponent<SpriteRenderer>();
        sr.sprite = branco;
        sr.color = corChao;
        if (materialSprites) sr.sharedMaterial = materialSprites;
    }

    void CriarAnelRelva(Vector3 centro)
    {
        // quantos pedaços de relva cabem no perímetro do círculo
        float largura = LarguraDoSprite(relva, alturaRelva);
        int n = Mathf.Max(8, Mathf.CeilToInt(2f * Mathf.PI * raioRelva / (largura * 0.95f)));
        for (int i = 0; i < n; i++)
        {
            float ang = i * Mathf.PI * 2f / n;
            Vector3 pos = centro + new Vector3(Mathf.Sin(ang), 0, Mathf.Cos(ang)) * raioRelva;
            CriarSprite(relva, pos, alturaRelva, centro, "Relva");
        }
    }

    void Espalhar(Sprite sprite, int quantos, Vector2 raio, float altura, Vector3 centro, float y, string nome)
    {
        // distribui à volta, com um pouco de aleatoriedade, para não ficarem todos em fila
        for (int i = 0; i < quantos; i++)
        {
            float ang = (i + Random.Range(0.15f, 0.85f)) * Mathf.PI * 2f / quantos;
            float r = Random.Range(raio.x, raio.y);
            float h = altura * Random.Range(0.85f, 1.15f);
            Vector3 pos = centro + new Vector3(Mathf.Sin(ang) * r, y, Mathf.Cos(ang) * r);
            CriarSprite(sprite, pos, h, centro, nome);
        }
    }

    void CriarNuvens(Vector3 centro)
    {
        for (int i = 0; i < numNuvens; i++)
        {
            Sprite s = nuvens[Random.Range(0, nuvens.Length)];
            if (!s) continue;
            float ang = (i + Random.Range(0.1f, 0.9f)) * Mathf.PI * 2f / numNuvens;
            float y = Random.Range(alturaNuvens.x, alturaNuvens.y);
            Vector3 pos = centro + new Vector3(Mathf.Sin(ang) * raioNuvens, y, Mathf.Cos(ang) * raioNuvens);
            // nas nuvens dá-se a largura e não a altura
            float altura = larguraNuvem * s.bounds.size.y / s.bounds.size.x;
            CriarSprite(s, pos, altura, centro, "Nuvem", false);
        }
    }

    /// <summary>Cria um sprite assente em "pos" (base no chão), com a altura pedida em metros, virado para o centro.</summary>
    void CriarSprite(Sprite sprite, Vector3 pos, float alturaMetros, Vector3 centro, string nome, bool assenteNoChao = true)
    {
        var go = new GameObject(nome);
        go.transform.SetParent(transform, false);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        if (materialSprites) sr.sharedMaterial = materialSprites;

        // escala para a altura pedida, seja qual for o Pixels Per Unit do sprite
        float escala = alturaMetros / sprite.bounds.size.y;
        go.transform.localScale = Vector3.one * escala;

        // o pivot dos sprites costuma ser o centro: sobe metade da altura para a base ficar no chão
        if (assenteNoChao) pos.y += (sprite.bounds.size.y * 0.5f - sprite.bounds.center.y) * escala;
        go.transform.position = pos;

        // virado para o centro (onde está o jogador)
        Vector3 paraFora = pos - centro; paraFora.y = 0;
        if (paraFora.sqrMagnitude > 0.001f) go.transform.rotation = Quaternion.LookRotation(paraFora, Vector3.up);
    }

    float LarguraDoSprite(Sprite s, float altura) => altura * s.bounds.size.x / s.bounds.size.y;

    void PintarCeu()
    {
        foreach (Camera cam in FindObjectsByType<Camera>(FindObjectsSortMode.None))
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = corCeu;
        }
    }
}
