using UnityEngine;

/// <summary>
/// Pato ao estilo do Duck Hunt original:
/// - voa em linhas retas com dois "modos": ângulo pequeno (quase horizontal)
///   ou ângulo grande (~55°, a subir);
/// - ressalta nos limites da zona de voo, mantendo o ângulo;
/// - o desenho muda conforme o ângulo visto pelo jogador
///   (de lado / diagonal), e mostra as costas quando foge;
/// - quando é atingido fica parado e assustado, e depois cai.
/// O virar para a câmara e esquerda/direita é tratado pelo Billboard.
/// </summary>
[RequireComponent(typeof(Collider))]
public class Duck : MonoBehaviour
{
    [Header("Voo")]
    public float speed = 1.2f;                 // m/s
    public float maxFlightTime = 6f;           // tempo até fugir
    public float maxDistanceFromStart = 3f;    // limite para os lados/profundidade
    public float maxHeight = 2.5f;             // limite de altura acima do ponto de partida

    [Header("Modos de voo (cada pato tem só um)")]
    public float shallowAngle = 30f;           // modo 30°: desenho de lado (_0,_1,_2)
    public float steepAngle = 45f;             // modo 45°: desenho diagonal (_3,_4,_5)
    [Range(0, 1)] public float steepChance = 0.5f; // probabilidade de nascer em modo 45°
    public float depthWobble = 0.25f;          // quanto se afasta/aproxima do jogador
    public float turnEvery = 2.5f;             // de vez em quando vira para o outro lado (mesmo ângulo)

    [Header("Animação (fotogramas da folha)")]
    public Sprite[] flySide;                   // ângulo pequeno: _0, _1, _2
    public Sprite[] flyDiagonal;               // ângulo grande: _3, _4, _5
    public Sprite[] flyAway;                   // de costas, a fugir: _6, _7, _8
    public float framesPerSecond = 8f;

    [Header("Atingido / queda")]
    public Sprite hitSprite;                   // _9
    public Sprite fallSprite;                  // _10
    public float hitPause = 0.4f;
    public float fallSpeed = 3f;
    public float fallFlipEvery = 0.12f;

    [Header("Cor (preenchida pelo GameManager)")]
    public DuckColor color = DuckColor.Azul;
    [Tooltip("Se ligado, vai buscar os fotogramas da cor à folha Resources/DuckHunt_Patos.")]
    public bool autoFramesByColor = true;

    public System.Action<Duck, bool> OnFinished; // (pato, foiAtingido)
    public System.Action<Duck> OnShot;            // no momento em que é atingido

    enum State { Flying, Hit, Falling, Escaping }
    State state = State.Flying;

    Vector3 startPos;
    Vector3 dir;
    float timer, turnTimer, stateTimer, flipTimer, animTimer;
    int frame;
    bool steepMode;     // true = pato de 45°, false = pato de 30° (fixo o voo todo)

    SpriteRenderer sr;
    Billboard billboard;

    void Start()
    {
        startPos = transform.position;
        sr = GetComponentInChildren<SpriteRenderer>();
        billboard = GetComponentInChildren<Billboard>();

        // a animação passa a ser feita aqui, por isso desligamos o Animator
        Animator anim = GetComponentInChildren<Animator>();
        if (anim) anim.enabled = false;

        if (autoFramesByColor) LoadFramesForColor();

        // cada pato escolhe o seu modo ao nascer e mantém-no
        steepMode = Random.value < steepChance;
        SetDirection(Random.value < 0.5f ? -1f : 1f, goingUp: true); // sai da relva a subir
    }

    void Update()
    {
        timer += Time.deltaTime;

        switch (state)
        {
            case State.Flying:
                turnTimer += Time.deltaTime;
                if (turnTimer >= turnEvery) Turn();

                transform.position += dir * speed * Time.deltaTime;
                Bounce();
                Animate(steepMode ? flyDiagonal : flySide);

                if (timer >= maxFlightTime) state = State.Escaping;
                break;

            case State.Escaping:
                // foge a direito para cima, de costas
                transform.position += Vector3.up * speed * 1.5f * Time.deltaTime;
                Animate(flyAway);
                if (transform.position.y > startPos.y + maxHeight + 3f) Finish(false);
                break;

            case State.Hit:
                stateTimer += Time.deltaTime;
                if (stateTimer >= hitPause) StartFalling();
                break;

            case State.Falling:
                transform.position += Vector3.down * fallSpeed * Time.deltaTime;
                flipTimer += Time.deltaTime;
                if (sr && flipTimer >= fallFlipEvery)
                {
                    flipTimer = 0;
                    sr.flipX = !sr.flipX;
                }
                if (transform.position.y < startPos.y - 1f) Finish(true);
                break;
        }
    }

