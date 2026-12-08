using UnityEngine;

/// <summary>Purely visual life for map units: ships sway, walkers hop while moving, every unit
/// lands with a small squash, and the selected unit's border breathes. Only the sprite child is
/// animated, so positions, hexes and colliders used by the rules are untouched.</summary>
[DisallowMultipleComponent]
public class UnitFeedback : MonoBehaviour
{
    private Unit unit;
    private Transform visual;
    private Vector3 baseLocalPosition;
    private Vector3 baseScale;
    private Quaternion baseRotation;
    private bool wasMoving;
    private float punchStart = -10f;
    private float phase;

    private void Awake()
    {
        unit = GetComponent<Unit>();
        if (unit != null && unit.UnitSprite != null)
        {
            visual = unit.UnitSprite.transform;
            baseLocalPosition = visual.localPosition;
            baseScale = visual.localScale;
            baseRotation = visual.localRotation;
        }
        phase = Random.value * 10f;
    }

    private void OnDisable()
    {
        if (visual == null) return;
        visual.localPosition = baseLocalPosition;
        visual.localRotation = baseRotation;
        visual.localScale = baseScale;
    }

    private void LateUpdate()
    {
        if (unit == null || visual == null) return;
        float t = Time.time + phase;
        bool moving = unit.IsMoving;
        Vector3 offset = Vector3.zero;
        float roll = 0f;

        if (unit.UnitType == UnitType.Naval)
        {
            roll = Mathf.Sin(t * 1.3f) * 1.6f + (moving ? Mathf.Sin(t * 7f) * 2.5f : 0f);
            offset.y = Mathf.Sin(t * 1.7f) * 0.03f;
        }
        else if (moving)
        {
            float step = Mathf.Abs(Mathf.Sin(t * 14f));
            offset.y = step * 0.12f;
            roll = Mathf.Sin(t * 14f) * 3f;
        }

        if (wasMoving && !moving) punchStart = Time.time;
        wasMoving = moving;

        float scale = 1f;
        float p = (Time.time - punchStart) / 0.26f;
        if (p < 1f) scale = 1f + Mathf.Sin(p * Mathf.PI) * 0.12f * (1f - p);

        visual.localPosition = baseLocalPosition + offset;
        visual.localRotation = baseRotation * Quaternion.Euler(0f, 0f, roll);
        visual.localScale = baseScale * scale;

        SpriteRenderer border = unit.BorderSprite;
        GameManager gm = GameManager.instance;
        if (border != null && border.gameObject.activeInHierarchy && gm != null && gm.CurUnit == unit)
        {
            Color c = border.color;
            c.a = 0.62f + 0.38f * Mathf.Sin(Time.time * 5f);
            border.color = c;
        }
    }
}
