using UnityEngine;

/// <summary>Pops a dialog or story panel in when it is shown.</summary>
[DisallowMultipleComponent]
public class PanelPop : MonoBehaviour
{
    private CanvasGroup group;
    private float started = -10f;
    private const float Duration = 0.22f;

    private void OnEnable()
    {
        if (group == null) group = GetComponent<CanvasGroup>();
        if (group == null) group = gameObject.AddComponent<CanvasGroup>();
        started = Time.unscaledTime;
        group.alpha = 0f;
        transform.localScale = Vector3.one * 0.96f;
        GameFeel.PlaySfx(name.Contains("Combat") ? Sfx.Drum : Sfx.Paper);
    }

    private void OnDisable()
    {
        transform.localScale = Vector3.one;
        if (group != null) group.alpha = 1f;
    }

    private void Update()
    {
        float t = (Time.unscaledTime - started) / Duration;
        if (t >= 1f)
        {
            if (group.alpha < 1f) { group.alpha = 1f; transform.localScale = Vector3.one; }
            return;
        }
        group.alpha = PolishUI.EaseOutCubic(t);
        transform.localScale = Vector3.one * Mathf.LerpUnclamped(0.96f, 1f, PolishUI.EaseOutBack(t));
    }
}
