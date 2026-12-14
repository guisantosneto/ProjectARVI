using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Regras do Duck Hunt original (NES):
/// - cada ronda tem 10 patos;
/// - Game A: 1 pato de cada vez, 3 balas por pato;
///   Game B: 2 patos de cada vez, 3 balas por par;
/// - se as balas acabam ou o tempo passa, os patos fogem;
/// - para passar de ronda é preciso acertar no mínimo de patos da "pass line"
///   (6 nas rondas 1-10, 7 nas 11-12, 8 nas 13-14, 9 nas 15-19, 10 a partir da 20);
///   se não, é Game Over;
/// - pontos por cor e por ronda; bónus PERFECT se acertar nos 10;
/// - os patos ficam mais rápidos a cada ronda.
/// </summary>
public class GameManager : MonoBehaviour
{
    public DuckSpawner spawner;
    public GameHUD hud; // opcional: se vazio, é criado automaticamente
    public Dog dog;     // opcional: se vazio, é criado automaticamente

    [Header("Modo")]
    [Tooltip("1 = Game A (um pato de cada vez), 2 = Game B (dois patos de cada vez)")]
    [Range(1, 2)] public int ducksAtOnce = 2;

    [Header("Regras")]
    public int ducksPerRound = 10;
    public int bulletsPerWave = 3;
    [Tooltip("Para testar: a arma nunca fica sem balas.")]
    public bool infiniteBullets = false;

    [Header("Velocidade (m/s) e tempo de voo")]
    public float speedPreto = 0.5f;       // lento
    public float speedAzul = 0.65f;       // médio
    public float speedVermelho = 0.8f;    // rápido
    public float speedIncreasePerRound = 0.06f; // +6% por ronda
    public float maxSpeedMultiplier = 2.2f;
    public float flightTimeStart = 6f;    // segundos até fugir na ronda 1
    public float flightTimeMin = 3f;

    [Header("Probabilidade de cada cor")]
    [Range(0, 1)] public float chancePreto = 0.5f;
    [Range(0, 1)] public float chanceAzul = 0.35f; // o resto é vermelho

    [Header("Pausas")]
    public float roundIntroTime = 2f;
    public float pauseBetweenWaves = 1.2f;
    public float pauseAfterRound = 2.5f;
    public float gameOverTime = 5f;

    // ---- estado do jogo (lido pelo HUD) ----
    public int Round { get; private set; }
    public int Score { get; private set; }
    public int TopScore { get; private set; }
    public int Bullets { get; private set; }
    public int PassLine => PassLineFor(Round);
    /// <summary>Resultado de cada um dos 10 patos da ronda: 0 = por voar, 1 = acertado, -1 = falhado.</summary>
    public int[] DuckResults { get; private set; }
    public int CurrentDuckIndex { get; private set; }

    readonly List<Duck> aliveDucks = new();
    int ducksPending;
    int hitsThisWave;
    Vector3 lastHitDirection;

    void Awake()
    {
        TopScore = PlayerPrefs.GetInt("DuckHunt_TopScore", 0);
        if (hud == null) hud = FindAnyObjectByType<GameHUD>();
        if (hud == null) hud = new GameObject("HUD").AddComponent<GameHUD>();
        hud.game = this;
        if (dog == null) dog = FindAnyObjectByType<Dog>();
        if (dog == null) dog = new GameObject("Cao").AddComponent<Dog>();
    }

    IEnumerator Start()
    {
        yield return new WaitUntil(() => spawner != null && spawner.Ready);
        yield return new WaitForSeconds(1f); // dá tempo ao headset e ao HUD de arrancarem
        NewGame();
    }

    void NewGame()
    {
        Round = 0;
        Score = 0;
        StartCoroutine(PlayRound());
    }

    IEnumerator PlayRound()
    {
        Round++;
        DuckResults = new int[ducksPerRound];
        CurrentDuckIndex = 0;
        Bullets = bulletsPerWave;
        hud.ShowMessage($"ROUND\n{Round}", roundIntroTime);
        yield return new WaitForSeconds(roundIntroTime);

        // patos em grupos de 1 (Game A) ou 2 (Game B)
        while (CurrentDuckIndex < ducksPerRound)
        {
            int count = Mathf.Min(ducksAtOnce, ducksPerRound - CurrentDuckIndex);
            yield return StartCoroutine(PlayWave(count));
            yield return new WaitForSeconds(pauseBetweenWaves);
        }

        // fim da ronda: conta os acertos
        int hits = 0;
        foreach (int r in DuckResults) if (r == 1) hits++;

        if (hits >= PassLine)
        {
            if (hits == ducksPerRound)
            {
                int bonus = PerfectBonus(Round);
                AddScore(bonus);
                hud.ShowMessage($"PERFECT!!\n\n{bonus}", pauseAfterRound);
            }
            else hud.ShowMessage("BOA!", pauseAfterRound);

            yield return new WaitForSeconds(pauseAfterRound);
            StartCoroutine(PlayRound());
        }
        else
        {
            hud.ShowMessage("GAME OVER", gameOverTime);
            SaveTopScore();
            yield return new WaitForSeconds(gameOverTime);
            NewGame();
        }
    }

