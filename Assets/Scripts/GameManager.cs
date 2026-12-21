using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DefaultExecutionOrder(-100)]
public class GameManager : MonoBehaviour
{
    // Singleton instance
    public static GameManager Instance { get; private set; }

    [Header("Animator")]
    public Animator animator;

    [Header("UI")]
    public TextMeshProUGUI gameStartText;
    public TextMeshProUGUI gameOverText;
    public Button retryButton;

    [Header("Tutorial")]
    public GameObject tutorialOverlay;

    [Header("Dark Background")]
    public GameObject darkBackground;

    [Header("Audio")]
    public AudioClip gameOverSound;

    [Range(0f, 1f)]
    public float gameOverVolume = 0.7f;

    private AudioSource audioSource;

    [Header("Score")]
    public float score;
    public TextMeshProUGUI scoreText;
    public TextMeshProUGUI hiscoreText;

    // References
    private PlayerController player;
    private Vector3 normalVisualScale;
    private Vector3 normalVisualPosition;
    private ObstacleGenerator spawner;

    [Header("Game Speed")]
    public float initialGameSpeed = 5f;
    public float gameSpeedIncrease = 0.1f;

    // Current speed
    public float gameSpeed { get; private set; }

    // ===== ENERGY SYSTEM =====
    [Range(1f, 2f)] public float stressBoost = 1.25f;
    [Min(0.1f)] public float stressRampSeconds = 1.4f;
    public float StressBlend { get; private set; }
    private EnergyTrails trails;
    private RunLandscape landscape;
    private static readonly int StrideRate = Animator.StringToHash("strideRate");
    private RunStory story;
    private bool ending;
    private Coroutine finale;
    private int pairs;
    private bool awaitingSecondTap;
    private float lastTap;
    private int deathFrame;

    public void ClearLane(float seconds)
    {
        if (spawner && spawner.isActiveAndEnabled) spawner.ClearLane(seconds);
    }

    // Three non-overlapping pairs. Ignore the input that caused the death.
    private void CheckSkip()
    {
        if (Time.frameCount == deathFrame) return;
        bool pressed = Input.touchCount > 0
            ? Input.GetTouch(0).phase == TouchPhase.Began
            : Input.GetMouseButtonDown(0);
        if (pressed) EndingTap(Time.unscaledTime);
    }

    private void EndingTap(float now)
    {
        if (!ending) return;
        float gap = now - lastTap;
        lastTap = now;
        if (gap > .85f) pairs = 0;
        if (!awaitingSecondTap || gap > .4f)
        {
            awaitingSecondTap = true;
            return;
        }
        awaitingSecondTap = false;
        if (++pairs < 3) return;
        StopCoroutine(finale);
        finale = null;
        story.ClearEnding(animator);
        if (isGameOver) ReturnToTutorial();
        ending = false;
    }
    public float FrameDistance { get; private set; }
    // Visual response only. Reset on each run, including restarts during a boost.
    public float SpeedFocus { get; private set; }
    private int displayedScore = -1;
    private readonly char[] digits = new char[10];

    [Header("Drifting mist")]
    [Range(0f, 0.5f)] public float mistOpacity = 0f;
    [Range(0f, 5f)] public float mistSpeed = 1.35f;
    private readonly Transform[] wisps = new Transform[6];
    [SerializeField] private Sprite[] mistSprites;

    private float currentMultiplier = 1f;
    private float targetMultiplier = 1f;



    // Game state
    [Header("Game State")]
    public bool isGameStarted = false;
    public bool isGameOver = false;

    // ===== TUTORIAL =====
    private bool tutorialClosed = false;

    // =====================================================
    // UNITY
    // =====================================================

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            DestroyImmediate(gameObject);
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void CreateMist()
    {
        if (mistOpacity <= 0f || mistSprites == null || mistSprites.Length == 0) return;
        for (int i = 0; i < wisps.Length; i++)
        {
            var wisp = new GameObject("Mist").AddComponent<SpriteRenderer>();
            wisps[i] = wisp.transform;
            wisp.transform.SetParent(transform, false);
            wisp.transform.position = new Vector3(-24f + i * 9f, 1.0f + (i * 7 % 5) * 0.49f, 0);
            wisp.transform.localScale = new Vector3(1f + (i % 2) * 0.16f, 1f + (i % 2) * 0.16f, 1);
            wisp.flipX = i % 2 == 1;
            wisp.sprite = mistSprites[i % mistSprites.Length];
            wisp.color = new Color(1, 1, 1, mistOpacity);
            wisp.sortingLayerName = "Obstacle";
            wisp.sortingOrder = -10;
        }
    }

    private void DriftMist(float dt)
    {
        if (!wisps[0]) return;
        for (int i = 0; i < wisps.Length; i++)
        {
            Vector3 p = wisps[i].position;
            p.x -= mistSpeed * dt * (0.8f + (i % 3) * 0.2f);
            if (p.x < -27f) p.x += 54f;
            wisps[i].position = p;
        }
    }

