using System.Collections.Generic;
using UnityEngine;

// The approved artwork uses a 960 x 600 viewport for a 16-unit-high camera.
// Keep this conversion fixed so that resizing the window never changes road speed.
public sealed class RunLandscape : MonoBehaviour
{
    [Header("Visual detail by running speed")]
    [SerializeField, Min(1)] float balancedSpeed = 12f;
    [SerializeField, Min(1)] float highSpeed = 23f;
    [SerializeField, Min(0)] float hysteresis = 2f;
    [SerializeField, Min(.1f)] float blendSeconds = 4f;
    [Header("Day and night")]
    [SerializeField] private Shader landscapeShader;
    [SerializeField, Min(1f)] private float phaseSeconds = 45f;
    [SerializeField, Min(0.01f)] private float transitionSeconds = 6f;

    [SerializeField] private TMPro.TMP_Text[] scoreLabels;
    bool brightScore;
    const float PixelsPerUnit = 37.5f;
    static readonly int Motion = Shader.PropertyToID("_Motion");
    readonly List<Texture2D> textures = new List<Texture2D>();
    readonly List<Strip> strips = new List<Strip>();
    readonly List<GameObject> originals = new List<GameObject>();
    Mesh quad;
    Camera view;
    float lastWidth;
    double elapsed;
    public float NightAmount { get; private set; }

    enum Kind { Shared, Skyline, Road, Flags, Banner }
    int target, roadLevel, arriving;
    double seam;
    static readonly int Join = Shader.PropertyToID("_Join");
    float progress, filteredSpeed;
    public float DetailLevel { get; private set; }

    sealed class Strip
    {
        public Transform transform;
        public Material material;
        public MeshRenderer renderer;
        public Vector3 rates;
        public Kind kind;
        public int level;
        public bool distant, wall;
        public float period, origin;
        public double distance;
    }

    Texture2D Load(string key)
    {
        // PNG bytes keep lossless pixel art compact even in an uncompressed WebGL build.
        var file = Resources.Load<TextAsset>("Greenwich/" + key);
        if (!file) throw new System.InvalidOperationException("Missing landscape texture " + key);
        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
        textures.Add(texture);
        if (!texture.LoadImage(file.bytes, true))
            throw new System.InvalidOperationException("Invalid landscape PNG " + key);
        texture.name = key;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;
        Resources.UnloadAsset(file);
        return texture;
    }

    void Awake()
    {
        view = Camera.main;
        if (!view || !landscapeShader || !landscapeShader.isSupported)
        {
            Debug.LogError("Landscape unavailable, keeping the original scene.", this);
            enabled = false;
            return;
        }

        // Do not touch the separate ground collider or any gameplay objects.
        foreach (Transform child in transform)
            if (child.gameObject.activeSelf) originals.Add(child.gameObject);

        quad = new Mesh { name = "Landscape strip" };
        quad.vertices = new[] { new Vector3(-.5f, -.5f), new Vector3(.5f, -.5f),
            new Vector3(-.5f, .5f), new Vector3(.5f, .5f) };
        quad.uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one };
        quad.triangles = new[] { 0, 2, 1, 1, 2, 3 };