    IEnumerator PlayWave(int count)
    {
        Bullets = bulletsPerWave;
        ducksPending = count;
        hitsThisWave = 0;
        aliveDucks.Clear();

        for (int i = 0; i < count; i++)
        {
            int slot = CurrentDuckIndex + i;
            DuckColor c = RandomColor();
            Duck d = spawner.SpawnDuck();
            d.Setup(c, SpeedFor(c), FlightTime());
            d.OnShot += duck => OnDuckShot(duck);
            d.OnFinished += (duck, wasHit) => OnDuckFinished(duck, wasHit, slot);
            aliveDucks.Add(d);
        }

        yield return new WaitUntil(() => ducksPending <= 0);

        bool anyEscaped = false;
        for (int i = 0; i < count; i++)
            if (DuckResults[CurrentDuckIndex + i] != 1) anyEscaped = true;
        if (anyEscaped && hitsThisWave == 0) hud.ShowMessage("FLY AWAY", 1.5f);

        // o cão: mostra os patos apanhados ou ri-se do jogador
        if (dog != null)
        {
            if (hitsThisWave > 0) yield return dog.MostrarPatos(hitsThisWave, lastHitDirection);
            else yield return dog.Rir(Camera.main ? Camera.main.transform.forward : Vector3.forward);
        }

        CurrentDuckIndex += count;
    }

    /// <summary>Chamado pela arma antes de disparar. Devolve false se não houver balas.</summary>
    public bool TryUseBullet()
    {
        if (infiniteBullets) return true;
        if (Bullets <= 0) return false;
        Bullets--;
        return true;
    }

    /// <summary>Chamado pela arma depois de cada tiro: sem balas, os patos que restam fogem.</summary>
    public void AfterShot()
    {
        if (infiniteBullets || Bullets > 0) return;
        foreach (Duck d in aliveDucks)
            if (d != null && d.IsAlive) d.FlyAway();
    }

    void OnDuckShot(Duck duck)
    {
        int pts = PointsFor(duck.color, Round);
        AddScore(pts);
        hitsThisWave++;
        if (Camera.main) lastHitDirection = duck.transform.position - Camera.main.transform.position;
        hud.ShowPoints(pts, duck.transform.position);
    }

    void OnDuckFinished(Duck duck, bool wasHit, int slot)
    {
        DuckResults[slot] = wasHit ? 1 : -1;
        aliveDucks.Remove(duck);
        ducksPending--;
    }

    void AddScore(int pts)
    {
        Score += pts;
        if (Score > TopScore) TopScore = Score;
    }

    void SaveTopScore()
    {
        PlayerPrefs.SetInt("DuckHunt_TopScore", TopScore);
        PlayerPrefs.Save();
    }

    void OnApplicationQuit() => SaveTopScore();

    // ---- tabelas do jogo original ----

    public static int PassLineFor(int round)
    {
        if (round <= 10) return 6;
        if (round <= 12) return 7;
        if (round <= 14) return 8;
        if (round <= 19) return 9;
        return 10;
    }

    public static int PointsFor(DuckColor c, int round)
    {
        int tier = round <= 5 ? 0 : round <= 10 ? 1 : 2;
        int[] preto = { 500, 800, 1000 };
        int[] azul = { 1000, 1600, 2000 };
        int[] vermelho = { 1500, 2400, 3000 };
        return c == DuckColor.Preto ? preto[tier] : c == DuckColor.Azul ? azul[tier] : vermelho[tier];
    }

    public static int PerfectBonus(int round)
    {
        if (round <= 10) return 10000;
        if (round <= 15) return 15000;
        if (round <= 20) return 20000;
        return 30000;
    }

    DuckColor RandomColor()
    {
        float r = Random.value;
        if (r < chancePreto) return DuckColor.Preto;
        if (r < chancePreto + chanceAzul) return DuckColor.Azul;
        return DuckColor.Vermelho;
    }

    float SpeedFor(DuckColor c)
    {
        float baseSpeed = c == DuckColor.Preto ? speedPreto : c == DuckColor.Azul ? speedAzul : speedVermelho;
        float mult = Mathf.Min(1f + speedIncreasePerRound * (Round - 1), maxSpeedMultiplier);
        return baseSpeed * mult;
    }

    float FlightTime() => Mathf.Max(flightTimeMin, flightTimeStart - 0.25f * (Round - 1));
}
