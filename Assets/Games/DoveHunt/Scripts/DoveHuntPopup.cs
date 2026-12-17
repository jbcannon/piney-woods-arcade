using UnityEngine;
using TMPro;

// A floating "+500 DOUBLE!" style label: drifts up, then fades and removes itself.
// Made at runtime by DoveHuntScoreManager; nothing to set up in the scene.
public class DoveHuntPopup : MonoBehaviour
{
    public float life = 1.2f;       // seconds on screen
    public float rise = 90f;        // how far it drifts up (canvas units)

    private TextMeshProUGUI text;
    private RectTransform rt;
    private Vector2 start;
    private float age;

    private void Awake()
    {
        text = GetComponent<TextMeshProUGUI>();
        rt = GetComponent<RectTransform>();
    }

    public void Begin(Vector2 anchoredPos)
    {
        start = anchoredPos;
        rt.anchoredPosition = start;
    }

    private void Update()
    {
        age += Time.deltaTime;
        float t = age / life;
        rt.anchoredPosition = start + Vector2.up * rise * (1f - (1f - t) * (1f - t));   // eases out
        float scale = t < 0.12f ? Mathf.Lerp(1.4f, 1f, t / 0.12f) : 1f;                  // little pop at the start
        rt.localScale = Vector3.one * scale;
        Color c = text.color;
        c.a = t < 0.6f ? 1f : 1f - (t - 0.6f) / 0.4f;
        text.color = c;
        if (age >= life) Destroy(gameObject);
    }
}
