using UnityEngine;

public class FlagAnimationController : MonoBehaviour
{
    private Animator animator;

    void Awake()
    {
        animator = GetComponent<Animator>();
    }

    private bool running;

    void Update()
    {
        if (GameManager.Instance == null) return;

        if (running == GameManager.Instance.isGameStarted) return;
        running = GameManager.Instance.isGameStarted;
        animator.SetBool(
            "isGameStarted",
            GameManager.Instance.isGameStarted
        );
    }
}