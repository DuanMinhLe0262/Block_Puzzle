using UnityEngine;

public class ClearBurstSpawner : MonoBehaviour
{
    [SerializeField] private ParticleSystem clearBurstPrefab;

    public void Spawn(Vector3 worldPos)
    {
        if (clearBurstPrefab == null) return;

        ParticleSystem ps = Instantiate(clearBurstPrefab, worldPos, Quaternion.identity);
        ps.Play();

        float life = ps.main.duration + ps.main.startLifetime.constantMax;
        Destroy(ps.gameObject, life + 0.2f);
    }
}