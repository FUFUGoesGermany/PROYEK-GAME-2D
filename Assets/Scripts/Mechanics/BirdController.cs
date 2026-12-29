using System.Collections;
using UnityEngine;
using TMPro;
using UnityEngine.Rendering;

public class BirdController : MonoBehaviour
{
    [Header("Flight Model v0.6")]
    [SerializeField] private float flapImpulse = 4f;
    [SerializeField] private float maxRiseSpeed = 6f;
    [SerializeField] private float diveSpeed = 7f;
    [SerializeField] private float diveAccel = 30f;
    [SerializeField] private float hoverDamp = 10f;
    private bool flapQueued;
    
    [Header("Health")]
    [SerializeField] private int maxHealth = 3;
    [SerializeField] private WorldScroller worldScroller;
    public int currentHealth;

    [Header("Boundaries")]
    [Tooltip("Batas atas layar (mentok, tidak mati)")]
    [SerializeField] private float topBoundary = 4.5f;

    [Tooltip("Batas bawah layar (mati)")]
    [SerializeField] private float bottomBoundary = -4.5f;

    [Header("Invincibility")]
    [Tooltip("Durasi kebal setelah spawn (detik)")]
    [SerializeField] private float invincibilityDuration = 1.5f;

    [Header("Skill: Shield & Boost Visual")]
    [SerializeField] private Color shieldColor = new Color(0.4f, 0.8f, 1f, 1f);
    [SerializeField] private float shieldBlinkFreq = 6f;
    private bool isShielded;
    private SpriteRenderer _sr;
    private Coroutine _shieldRoutine;
    private Coroutine _boostVisualRoutine;

    public bool IsShielded => isShielded;

    [Header("Debug")]
    [Tooltip("Aktifkan restart dengan tombol Space (untuk testing)")]
    [SerializeField] private bool enableDebugRestart = true;

    [Header("UI References")]
    [SerializeField] private TextMeshProUGUI healthText;
    [SerializeField] private GameObject[] heartIcons;

    public event System.Action OnFlap;
    public event System.Action OnDamaged;
    public event System.Action OnDied;
    public event System.Action OnShieldEnded;          
    public bool IsDiving { get; private set; } 
    public event System.Action OnDiveStart;
    public event System.Action OnHeadBump;
    private bool _wasDiving;

    // Simpan posisi spawn awal
    private Vector2 initialSpawnPosition;

    // Private 
    private Rigidbody2D rb;
    private float invincibilityTimer;
    private bool isInvincible;
    private bool isDead;
    public int CurrentHearts => currentHealth;
    private Collider2D birdCollider;

    // Tambahan untuk MediaPipe
    private bool isPoseDiving;
    
    public void Flap() => flapQueued = true; 
    public void SetPoseDive(bool on) => isPoseDiving = on;
    public void TriggerFlapVisual() => OnFlap?.Invoke();

    // Properties untuk diakses sistem lain 
    public bool IsDead => isDead;
    public bool IsInvincible => isInvincible;
    public float CurrentVelocityY => rb != null ? rb.linearVelocity.y : 0f;

    void Awake()
    {
        birdCollider = GetComponent<Collider2D>();
        rb = GetComponent<Rigidbody2D>();
            if (worldScroller == null) worldScroller = FindFirstObjectByType<WorldScroller>();  

        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        
        rb.bodyType = RigidbodyType2D.Kinematic; // Mulai kinematic, nanti diubah saat game start
        _sr = GetComponent<SpriteRenderer>();
    }

    void Start()
    {
        initialSpawnPosition = transform.position;
        currentHealth = maxHealth;
        isDead = false;

        UpdateHealthUI();
        StartInvincibility();
    }

    void FixedUpdate()
    {
        if (isDead) return;
        if (rb.bodyType == RigidbodyType2D.Kinematic)
        {   
            flapQueued = false; 
            rb.linearVelocity = Vector2.zero;
            return;
        } 

        Vector2 vel = rb.linearVelocity;

        if (flapQueued)
        { 
            vel.y += flapImpulse;
            flapQueued = false;
            OnFlap?.Invoke();  
        }
        
        IsDiving = Input.GetKey(KeyCode.S) || isPoseDiving;
        if (IsDiving)
        {
            vel.y = Mathf.MoveTowards(vel.y, -diveSpeed, diveAccel * Time.fixedDeltaTime);
        }
        else
        {
            vel.y = Mathf.MoveTowards(vel.y, 0f, hoverDamp * Time.fixedDeltaTime);
        }

        if (IsDiving && !_wasDiving) OnDiveStart?.Invoke();
        _wasDiving = IsDiving;

        rb.linearVelocity = vel;
        ClampVelocity();
        HandleBoundaries();
    }

    void Update()
    {
        UpdateInvincibility();
        HandleDebugRestart();

        if (Input.GetKeyDown(KeyCode.W))
        {
            flapQueued = true;
        }
    }
   
    // Debug Restart
    private void HandleDebugRestart()
    {
        if (!enableDebugRestart) return;

        if (Input.GetKeyDown(KeyCode.Space))
        {
            ResetBird(initialSpawnPosition);
            Debug.Log("[BirdController] Restarting bird...");
        }
    }
    
    private void ClampVelocity()
    {
        Vector2 vel = rb.linearVelocity;
        vel.y = Mathf.Clamp(vel.y, -diveSpeed, maxRiseSpeed);
        rb.linearVelocity = vel;
    }

