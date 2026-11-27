using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class BallController : MonoBehaviour
{
    public float moveSpeed = 5f;
    public float rollSpeed = 300f;
    public float jumpForce = 7f;

    private Rigidbody2D rb;
    private float moveDirection;
    private bool isGrounded;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    void Update()
    {
        // Detect horizontal input
        moveDirection = 0f;
        if (Input.GetKey(KeyCode.A)) moveDirection = -1f;
        if (Input.GetKey(KeyCode.D)) moveDirection = 1f;

        // Detect jump input
        if (Input.GetKeyDown(KeyCode.Space) && isGrounded)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
            isGrounded = false;
        }
    }

    void FixedUpdate()
    {
        // Move horizontally while keeping the current vertical speed (falling/jumping)
        rb.linearVelocity = new Vector2(moveDirection * moveSpeed, rb.linearVelocity.y);

        // Apply spin
        rb.angularVelocity = -moveDirection * rollSpeed;
    }

    // Reset jump when hitting a solid collider
    private void OnCollisionEnter2D(Collision2D collision)
    {
        isGrounded = true;
    }
}