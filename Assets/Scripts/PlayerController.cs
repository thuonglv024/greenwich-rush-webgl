using UnityEngine;

public class PlayerController : MonoBehaviour
{
    private Animator animator;
    private CharacterController character;
    private AudioSource audioSource;

    // =====================================================
    // HIT EFFECT
    // =====================================================

    private SpriteRenderer spriteRenderer;
    private Color originalColor;

    [Header("Hit Effect")]
    public float hitFlashDuration = 0.8f;
    public Color hitFlashColor = Color.red;

    [Header("Heal Effect")]
    public float healFlashDuration = 0.25f;
    public Color healFlashColor = Color.green;

    // =====================================================
    // MOVEMENT
    // =====================================================

    private Vector3 direction;

    [Header("Movement")]
    public float gravity = 9.81f * 2f;
    public float jumpForce = 8f;

    // =====================================================
    // JUMP ASSIST
    // =====================================================

    [Header("Jump Assist")]
    public float coyoteTime = 0.12f;
    public float jumpBufferTime = 0.16f;

    private float coyoteCounter;
    private float jumpBufferCounter;

    // =====================================================
    // ANIMATION FIX
    // =====================================================

    // Distance limits apply only to jumps started under Stress.
    [Min(1f)] public float minJumpDistance = 8.4f;
    [Min(1f)] public float maxJumpDistance = 11.2f;
    [Tooltip("Fraction of apex height lost at full Stress.")]
    [Range(0f, 0.15f)] public float stressHeightLoss = 0.15f;
    [Tooltip("Fraction of the jump spent rising at full Stress.")]
    [Range(0.5f, 0.65f)] public float stressApex = 0.61f;
    private bool stressJump;
    private float jumpDistance;
    private float jumpApex, jumpHeightLoss;
    private float jumpTravel;
    private float lastHeight;
    private Vector3 startPosition;

    // =====================================================
    // HEALTH
    // =====================================================

    [Header("Health")]
    public int maxHealth = 3;
    public int currentHealth = 1;
    public HeartUI heartUI;

    // =====================================================
    // SHIELD
    // =====================================================

    [Header("Shield")]
    [Min(.1f)] public float equipSeconds = .64f;
    [Min(.1f)] public float removeSeconds = .5f;
    public float ArmorFit { get; private set; }
    public bool ChangingArmor => hasShield ? ArmorFit < 1f : ArmorFit > 0f;
    public bool hasShield = false;
    public float shieldDuration = 10f;
    public GameObject shieldIcon;

    // =====================================================
    // ENERGY
    // =====================================================

    [Header("Energy")]
    public bool hasEnergy = false;
    public float energyDuration = 10f;
    public GameObject energyIcon;

    [Header("Energy Warning")]
    public float warningTime = 3f;

    private bool isEnergyEnding = false;

    // =====================================================
    // STRESS
    // =====================================================

    [Header("Stress")]
    public bool hasStress = false;
    public float stressDuration = 10f;
    public GameObject stressIcon;

    // =====================================================
    // AUDIO
    // =====================================================

    [Header("Audio")]
    public AudioClip jumpSound;
    public AudioClip hitSound;
    public AudioClip pickupSound;
    public AudioClip dieSound;

    [Range(0f, 1f)] public float jumpVolume = 0.3f;
    [Range(0f, 1f)] public float hitVolume = 0.6f;
    [Range(0f, 1f)] public float pickupVolume = 0.5f;
    [Range(0f, 1f)] public float dieVolume = 1f;

    private Coroutine shieldCoroutine;
    private Coroutine energyCoroutine;
    private Coroutine stressCoroutine;

    // =====================================================
    // UNITY
    // =====================================================

    private void Awake()
    {
        animator = GetComponentInChildren<Animator>();
        character = GetComponent<CharacterController>();
        startPosition = transform.position;
        audioSource = GetComponent<AudioSource>();

        spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        if (spriteRenderer != null)
        {
            originalColor = spriteRenderer.color;
        }
    }

    private void OnEnable()
    {
        if (spriteRenderer) spriteRenderer.color = originalColor;
        transform.position = startPosition;
        direction = Vector3.zero;

        currentHealth = 1;

        ArmorFit = 0f;
        hasShield = false;
        hasEnergy = false;
        hasStress = false;
        stressJump = false;
        stressCoroutine = null;

        isEnergyEnding = false;

        coyoteCounter = 0f;
        jumpBufferCounter = 0f;


        if (shieldIcon != null)
        {
            shieldIcon.SetActive(false);
        }

        if (energyIcon != null)
        {
            energyIcon.SetActive(false);
        }

        if (stressIcon != null)
        {
            stressIcon.SetActive(false);
        }

        if (animator != null)
        {
            animator.SetBool("isGrounded", true);
            animator.SetBool("hasEnergy", false);
        }

        UpdateHeartUI();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            QuitGame();
            return;
        }