    // BOUNDARIES
    private void HandleBoundaries()
    {
        Vector2 pos = transform.position;

        if (pos.y > topBoundary)
        {
            pos.y = topBoundary;
            transform.position = pos;

            if (rb.linearVelocity.y > 0)
            {   
                OnHeadBump?.Invoke();
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, 0f);
            }
        }

        if (pos.y < bottomBoundary)
        {
            Die();
        }
    }

    // === HIT RESPONSE: teleport bird ke posisi tengah aman setelah kena damage ===
    private void RepositionAfterHit()
    {
        transform.position = initialSpawnPosition;   // pulang ke tengah layar
        if (rb != null) rb.linearVelocity = Vector2.zero;
    }
    // INVINCIBILITY
    public void StartInvincibility()
    {
        isInvincible = true;
        invincibilityTimer = invincibilityDuration;
            if (birdCollider != null) birdCollider.isTrigger = true;   // mode nembus: tidak ada dorongan fisika
    }

        public void ActivateShield(float duration)
    {
        if (_shieldRoutine != null) StopCoroutine(_shieldRoutine);
        _shieldRoutine = StartCoroutine(ShieldRoutine(duration));
    }

    private IEnumerator ShieldRoutine(float duration)
    {
        isShielded = true;
        if (birdCollider != null) birdCollider.isTrigger = true;   // ghost: menembus obstacle

        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            if (_sr != null)
            {
                float wave = (Mathf.Sin(Time.time * shieldBlinkFreq * Mathf.PI * 2f) + 1f) * 0.5f;
                _sr.color = Color.Lerp(Color.white, shieldColor, wave * 0.7f);
            }
            yield return null;
        }

        isShielded = false;
        OnShieldEnded?.Invoke();
        if (_sr != null) _sr.color = Color.white;
        if (birdCollider != null && !isInvincible) birdCollider.isTrigger = false;
        _shieldRoutine = null;
    }

    public void ActivateBoostVisual(float duration)
    {
        if (_boostVisualRoutine != null) StopCoroutine(_boostVisualRoutine);
        _boostVisualRoutine = StartCoroutine(BoostVisualRoutine(duration));
    }

    private IEnumerator BoostVisualRoutine(float duration)
    {
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            if (_sr != null && !isShielded)
            {
                // blink gradasi: alpha berkedip cepat = rasa "dash"
                float wave = (Mathf.Sin(t * 18f) + 1f) * 0.5f;
                _sr.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.45f, 1f, wave));
            }
            yield return null;
        }
        if (_sr != null && !isShielded) _sr.color = Color.white;
        _boostVisualRoutine = null;
    }

    private void UpdateInvincibility()
    {
        if (!isInvincible) return;

        invincibilityTimer -= Time.deltaTime;

        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            sr.enabled = Mathf.PingPong(Time.unscaledTime * 8f, 1f) > 0.3f;
        }

        if (invincibilityTimer <= 0f)
        {
            isInvincible = false;
            if (sr != null) sr.enabled = true;
                if (birdCollider != null && !isShielded) birdCollider.isTrigger = false;
        }
    }

    // DEATH dan COLLISION
    public void Die()
    {
        if (isDead) return;

        isDead = true;
        flapQueued = false;
        OnDied?.Invoke();

        rb.linearVelocity = Vector2.zero;
        rb.bodyType = RigidbodyType2D.Kinematic;

        Debug.Log("[BirdController] Bird died!");
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (isDead || isInvincible) return;

        string tag = collision.gameObject.tag;

        Debug.Log($"[Bird] Ditabrak oleh: {collision.gameObject.name} (tag: {tag})");
        if (tag == "Obstacle" || tag == "Enemy")
        {
            TakeDamage();
        }   
    }

    public void TakeDamage()
    {   
        if (isShielded) return;   // perisai aktif: damage diabaikan
        if (isInvincible || isDead) return;

        
        currentHealth--;
        OnDamaged?.Invoke();
        RepositionAfterHit();
            if (worldScroller != null) worldScroller.TriggerHitSlowMo();
        UpdateHealthUI();
        
        Debug.Log($"[BirdController] Si Fufu kena damage: {currentHealth}/{maxHealth}");

        if (currentHealth <= 0)
        {
            Die();
        }
        else
        {
            StartInvincibility();
        }
    }

    public void SetBirdKinematic(bool isKinematic)
    {
        rb.bodyType = isKinematic ? RigidbodyType2D.Kinematic : RigidbodyType2D.Dynamic;
    }

    public void SetGhostForOutro(bool ghost)
    {
        if (birdCollider != null) birdCollider.isTrigger = ghost;
    }

    public void ResetBird(Vector2 spawnPosition)
    {
        currentHealth = maxHealth;
        isDead = false;
        isInvincible = false;
        flapQueued = false;
        isPoseDiving = false;
        isShielded = false;
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.linearVelocity = Vector2.zero;
        transform.position = spawnPosition;
        SetBirdKinematic(false);

        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr != null) sr.enabled = true;
        if (birdCollider != null) birdCollider.isTrigger = false;
        if (_sr != null) _sr.color = Color.white;
    
        UpdateHealthUI();
        StartInvincibility();
    }

    // --- TAMBAHAN BARU: UPDATE UI HATI ---
    private void UpdateHealthUI()
    {
        if (healthText != null)
        {
            healthText.text = $"Hp: {currentHealth}";
        }
        
        if (heartIcons != null && heartIcons.Length > 0)
        {
            for (int i = 0; i < heartIcons.Length; i++)
            {
                if (heartIcons[i] != null)
                {
                    // Aktifkan ikon hati jika indexnya lebih kecil dari jumlah nyawa saat ini
                    heartIcons[i].SetActive(i < currentHealth);
                }
            }
        }
    }
}