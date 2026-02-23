using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class PlayerLoseOnEnemy : MonoBehaviour
{
    [Header("Fade")]
    [SerializeField] private Image fadeImage;
    [SerializeField] private float fadeDuration = 2f;

    [Header("Disable on lose")]
    [Tooltip("Если задан — будет отключён при проигрыше (например JumpCarController)")]
    [SerializeField] private MonoBehaviour controllerToDisable;

    private bool lost;
    private Rigidbody2D rb;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();

        if (!controllerToDisable)
            controllerToDisable = GetComponent<JumpCarController>();

        if (fadeImage)
        {
            var c = fadeImage.color;
            c.a = 0f;
            fadeImage.color = c;
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (lost) return;

        if (collision.gameObject.layer == LayerMask.NameToLayer("Enemy"))
            Lose();
    }

    private void Lose()
    {
        lost = true;

        if (controllerToDisable) controllerToDisable.enabled = false;
        if (rb) rb.linearVelocity = Vector2.zero;

        StartCoroutine(FadeAndReloadCo());
    }

    private IEnumerator FadeAndReloadCo()
    {
        if (!fadeImage)
        {
            yield return new WaitForSeconds(fadeDuration);
        }
        else
        {
            float t = 0f;
            Color c = fadeImage.color;

            while (t < fadeDuration)
            {
                t += Time.deltaTime;
                float a = Mathf.Clamp01(t / fadeDuration);
                fadeImage.color = new Color(c.r, c.g, c.b, a);
                yield return null;
            }

            fadeImage.color = new Color(c.r, c.g, c.b, 1f);
        }

        var scene = SceneManager.GetActiveScene();
        SceneManager.LoadScene(scene.buildIndex);
    }
}