using UnityEngine;

// Keep the sky, HUD and gameplay sprites on their original materials.
public sealed class BackgroundDepth : MonoBehaviour
{
    [System.Serializable]
    private class Layer
    {
        public Transform[] roots;
        [Range(0f, 1f)] public float saturation;
        [Range(0f, 1f)] public float contrast;
        [Range(0f, 1f)] public float cool;
        [Range(0f, 1f)] public float laneStrength;
        [System.NonSerialized] public Material material;
        [System.NonSerialized] public SpriteRenderer[] renderers;
        [System.NonSerialized] public Material[] originals;
    }

    [SerializeField] private Shader depthShader;
    [SerializeField] private Layer[] layers;
    [Header("Speed response")]
    [Min(0f)] public float startSpeed = 6f;
    [Min(1f)] public float fullSpeed = 30f;
    [Min(0.05f)] public float blendSeconds = 0.55f;
    [Range(0f, 1f)] public float strength = 1f;

    private static readonly int Grade = Shader.PropertyToID("_Grade");
    private static readonly int Focus = Shader.PropertyToID("_Focus");
    private float focus;
    private float lastFocus = -1f;
    private float lastStrength = -1f;

    private void Awake()
    {
        if (!depthShader || !depthShader.isSupported || layers == null)
        {
            enabled = false;
            return;
        }
        var sprites = new System.Collections.Generic.List<SpriteRenderer>();
        foreach (var layer in layers)
        {
            sprites.Clear();
            foreach (var root in layer.roots)
                if (root) sprites.AddRange(root.GetComponentsInChildren<SpriteRenderer>(true));

            layer.renderers = sprites.ToArray();
            layer.originals = new Material[sprites.Count];
            for (int i = 0; i < sprites.Count; i++)
                layer.originals[i] = sprites[i].sharedMaterial;
            layer.material = new Material(depthShader);
        }
        Apply();
    }

    private void SetMaterials(bool useDepth)
    {
        if (layers == null) return;
        foreach (var layer in layers)
        {
            if (!layer.material) continue;
            for (int i = 0; i < layer.renderers.Length; i++)
                if (layer.renderers[i])
                    layer.renderers[i].sharedMaterial = useDepth ? layer.material : layer.originals[i];
        }
    }

    private void OnEnable() => SetMaterials(true);
    private void OnDisable() => SetMaterials(false);

    private void OnDestroy()
    {
        if (layers == null) return;
        foreach (var layer in layers)
            if (layer.material) Destroy(layer.material);
    }

    private void LateUpdate()
    {
        var game = GameManager.Instance;
        if (!game || game.isGameOver) return;
        float target = Mathf.InverseLerp(startSpeed, Mathf.Max(startSpeed + 0.1f, fullSpeed),
            game.GetFinalGameSpeed());
        focus = Mathf.Lerp(focus, target, 1f - Mathf.Exp(-Time.deltaTime / blendSeconds));
        if (Mathf.Abs(lastFocus - focus) > 0.001f || lastStrength != strength)
            Apply();
    }

    private void Apply()
    {
        lastFocus = focus;
        lastStrength = strength;
        foreach (var layer in layers)
        {
            layer.material.SetVector(Grade, new Vector4(layer.saturation, layer.contrast,
                layer.cool, layer.laneStrength));
            layer.material.SetVector(Focus, new Vector4(focus, strength, 0, 0));
        }
    }
}