    private void Start()
    {
        // Let the browser pace WebGL on requestAnimationFrame, including high-refresh screens.
#if UNITY_WEBGL && !UNITY_EDITOR
        Application.targetFrameRate = -1;
#elif UNITY_STANDALONE && !UNITY_EDITOR
        QualitySettings.vSyncCount = 1;
#endif
        normalVisualScale = animator.transform.localScale;
        normalVisualPosition = animator.transform.localPosition;
        story = GetComponent<RunStory>();
        gameOverText.gameObject.SetActive(false);
        retryButton.gameObject.SetActive(false);
        CreateMist();
        UpdateHiscore();
#if !UNITY_WEBGL || UNITY_EDITOR
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
#endif

        player = FindObjectOfType<PlayerController>();
        spawner = FindObjectOfType<ObstacleGenerator>();
        audioSource = GetComponent<AudioSource>();

        animator.SetBool("isGameStarted", false);

        trails = gameObject.AddComponent<EnergyTrails>();
        landscape = FindObjectOfType<RunLandscape>();

        spawner.gameObject.SetActive(false);

        isGameStarted = false;
        isGameOver = false;

        // ===== SHOW TUTORIAL =====

        tutorialClosed = false;

        if (tutorialOverlay != null)
        {
            tutorialOverlay.SetActive(true);
        }

        if (darkBackground != null)
        {
            darkBackground.SetActive(true);
        }

        if (gameStartText != null)
        {
            gameStartText.gameObject.SetActive(false);
        }
    }

    // =====================================================
    // NEW GAME
    // =====================================================

    public void NewGame()
    {
        if (ending) return;
        if (landscape) landscape.ResetRun();
        // Reset speed system
        SpeedFocus = 0f;
        FrameDistance = 0f;
        trails.Clear();

        currentMultiplier = 1f;
        targetMultiplier = 1f;

        // Reset score
        score = 0f;
        displayedScore = -1;

        // Reset speed
        gameSpeed = initialGameSpeed;

        // Enable manager
        enabled = true;

        ResetPlayerVisuals(true);
        story.Begin(animator.GetComponent<SpriteRenderer>());
        spawner.gameObject.SetActive(false);
        // Advance starts spawning only after the teacher has left the view.

        // Hide UI
        gameOverText.gameObject.SetActive(false);
        retryButton.gameObject.SetActive(false);

        // ===== HIDE DARK BG =====

        if (darkBackground != null)
        {
            darkBackground.SetActive(false);
        }

        // Reset states
        isGameOver = false;
        isGameStarted = true;

        animator.SetBool("isGameStarted", true);
        animator.SetBool("isGameOver", false);
    }

    // =====================================================
    // RETURN TO TUTORIAL
    // =====================================================

    private void ResetPlayerVisuals(bool running)
    {
        StressBlend = 0f;
        player.gameObject.SetActive(false);
        // Restore the scene pose before Animator captures its defaults on reactivation.
        animator.transform.localScale = normalVisualScale;
        animator.transform.localPosition = normalVisualPosition;
        player.gameObject.SetActive(true);
        animator.Rebind();
        animator.SetFloat(StrideRate, 1f);
        animator.SetBool("hasEnergy", false);
        animator.SetBool("isGrounded", true);
        animator.SetBool("isGameOver", false);
        animator.SetBool("isGameStarted", running);
        animator.Play(running ? "Base Layer.Run" : "Base Layer.Idle", 0, 0f);
        // Apply the first normal frame before RunStory reads the player's size.
        animator.Update(0f);
    }

    private void ReturnToTutorial()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        RushEvent(3, 0);
#endif
        if (landscape) landscape.ResetRun();
        ResetPlayerVisuals(false);
        score = 0f;
        scoreText.text = "00000";
        isGameStarted = false;
        isGameOver = false;

        tutorialClosed = false;

        SpeedFocus = 0f;
        FrameDistance = 0f;
        gameSpeed = 0f;
        trails.Clear();

        // =====================================
        // UI
        // =====================================

        if (tutorialOverlay != null)
        {
            tutorialOverlay.SetActive(true);
        }

        if (darkBackground != null)
        {
            darkBackground.SetActive(true);
        }

        if (gameStartText != null)
        {
            gameStartText.gameObject.SetActive(false);
        }

        if (gameOverText != null)
        {
            gameOverText.gameObject.SetActive(false);
        }

        if (retryButton != null)
        {
            retryButton.gameObject.SetActive(false);
        }

        // =====================================
        // STOP GAMEPLAY
        // =====================================

        if (spawner != null)
        {
            spawner.gameObject.SetActive(false);
        }

    }

    // =====================================================
    // START GAME
    // =====================================================

#if UNITY_WEBGL && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")]
    private static extern int RushCanPlay();
    [System.Runtime.InteropServices.DllImport("__Internal")]
    private static extern void RushEvent(int kind, int points);
