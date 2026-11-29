
using UnityEngine;

public class PlayerControl : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float dashSpeed = 12f;
    [SerializeField] private float dashDuration = 0.2f;
    [SerializeField] private float dashCooldown = 0.5f;

    [SerializeField] private Animator animator;
    [SerializeField] private SpriteRenderer spriteRenderer;

    private Rigidbody2D rb;

    private Vector2 movement;
    private Vector2 lastDirection = Vector2.down;
    private Vector2 dashDirection;

    private bool isDashing;
    private float dashTime;
    private float cooldownTime;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    private void Update()
    {
        movement.x = Input.GetAxisRaw("Horizontal");
        movement.y = Input.GetAxisRaw("Vertical");
        movement = movement.normalized;

        if (!isDashing && movement != Vector2.zero)
        {
            lastDirection = movement;

            if (movement.x != 0)
                spriteRenderer.flipX = movement.x < 0;
        }

        if (cooldownTime > 0)
            cooldownTime -= Time.deltaTime;

        if (isDashing)
        {
            dashTime -= Time.deltaTime;

            if (dashTime <= 0)
                isDashing = false;
        }
        else if (Input.GetKeyDown(KeyCode.Space) && cooldownTime <= 0)
        {
            dashDirection = movement != Vector2.zero
                ? movement
                : lastDirection;

            lastDirection = dashDirection;

            if (dashDirection.x != 0)
                spriteRenderer.flipX = dashDirection.x < 0;

            isDashing = true;
            dashTime = dashDuration;
            cooldownTime = dashCooldown;

            animator.SetTrigger("Dash");
        }

        animator.SetFloat("Speed", movement.magnitude);
    }

    private void FixedUpdate()
    {
        if (isDashing)
            rb.linearVelocity = dashDirection * dashSpeed;
        else
            rb.linearVelocity = movement * moveSpeed;
    }
}
