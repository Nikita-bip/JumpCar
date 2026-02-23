using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class RestartButton : MonoBehaviour
{
    [SerializeField] private Image fadeImage;
    [SerializeField] private float fadeDuration = 0.6f;

    public void Restart()
    {
        StartCoroutine(RestartCo());
    }

    private IEnumerator RestartCo()
    {
        if (fadeImage)
        {
            Color c = fadeImage.color;
            float startA = c.a;

            float t = 0f;
            while (t < fadeDuration)
            {
                t += Time.deltaTime;
                float a = Mathf.Lerp(startA, 1f, Mathf.Clamp01(t / fadeDuration));
                fadeImage.color = new Color(c.r, c.g, c.b, a);
                yield return null;
            }

            fadeImage.color = new Color(c.r, c.g, c.b, 1f);
        }

        var scene = SceneManager.GetActiveScene();
        SceneManager.LoadScene(scene.buildIndex);
    }
}