#endif

    public void GameStart()
    {
        // =========================================
        // CLOSE TUTORIAL FIRST
        // =========================================

        if (!tutorialClosed)
        {
            if (Input.GetMouseButtonDown(0) ||
                Input.GetKeyDown(KeyCode.Space))
            {
                tutorialClosed = true;

                if (tutorialOverlay != null)
                {
                    tutorialOverlay.SetActive(false);
                }

                // ===== HIDE DARKGROUND =====

                if (darkBackground != null)
                {
                    darkBackground.SetActive(false);
                }

                if (gameStartText != null)
                {
                    gameStartText.gameObject.SetActive(true);
                }
            }

            return;
        }

        // =========================================
        // START GAME
        // =========================================

        if ((Input.GetKeyDown(KeyCode.Space) ||
             Input.GetMouseButtonDown(0))
            && !isGameStarted)
        {
            isGameStarted = true;
#if UNITY_WEBGL && !UNITY_EDITOR
            RushEvent(1, 0);
#endif
            NewGame();

            if (gameStartText != null)
            {
                gameStartText.gameObject.SetActive(false);
            }
        }
    }

    // =====================================================
    // UPDATE
    // =====================================================

    private void Update()
    {
        // =====================================
        // GAME OVER INPUT
        // =====================================

        if (ending) { CheckSkip(); return; }
#if UNITY_WEBGL && !UNITY_EDITOR
        if (RushCanPlay() == 0) return;
#endif
        if (isGameOver) return;

        if (!isGameStarted)
        {
            GameStart();
            if (!isGameStarted) return;
        }

        float dt = Time.deltaTime;
        story.Advance(dt);
        if (!story.Chasing && !spawner.gameObject.activeSelf)
            spawner.gameObject.SetActive(true);
        DriftMist(dt);
        currentMultiplier = Mathf.MoveTowards(currentMultiplier, targetMultiplier,
            dt * (targetMultiplier > currentMultiplier ? 3f : 0.6f));
        StressBlend = Mathf.MoveTowards(StressBlend, player.hasStress ? 1f : 0f, dt / stressRampSeconds);
        gameSpeed += gameSpeedIncrease * currentMultiplier * dt;
        float speed = GetFinalGameSpeed();
        FrameDistance = speed * dt;
        // Only the Run state uses this parameter. Never retime jumps or the finale.
        float stride = Mathf.Lerp(1f, 1.45f, Mathf.InverseLerp(5f, 26f, speed));
        animator.SetFloat(StrideRate, stride, .32f, dt);
        float targetFocus = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(8f, 30f, speed));
        SpeedFocus = Mathf.Lerp(SpeedFocus, targetFocus, 1f - Mathf.Exp(-dt / 0.45f));
        trails.Tick(player.hasEnergy, dt, SpeedFocus);
        score += FrameDistance;

        int points = Mathf.FloorToInt(score);
        if (points == displayedScore) return;
        displayedScore = points;
        int start = digits.Length;
        do
        {
            digits[--start] = (char)('0' + points % 10);
            points /= 10;
        } while (points > 0 || digits.Length - start < 5);
        scoreText.SetCharArray(digits, start, digits.Length - start);
    }

    public void SetEnergyMode(bool active)
    {
        targetMultiplier = active ? 2f : 1f;
    }

    public void StartEnergyEnding()
    {
        targetMultiplier = 1f;
    }

    private void UpdateHiscore()
    {
        float hiscore =
            PlayerPrefs.GetFloat("hiscore", 0);

        hiscoreText.text =
            Mathf.FloorToInt(hiscore).ToString("D5");

        if (isGameOver)
        {
            if (score > hiscore)
            {
                hiscore = score;

                PlayerPrefs.SetFloat(
                    "hiscore",
                    hiscore
                );
            }

            hiscoreText.text =
                Mathf.FloorToInt(hiscore).ToString("D5");
        }
    }

    // =====================================================
    // GAME OVER
    // =====================================================

    public void GameOver()
    {
        if (ending || !isGameStarted) return;
        ending = true;
#if UNITY_WEBGL && !UNITY_EDITOR
        RushEvent(2, Mathf.FloorToInt(score));
#endif
        SpeedFocus = 0f;
        FrameDistance = 0f;
        gameSpeed = 0f;
        trails.Clear();

        if (CameraShake.Instance != null)
        {
            CameraShake.Instance.Shake(
                0.35f,
                0.18f
            );
        }

        if (gameOverSound != null &&
            audioSource != null)
        {
            audioSource.PlayOneShot(
                gameOverSound,
                gameOverVolume
            );
        }

        animator.SetBool("isGameOver", true);

        spawner.gameObject.SetActive(false);

        isGameOver = true;
        UpdateHiscore();
        player.StopAllCoroutines();
        pairs = 0;
        awaitingSecondTap = false;
        deathFrame = Time.frameCount;
        finale = StartCoroutine(FinishRun());
    }

    private System.Collections.IEnumerator FinishRun()
    {
        yield return story.Ending(animator, ReturnToTutorial);
        finale = null;
        ending = false;
    }

    public float GetFinalGameSpeed()
    {
        if (!isGameStarted || isGameOver) return 0f;
        return (gameSpeed + story.ExtraSpeed) * currentMultiplier * Mathf.Lerp(1f, stressBoost, Mathf.SmoothStep(0f, 1f, StressBlend));
    }
}