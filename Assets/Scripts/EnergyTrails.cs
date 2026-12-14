using UnityEngine;

// Short, tapered streaks in camera space. Reuse a single texture and all renderers.
public sealed class EnergyTrails : MonoBehaviour
{
    const int Count = 44;
    readonly SpriteRenderer[] lines = new SpriteRenderer[Count];
    Camera view;
    Texture2D texture;
    Sprite sprite;
    float amount;
    float clock;
    int visibleCount;
    float lastHeight;

    void Awake()
    {
        view = Camera.main;
        texture = new Texture2D(32, 1, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        for (int i = 0; i < 32; i++)
            texture.SetPixel(i, 0, new Color(1, 1, 1, 1f - i / 31f));
        texture.Apply(false, true);
        sprite = Sprite.Create(texture, new Rect(0, 0, 32, 1), Vector2.one * 0.5f, 1, 0, SpriteMeshType.FullRect);
        for (int i = 0; i < Count; i++)
        {
            var line = new GameObject("Energy streak").AddComponent<SpriteRenderer>();
            line.transform.SetParent(transform, false);
            line.sprite = sprite;
            line.sortingLayerName = "Obstacle";
            line.sortingOrder = -2;
            line.enabled = false;
            lines[i] = line;
        }
    }

    public void Tick(bool active, float dt, float focus)
    {
        // Only eight faint outer streaks at cruising speed. Energy retains all 44.
        float breeze = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.3f, 1f, focus));
        if (!active && amount <= 0 && breeze <= 0 && visibleCount == 0) return;
        amount = Mathf.MoveTowards(amount, active ? 1 : 0, dt * 4f);
        int count = amount > 0 ? Count : (breeze > 0 ? 8 : 0);
        if (count == 0) { Clear(); return; }
        while (visibleCount > count) lines[--visibleCount].enabled = false;
        while (visibleCount < count) lines[visibleCount++].enabled = true;
        clock += dt;
        float h = 2f * view.orthographicSize;
        if (lastHeight != h)
        {
            lastHeight = h;
            for (int j = 0; j < Count; j++)
            {
                int index = Lane(j);
                lines[j].transform.localScale = new Vector3(Speed(index) * 0.052f, h / 420f, 1);
            }
        }
        float w = h * view.aspect;
        Vector3 center = view.transform.position;
        for (int j = 0; j < count; j++)
        {
            // Interleave the two edges so the same streaks persist across boosts.
            int i = Lane(j);
            float y = (i + 0.5f) / Count - 0.5f;
            float speed = Speed(i);
            float x = 0.5f - Mathf.Repeat(i * 0.618f + clock * speed, 1f);
            var line = lines[j];
            line.transform.position = new Vector3(center.x + x * (w + 3f), center.y + y * h, 0);
            float edge = j < 8 ? breeze * 0.16f : 0f;
            float alpha = Mathf.Lerp(edge, 0.36f + Mathf.Abs(y) * 0.95f, amount);
            line.color = i % 4 == 0 ? new Color(1, 0.86f, 0.31f, alpha) : new Color(1, 1, 1, alpha);
        }
    }

    static int Lane(int j) => j % 2 == 0 ? j / 2 : Count - 1 - j / 2;
    static float Speed(int i) => 0.65f + Mathf.Repeat(i * i * 0.17321f, 1f);

    public void Clear()
    {
        visibleCount = 0;
        amount = clock = 0;
        foreach (var line in lines) line.enabled = false;
    }

    void OnDestroy()
    {
        Destroy(sprite);
        Destroy(texture);
    }
}
