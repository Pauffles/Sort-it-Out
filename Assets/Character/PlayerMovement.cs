using SortItOut.Interaction;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Animator))]
public class PlayerMovement : MonoBehaviour
{
    public float moveSpeed = 5f;
    private Rigidbody2D rb;
    private Animator animator;
    private Vector2 movement;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
    }

    void Update()
    {
        if (PauseMenuController.IsPaused || Time.timeScale <= 0f)
        {
            movement = Vector2.zero;
            if (animator != null) animator.SetFloat("Speed", 0f);
            return;
        }

        movement = Vector2.zero;

        // Movement keys default to W/A/S/D and respect custom keybinds saved in GameSettingsManager
        if (Input.GetKey(GameSettingsManager.MoveUpKey)) movement.y = 1f;
        if (Input.GetKey(GameSettingsManager.MoveLeftKey)) movement.x = -1f;
        if (Input.GetKey(GameSettingsManager.MoveDownKey)) movement.y = -1f;
        if (Input.GetKey(GameSettingsManager.MoveRightKey)) movement.x = 1f;

        // Normalise prevents the character from moving faster diagonally
        movement.Normalize();

        // Update Animator parameters
        if (movement != Vector2.zero)
        {
            animator.SetFloat("MoveX", movement.x);
            animator.SetFloat("MoveY", movement.y);
            animator.SetFloat("Speed", 1f);
        }
        else
        {
            animator.SetFloat("Speed", 0f);
        }
    }

    void FixedUpdate()
    {
        // Execute physical movement (applies permanent Movement Speed upgrade multiplier from Shop)
        float effectiveSpeed = moveSpeed * ShopUpgradesManager.MovementSpeedMultiplier;
        rb.MovePosition(rb.position + movement * effectiveSpeed * Time.fixedDeltaTime);
    }
}