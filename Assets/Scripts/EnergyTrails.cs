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

    public void Tick(bool active, float dt)
    {
        if (!active && amount <= 0) return;
        amount = Mathf.MoveTowards(amount, active ? 1 : 0, dt * 4f);
        if (amount <= 0) { Clear(); return; }
        clock += dt;
        float h = 2f * view.orthographicSize;
        float w = h * view.aspect;
        Vector3 center = view.transform.position;
        for (int i = 0; i < Count; i++)
        {
            float y = (i + 0.5f) / Count - 0.5f;
            float speed = 0.65f + Mathf.Repeat(i * i * 0.17321f, 1f);
            float x = 0.5f - Mathf.Repeat(i * 0.618f + clock * speed, 1f);
            var line = lines[i];
            line.enabled = true;
            line.transform.position = new Vector3(center.x + x * (w + 3f), center.y + y * h, 0);
            line.transform.localScale = new Vector3(speed * 0.052f, h / 420f, 1);
            float alpha = amount * (0.36f + Mathf.Abs(y) * 0.95f);
            line.color = i % 4 == 0 ? new Color(1, 0.86f, 0.31f, alpha) : new Color(1, 1, 1, alpha);
        }
    }

    public void Clear()
    {
        amount = clock = 0;
        foreach (var line in lines) line.enabled = false;
    }

    void OnDestroy()
    {
        Destroy(sprite);
        Destroy(texture);
    }
}
