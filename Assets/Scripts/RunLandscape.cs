using System.Collections.Generic;
using UnityEngine;

// One camera-sized quad. Positions are in the approved 1584 x 990 artwork.
public sealed class RunLandscape : MonoBehaviour
{
    [SerializeField, Min(1)] float balancedSpeed = 12f;
    [SerializeField, Min(1)] float highSpeed = 23f;
    [SerializeField, Min(0)] float hysteresis = 2f;
    [SerializeField, Min(.1f)] float blendSeconds = 4f;
    [SerializeField] Shader landscapeShader;
    [SerializeField, Min(1f)] float phaseSeconds = 45f;
    [SerializeField, Min(.01f)] float transitionSeconds = 6f;
    [SerializeField] TMPro.TMP_Text[] scoreLabels;

    const float Height = 990f;
    const float RouteWidth = 9600f;
    const float RiverPeriod = 10f;
    static readonly int Motion = Shader.PropertyToID("_Motion");
    static readonly int Layers = Shader.PropertyToID("_Layers");
    readonly List<Texture2D> textures = new List<Texture2D>();
    readonly List<GameObject> originals = new List<GameObject>();
    Camera view;
    Vector3 panelCenter;
    GameObject panel;
    Mesh quad;
    Material material;
    bool brightScore;
    int target;
    double elapsed, road, distant, riverTime;
    float filteredSpeed, progress;
    public float NightAmount { get; private set; }
    public float DetailLevel { get; private set; }

    void Bind(string property, string key)
    {
        var file = Resources.Load<TextAsset>(key);
        if (!file) throw new System.InvalidOperationException("Missing landscape " + key);
        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
        textures.Add(texture);
        try
        {
            if (!texture.LoadImage(file.bytes, true))
                throw new System.InvalidOperationException("Invalid landscape " + key);
            texture.name = key;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            material.SetTexture(property, texture);
        }
        finally { Resources.UnloadAsset(file); }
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
        foreach (Transform child in transform)
            if (child.gameObject.activeSelf) originals.Add(child.gameObject);

        material = new Material(landscapeShader);
        try
        {
            Bind("_SkyTex", "Rush14/sky");
            Bind("_NightTex", "Greenwich/sky-night");
            Bind("_City", "Rush14/layer792");
            Bind("_London", "Rush14/layer1584");
            Bind("_College", "Rush14/layer2200");
            Bind("_Bank", "Rush14/layer3168");
            Bind("_Route", "Rush14/route");
        }
        catch (System.Exception ex)
        {
            Debug.LogException(ex, this);
            enabled = false;
            return;
        }
        panelCenter = view.transform.position;
        panelCenter.z = 30;
        panel = new GameObject("Greenwich riverside");
        panel.transform.SetParent(transform, false);
        quad = new Mesh { name = "Landscape" };
        quad.vertices = new[] { new Vector3(-.5f,-.5f), new Vector3(.5f,-.5f),
            new Vector3(-.5f,.5f), new Vector3(.5f,.5f) };
        quad.uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one };
        quad.triangles = new[] { 0,2,1, 1,2,3 };
        panel.AddComponent<MeshFilter>().sharedMesh = quad;
        var renderer = panel.AddComponent<MeshRenderer>();
        renderer.sortingLayerName = "Flags";
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        Resize();
        ResetRun();
    }

    void Resize()
    {
        float height = 2 * view.orthographicSize;
        panel.transform.position = panelCenter;
        panel.transform.localScale = new Vector3(height * view.aspect + 1, height + 1, 1);
        material.SetFloat("_PixelsPerUnit", Height / height);
    }

    public void ResetRun()
    {
        if (!panel) return;
        elapsed = road = distant = riverTime = 0;
        target = 0;
        progress = filteredSpeed = DetailLevel = 0;
        Advance(0, 0);
    }

    // GameManager has integrated FrameDistance before either LateUpdate runs.
    public bool OnRoadJoin(float worldX)
    {
        float pixels = Height / (2 * view.orthographicSize);
        float x = 792 + (worldX - panelCenter.x + GameManager.Instance.score) * pixels;
        float half = RouteWidth * .5f;
        return Mathf.Abs(Mathf.Repeat(x + half * .5f, half) - half * .5f) < 315;
    }

    void LateUpdate()
    {
        if (!Mathf.Approximately(panel.transform.localScale.x, 2 * view.orthographicSize * view.aspect + 1))
            Resize();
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
        // The four skyline tiles each complete one lap per route at normal speed.
        // Only distant layers slow down on boosts. The road must track colliders.
        double step = distance * Height / (2 * view.orthographicSize);
        road = (road + step) % RouteWidth;
        distant = (distant + step * (1 - .17f * DetailLevel)) % RouteWidth;
        riverTime = (riverTime + dt) % RiverPeriod;
        float lap = (float)(distant / RouteWidth);
        material.SetVector(Layers, new Vector4(792, 1584, 2200, 3168) * lap);
        material.SetVector(Motion, new Vector4((float)road, NightAmount,
            (float)riverTime * (2 * Mathf.PI / RiverPeriod), DetailLevel * .5f));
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
        if (!panel) return;
        foreach (var original in originals) original.SetActive(false);
        panel.SetActive(true);
    }

    void OnDisable()
    {
        SetScoreContrast(false);
        if (panel) panel.SetActive(false);
        foreach (var original in originals) if (original) original.SetActive(true);
    }

    void OnDestroy()
    {
        if (material) Destroy(material);
        foreach (var texture in textures) Destroy(texture);
        if (quad) Destroy(quad);
        if (panel) Destroy(panel);
    }
}
