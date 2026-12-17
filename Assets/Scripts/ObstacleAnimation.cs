using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public sealed class ObstacleAnimation : MonoBehaviour
{
    [SerializeField] Sprite[] normal;
    [SerializeField] Sprite[] basic;
    [SerializeField] float[] normalSeconds;
    [SerializeField] float[] basicSeconds;

    const float EnterBasic = 15f;
    const float ExitBasic = 13f;

    SpriteRenderer display;
    bool simplified;
    int frame;
    float elapsed;

    void Awake() => display = GetComponent<SpriteRenderer>();

    void OnEnable()
    {
        var game = GameManager.Instance;
        Restart(game && game.GetFinalGameSpeed() >= EnterBasic);
    }

    void Restart(bool useBasic)
    {
        simplified = useBasic;
        elapsed = 0f;
        frame = 0;
        display.sprite = (simplified ? basic : normal)[0];
    }

    void LateUpdate()
    {
        var game = GameManager.Instance;
        if (!game || !game.isGameStarted || game.isGameOver) return;

        float speed = game.GetFinalGameSpeed();
        bool next = speed >= (simplified ? ExitBasic : EnterBasic);
        if (next != simplified) Restart(next);

        var frames = simplified ? basic : normal;
        if (frames.Length == 1 || speed <= 0f) return;
        var durations = simplified ? basicSeconds : normalSeconds;
        elapsed += Time.deltaTime;
        while (elapsed >= Mathf.Max(.01f, durations[frame]))
        {
            elapsed -= Mathf.Max(.01f, durations[frame]);
            frame = (frame + 1) % frames.Length;
        }
        if (display.sprite != frames[frame]) display.sprite = frames[frame];
    }
}
