using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Hover lift, press squash and click sound for any Button or Toggle.</summary>
[DisallowMultipleComponent]
public class ButtonFeel : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
{
    private Selectable selectable;
    private Vector3 baseScale = Vector3.one;
    private float target = 1f;
    private float current = 1f;
    private bool hovered;
    private bool pressed;

    // Large cards (nation choices) should move less than small buttons.
    private float hoverScale = 1.045f;

    private void Awake()
    {
        selectable = GetComponent<Selectable>();
        baseScale = transform.localScale;
        var rect = transform as RectTransform;
        if (rect != null && rect.rect.width > 300f) hoverScale = 1.02f;
    }

    private void OnDisable()
    {
        hovered = pressed = false;
        current = target = 1f;
        transform.localScale = baseScale;
    }

    private bool Interactable => selectable == null || selectable.IsInteractable();

    public void OnPointerEnter(PointerEventData eventData)
    {
        hovered = true;
        if (Interactable) GameFeel.PlaySfx(Sfx.Hover);
    }

    public void OnPointerExit(PointerEventData eventData) { hovered = false; pressed = false; }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left) pressed = true;
    }

    public void OnPointerUp(PointerEventData eventData) { pressed = false; }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;
        GameFeel.PlaySfx(Interactable ? Sfx.Click : Sfx.Error);
        if (Interactable) current = 0.94f; // small kick, springs back
    }

    private void Update()
    {
        target = !Interactable ? 1f : pressed ? 0.95f : hovered ? hoverScale : 1f;
        current = Mathf.Lerp(current, target, PolishUI.Damp(18f, Time.unscaledDeltaTime));
        transform.localScale = baseScale * current;
    }
}