    /// <summary>Define a direção com o ângulo do modo deste pato.</summary>
    void SetDirection(float side, bool goingUp)
    {
        turnTimer = 0;
        Transform cam = Camera.main.transform;

        // eixos "do ecrã" vistos pelo jogador, no plano horizontal
        Vector3 right = cam.right; right.y = 0; right.Normalize();
        Vector3 forward = cam.forward; forward.y = 0; forward.Normalize();

        float angle = (steepMode ? steepAngle : shallowAngle) * Mathf.Deg2Rad;
        float vertical = goingUp ? 1f : -1f;

        dir = right * Mathf.Cos(angle) * side
            + Vector3.up * Mathf.Sin(angle) * vertical
            + forward * Random.Range(-depthWobble, depthWobble);
        dir.Normalize();
    }

    /// <summary>Vira para o outro lado, mantendo o ângulo e o sentido vertical.</summary>
    void Turn()
    {
        Transform cam = Camera.main.transform;
        float side = Vector3.Dot(dir, cam.right) >= 0 ? -1f : 1f;
        SetDirection(side, goingUp: dir.y >= 0);
    }

    /// <summary>Ressalta nos limites, como o pato a bater nas bordas do ecrã.</summary>
    void Bounce()
    {
        Vector3 p = transform.position;

        // chão (relva) e teto
        if (p.y < startPos.y && dir.y < 0) dir.y = -dir.y;
        if (p.y > startPos.y + maxHeight && dir.y > 0) dir.y = -dir.y;

        // lados / profundidade: volta para dentro da zona de voo
        Vector3 offset = p - startPos; offset.y = 0;
        if (offset.magnitude > maxDistanceFromStart)
        {
            Vector3 flat = new Vector3(dir.x, 0, dir.z);
            if (Vector3.Dot(flat, offset) > 0)
            {
                Vector3 n = offset.normalized;
                flat = Vector3.Reflect(flat, n);
                dir = new Vector3(flat.x, dir.y, flat.z).normalized;
            }
        }
    }

    void Animate(Sprite[] frames)
    {
        if (sr == null || frames == null || frames.Length == 0) return;
        animTimer += Time.deltaTime;
        if (animTimer >= 1f / framesPerSecond)
        {
            animTimer = 0;
            frame = (frame + 1) % frames.Length;
        }
        sr.sprite = frames[frame % frames.Length];
    }

    /// <summary>Chamado pela arma quando o raio acerta neste pato.</summary>
    public void Hit()
    {
        if (!IsAlive) return;
        state = State.Hit;
        stateTimer = 0;
        if (sr && hitSprite) sr.sprite = hitSprite;
        OnShot?.Invoke(this);
    }

    /// <summary>Obriga o pato a fugir (acabaram as balas ou o tempo).</summary>
    public void FlyAway()
    {
        if (state == State.Flying) state = State.Escaping;
    }

    /// <summary>Configuração dada pelo GameManager ao criar o pato.</summary>
    public void Setup(DuckColor c, float newSpeed, float flightTime)
    {
        color = c;
        speed = newSpeed;
        maxFlightTime = flightTime;
    }

    // ---- fotogramas por cor ----
    // A folha DuckHunt_Patos tem 3 linhas (azul, preto, vermelho) de 11 fotogramas:
    // 0-2 lado, 3-5 diagonal, 6-8 costas, 9 atingido, 10 a cair.
    static Sprite[] sheet;

    void LoadFramesForColor()
    {
        if (sheet == null)
        {
            Sprite[] all = Resources.LoadAll<Sprite>("DuckHunt_Patos");
            if (all == null || all.Length < 33)
            {
                Debug.LogWarning("[Duck] Não encontrei a folha em Assets/Resources/DuckHunt_Patos. Uso os fotogramas do Inspector.");
                return;
            }
            System.Array.Sort(all, (a, b) => FrameNumber(a).CompareTo(FrameNumber(b)));
            sheet = all;
        }
        int row = color == DuckColor.Azul ? 0 : color == DuckColor.Preto ? 1 : 2;
        int o = row * 11;
        flySide = new[] { sheet[o + 0], sheet[o + 1], sheet[o + 2] };
        flyDiagonal = new[] { sheet[o + 3], sheet[o + 4], sheet[o + 5] };
        flyAway = new[] { sheet[o + 6], sheet[o + 7], sheet[o + 8] };
        hitSprite = sheet[o + 9];
        fallSprite = sheet[o + 10];
        if (sr) sr.sprite = flySide[0];
    }

    static int FrameNumber(Sprite s)
    {
        int i = s.name.LastIndexOf('_');
        return int.TryParse(s.name.Substring(i + 1), out int n) ? n : 0;
    }

    void StartFalling()
    {
        state = State.Falling;
        if (billboard) billboard.controlFlip = false;
        if (sr && fallSprite) sr.sprite = fallSprite;
    }

    public bool IsAlive => state == State.Flying;

    void Finish(bool wasHit)
    {
        OnFinished?.Invoke(this, wasHit);
        Destroy(gameObject);
    }
}

public enum DuckColor { Preto, Azul, Vermelho }
