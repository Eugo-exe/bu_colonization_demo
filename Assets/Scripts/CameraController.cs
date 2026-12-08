using UnityEngine;
using UnityEngine.InputSystem;

public class CameraController : MonoBehaviour
{
    private Camera cam;

    private InputAction moveAction;
    private Vector2 moveValue;

    [SerializeField]
    private float moveSpeed;

    private InputAction zoomAction;
    private Vector2 zoomValue;

    [SerializeField]
    private float zoomSpeed;
    [SerializeField]
    private float zoomModifier;

    // Presentation only: the camera glides to MoveCamera targets, zoom eases, and events can shake it.
    private bool gliding;
    private Vector3 glideTarget;
    private float targetSize = -1f;
    private float shakeUntil;
    private float shakeStrength;
    private Vector3 shakeOffset;

    public static CameraController instance;

    void Awake()
    {
        instance = this;
        cam = Camera.main;
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        moveAction = InputSystem.actions.FindAction("Move");
        zoomAction = InputSystem.actions.FindAction("Zoom");
    }

    // Update is called once per frame
    void Update()
    {
        transform.position -= shakeOffset;
        shakeOffset = Vector3.zero;

        Glide();

        if (!(AssignmentPresentation.GuideOpen || (UIManager.instance != null && UIManager.instance.IsModalOpen)
            || (DialogManager.instance != null && DialogManager.instance.HasBlockingDialog)))
        {
            MoveByKB();
            ZoomInOut();
        }

        EaseZoom();
        ApplyShake();
    }

    public void MoveByKB()
    {
        moveValue = moveAction != null ? moveAction.ReadValue<Vector2>() : Vector2.zero;
        Vector3 dir = new Vector3(moveValue.x, moveValue.y, 0f);
        if (dir.sqrMagnitude > 0.0001f) gliding = false; // the player takes over

        transform.position += dir * moveSpeed * Time.deltaTime;
    }

    public void ZoomInOut()
    {
        zoomValue = zoomAction != null ? zoomAction.ReadValue<Vector2>() : Vector2.zero;
        zoomModifier = zoomValue.y * 0.05f;

        if (Keyboard.current != null && Keyboard.current.zKey.isPressed)
            zoomModifier = -0.005f;
        if (Keyboard.current != null && Keyboard.current.xKey.isPressed)
            zoomModifier = 0.005f;

        if (targetSize < 0f) targetSize = cam.orthographicSize;
        targetSize = Mathf.Clamp(targetSize + zoomModifier * zoomSpeed, 4, 10);
    }

    public void MoveCamera(Vector3 pos)
    {
        Vector3 target = new Vector3(pos.x, pos.y, -10f);
        // Glide to targets already on screen; cut straight to anything off screen so the
        // destination is always in view immediately, exactly as before.
        if (cam == null || Mathf.Abs(target.x - transform.position.x) > cam.orthographicSize * cam.aspect * 0.95f
            || Mathf.Abs(target.y - transform.position.y) > cam.orthographicSize * 0.95f)
        {
            SnapCamera(pos);
            return;
        }
        glideTarget = target;
        gliding = true;
    }

    public void SnapCamera(Vector3 pos)
    {
        gliding = false;
        transform.position = new Vector3(pos.x, pos.y, -10f);
    }

    public void Shake(float strength, float duration)
    {
        shakeStrength = Mathf.Max(shakeStrength, strength);
        shakeUntil = Mathf.Max(shakeUntil, Time.unscaledTime + duration);
    }

    private void Glide()
    {
        if (!gliding) return;
        transform.position = Vector3.Lerp(transform.position, glideTarget, 1f - Mathf.Exp(-9f * Time.unscaledDeltaTime));
        if ((transform.position - glideTarget).sqrMagnitude < 0.0004f)
        {
            transform.position = glideTarget;
            gliding = false;
        }
    }

    private void EaseZoom()
    {
        if (targetSize < 0f || cam == null) return;
        cam.orthographicSize = Mathf.Lerp(cam.orthographicSize, targetSize, 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime));
    }

    private void ApplyShake()
    {
        if (Time.unscaledTime >= shakeUntil) { shakeStrength = 0f; return; }
        float fade = Mathf.Clamp01((shakeUntil - Time.unscaledTime) / 0.25f);
        shakeOffset = (Vector3)(Random.insideUnitCircle * shakeStrength * fade);
        transform.position += shakeOffset;
    }
}
