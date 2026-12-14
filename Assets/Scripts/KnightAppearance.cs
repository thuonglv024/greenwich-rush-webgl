using UnityEngine;

// Use the Animator's actual pose as the clock. Picking up a shield never restarts
// a stride, changes jump timing, or interferes with Energy and the ending.
[RequireComponent(typeof(PlayerController))]
public sealed class KnightAppearance : MonoBehaviour
{
    [SerializeField] SpriteRenderer art;
    [SerializeField] Sprite[] run;
    [SerializeField] Sprite[] knight;
    [SerializeField] Sprite[] jump;
    [SerializeField] Texture2D knightJump;
    [SerializeField] Texture2D apex;

    static readonly int Suit = Shader.PropertyToID("_Suit");
    static readonly int Pose = Shader.PropertyToID("_Pose");
    static readonly int Amount = Shader.PropertyToID("_Amount");
    static readonly int Cell = Shader.PropertyToID("_Cell");

    // x/y = top-left cell, z = crown, w = horizontal anchor in sheet pixels.
    static readonly Vector4[] cells = {
        new Vector4(0,0,86,264), new Vector4(512,0,19,778),
        new Vector4(1024,0,11,1275), new Vector4(0,0,75,631),
        new Vector4(0,512,525,263), new Vector4(512,512,525,760),
        new Vector4(1024,512,630,1280)
    };
    float groundY, previousY;
    bool falling;
    // Pixel height from crown to sole in each drawing, before scaling.
    static readonly float[] heights = { 373, 427, 395, 1020, 380, 441, 339 };
    const float JumpArtScale = 1.09f;
    static readonly float[] scales = { .47f, .46f, .47f, .197f, .47f, .46f, .455f };
    PlayerController player;
    Animator animator;
    Material material, original;
    Sprite previous;
    int frame = -1;
    float amount;

    void Awake()
    {
        player = GetComponent<PlayerController>();
        groundY = previousY = transform.position.y;
        animator = art.GetComponent<Animator>();
        original = art.sharedMaterial;
        material = new Material(original);
        art.sharedMaterial = material;
    }

    void OnDisable()
    {
        amount = 0;
        Clear();
    }

    void Clear()
    {
        previous = null;
        frame = -1;
        if (material) material.SetFloat(Amount, 0);
    }

    void LateUpdate()
    {
        // Track the actual arc, including shorter Stress jumps and mid-air pickups.
        float y = transform.position.y;
        if (animator.GetBool("isGrounded")) groundY = y;
        if (Mathf.Abs(y - previousY) > .0001f) falling = y < previousY;
        previousY = y;
        if (player.ArmorFit <= 0 || GameManager.Instance.isGameOver)
        {
            if (amount > 0) { amount = 0; Clear(); }
            return;
        }

        var source = art.sprite;
        int step = System.Array.IndexOf(run, source);
        float lift = 0;
        int pose = -1;
        if (step < 0)
        {
            int j = System.Array.IndexOf(jump, source);
            if (j < 0)
            {
                // The aircraft has its own silhouette. Keep the shield timer intact.
                if (previous) Clear();
                return;
            }
            float peak = player.jumpForce * player.jumpForce / (2 * player.gravity);
            lift = Mathf.Clamp01((y - groundY) / peak);
            pose = lift > .94f ? 3 : falling ? (lift > .72f ? 4 : lift > .14f ? 5 : 6)
                           : (lift < .18f ? 0 : lift < .72f ? 1 : 2);
        }

        if (previous != source || pose >= 0 || pose != frame)
        {
            previous = source;
            frame = pose;
            if (pose >= 0)
            {
                var cell = cells[pose];
                // Enlarge only the knight artwork, keeping its feet on the original arc.
                float scale = scales[pose] * JumpArtScale;
                float size = pose == 3 ? apex.width : 512;
                float crown = pose == 0 ? 180 : pose == 6 ? 202 : 153 - 106 * lift;
                crown -= heights[pose] * (scale - scales[pose]);
                material.SetTexture(Suit, pose == 3 ? apex : knightJump);
                material.SetVector(Cell, new Vector4(cell.x,cell.y,size,size));
                material.SetVector(Pose, new Vector4(120 - (cell.w-cell.x)*scale,
                    crown - (cell.z-cell.y)*scale, scale, 1));
            }
            else
            {
                material.SetTexture(Suit, knight[step].texture);
                material.SetVector(Cell, new Vector4(0, 0, 240, 240));
                material.SetVector(Pose, new Vector4(0, 0, 1, 0));
            }
        }

        amount = player.ArmorFit;
        material.SetFloat("_Removing", player.hasShield ? 0 : 1);
        material.SetFloat(Amount, amount);
    }

    void OnDestroy()
    {
        if (art) art.sharedMaterial = original;
        if (material) Destroy(material);
    }
}
