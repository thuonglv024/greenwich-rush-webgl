using UnityEngine;

public class InfiniteLayer : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 1f;

    [Header("Loop")]
    public float recycleOffset = 10f;

    [Header("Spacing")]
    public float extraSpacing = 0f;

    [Header("Fix Small Gap")]
    public float overlapFix = 0.05f;

    [Header("Camera")]
    public float leftBoundOffset = 30f;

    [Header("Loop Type")]
    public bool useDynamicWidth = true;

    [Header("Ground Mode")]
    public bool matchGameSpeed = false;

    [Header("Parallax")]
    public float speedInfluence = 1f;

    [Tooltip("Fraction of this layer's normal parallax retained at high speed.")]
    [Range(0f, 1f)] public float fastParallax = 1f;

    private Transform[] segments;
    private SpriteRenderer[] sprites;
    private Vector3[] positions;

    private Camera mainCamera;

    // =====================================================
    // UNITY
    // =====================================================

    private void Start()
    {
        mainCamera = Camera.main;

        // =========================================
        // AUTO GET ALL CHILDREN
        // =========================================

        segments = new Transform[transform.childCount];
        sprites = new SpriteRenderer[segments.Length];
        positions = new Vector3[segments.Length];

        for (int i = 0; i < transform.childCount; i++)
        {
            segments[i] = transform.GetChild(i);
            sprites[i] = segments[i].GetComponent<SpriteRenderer>();
            positions[i] = segments[i].position;
        }
    }

    private void Update()
    {
        var game = GameManager.Instance;
        if (!game || game.FrameDistance <= 0f || segments.Length == 0) return;

        // The ground and all road-locked details always use the exact simulation delta.
        float distance = game.FrameDistance;
        if (!matchGameSpeed)
        {
            float ratio = moveSpeed / Mathf.Max(0.01f, game.initialGameSpeed);
            ratio *= Mathf.Lerp(1f, fastParallax, game.SpeedFocus);
            distance = Mathf.Lerp(moveSpeed * Time.deltaTime, distance * ratio, speedInfluence);
        }

        // These segments only scroll horizontally. Cache their positions so that
        // finding the next tile requires no extra Transform reads per frame.
        float leftBound = mainCamera.transform.position.x - leftBoundOffset;
        int right = 0;
        bool recycle = false;
        for (int i = 0; i < segments.Length; i++)
        {
            positions[i].x -= distance;
            segments[i].position = positions[i];
            if (positions[i].x > positions[right].x) right = i;
            if (positions[i].x < leftBound) recycle = true;
        }
        if (!recycle) return;

        for (int i = 0; i < segments.Length; i++)
        {
            if (positions[i].x >= leftBound) continue;
            if (useDynamicWidth)
            {
                if (!sprites[right] || !sprites[i]) continue;
                positions[i].x = sprites[right].bounds.max.x + sprites[i].bounds.extents.x
                    - overlapFix + extraSpacing;
            }
            else
                positions[i].x = positions[right].x + recycleOffset;

            segments[i].position = positions[i];
            right = i;
        }
    }
}
