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

    private Transform[] segments;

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

        for (int i = 0; i < transform.childCount; i++)
        {
            segments[i] = transform.GetChild(i);
        }
    }

    private void Update()
    {
        var game = GameManager.Instance;
        if (!game || game.FrameDistance <= 0f || segments.Length == 0) return;

        // Preserve the depth ratios configured at starting speed, even during boosts.
        float ratio = matchGameSpeed ? 1f : moveSpeed / Mathf.Max(0.01f, game.initialGameSpeed);
        float distance = matchGameSpeed ? game.FrameDistance :
            Mathf.Lerp(moveSpeed * Time.deltaTime, game.FrameDistance * ratio, speedInfluence);

        float leftBound = mainCamera.transform.position.x - leftBoundOffset;
        Transform rightMost = segments[0];
        float maxX = float.NegativeInfinity;
        float minX = float.PositiveInfinity;
        foreach (Transform segment in segments)
        {
            Vector3 position = segment.position;
            position.x -= distance;
            segment.position = position;
            minX = Mathf.Min(minX, position.x);
            if (position.x > maxX)
            {
                maxX = position.x;
                rightMost = segment;
            }
        }
        if (minX >= leftBound) return;

        for (int i = 0; i < segments.Length; i++)
        {
            Transform current = segments[i];

            // =========================================
            // RECYCLE WHEN TOO FAR LEFT
            // =========================================

            if (current.position.x < leftBound)
            {
                Vector3 newPos = current.position;

                // =====================================
                // DIFFERENT SIZE MODE
                // =====================================

                if (useDynamicWidth)
                {
                    SpriteRenderer rightRenderer =
                        rightMost.GetComponent<SpriteRenderer>();

                    SpriteRenderer currentRenderer =
                        current.GetComponent<SpriteRenderer>();

                    if (rightRenderer == null ||
                        currentRenderer == null)
                    {
                        return;
                    }

                    float rightMostEdge =
                        rightRenderer.bounds.max.x;

                    float currentHalfWidth =
                        currentRenderer.bounds.size.x * 0.5f;

                    newPos.x =
                        rightMostEdge +
                        currentHalfWidth -
                        overlapFix +
                        extraSpacing;
                }
                else
                {
                    // =====================================
                    // SAME SIZE MODE
                    // =====================================

                    newPos.x =
                        rightMost.position.x +
                        recycleOffset;
                }

                current.position = newPos;

                rightMost = current;
            }
        }
    }

}
