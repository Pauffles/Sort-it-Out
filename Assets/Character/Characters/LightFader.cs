using UnityEngine;

public class LightFader : MonoBehaviour
{
    public float fadeDuration = 10f;
    private SpriteRenderer spriteRenderer;
    private float timeRemaining;

    void Start()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        timeRemaining = fadeDuration;
    }

    void Update()
    {
        if (timeRemaining > 0)
        {
            timeRemaining -= Time.deltaTime;

            // Calculate light remaining as a value between 0.0 and 1.0
            float lightPercentage = timeRemaining / fadeDuration;

            // Darken the sprite by multiplying its RGB values
            spriteRenderer.color = new Color(lightPercentage, lightPercentage, lightPercentage, 1f);
        }
    }

    // Detect collision with the light orb
    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.gameObject.CompareTag("Orb"))
        {
            // Reset the timer and restore full brightness
            timeRemaining = fadeDuration;
            spriteRenderer.color = Color.white;

            // Destroy the orb so it cannot be collected twice
            Destroy(collision.gameObject);
        }
    }
}
