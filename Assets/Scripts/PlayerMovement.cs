using UnityEngine;
using UnityEngine.UI;

public class PlayerMovement : MonoBehaviour
{
    [Header("Movement / Block")]
    [SerializeField] private float Speed = 5f;
    [SerializeField] private float JumpHeight = 10f;
    [SerializeField] private float BlockCooldown = 0.5f;
    [SerializeField] private float BlockDuration = 0.35f;

    [Header("Health / UI")]
    [SerializeField] private int maxHearts = 5;          // how many hearts to show
    [SerializeField] private HeartsUI heartsUI;          // assign your HeartsUI in Inspector
    [SerializeField] private float invulnerabilityTime = 1f;
    [SerializeField] private GameObject gameOverPanel; // assign in Inspector


    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip playerHitSound;

    public bool IsBlocking => isBlocking;

    Rigidbody2D rb;
    SpriteRenderer spriteRenderer;
    Animator animator;
    Camera mainCamera;

    bool grounded;
    bool isBlocking;

    float lastBlockTime;
    float playerHalfWidth;
    float invulnUntil;

    int currentHearts;

    public Image shieldCooldown;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        animator = GetComponent<Animator>();
        mainCamera = Camera.main;

        playerHalfWidth = spriteRenderer.bounds.size.x * 0.5f;

        // init hearts
        currentHearts = Mathf.Max(1, maxHearts);
        if (heartsUI) heartsUI.SetHearts(currentHearts, maxHearts);

        if (!audioSource) audioSource = GetComponent<AudioSource>();
        if (audioSource) audioSource.spatialBlend = 0f; // 2D so it’s always audible
    }

    void Update()
    {
        float x = Input.GetAxis("Horizontal");

        if (isBlocking && grounded) rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        else rb.linearVelocity = new Vector2(x * Speed, rb.linearVelocity.y);

        if (x > 0f) spriteRenderer.flipX = false;
        else if (x < 0f) spriteRenderer.flipX = true;

        if (Input.GetButtonDown("Jump") && grounded) Jump();

        if ((Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.RightShift))
            && !isBlocking && Time.time >= lastBlockTime + BlockCooldown)
        {
            ShieldBlock();
        }

        ConstrainToCameraBounds();
        UpdateJumpAnimation();
        UpdateShieldCooldownUI();

        animator.SetBool("Run", x != 0f && !isBlocking);
        animator.SetBool("Grounded", grounded);
        animator.SetBool("IsBlocking", isBlocking);
    }

    void Jump()
    {
        rb.AddForce(new Vector2(0f, JumpHeight), ForceMode2D.Impulse);
        animator.SetTrigger("Jump");
        grounded = false;
    }

    public void ShieldBlock()
    {
        isBlocking = true;
        animator.SetTrigger("Block");

        if (shieldCooldown) shieldCooldown.fillAmount = 0f;

        CancelInvoke(nameof(StopBlocking));
        Invoke(nameof(StopBlocking), BlockDuration);
    }

    public void StopBlocking()
    {
        if (!isBlocking) return;
        isBlocking = false;
        lastBlockTime = Time.time;
    }

    void UpdateJumpAnimation()
    {
        if (!grounded)
        {
            float vy = rb.linearVelocity.y; // fixed
            if (vy > 1f) animator.SetInteger("JumpFrame", 1);
            else if (vy >= -1f && vy <= 1f) animator.SetInteger("JumpFrame", 2);
            else animator.SetInteger("JumpFrame", 3);
        }
        else animator.SetInteger("JumpFrame", 0);
    }

    void ConstrainToCameraBounds()
    {
        if (!mainCamera) return;
        float h = mainCamera.orthographicSize * 2f;
        float w = h * mainCamera.aspect;
        Vector3 c = mainCamera.transform.position;
        float left = c.x - w * 0.5f + playerHalfWidth;
        float right = c.x + w * 0.5f - playerHalfWidth;
        float bottom = c.y - h * 0.5f;
        float top = c.y + h * 0.5f;
        Vector3 p = transform.position;
        p.x = Mathf.Clamp(p.x, left, right);
        p.y = Mathf.Clamp(p.y, bottom, top);
        transform.position = p;
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Ground")) grounded = true;
    }

    // Keep ignoring enemy weapon triggers. Damage is applied by Enemy during its attack window.
    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("EnemyWeapon")) return;
        if (other.CompareTag("Ground") || other.CompareTag("PlayerHitbox")) return;

        // If something else with EnemyKnight collides (failsafe)
        var enemy = other.GetComponent<EnemyKnight>() ?? other.GetComponentInParent<EnemyKnight>();
        if (!enemy) return;

        if (isBlocking) enemy.TakeDamage();
        else TakeDamage();
    }

    public void TakeDamage(int amount = 1)
    {
        if (Time.time < invulnUntil) return;

        // SFX
        if (playerHitSound && audioSource) audioSource.PlayOneShot(playerHitSound);

        // Hearts
        currentHearts = Mathf.Max(0, currentHearts - amount);
        if (heartsUI) heartsUI.SetHearts(currentHearts, maxHearts);

        // Anim + i-frames
        animator.SetTrigger("Hurt");
        invulnUntil = Time.time + invulnerabilityTime;

        if (currentHearts <= 0) Die();
    }

   void Die()
{
    rb.linearVelocity = Vector2.zero;
    enabled = false;  // stop input + movement
    animator.SetTrigger("Hurt");

    // Show Game Over panel
    if (gameOverPanel)
        gameOverPanel.SetActive(true);

    // optional: pause the game
    Time.timeScale = 0f;
}


    void UpdateShieldCooldownUI()
    {
        if (!shieldCooldown) return;
        float timeSinceLastBlock = Time.time - lastBlockTime;
        float cooldownProgress = Mathf.Clamp01(timeSinceLastBlock / BlockCooldown);
        shieldCooldown.fillAmount = cooldownProgress;
    }
}
