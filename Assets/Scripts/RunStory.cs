using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public sealed class RunStory : MonoBehaviour
{
    [Header("Opening")]
    [SerializeField] private Sprite[] stride;
    [SerializeField, Min(0.1f)] private float entranceSeconds = 2.1f;
    [SerializeField, Min(0.1f)] private float chaseSeconds = 5f;
    [SerializeField, Min(0.1f)] private float escapeSeconds = 2f;
    [SerializeField, Min(0f)] private float escapeSpeed = 1.8f;
    [Header("Ending")]
    [SerializeField] private RectTransform canvas;
    [SerializeField] private AnimationClip death;
    [SerializeField] private Texture2D goodnight;
    [SerializeField, Min(1f)] private float framesPerSecond = 12f;

    private SpriteRenderer chaser;
    private Camera view;
    private Image white, black, returning;
    private RawImage sleeper, story;
    private RectTransform area;
    // Goodnight cells contain the original 240x240 sprite at (180, 75) from the top left.
    private static readonly Vector2 CellSize = new Vector2(448, 320);
    private static readonly Vector2 LionBottomLeft = new Vector2(180, 5);
    // The standing pose uses a 240 px Chaser at 130%, top left (-45, 10).
    private const float ChaserRatio = 1.3f;
    private const float ReturnSeconds = 1.15f;
    private CharacterController runner;
    private float elapsed, playerX, groundY, stridePhase, footOffset, halfWidth;
    private const int Columns = 8, Rows = 8, FrameCount = 56;
    public bool Chasing => chaser && chaser.enabled;
    public float ExtraSpeed { get; private set; }

    private void Awake()
    {
        view = Camera.main;
        chaser = new GameObject("Chaser").AddComponent<SpriteRenderer>();
        chaser.transform.SetParent(transform, false);
        chaser.sortingLayerName = "Player";
        chaser.sortingOrder = -1;
        chaser.enabled = false;

        white = Panel<Image>("Whiteout", canvas);
        area = new GameObject("Story area", typeof(RectTransform)).GetComponent<RectTransform>();
        area.SetParent(white.transform, false);
        area.offsetMin = area.offsetMax = Vector2.zero;
        sleeper = Illustration("Sleeping lion", area);
        returning = Panel<Image>("Returning chaser", area);
        returning.raycastTarget = false;
        returning.rectTransform.anchorMin = returning.rectTransform.anchorMax = Vector2.zero;
        story = Illustration("Goodnight", area);
        sleeper.uvRect = Cell(FrameCount);
        black = Panel<Image>("Fade to black", canvas);
        white.gameObject.SetActive(false);
        black.gameObject.SetActive(false);
    }

    private static T Panel<T>(string label, Transform parent) where T : Graphic
    {
        var panel = new GameObject(label, typeof(RectTransform)).AddComponent<T>();
        var rect = panel.rectTransform;
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return panel;
    }

    private RawImage Illustration(string label, Transform parent)
    {
        var image = Panel<RawImage>(label, parent);
        image.texture = goodnight;
        image.raycastTarget = false;
        return image;
    }

    private void MatchDeathPose(SpriteRenderer player)
    {
        // Project the full sprite rect. Tight mesh bounds vary from frame to frame.
        var sprite = player.sprite;
        Vector2 origin = -(LionBottomLeft + sprite.pivot) / sprite.pixelsPerUnit;
        Vector2 end = origin + CellSize / sprite.pixelsPerUnit;
        var t = player.transform;
        area.anchorMin = view.WorldToViewportPoint(t.TransformPoint(origin));
        area.anchorMax = view.WorldToViewportPoint(t.TransformPoint(end));
    }

    private static Rect Cell(int frame) => new Rect((frame % Columns) / (float)Columns,
        1f - (1 + frame / Columns) / (float)Rows, 1f / Columns, 1f / Rows);

    public void Begin(SpriteRenderer player)
    {
        playerX = player.transform.position.x;
        float scale = Mathf.Abs(player.transform.lossyScale.y);
        float size = scale * ChaserRatio / Mathf.Abs(chaser.transform.parent.lossyScale.y);
        chaser.transform.localScale = new Vector3(size, size, 1);
        // Both sets of sprites stand 104 pixels below the pivot.
        runner = player.GetComponentInParent<CharacterController>();
        footOffset = player.transform.position.y - runner.transform.position.y
            + 104f / stride[0].pixelsPerUnit * scale * (ChaserRatio - 1f);
        groundY = runner.transform.position.y + footOffset;
        halfWidth = stride[0].rect.width * 0.5f * scale * ChaserRatio / stride[0].pixelsPerUnit;
        stridePhase = 0f;
        elapsed = ExtraSpeed = 0f;
        chaser.enabled = true;
        Advance(0f);
    }

    public void Advance(float dt)
    {
        if (!chaser.enabled) return;
        if (runner.isGrounded) groundY = runner.transform.position.y + footOffset;
        elapsed += dt;
        float t = Mathf.Clamp01((elapsed - chaseSeconds) / escapeSeconds);
        ExtraSpeed = escapeSpeed * Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, t * 1.8f));
        float left = view.transform.position.x - view.orthographicSize * view.aspect;
        float gap = Mathf.Clamp(playerX - left - 1.35f, 2.45f, 3.7f);
        float x = playerX - gap + 0.22f * Mathf.Sin(elapsed * 2.6f) * (1f - t);
        // Enter at a run, then match the chase pace without restarting the five-second clock.
        float entry = Mathf.Clamp01(elapsed / Mathf.Min(entranceSeconds, chaseSeconds));
        float offscreen = left - halfWidth;
        x = Mathf.Lerp(offscreen, x, entry * (1f + entry * (1f - entry)));
        x = Mathf.Lerp(x, offscreen, t * t);
        chaser.transform.position = new Vector3(x, groundY, 0);
        stridePhase += dt * Mathf.Lerp(Mathf.Lerp(12.5f, 11.5f, entry), 5f, t);
        chaser.sprite = stride[(int)stridePhase % stride.Length];
        if (t >= 1f) chaser.enabled = false;
    }

    private static IEnumerator Fade(Graphic panel, Color color, float from, float to, float duration)
    {
        for (float t = 0; t < duration; t += Time.deltaTime)
        {
            color.a = Mathf.SmoothStep(from, to, t / duration);
            panel.color = color;
            yield return null;
        }
        color.a = to;
        panel.color = color;
    }

    private IEnumerator RunBack()
    {
        // Positions in the same pixel grid as the ending. Keep feet on the same baseline.
        float width = 240f * ChaserRatio;
        Vector2 scale = new Vector2(area.rect.width / CellSize.x, area.rect.height / CellSize.y);
        var rect = returning.rectTransform;
        rect.sizeDelta = Vector2.Scale(Vector2.one * width, scale);
        float stopX = -45f + width / 2f;
        float startX = Mathf.Min(-width / 2f, -area.anchorMin.x * canvas.rect.width / scale.x - width / 2f);
        float y = CellSize.y - 10f - width / 2f;
        returning.enabled = true;
        for (float time = 0; time < ReturnSeconds; time += Time.deltaTime)
        {
            float t = time / ReturnSeconds;
            // Coast for the first part of the run and brake to a stop on Run4.
            float brake = Mathf.Max(0, t - 0.6f);
            float distance = (t - brake * brake / 0.8f) / 0.8f;
            rect.anchoredPosition = Vector2.Scale(new Vector2(Mathf.Lerp(startX, stopX, distance), y), scale);
            returning.sprite = stride[(int)(distance * (stride.Length + 3.99f)) % stride.Length];
            yield return null;
        }
        returning.enabled = false;
    }

    public void ClearEnding(Animator animator)
    {
        white.gameObject.SetActive(false);
        black.gameObject.SetActive(false);
        sleeper.enabled = story.enabled = returning.enabled = false;
        animator.GetComponent<SpriteRenderer>().forceRenderingOff = false;
    }

    public IEnumerator Ending(Animator animator, System.Action reset)
    {
        chaser.enabled = false;
        ExtraSpeed = 0f;
        animator.SetBool("hasEnergy", false);
        animator.Play("Base Layer.Death", 0, 0f);
        white.gameObject.SetActive(true);
        sleeper.enabled = story.enabled = returning.enabled = false;
        white.color = new Color(1f, 1f, 1f, 0f);
        var player = animator.GetComponent<SpriteRenderer>();
        // Four 7.5 fps fall poses precede the baked-in blanket in Death.
        yield return new WaitForSeconds(Mathf.Min(death.length, 0.49f));
        MatchDeathPose(player);
        player.forceRenderingOff = true;
        sleeper.enabled = true;
        yield return Fade(white, Color.white, 0f, 1f, 2.2f);
        yield return new WaitForSeconds(0.3f);
        yield return RunBack();

        sleeper.enabled = false;
        story.enabled = true;
        // Cell 56 is the sleeper. Cells 57..63 are the stop and blanket pickup.
        for (int frame = FrameCount + 1; frame < Rows * Columns; frame++)
        {
            story.uvRect = Cell(frame);
            yield return new WaitForSeconds(frame == FrameCount + 1 ? 0.28f : 1f / framesPerSecond);
        }

        for (float t = 0; t < FrameCount / framesPerSecond; t += Time.deltaTime)
        {
            story.uvRect = Cell((int)(t * framesPerSecond));
            yield return null;
        }
        story.uvRect = Cell(FrameCount - 1);
        yield return new WaitForSeconds(0.65f);
        black.gameObject.SetActive(true);
        yield return Fade(black, Color.black, 0, 1, 0.85f);
        yield return null;
        white.gameObject.SetActive(false);
        player.forceRenderingOff = false;
        reset();
        yield return new WaitForSeconds(0.2f);
        yield return Fade(black, Color.black, 1, 0, 0.42f);
        black.gameObject.SetActive(false);
    }
}
