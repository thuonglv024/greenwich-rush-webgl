using UnityEngine;
using UnityEngine.UI;

// Render behind the HUD and follow the player's motion after animation and camera shake.
[RequireComponent(typeof(Canvas))]
[DefaultExecutionOrder(100)]
public sealed class StressVision : MonoBehaviour
{
    [SerializeField] Shader vignette;
    [SerializeField] Animator playerArt;
    [SerializeField, Min(1f)] float radius = 570f;
    [SerializeField, Min(.001f)] float followTime = .045f;

    static readonly int Focus = Shader.PropertyToID("_Focus");
    static readonly int Radius = Shader.PropertyToID("_Radius");
    static readonly int Shade = Shader.PropertyToID("_Shade");
    RawImage overlay;
    Material ink;
    Camera view;
    Vector2 center, velocity;
    float floorY;

    void Awake()
    {
        view = GetComponent<Canvas>().worldCamera;
        if (!view || !vignette || !playerArt || !vignette.isSupported)
        {
            Debug.LogError("Missing Stress vision camera, player or shader.", this);
            enabled = false;
            return;
        }

        floorY = playerArt.transform.position.y;
        ink = new Material(vignette);
        var panel = new GameObject("Stress vision", typeof(RectTransform), typeof(RawImage));
        panel.layer = gameObject.layer;
        overlay = panel.GetComponent<RawImage>();
        overlay.enabled = false;
        overlay.material = ink;
        overlay.raycastTarget = false;
        var rect = overlay.rectTransform;
        rect.SetParent(transform, false);
        rect.SetAsFirstSibling();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    void LateUpdate()
    {
        var game = GameManager.Instance;
        var art = playerArt.transform;
        if (playerArt.GetBool("isGrounded")) floorY = art.parent.position.y;
        if (!game || !game.isGameStarted || game.isGameOver || game.StressBlend <= 0f)
        {
            overlay.enabled = false;
            return;
        }

        // The jump drawings lift the torso within their taller sprite canvas.
        // Derive that offset continuously from height, not from sprite frame changes.
        Vector3 target = art.position;
        if (!playerArt.GetBool("hasEnergy"))
            target.y += Mathf.Clamp01((art.parent.position.y - floorY) / 3f) * 1.4f;
        if (!overlay.enabled)
        {
            center = target;
            velocity = Vector2.zero;
            overlay.enabled = true;
        }
        center = Vector2.SmoothDamp(center, target, ref velocity, followTime);
        Vector3 uv = view.WorldToViewportPoint(center);
        // SpeedFocus is already eased and time-filtered by GameManager.
        // Stay at B through speed 12, then expand the same pixel rings to C.
        float blend = Mathf.InverseLerp(.087f, 1f, game.SpeedFocus);
        ink.SetFloat(Radius, radius + 60f * blend);
        ink.SetFloat(Shade, Mathf.Lerp(.925f, .88f, blend));
        ink.SetVector(Focus, new Vector4(uv.x, uv.y, view.aspect,
            Mathf.SmoothStep(0f, 1f, game.StressBlend)));
    }

    void OnDisable()
    {
        if (overlay) overlay.enabled = false;
    }

    void OnDestroy()
    {
        if (overlay) Destroy(overlay.gameObject);
        if (ink) Destroy(ink);
    }
}
