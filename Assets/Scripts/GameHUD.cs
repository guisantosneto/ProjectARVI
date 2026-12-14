using System.Collections;
using System.Text;
using TMPro;
using UnityEngine;

/// <summary>
/// HUD em VR, ao estilo da barra do Duck Hunt original, num painel no mundo
/// (à frente do jogador, abaixo do olhar):  R=1 | SHOT ||| | HIT oooooooooo | SCORE
/// Mostra também mensagens grandes (ROUND 1, FLY AWAY, PERFECT, GAME OVER)
/// e os pontos a flutuar no sítio onde o pato foi atingido.
/// É criado automaticamente pelo GameManager se não existir na cena.
/// </summary>
public class GameHUD : MonoBehaviour
{
    [HideInInspector] public GameManager game;

    [Tooltip("Arrasta para aqui o PressStart2P-Regular SDF (pasta Fonts).")]
    public TMP_FontAsset font;

    [Header("O que mostrar")]
    [Tooltip("Painel com R=, SHOT, HIT e SCORE.")]
    public bool showPanel = false;
    [Tooltip("Mensagens grandes: ROUND, FLY AWAY, PERFECT, GAME OVER.")]
    public bool showMessages = true;
    [Tooltip("Pontos a flutuar onde o pato foi atingido.")]
    public bool showPoints = true;

    public enum FollowMode { Fixo, SegueSuave, PresoACabeca }

    [Header("Posição do painel")]
    [Tooltip("Fixo = fica parado no mundo; SegueSuave = acompanha o olhar com atraso (recomendado em VR); PresoACabeca = colado à vista")]
    public FollowMode mode = FollowMode.SegueSuave;
    public float panelDistance = 1.2f;   // metros à frente dos olhos
    public float panelBelowEyes = 0.35f; // metros abaixo do centro da vista
    public float messageDistance = 2.5f;
    [Tooltip("Rapidez com que o HUD apanha o olhar no modo SegueSuave (mais alto = mais rígido)")]
    public float followSpeed = 4f;

    [Header("Tamanhos")]
    public float panelFontSize = 0.32f;
    public float messageFontSize = 1.6f;
    public float pointsFontSize = 0.9f;

    [Header("Cores (como no original)")]
    public Color green = new Color(0.55f, 0.85f, 0.1f);
    public Color blue = new Color(0.25f, 0.75f, 1f);
    public Color red = new Color(0.9f, 0.2f, 0.15f);

    TextMeshPro panel, message;
    Coroutine messageRoutine;

    IEnumerator Start()
    {
        // espera que a câmara do headset exista e esteja no sítio
        yield return null;
        Transform cam = Camera.main.transform;
        Vector3 fwd = cam.forward; fwd.y = 0;
        if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
        fwd.Normalize();

        // painel com a barra do jogo
        panel = MakeText("Painel", panelFontSize, new Color(0, 0, 0, 0));
        panel.transform.position = cam.position + fwd * panelDistance + Vector3.down * panelBelowEyes;
        Face(panel.transform, cam.position);
        // tira o painel ligeiramente inclinado para cima, como um ecrã à frente
        panel.transform.Rotate(20f, 0, 0, Space.Self);

        // mensagens grandes
        message = MakeText("Mensagem", messageFontSize, Color.white);
        message.transform.position = cam.position + fwd * messageDistance;
        Face(message.transform, cam.position);
        message.gameObject.SetActive(false);
    }

    void Update()
    {
        if (panel == null || game == null) return;
        panel.gameObject.SetActive(showPanel);
        if (showPanel) panel.text = BuildPanel();
    }

    void LateUpdate()
    {
        if (panel == null || mode == FollowMode.Fixo || Camera.main == null) return;
        Transform cam = Camera.main.transform;

        // posições-alvo: painel em baixo no campo de visão, mensagens ao centro
        Vector3 panelTarget = cam.position + cam.forward * panelDistance - cam.up * panelBelowEyes;
        Vector3 msgTarget = cam.position + cam.forward * messageDistance;
        Quaternion rotTarget = Quaternion.LookRotation(cam.forward, cam.up);

        if (mode == FollowMode.PresoACabeca)
        {
            panel.transform.SetPositionAndRotation(panelTarget, rotTarget);
            message.transform.SetPositionAndRotation(msgTarget, rotTarget);
        }
        else
        {
            float k = 1f - Mathf.Exp(-followSpeed * Time.deltaTime);
            panel.transform.position = Vector3.Lerp(panel.transform.position, panelTarget, k);
            panel.transform.rotation = Quaternion.Slerp(panel.transform.rotation, rotTarget, k);
            message.transform.position = Vector3.Lerp(message.transform.position, msgTarget, k);
            message.transform.rotation = Quaternion.Slerp(message.transform.rotation, rotTarget, k);
        }
    }

