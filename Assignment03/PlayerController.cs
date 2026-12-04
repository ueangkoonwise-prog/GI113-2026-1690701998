using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

public class PlayerController : MonoBehaviour
{
    [SerializeField] string playerName = "Alien";

    [Range(1, 10)]
    [SerializeField] float moveSpeed = 5.5f;
    public float jumpForce = 7.5f;

    int totalCoin = 9;
    int coin;
    bool isGrounded = true;
    MovingPlatform currentPlatform;

    Rigidbody2D rb;
    SpriteRenderer sprites;
    Vector2 move;
    string bar;

    public TMP_Text coinText;
    public TMP_Text debugText;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        coinText.text = $"Coins: 0/{totalCoin}";

        rb = GetComponent<Rigidbody2D>();
        sprites = GetComponent<SpriteRenderer>();

    }

    // Update is called once per frame
    void Update()
    {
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

        if (PauseMenu.IsPaused)
        {
            move = Vector2.zero;
            return;
        }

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
    }

    // 50Hz Move +1 หรือ -1 //400fps
    void FixedUpdate()
    {
        Vector2 platformVelocity = currentPlatform != null ? currentPlatform.CurrentVelocity : Vector2.zero;
        rb.linearVelocity = new Vector2(move.x * moveSpeed + platformVelocity.x, rb.linearVelocity.y); // Vector x, y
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

    void OnCollisionStay2D(Collision2D collision)
    {
        if (collision.GetContact(0).normal.y > 0.1f)
        {
            isGrounded = true;
            currentPlatform = collision.collider.TryGetComponent<MovingPlatform>(out var platform)
                ? platform
                : null;
        }
    }

    void OnCollisionExit2D(Collision2D collision)
    {
        isGrounded = false;
        if (collision.collider.TryGetComponent<MovingPlatform>(out var platform) && platform == currentPlatform)
        {
            currentPlatform = null;
        }
    }

}
