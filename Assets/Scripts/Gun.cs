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

    [Header("Mira")]
    public bool autoLaser = true;       // cria o laser e o ponto de mira automaticamente
    public Color laserColor = new Color(1f, 0.2f, 0.2f, 0.8f);
    public float laserWidth = 0.004f;
    public float reticleSize = 0.04f;

    [Header("Feedback (opcional)")]
    public LineRenderer laser;          // mira visível no comando (criado sozinho se autoLaser)
    public AudioSource shotSound;
    public GameObject hitEffectPrefab;  // ex.: partículas de penas

    GameManager game;
    Transform reticle;

    void Start()
    {
        game = FindAnyObjectByType<GameManager>();
        if (autoLaser) CreateLaser();
    }

    void CreateLaser()
    {
        Material mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        mat.color = laserColor;

        if (laser == null)
        {
            laser = new GameObject("Laser").AddComponent<LineRenderer>();
            laser.transform.SetParent(transform, false);
            laser.positionCount = 2;
            laser.startWidth = laserWidth;
            laser.endWidth = laserWidth * 0.5f;
            laser.material = mat;
            laser.useWorldSpace = true;
        }

        // ponto de mira: pequena esfera onde o raio bate
        GameObject r = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        r.name = "Reticle";
        Destroy(r.GetComponent<Collider>()); // não pode bloquear os tiros
        r.GetComponent<Renderer>().material = mat;
        r.transform.localScale = Vector3.one * reticleSize;
        reticle = r.transform;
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
        bool hitSomething = Physics.Raycast(ray, out RaycastHit h, range, hitMask);
        float dist = hitSomething ? h.distance : range;
        Vector3 end = ray.origin + ray.direction * dist;

        // o laser só faz sentido em VR; no PC basta o cursor do rato
        bool show = UsingHeadset() && controller != null;
        if (laser)
        {
            laser.enabled = show;
            laser.SetPosition(0, ray.origin);
            laser.SetPosition(1, end);
        }
        if (reticle)
        {
            reticle.gameObject.SetActive(show && hitSomething);
            reticle.position = end;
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