    string BuildPanel()
    {
        var sb = new StringBuilder();
        string G = ColorUtility.ToHtmlStringRGB(green);
        string B = ColorUtility.ToHtmlStringRGB(blue);
        string R = ColorUtility.ToHtmlStringRGB(red);

        // R=1
        sb.Append($"<color=#{G}>R={game.Round}</color>     ");

        // SHOT: uma barra por bala
        sb.Append($"<color=#{B}>SHOT </color>");
        if (game.infiniteBullets) sb.Append("<color=#FFD040>inf</color>");
        else
            for (int i = 0; i < game.bulletsPerWave; i++)
                sb.Append(i < game.Bullets ? "<color=#FFD040>|</color>" : "<color=#333333>|</color>");
        sb.Append("     ");

        // HIT: 10 patos (branco = por voar, vermelho = acertado, cinzento = falhado)
        sb.Append($"<color=#{G}>HIT </color>");
        int[] res = game.DuckResults;
        int n = res != null ? res.Length : game.ducksPerRound;
        for (int i = 0; i < n; i++)
        {
            int r = res != null ? res[i] : 0;
            string col = r == 1 ? R : r == -1 ? "555555" : "FFFFFF";
            // o(s) pato(s) que estão a voar agora piscam
            bool current = res != null && r == 0 && i >= game.CurrentDuckIndex && i < game.CurrentDuckIndex + game.ducksAtOnce;
            if (current && Mathf.FloorToInt(Time.time * 4) % 2 == 0) col = "222222";
            sb.Append($"<color=#{col}>o</color>");
        }

        // SCORE
        sb.Append($"     <color=#FFFFFF>{game.Score:000000}</color>");
        // pass line (mínimo para passar)
        sb.Append($"\n<color=#{B}>MIN {game.PassLine}   TOP {game.TopScore:000000}</color>");
        return sb.ToString();
    }

    /// <summary>Mostra uma mensagem grande durante uns segundos.</summary>
    public void ShowMessage(string text, float seconds)
    {
        if (message == null || !showMessages) return;
        if (messageRoutine != null) StopCoroutine(messageRoutine);
        messageRoutine = StartCoroutine(MessageRoutine(text, seconds));
    }

    IEnumerator MessageRoutine(string text, float seconds)
    {
        message.text = text;
        message.gameObject.SetActive(true);
        yield return new WaitForSeconds(seconds);
        message.gameObject.SetActive(false);
    }

    /// <summary>Pontos a flutuar no sítio do pato (+500).</summary>
    public void ShowPoints(int points, Vector3 where)
    {
        if (!showPoints) return;
        StartCoroutine(PointsRoutine(points, where));
    }

    IEnumerator PointsRoutine(int points, Vector3 where)
    {
        TextMeshPro t = MakeText("Pontos", pointsFontSize, Color.white);
        t.text = points.ToString();
        t.transform.position = where + Vector3.up * 0.2f;
        float time = 0;
        while (time < 1.2f)
        {
            time += Time.deltaTime;
            t.transform.position += Vector3.up * 0.15f * Time.deltaTime;
            if (Camera.main) Face(t.transform, Camera.main.transform.position);
            yield return null;
        }
        Destroy(t.gameObject);
    }

    TextMeshPro MakeText(string name, float size, Color color)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        var t = go.AddComponent<TextMeshPro>();
        if (font) t.font = font;
        t.fontSize = size;
        t.color = color == new Color(0, 0, 0, 0) ? Color.white : color;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.richText = true;
        t.rectTransform.sizeDelta = new Vector2(6f, 1f);
        return t;
    }

    static void Face(Transform t, Vector3 viewer)
    {
        Vector3 d = t.position - viewer; d.y = 0;
        if (d.sqrMagnitude > 0.0001f) t.rotation = Quaternion.LookRotation(d, Vector3.up);
    }
}