        if (GameManager.Instance.isGameOver)
        {
            return;
        }

        float durationSeconds = hasShield ? equipSeconds : removeSeconds;
        ArmorFit = Mathf.MoveTowards(ArmorFit, hasShield ? 1f : 0f,
            Time.deltaTime / Mathf.Max(.1f, durationSeconds));
        UpdateJumpTimers();

        bool wasGrounded = character.isGrounded;
        if (wasGrounded && direction.y < 0f) direction.y = -2f;
        if (coyoteCounter > 0f) TryStartJump();

        MoveVertical();

        // isGrounded describes the most recent Move. Consume a queued tap on
        // contact, before waiting another Update or switching back to Run.
        if (!wasGrounded && character.isGrounded && direction.y <= 0f && TryStartJump())
        {
            MoveVertical();
            // Chained jumps never enter Run, so rewind the non-looping clip.
            if (animator && !hasEnergy && animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Jump"))
                animator.Play("Base Layer.Jump", 0, 0f);
        }

        UpdateAnimator();
    }

    private void MoveVertical()
    {
        if (stressJump)
        {
            jumpTravel += GameManager.Instance.FrameDistance;
            float t = Mathf.Clamp01(jumpTravel / jumpDistance);
            float phase = (t - jumpApex) / (t < jumpApex ? jumpApex : 1f - jumpApex);
            float height = jumpForce * jumpForce / (2f * gravity) * (1f - jumpHeightLoss) * (1f - phase * phase);
            float step = height - lastHeight;
            lastHeight = height;
            if (t >= 1f)
            {
                stressJump = false;
                step -= 0.12f;
            }
            direction.y = step / Mathf.Max(Time.deltaTime, 0.0001f);
            character.Move(Vector3.up * step);
        }
        else
        {
            // Normal jumps use vertical velocity, independent of scrolling speed.
            direction.y -= gravity * Time.deltaTime;
            character.Move(direction * Time.deltaTime);
        }
    }

    // =====================================================
    // ANIMATOR
    // =====================================================

    private void LateUpdate()
    {
        // EnergyRun animates visual scale from 1.4 to 2.4. Keep the feet aligned.
        if (animator && animator.transform != transform)
            animator.transform.localPosition = Vector3.up * (animator.transform.localScale.y - 1.4f) * 0.95f;
    }

    private void UpdateAnimator()
    {
        if (animator == null) return;

        bool grounded =
            character.isGrounded &&
            direction.y <= 0.1f;

        animator.SetBool("isGrounded", grounded);
    }

    // =====================================================
    // JUMP SYSTEM
    // =====================================================

    private void UpdateJumpTimers()
    {
        // ===== COYOTE TIME =====
        if (character.isGrounded && !stressJump)
        {
            coyoteCounter = coyoteTime;
        }
        else
        {
            coyoteCounter -= Time.deltaTime;
        }

        // ===== JUMP BUFFER =====
        if (Input.GetKeyDown(KeyCode.Space) ||
            Input.GetMouseButtonDown(0))
        {
            jumpBufferCounter = jumpBufferTime;
        }
        else
        {
            jumpBufferCounter -= Time.deltaTime;
        }
    }

    private bool TryStartJump()
    {
        var game = GameManager.Instance;
        if (jumpBufferCounter <= 0f || stressJump || !game.isGameStarted || game.isGameOver)
            return false;

        PlaySound(jumpSound, jumpVolume);

        // The pickup state is sampled once, never halfway through a jump.
        stressJump = hasStress;
        if (stressJump)
        {
            float duration = 2f * jumpForce / gravity;
            float minimum = Mathf.Lerp(minJumpDistance, maxJumpDistance, 0.55f);
            float speed = game.GetFinalGameSpeed();
            // Keep the short Stress arc, but prevent a fixed distance from
            // compressing the entire jump into a few frames at high speed.
            // Ease the slow takeoff as the available reaction window shrinks.
            float relief = Mathf.InverseLerp(22f, 55f, speed);
            jumpApex = Mathf.Lerp(stressApex, .5f, relief);
            jumpHeightLoss = Mathf.Lerp(stressHeightLoss, stressHeightLoss * .4f, relief);
            float limit = Mathf.Max(maxJumpDistance, speed * duration * .82f);
            jumpDistance = Mathf.Clamp(speed * duration, minimum, limit);
            lastHeight = jumpTravel = 0f;
        }
        else
        {
            direction.y = jumpForce;
        }

        jumpBufferCounter = 0f;
        coyoteCounter = 0f;
        return true;
    }

