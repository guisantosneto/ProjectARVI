using UnityEngine;

/// <summary>
/// Põe um sprite 2D sempre virado para a câmara (estilo "billboard", como nos
/// jogos retro) e vira-o para a esquerda/direita conforme a direção em que voa.
/// Coloca-se no objeto do sprite, que deve ser filho do Pato.
/// </summary>
public class Billboard : MonoBehaviour
{
    [Tooltip("Marca se o desenho original estiver virado para a esquerda.")]
    public bool spriteFacesLeft = false;

    [HideInInspector] public bool controlFlip = true; // o Duck desliga isto quando cai

    SpriteRenderer sr;
    Vector3 lastPos;

    void Start()
    {
        sr = GetComponentInChildren<SpriteRenderer>();
        lastPos = transform.position;
    }

    void LateUpdate()
    {
        Camera cam = Camera.main;
        if (cam == null) return;

        // virar o plano do sprite para a câmara
        Vector3 toCam = transform.position - cam.transform.position;
        if (toCam.sqrMagnitude > 0.0001f)
            transform.rotation = Quaternion.LookRotation(toCam, Vector3.up);

        // virar esquerda/direita conforme o movimento visto pelo jogador
        Vector3 vel = transform.position - lastPos;
        lastPos = transform.position;
        float side = Vector3.Dot(vel, cam.transform.right);
        if (controlFlip && sr != null && Mathf.Abs(side) > 0.0005f)
        {
            bool movingRight = side > 0;
            sr.flipX = spriteFacesLeft ? movingRight : !movingRight;
        }
    }
}
