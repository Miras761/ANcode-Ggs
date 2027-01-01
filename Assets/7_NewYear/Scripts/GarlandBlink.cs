using UnityEngine;

// Мигание гирлянды: подматериал 0 - провод, остальные - лампочки разных цветов.
public class GarlandBlink : MonoBehaviour
{
    public Color[] colors;
    public float speed = 0.8f;
    public float dim = 0.22f;
    private Renderer rend;
    private MaterialPropertyBlock block;
    private float offset;

    private void Start()
    {
        rend = GetComponent<Renderer>();
        block = new MaterialPropertyBlock();
        offset = Mathf.Abs(transform.position.x + transform.position.z) % 4f;
    }

    private void Update()
    {
        if (!rend.isVisible) return;
        for (int i = 0; i < colors.Length; i++)
        {
            float wave = Mathf.Sin((Time.time * speed + offset + i / (float)colors.Length) * Mathf.PI * 2f);
            block.SetColor("_Color", colors[i] * Mathf.Lerp(dim, 1f, Mathf.SmoothStep(0f, 1f, wave * 0.9f + 0.5f)));
            rend.SetPropertyBlock(block, i + 1);
        }
    }
}