    // =====================================================
    // ITEM PICKUP
    // =====================================================

    public void CollectItem(ItemType itemType)
    {
        PlaySound(pickupSound, pickupVolume);

        switch (itemType)
        {
            case ItemType.Heart:
                AddHealth();
                break;

            case ItemType.Shield:
                ActivateShield();
                break;

            case ItemType.Energy:
                ActivateEnergy();
                break;

            case ItemType.Stress:
                ActivateStress();
                break;
        }
    }

    private void AddHealth()
    {
        currentHealth++;

        if (currentHealth > maxHealth)
        {
            currentHealth = maxHealth;
        }

        UpdateHeartUI();

        StartCoroutine(HealFlashCoroutine());

        Debug.Log("Health: " + currentHealth);
    }

    // =====================================================
    // COLLISION
    // =====================================================

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Obstacle")) return;

        HandleObstacleCollision(other.gameObject);
    }

    private void HandleObstacleCollision(GameObject obstacle)
    {
        if (!obstacle.activeSelf || GameManager.Instance.isGameOver) return;
        // Physics can deliver another trigger before the spawner clears its pools.
        if (ChangingArmor)
        {
            obstacle.SetActive(false);
            return;
        }
        // A real impact always gives feedback, even when no heart is lost.
        PlaySound(hitSound, hitVolume);

        if (CameraShake.Instance != null)
        {
            CameraShake.Instance.Shake(0.12f, 0.08f);
        }

        if (hasEnergy || hasShield)
        {
            obstacle.SetActive(false);
            // The plane takes priority. On foot, a single hit consumes the shield.
            if (!hasEnergy) BreakShield();
            return;
        }

        TakeDamage();

        if (currentHealth > 0)
        {
            obstacle.SetActive(false);

            StartCoroutine(HitFlashCoroutine());
        }
    }

    private void TakeDamage()
    {
        currentHealth--;

        UpdateHeartUI();

        Debug.Log("Current Health: " + currentHealth);

        if (currentHealth <= 0)
        {
            PlaySound(dieSound, dieVolume);

            GameManager.Instance.GameOver();
        }
    }

    // =====================================================
    // HIT FLASH
    // =====================================================

    private System.Collections.IEnumerator HitFlashCoroutine()
    {
        if (spriteRenderer == null) yield break;

        spriteRenderer.color = hitFlashColor;

        yield return new WaitForSeconds(hitFlashDuration);

        spriteRenderer.color = originalColor;
    }

    private System.Collections.IEnumerator HealFlashCoroutine()
    {
        if (spriteRenderer == null) yield break;

        spriteRenderer.color = healFlashColor;

        yield return new WaitForSeconds(healFlashDuration);

        spriteRenderer.color = originalColor;
    }

    // =====================================================
    // PLAYER BLINK
    // =====================================================

    private System.Collections.IEnumerator EnergyBlinkCoroutine()
    {
        while (hasEnergy && isEnergyEnding)
        {
            if (spriteRenderer != null)
            {
                spriteRenderer.color = Color.white;
            }

            yield return new WaitForSeconds(0.1f);

            if (spriteRenderer != null)
            {
                spriteRenderer.color = originalColor;
            }

            yield return new WaitForSeconds(0.1f);
        }

        if (spriteRenderer != null)
        {
            spriteRenderer.color = originalColor;
        }
    }

    // =====================================================
    // ICON BLINK
    // =====================================================

    private static void ShowIcon(GameObject icon)
    {
        if (icon.TryGetComponent(out CanvasGroup group)) group.alpha = 1f;
        icon.SetActive(true);
    }

    private System.Collections.IEnumerator BlinkIcon(
        GameObject icon,
        System.Func<bool> isActive
    )
    {
        if (icon == null)
        {
            yield break;
        }

        var group = icon.GetComponent<CanvasGroup>();
        if (!group) group = icon.AddComponent<CanvasGroup>();
        float phase = 0f;
        while (isActive())
        {
            phase += Time.deltaTime * (9f + Mathf.Min(phase * 0.3f, 10f));
            group.alpha = 0.68f + 0.32f * Mathf.Cos(phase);
            yield return null;
        }
        group.alpha = 1f;
    }

    // =====================================================
    // SHIELD
    // =====================================================

    private void ActivateShield()
    {
        if (shieldCoroutine != null)
        {
            StopCoroutine(shieldCoroutine);
        }

        shieldCoroutine = StartCoroutine(ShieldCoroutine());
    }

    private void BreakShield()
    {
        hasShield = false;

        if (shieldCoroutine != null)
        {
            StopCoroutine(shieldCoroutine);
            shieldCoroutine = null;
        }

        if (shieldIcon != null)
        {
            shieldIcon.SetActive(false);
        }

        Debug.Log("Shield Broken");
    }

    private System.Collections.IEnumerator ShieldCoroutine()
    {
        hasShield = true;

        if (shieldIcon != null)
        {
            ShowIcon(shieldIcon);
        }

        Debug.Log("Shield Activated");

        float timer = shieldDuration;

        bool warningStarted = false;

        while (timer > 0f && hasShield)
        {
            timer -= Time.deltaTime;

            if (timer <= warningTime && !warningStarted)
            {
                warningStarted = true;

                StartCoroutine(BlinkIcon(
                    shieldIcon,
                    () => hasShield
                ));
            }

            yield return null;
        }

        hasShield = false;

        if (shieldIcon != null)
        {
            shieldIcon.SetActive(false);
        }

        shieldCoroutine = null;

        Debug.Log("Shield Ended");
    }

    // =====================================================
    // ENERGY
    // =====================================================

    private void ActivateEnergy()
    {
        if (CameraShake.Instance != null)
        {
            CameraShake.Instance.Shake(0.2f, 0.04f);
        }

        if (energyCoroutine != null)
        {
            StopCoroutine(energyCoroutine);
        }

        energyCoroutine = StartCoroutine(EnergyCoroutine());
    }

    private System.Collections.IEnumerator EnergyCoroutine()
    {
        hasEnergy = true;
        GameManager.Instance.ClearLane(.8f);
        isEnergyEnding = false;

        if (energyIcon != null)
        {
            ShowIcon(energyIcon);
        }

        if (animator != null)
        {
            animator.SetBool("hasEnergy", true);
        }

        GameManager.Instance.SetEnergyMode(true);

        float timer = energyDuration;

        while (timer > 0f)
        {
            timer -= Time.deltaTime;

            if (timer <= warningTime && !isEnergyEnding)
            {
                isEnergyEnding = true;

                StartCoroutine(EnergyBlinkCoroutine());

                StartCoroutine(BlinkIcon(
                    energyIcon,
                    () => hasEnergy && isEnergyEnding
                ));

                GameManager.Instance.StartEnergyEnding();
            }

            yield return null;
        }

        hasEnergy = false;
        GameManager.Instance.ClearLane(.8f);
        isEnergyEnding = false;

        if (energyIcon != null)
        {
            energyIcon.SetActive(false);
        }

        if (animator != null)
        {
            animator.SetBool("hasEnergy", false);
        }

        GameManager.Instance.SetEnergyMode(false);

        energyCoroutine = null;
    }

    // =====================================================
    // STRESS
    // =====================================================

    private void ActivateStress()
    {
        if (stressCoroutine != null)
        {
            StopCoroutine(stressCoroutine);
        }

        stressCoroutine = StartCoroutine(StressCoroutine());
    }

    private System.Collections.IEnumerator StressCoroutine()
    {
        hasStress = true;
        GameManager.Instance.ClearLane(GameManager.Instance.stressRampSeconds);

        if (stressIcon != null)
        {
            ShowIcon(stressIcon);
        }

        float timer = stressDuration;

        bool warningStarted = false;

        while (timer > 0f)
        {
            timer -= Time.deltaTime;

            if (timer <= warningTime && !warningStarted)
            {
                warningStarted = true;

                StartCoroutine(BlinkIcon(
                    stressIcon,
                    () => hasStress
                ));
            }

            yield return null;
        }

        hasStress = false;
        GameManager.Instance.ClearLane(GameManager.Instance.stressRampSeconds);

        if (stressIcon != null)
        {
            stressIcon.SetActive(false);
        }

        stressCoroutine = null;
    }

    // =====================================================
    // UI
    // =====================================================

    private void UpdateHeartUI()
    {
        if (heartUI != null)
        {
            heartUI.UpdateHearts(currentHealth);
        }
    }

    // =====================================================
    // AUDIO
    // =====================================================

    private void PlaySound(AudioClip clip, float volume)
    {
        if (clip != null && audioSource != null)
        {
            audioSource.PlayOneShot(clip, volume);
        }
    }

    // =====================================================
    // QUIT
    // =====================================================

    private void QuitGame()
    {
#if UNITY_STANDALONE
        Application.Quit();
#endif

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}
