using System.Collections;
using UnityEngine;

/// <summary>
/// O cão do Duck Hunt. Depois de cada par de patos sobe de trás da relva:
/// - segura 1 ou 2 patos, se acertaste;
/// - ri-se de ti, se falhaste todos.
/// Os desenhos vêm de Assets/Resources/DuckHunt_Cao (folha cortada em grelha de 64 x 64):
/// 0 e 1 = a rir, 2 = com 1 pato, 3 = com 2 patos.
/// É criado automaticamente pelo GameManager se não existir na cena.
/// </summary>
public class Dog : MonoBehaviour
{
    [Tooltip("Distância ao jogador (logo atrás do anel de relva).")]
    public float distancia = 3.5f;
    [Tooltip("Altura do cão, em metros.")]
    public float altura = 0.9f;
    [Tooltip("Altura da base do cão quando aparece: tem de ficar bem acima da relva para se ver (metros).")]
    public float alturaVisivel = 0.6f;
    [Tooltip("Altura da base do cão quando está escondido atrás da relva (metros).")]
    public float alturaEscondido = -0.5f;
    public float tempoSubir = 0.35f;
    public float tempoMostrar = 1.2f;
    public float tempoRir = 1.6f;
    [Tooltip("Opcional. Se vazio, usa o mesmo material dos patos (que sabemos que aparece na build).")]
    public Material material;

    SpriteRenderer sr;
    Sprite[] frames;

    void Awake()
    {
        frames = Resources.LoadAll<Sprite>("DuckHunt_Cao");
        System.Array.Sort(frames, (a, b) => Numero(a).CompareTo(Numero(b)));
        if (frames.Length < 4) Debug.LogWarning($"[Dog] A folha Assets/Resources/DuckHunt_Cao tem {frames.Length} desenhos; precisa de 4 (corta-a em grelha de 64 x 64).");

        sr = gameObject.AddComponent<SpriteRenderer>();
        if (!material)
        {
            DuckSpawner spawner = FindAnyObjectByType<DuckSpawner>();
            if (spawner && spawner.duckPrefab)
            {
                var patoSr = spawner.duckPrefab.GetComponentInChildren<SpriteRenderer>(true);
                if (patoSr) material = patoSr.sharedMaterial;
            }
        }
        if (material) sr.sharedMaterial = material;
        sr.enabled = false;
    }

    /// <summary>O cão aparece com os patos apanhados (1 ou 2), na direção de onde caíram.</summary>
    public IEnumerator MostrarPatos(int quantos, Vector3 direcao)
    {
        if (frames.Length < 4) yield break;
        Colocar(direcao, frames[quantos >= 2 ? 3 : 2]);
        yield return Mover(alturaEscondido, alturaVisivel);
        yield return new WaitForSeconds(tempoMostrar);
        yield return Mover(alturaVisivel, alturaEscondido);
        sr.enabled = false;
    }

    /// <summary>O cão ri-se do jogador (à frente dele).</summary>
    public IEnumerator Rir(Vector3 direcao)
    {
        if (frames.Length < 4) yield break;
        Colocar(direcao, frames[0]);
        yield return Mover(alturaEscondido, alturaVisivel);
        float t = 0;
        while (t < tempoRir)
        {
            sr.sprite = frames[Mathf.FloorToInt(t / 0.15f) % 2 == 0 ? 0 : 1];
            t += Time.deltaTime;
            yield return null;
        }
        yield return Mover(alturaVisivel, alturaEscondido);
        sr.enabled = false;
    }

    void Colocar(Vector3 direcao, Sprite s)
    {
        Transform olhos = Camera.main.transform;
        Vector3 jogador = olhos.position; jogador.y = 0;
        direcao.y = 0;
        if (direcao.sqrMagnitude < 0.01f) { direcao = olhos.forward; direcao.y = 0; }
        direcao.Normalize();

        sr.sprite = s;
        transform.localScale = Vector3.one * (altura / s.bounds.size.y);
        transform.position = jogador + direcao * distancia;
        transform.rotation = Quaternion.LookRotation(direcao, Vector3.up); // virado para o jogador
        sr.enabled = true;
    }

    IEnumerator Mover(float deY, float paraY)
    {
        float t = 0;
        while (t < tempoSubir)
        {
            t += Time.deltaTime;
            Vector3 p = transform.position;
            // y é a base do cão: soma meia altura porque o pivot do sprite é o centro
            p.y = Mathf.Lerp(deY, paraY, t / tempoSubir) + altura * 0.5f;
            transform.position = p;
            yield return null;
        }
    }

    static int Numero(Sprite s)
    {
        int i = s.name.LastIndexOf('_');
        return int.TryParse(s.name.Substring(i + 1), out int n) ? n : 0;
    }
}
