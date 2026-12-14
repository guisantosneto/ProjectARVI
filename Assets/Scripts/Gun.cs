using System.Collections;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// A arma. No PC dispara com o clique do rato (raio a partir da câmara);
/// no Quest dispara com o gatilho do comando direito (raio a partir do comando)
/// e faz vibrar o comando.
/// </summary>
public class Gun : MonoBehaviour
{
    [Tooltip("Transform do comando direito (ex.: RightControllerAnchor do Camera Rig). Se vazio, usa o rato.")]
    public Transform controller;
    public float range = 30f;
    public LayerMask hitMask = ~0;

    [Header("Mira (sprite do Duck Hunt)")]
    [Tooltip("Arrasta o Mira.png (Assets/Sprites/Cenario_HUD).")]
    public Sprite miraSprite;
    [Tooltip("Opcional. Se vazio, usa o mesmo material dos patos (que sabemos que aparece na build).")]
    public Material spriteMaterial;
    [Tooltip("Tamanho aparente da mira, em graus (fica sempre do mesmo tamanho, perto ou longe).")]
    public float miraGraus = 3f;
    [Tooltip("A que distância fica a mira quando não estás a apontar para nada (metros).")]
    public float miraDistancia = 6f;
    [Tooltip("Mostrar a mira também no PC (por baixo do rato).")]
    public bool miraNoPC = true;

    [Header("Feedback (opcional)")]
    public AudioSource shotSound;
    public GameObject hitEffectPrefab;  // ex.: partículas de penas

    GameManager game;
    Transform mira;

    void Start()
    {
        game = FindAnyObjectByType<GameManager>();
        CriarMira();
    }

    void CriarMira()
    {
        if (!miraSprite) { Debug.LogWarning("[Gun] Falta o sprite da mira (Mira Sprite)."); return; }

        var go = new GameObject("Mira");
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = miraSprite;
        sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        sr.receiveShadows = false;

        // Usa um material que temos a certeza de que vai na build: o dos patos.
        // (Materiais criados por código ou procurados pelo nome podem ser retirados e aparecem a rosa.)
        Material m = spriteMaterial;
        if (!m && game && game.spawner && game.spawner.duckPrefab)
        {
            var patoSr = game.spawner.duckPrefab.GetComponentInChildren<SpriteRenderer>(true);
            if (patoSr) m = patoSr.sharedMaterial;
        }
        if (m) sr.sharedMaterial = m;

        mira = go.transform;
    }

    void Update()
    {
        Ray ray;
        bool fire;

        if (controller != null && UsingHeadset())
        {
            ray = new Ray(controller.position, controller.forward);
            fire = OVRInput.GetDown(OVRInput.Button.PrimaryIndexTrigger, OVRInput.Controller.RTouch);
        }
        else
        {
            ray = Camera.main.ScreenPointToRay(MousePosition());
            fire = MouseClicked();
        }

        UpdateLaser(ray);
        if (fire) Shoot(ray);
    }

    void Shoot(Ray ray)
    {
        if (game != null && !game.TryUseBullet())
        {
            Debug.Log("[Gun] Sem balas!");
            return;
        }

        if (shotSound) shotSound.Play();
        if (UsingHeadset()) StartCoroutine(Vibrate(0.15f));

        if (Physics.Raycast(ray, out RaycastHit hit, range, hitMask))
        {
            Duck duck = hit.collider.GetComponentInParent<Duck>();
            if (duck != null && duck.IsAlive)
            {
                duck.Hit();
                Debug.Log("[Gun] Acertou!");
                if (hitEffectPrefab) Instantiate(hitEffectPrefab, hit.point, Quaternion.identity);
            }
            else Debug.Log($"[Gun] Falhou (bateu em {hit.collider.name})");
        }
        else Debug.Log("[Gun] Falhou (não bateu em nada)");

        if (game != null) game.AfterShot(); // se acabaram as balas, os patos fogem
    }

    void UpdateLaser(Ray ray)
    {
        if (!mira) return;
        bool vr = UsingHeadset() && controller != null;
        bool mostrar = vr || miraNoPC;
        mira.gameObject.SetActive(mostrar);
        if (!mostrar) return;

        // a mira fica onde o raio bate (um pouco à frente, para não se esconder no pato)
        // ou, se não bater em nada, a uma distância fixa ao longo do raio
        float dist = Physics.Raycast(ray, out RaycastHit h, range, hitMask) ? Mathf.Max(0.3f, h.distance - 0.1f) : miraDistancia;
        mira.position = ray.origin + ray.direction * dist;

        // sempre virada para os olhos do jogador, e sempre do mesmo tamanho aparente
        Transform olhos = Camera.main ? Camera.main.transform : null;
        if (olhos)
        {
            Vector3 paraLonge = mira.position - olhos.position;
            mira.rotation = Quaternion.LookRotation(paraLonge, olhos.up);
            float tamanho = 2f * paraLonge.magnitude * Mathf.Tan(miraGraus * 0.5f * Mathf.Deg2Rad);
            mira.localScale = Vector3.one * (tamanho / miraSprite.bounds.size.x);
        }
    }

    IEnumerator Vibrate(float seconds)
    {
        OVRInput.SetControllerVibration(1f, 0.8f, OVRInput.Controller.RTouch);
        yield return new WaitForSeconds(seconds);
        OVRInput.SetControllerVibration(0, 0, OVRInput.Controller.RTouch);
    }

    static bool UsingHeadset() => OVRManager.isHmdPresent;

    // --- Rato (funciona com o Input System novo ou o antigo) ---
    static Vector3 MousePosition()
    {
#if ENABLE_INPUT_SYSTEM
        return Mouse.current != null ? (Vector3)Mouse.current.position.ReadValue() : Vector3.zero;
#else
        return Input.mousePosition;
#endif
    }

    static bool MouseClicked()
    {
#if ENABLE_INPUT_SYSTEM
        return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
#else
        return Input.GetMouseButtonDown(0);
#endif
    }
}
