using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class PlayerController : MonoBehaviour
{
    [SerializeField] string playerName = "Alien";

    [Range(1, 10)]
    [SerializeField] float moveSpeed = 5.5f;
    public float jumpForce = 7.5f;

    [Header("Lives & Damage")]
    [SerializeField] int maxLives = 3;
    [SerializeField] float invulnerabilityDuration = 1f;
    [SerializeField] float blinkInterval = 0.1f;
    [SerializeField] float fallYThreshold = -6f;
    [SerializeField] AudioClip hurtClip;

    [Header("HUD & Game Over")]
    [SerializeField] Image[] heartImages;
    [SerializeField] Sprite fullHeartSprite;
    [SerializeField] Sprite emptyHeartSprite;
    [SerializeField] GameObject gameOverPanel;
    [SerializeField] Button retryButton;
    [SerializeField] GameObject levelCompletePanel;
    [SerializeField] Button restartButton;
    [SerializeField] TMP_Text[] keyCountTexts;

    int totalCoin = 9;
    int coin;
    int lives;
    readonly int[] keyCounts = new int[4];
    bool isGrounded = true;
    bool isInvulnerable;
    bool isGameOver;

    Rigidbody2D rb;
    SpriteRenderer sprites;
    Animator anim;
    AudioSource audioSource;
    Vector2 move;
    Vector3 respawnPosition;
    Coroutine blinkRoutine;
    string bar;

    static readonly int IsWalkingHash = Animator.StringToHash("isWalking");
    static readonly int IsGroundedHash = Animator.StringToHash("isGrounded");
    static readonly int HurtHash = Animator.StringToHash("Hurt");

    public TMP_Text coinText;
    public TMP_Text debugText;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        Time.timeScale = 1f;

        coinText.text = $"Coins: 0/{totalCoin}";

        rb = GetComponent<Rigidbody2D>();
        sprites = GetComponent<SpriteRenderer>();
        anim = GetComponent<Animator>();
        audioSource = GetComponent<AudioSource>();
        respawnPosition = transform.position;

        lives = maxLives;
        UpdateHearts();
        UpdateKeyHUD();

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(false);
        }

        if (levelCompletePanel != null)
        {
            levelCompletePanel.SetActive(false);
        }

        if (retryButton != null)
        {
            retryButton.onClick.AddListener(ReloadScene);
        }

        if (restartButton != null)
        {
            restartButton.onClick.AddListener(ReloadScene);
        }
    }

    // Update is called once per frame
    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
        {
            ReloadScene();
            return;
        }

        if (isGameOver) return;

        if (transform.position.y < fallYThreshold)
        {
            TakeDamage(respawnOnSurvive: true);
            return;
        }

        bar = "";
        for (int i = 0; i < totalCoin; i++)
        {
            if (i < coin)
            {
                bar += "#";
            }
            else
            {
                bar += "-";
            }
        }

        debugText.text = $"Position: {transform.position.x.ToString("F2")}, {transform.position.y.ToString("F2")}" +
            $"\nCoins: {bar}";

        move = InputSystem.actions.FindAction("Move").ReadValue<Vector2>();

        if (InputSystem.actions.FindAction("Jump").WasPressedThisFrame() && isGrounded)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
        }

        if (move.x > 0.1f)
        {
            sprites.flipX = false;
        }
        else if (move.x < -0.1f)
        {
            sprites.flipX = true;
        }

        if (anim != null)
        {
            anim.SetBool(IsWalkingHash, Mathf.Abs(move.x) > 0.1f);
            anim.SetBool(IsGroundedHash, isGrounded);
        }
    }

    // 50Hz Move +1 หรือ -1 //400fps
    void FixedUpdate()
    {
        if (isGameOver) return;
        rb.linearVelocity = new Vector2(move.x * moveSpeed, rb.linearVelocity.y); // Vector x, y
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.gameObject.CompareTag("Coin"))
        {
            coin++;
            Debug.LogWarning($"Coin collected! Total: {coin}"); //Console

            coinText.text = $"Coins: {coin}/{totalCoin}"; // UI
            if (coin == totalCoin)
            {
                coinText.text = "ALL COINS COLLECTED!!";
            }

            Destroy(other.gameObject);
        }
    }

    public void TakeDamage(bool respawnOnSurvive = false)
    {
        if (isGameOver || (!respawnOnSurvive && isInvulnerable)) return;

        lives = Mathf.Max(0, lives - 1);
        UpdateHearts();

        if (audioSource != null && hurtClip != null)
        {
            audioSource.PlayOneShot(hurtClip);
        }

        if (anim != null)
        {
            anim.SetTrigger(HurtHash);
        }

        if (lives <= 0)
        {
            TriggerGameOver();
            return;
        }

        if (respawnOnSurvive)
        {
            Respawn();
        }

        if (blinkRoutine != null)
        {
            StopCoroutine(blinkRoutine);
        }
        blinkRoutine = StartCoroutine(InvulnerabilityBlink());
    }

    IEnumerator InvulnerabilityBlink()
    {
        isInvulnerable = true;
        float elapsed = 0f;

        while (elapsed < invulnerabilityDuration)
        {
            if (sprites != null)
            {
                sprites.enabled = !sprites.enabled;
            }
            yield return new WaitForSeconds(blinkInterval);
            elapsed += blinkInterval;
        }

        if (sprites != null)
        {
            sprites.enabled = true;
        }
        isInvulnerable = false;
        blinkRoutine = null;
    }

    public void CompleteLevel()
    {
        if (isGameOver) return;
        ShowEndScreen(levelCompletePanel, restartButton);
    }

    void TriggerGameOver()
    {
        ShowEndScreen(gameOverPanel, retryButton);
    }

    void ShowEndScreen(GameObject panel, Button focusButton)
    {
        isGameOver = true;
        isInvulnerable = false;

        if (blinkRoutine != null)
        {
            StopCoroutine(blinkRoutine);
            blinkRoutine = null;
        }

        if (sprites != null)
        {
            sprites.enabled = true;
        }

        move = Vector2.zero;
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
        }

        if (panel != null)
        {
            panel.SetActive(true);
        }

        Time.timeScale = 0f;

        if (EventSystem.current != null && focusButton != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(focusButton.gameObject);
        }
    }

    public void ReloadScene()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void AddKey(KeyColour colour)
    {
        keyCounts[(int)colour]++;
        UpdateKeyHUD();
    }

    public int GetKeyCount(KeyColour colour) => keyCounts[(int)colour];

    public bool UseKeys(KeyColour colour, int amount)
    {
        int index = (int)colour;
        if (keyCounts[index] < amount) return false;

        keyCounts[index] -= amount;
        UpdateKeyHUD();
        return true;
    }

    void UpdateKeyHUD()
    {
        if (keyCountTexts == null) return;

        for (int i = 0; i < keyCountTexts.Length && i < keyCounts.Length; i++)
        {
            if (keyCountTexts[i] != null)
            {
                keyCountTexts[i].text = keyCounts[i].ToString();
            }
        }
    }

    void UpdateHearts()
    {
        if (heartImages == null) return;

        for (int i = 0; i < heartImages.Length; i++)
        {
            if (heartImages[i] != null)
            {
                heartImages[i].sprite = i < lives ? fullHeartSprite : emptyHeartSprite;
            }
        }
    }

    public void Respawn()
    {
        transform.position = respawnPosition;
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
        }
    }

    void OnCollisionStay2D(Collision2D collision)
    {
        if (collision.GetContact(0).normal.y > 0.1f)
        {
            isGrounded = true;
        }
    }

    void OnCollisionExit2D(Collision2D collision)
    {
        isGrounded = false;
    }
}
