using UnityEngine;

/// <summary>
/// Versão simples: os patos aparecem em posições aleatórias num arco
/// à frente do jogador (sem usar a sala real / MRUK).
/// </summary>
public class DuckSpawner : MonoBehaviour
{
    public Duck duckPrefab;

    [Header("Zona onde os patos aparecem")]
    [Tooltip("Distância mínima e máxima ao jogador (metros).")]
    public float minDistance = 3f;
    public float maxDistance = 6f;

    [Tooltip("Ângulo do arco à frente do jogador (graus). 180 = meia volta.")]
    public float arcAngle = 120f;

    [Tooltip("Altura a que os patos começam (relativa ao chão).")]
    public float spawnHeight = 0.5f;

    public bool Ready { get; private set; }

    void Start() => Ready = true;

    public Duck SpawnDuck()
    {
        return Instantiate(duckPrefab, PickSpawnPosition(), Quaternion.identity);
    }

    Vector3 PickSpawnPosition()
    {
        Transform cam = Camera.main.transform;

        // direção para onde o jogador está virado (só no plano horizontal)
        Vector3 forward = cam.forward;
        forward.y = 0;
        if (forward.sqrMagnitude < 0.01f) forward = Vector3.forward;
        forward.Normalize();

        float angle = Random.Range(-arcAngle / 2f, arcAngle / 2f);
        Vector3 dir = Quaternion.Euler(0, angle, 0) * forward;
        float dist = Random.Range(minDistance, maxDistance);

        Vector3 pos = cam.position + dir * dist;
        pos.y = spawnHeight;
        return pos;
    }
}