        // Preload once. All variants keep their scrolling phase even when hidden.
        try
        {
            Add("sky", 0, 0, Vector3.zero, sky: true);
            Add("cloud", 3, -301, new Vector3(.022f, .015f, .01f));
            for (int i = 0; i < 3; i++)
                Add("far" + i, 112, -464, new Vector3(.095f, .069f, .046f), Kind.Skyline, i);
            for (int i = 0; i < 3; i++)
                Add("near" + i, 75, -285, new Vector3(.49f, .38f, .29f), Kind.Skyline, i);

            var wall = Add("wall", 449, -280, Vector3.one, Kind.Road, 0);
            Add("wall", 537, -295, Vector3.one, Kind.Road, 0, reuse: wall);
            Add("road0", 318, -280, Vector3.one, Kind.Road, 0, rowHeight: 180);
            for (int i = 1; i <= 2; i++)
            {
                var road = Add("road" + i, 318, 480, Vector3.one, Kind.Road, i, rowHeight: 180);
                // Leave 5px below the viewport for a 3px impact shake and filtering.
                Add("base", 558, 480, Vector3.one, Kind.Road, i, rowHeight: 180, reuse: road, crop: 133);
            }
            var flags = Add("flags", 272, 295, Vector3.one, Kind.Flags, 0, spacing: 394);
            Add("flags", 272, 295, Vector3.one, Kind.Flags, 1, spacing: 720, reuse: flags);
            Add("flags", 272, 295, Vector3.one, Kind.Flags, 2, spacing: 1280, reuse: flags);
            // One continuous logo ribbon, with no blackout between tiers.
            Add("ban0", 498, -371, new Vector3(.032f, .026f, .02f), Kind.Banner, banner: true);
        }
        catch (System.Exception ex)
        {
            Debug.LogException(ex, this);
            enabled = false;
            return;
        }
        Resize();
        ResetRun();
    }

    Strip Add(string key, int top, float origin, Vector3 rates,
        Kind kind = Kind.Shared, int level = 0, int rowHeight = 0,
        int spacing = 0, bool sky = false, bool banner = false, Strip reuse = null, int crop = 0)
    {
        var day = reuse == null ? Load(key + "-day") : (Texture2D)reuse.material.mainTexture;
        var night = reuse != null ? reuse.material.GetTexture("_NightTex") :
            banner ? day : Load(key + "-night");
        int rows = rowHeight == 0 ? 1 : day.height / rowHeight;
        int height = spacing > 0 ? 142 : day.height / rows - crop;
        var obj = new GameObject(key);
        obj.transform.SetParent(transform, false);
        obj.transform.position = new Vector3(0, 10 - (top + height * .5f) / PixelsPerUnit, 30);
        obj.transform.localScale = new Vector3(1, height / PixelsPerUnit, 1);
        obj.AddComponent<MeshFilter>().sharedMesh = quad;
        var renderer = obj.AddComponent<MeshRenderer>();
        renderer.sortingLayerName = "Flags";
        renderer.sortingOrder = strips.Count;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        var mat = new Material(landscapeShader) { mainTexture = day, name = key };
        mat.SetTexture("_NightTex", night);
        mat.SetVector("_Layout", new Vector4(day.width, rows, spacing, crop));
        mat.SetFloat("_Sky", sky ? 1 : 0);
        mat.SetFloat("_Kind", (int)kind);
        renderer.sharedMaterial = mat;
        var strip = new Strip { transform = obj.transform, material = mat, rates = rates,
            renderer = renderer, level = level, kind = kind, distant = key.StartsWith("far"), wall = key == "wall",
            origin = origin, period = spacing > 0 ? spacing * 2 : day.width * rows };
        strips.Add(strip);
        return strip;
    }

    void Resize()
    {
        lastWidth = 2 * view.orthographicSize * view.aspect + 1;
        foreach (var strip in strips)
        {
            Vector3 scale = strip.transform.localScale;
            scale.x = lastWidth;
            strip.transform.localScale = scale;
        }
    }

    public void ResetRun()
    {
        elapsed = 0;
        target = roadLevel = arriving = 0;
        seam = 0;
        progress = filteredSpeed = DetailLevel = 0;
        foreach (var strip in strips) strip.distance = 0;
        Advance(0, 0);
    }

    void LateUpdate()
    {
        if (lastWidth != 2 * view.orthographicSize * view.aspect + 1) Resize();
        var game = GameManager.Instance;
        if (!game || game.FrameDistance <= 0) return;
        UpdateDetail(game.GetFinalGameSpeed(), Time.deltaTime);
        Advance(game.FrameDistance, Time.deltaTime);
    }

    void UpdateDetail(float speed, float dt)
    {
        // Ignore brief fluctuations when pickups fade, and always traverse B on a boost.
        filteredSpeed = Mathf.Lerp(filteredSpeed, speed, 1 - Mathf.Exp(-dt / .35f));
        if (filteredSpeed >= highSpeed) target = 2;
        else if (target == 2 && filteredSpeed < highSpeed - hysteresis) target = 1;
        if (target == 0 && filteredSpeed >= balancedSpeed) target = 1;
        else if (target == 1 && filteredSpeed < balancedSpeed - hysteresis) target = 0;

        progress = Mathf.MoveTowards(progress, target, dt / blendSeconds);
        DetailLevel = Mathf.SmoothStep(0, 1, progress) + Mathf.SmoothStep(0, 1, progress - 1);
    }

    void Advance(float distance, float dt)
    {
        double cycle = 2.0 * phaseSeconds;
        elapsed = (elapsed + dt) % cycle;
        float duration = Mathf.Min(phaseSeconds, transitionSeconds);
        float ramp = Mathf.Min((float)elapsed - phaseSeconds + duration, (float)(cycle - elapsed));
        NightAmount = Mathf.SmoothStep(0, 1, Mathf.Clamp01(ramp / duration));
        // Only dirty the HUD when its contrast needs to change.
        var game = GameManager.Instance;
        SetScoreContrast(NightAmount > .43f || (game && game.isGameStarted && game.StressBlend > .45f));
        float flagFrame = (int)(elapsed * 4) % 2;
        // The join is fixed to a point on the road, never to screen time. Let the
        // incoming section finish passing even if a short-lived boost wears off.
        if (arriving == roadLevel && (progress - roadLevel) * Mathf.Sign(target - roadLevel) >= .38f && target != roadLevel)
        {
            arriving += progress > roadLevel ? 1 : -1;
            seam = lastWidth * PixelsPerUnit * .5 + 340;
        }
        if (arriving != roadLevel)
        {
            seam -= distance * PixelsPerUnit;
            if (seam < -lastWidth * PixelsPerUnit * .5 - 750) roadLevel = arriving;
        }
        float a = Mathf.Max(0, 1 - DetailLevel);
        float c = Mathf.Max(0, DetailLevel - 1);
        var weights = new Vector3(a, 1 - a - c, c);
        // Distant masonry loses small details first. Near facades follow more slowly.
        float stage = Mathf.Floor(progress);
        float phase = progress - stage;
        float far = stage + Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, .58f, phase));
        float near = stage + Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.22f, 1, phase));
        foreach (var strip in strips)
        {
            // Integrate the velocity rather than multiplying the entire run by a new ratio.
            float rate = Vector3.Dot(strip.rates, weights);
            strip.distance = (strip.distance + (double)distance * PixelsPerUnit * rate) % strip.period;
            bool passing = strip.kind == Kind.Road || strip.kind == Kind.Flags;
            float detail = strip.distant ? far : near;
            bool visible = passing ? strip.level == roadLevel || strip.level == arriving :
                strip.kind != Kind.Skyline || Mathf.Abs(strip.level - detail) < 1;
            if (strip.renderer.enabled != visible) strip.renderer.enabled = visible;
            if (!visible) continue;

            // Keep the lower skyline opaque: both versions have identical silhouettes.
            float mix = strip.kind == Kind.Skyline ? Mathf.Clamp01(1 + detail - strip.level) : 1;
            if (passing)
            {
                float direction = roadLevel == arriving ? 0 : strip.level == arriving ? 1 : -1;
                strip.material.SetVector(Join, new Vector4((float)seam, direction,
                    strip.level == Mathf.Max(roadLevel, arriving) ? 1 : 0, strip.wall ? 1 : 0));
            }
            strip.material.SetVector(Motion, new Vector4((float)strip.distance - strip.origin,
                NightAmount, flagFrame, mix));
        }
    }

    void SetScoreContrast(bool darkSky)
    {
        if (brightScore == darkSky || scoreLabels == null) return;
        brightScore = darkSky;
        foreach (var label in scoreLabels)
            if (label) label.color = darkSky ? new Color32(255, 246, 202, 255) : new Color32(0, 0, 0, 255);
    }

    void OnEnable()
    {
        foreach (var original in originals) original.SetActive(false);
        foreach (var strip in strips) strip.transform.gameObject.SetActive(true);
    }

    void OnDisable()
    {
        SetScoreContrast(false);
        foreach (var strip in strips) if (strip.transform) strip.transform.gameObject.SetActive(false);
        foreach (var original in originals) if (original) original.SetActive(true);
    }

    void OnDestroy()
    {
        foreach (var strip in strips) Destroy(strip.material);
        foreach (var texture in textures) Destroy(texture);
        if (quad) Destroy(quad);
    }
}
