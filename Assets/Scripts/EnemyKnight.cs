using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class EnemyKnight : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] Collider2D weaponHitbox;
    [SerializeField] PlayerMovement player;
    [SerializeField] SpriteRenderer sr;

    [Header("Attack Timing")]
    [SerializeField] float hitStartDelay = 0.27f;
    [SerializeField] float hitActiveDuration = 0.05f;

    [Header("Stats")]
    [SerializeField] float speed = 3f;
    [SerializeField] float stopDistance = 1f;
    [SerializeField] int maxHealth = 10;
    [SerializeField] float stopTime = 0.5f;
    [SerializeField] float knockbackForce = 8f;

    [Header("Audio")]
    [SerializeField] AudioSource audioSource;

    [SerializeField] AudioClip blockSound;      // block parry sound
    [SerializeField] AudioClip deathSound;      // enemy death


    Rigidbody2D rb;
    Animator anim;
    int health;
    float nextAttackTime;
    float moveSpeed;
    bool isKnocked;
    bool attackWindowRunning;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        if (!audioSource) audioSource = GetComponent<AudioSource>();

        rb.gravityScale = 4f;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;

        if (weaponHitbox) weaponHitbox.enabled = false;
        if (!player) player = FindObjectOfType<PlayerMovement>();
        if (!sr) sr = GetComponentInChildren<SpriteRenderer>();

        moveSpeed = speed;
        health = maxHealth;
        ScheduleNextAttack();
    }

    void FixedUpdate()
    {
        if (!player || isKnocked) return;

        Vector2 toPlayer = (player.transform.position - transform.position);
        float dist = toPlayer.magnitude;
        Vector2 dir = toPlayer.normalized;

        // movement + animation  (fixed: velocity not linearVelocity)
        if (dist > stopDistance)
        {
            rb.linearVelocity = new Vector2(dir.x * moveSpeed, rb.linearVelocity.y);
            anim?.SetBool("Walk", true);
        }
        else
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            anim?.SetBool("Walk", false);
        }

        // face player
        if (sr)
        {
            if (dir.x > 0.05f) sr.flipX = false;
            else if (dir.x < -0.05f) sr.flipX = true;
        }

        if (Time.time >= nextAttackTime && dist <= stopDistance + 0.25f)
        {
            anim?.SetTrigger("Attack");
            ScheduleNextAttack();
            if (!attackWindowRunning) StartCoroutine(AttackWindow());
        }
    }

    System.Collections.IEnumerator AttackWindow()
    {
        attackWindowRunning = true;
        yield return new WaitForSeconds(hitStartDelay);

        if (weaponHitbox) weaponHitbox.enabled = true;

        float t = 0f;
        bool didHit = false;
        var playerCol = player ? player.GetComponent<Collider2D>() : null;

        while (t < hitActiveDuration)
        {
            if (!didHit && weaponHitbox && player && playerCol && weaponHitbox.IsTouching(playerCol))
            {
                if (player.IsBlocking)
                {
                    if (blockSound) 
                    TakeDamage(); // enemy takes damage/knockback
                }
                
                didHit = true; // only once per swing
            }

            t += Time.fixedDeltaTime;
            yield return new WaitForFixedUpdate();
        }

        if (weaponHitbox) weaponHitbox.enabled = false;
        attackWindowRunning = false;
    }

    void ScheduleNextAttack()
    {
        nextAttackTime = Time.time + Random.Range(1.2f, 4.2f);
    }

    public void TakeDamage()
    {
        if (blockSound) audioSource.PlayOneShot(blockSound);


       

        health--;
        Time.timeScale = 0.2f;
        Time.fixedDeltaTime = 0.02f * Time.timeScale;
        moveSpeed = 0f;
        anim?.SetTrigger("Hurt");

        if (player)
        {
            Vector2 dir = ((Vector2)transform.position - (Vector2)player.transform.position).normalized;
            rb.AddForce(dir * knockbackForce, ForceMode2D.Impulse);
        }

        isKnocked = true;
        CancelInvoke(nameof(ResumeMove));
        Invoke(nameof(ResumeMove), stopTime);
    }

    void ResumeMove()
    {
        Time.timeScale = 1f;
        Time.fixedDeltaTime = 0.02f;
        moveSpeed = speed;
        isKnocked = false;

        if (health <= 0)
        {
            StartCoroutine(DieRoutine()); // let death sound play fully
        }
    }

    System.Collections.IEnumerator DieRoutine()
    {
        float delay = 0f;
        if (deathSound)
        {
            audioSource.PlayOneShot(deathSound);
            delay = deathSound.length;
        }

        // disable combat while dying
        if (weaponHitbox) weaponHitbox.enabled = false;
        enabled = false; // stop Update/FixedUpdate driving logic

        if (delay > 0f) yield return new WaitForSeconds(delay);
        Destroy(gameObject);
    }

    void OnDrawGizmos()
    {
        if (!weaponHitbox) return;
        Gizmos.color = attackWindowRunning ? Color.red : Color.green;
        var b = weaponHitbox.bounds;
        Gizmos.DrawWireCube(b.center, b.size);
    }
}
