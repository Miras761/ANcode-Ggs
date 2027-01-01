using UnityEngine;

// Держит облако снега над игроком и убирает снежинки, которые опустились ниже крыши или земли.
// Столкновения частиц тут не годятся: в настройках качества particleRaycastBudget = 4.
[RequireComponent(typeof(ParticleSystem))]
[DefaultExecutionOrder(200)]
public class SnowFollower : MonoBehaviour
{
    public float height = 13f;
    public LayerMask roofs = ~0;

    private const int Size = 512;
    private const float Cell = 0.5f;
    private readonly float[] roof = new float[Size * Size];
    private readonly bool[] known = new bool[Size * Size];
    private ParticleSystem snow;
    private ParticleSystem.Particle[] flakes;
    private Transform cam;

    private void Awake()
    {
        snow = GetComponent<ParticleSystem>();
        flakes = new ParticleSystem.Particle[snow.main.maxParticles];
    }

    private void LateUpdate()
    {
        if (cam == null || !cam.gameObject.activeInHierarchy)
        {
            if (Camera.main == null) return;
            cam = Camera.main.transform;
        }
        transform.position = cam.position + Vector3.up * height;

        int count = snow.GetParticles(flakes), alive = 0;
        for (int i = 0; i < count; i++)
            if (flakes[i].position.y > RoofAt(flakes[i].position))
                flakes[alive++] = flakes[i];
        if (alive != count) snow.SetParticles(flakes, alive);
    }

    // Высота самой верхней поверхности в клетке; каждая клетка измеряется один раз.
    private float RoofAt(Vector3 p)
    {
        int x = Mathf.FloorToInt(p.x / Cell) + Size / 2, z = Mathf.FloorToInt(p.z / Cell) + Size / 2;
        if (x < 0 || z < 0 || x >= Size || z >= Size) return float.MinValue;
        int i = z * Size + x;
        if (!known[i])
        {
            known[i] = true;
            Vector3 top = new Vector3((x - Size / 2 + 0.5f) * Cell, 120f, (z - Size / 2 + 0.5f) * Cell);
            roof[i] = Physics.Raycast(top, Vector3.down, out RaycastHit hit, 200f, roofs, QueryTriggerInteraction.Ignore) ? hit.point.y : float.MinValue;
        }
        return roof[i];
    }
}
