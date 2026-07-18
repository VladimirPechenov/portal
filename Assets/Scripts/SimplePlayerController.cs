using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(CapsuleCollider))]
public class SimplePlayerController : MonoBehaviour
{
    [SerializeField] private Camera viewCamera;
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float mouseSensitivity = 2f;
    [SerializeField] private bool lockCursorOnStart = true;

    private Rigidbody body;
    private float pitch;
    private bool controlEnabled = true;

    public Camera ViewCamera
    {
        get { return viewCamera; }
        set { viewCamera = value; }
    }

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        body.freezeRotation = true;
        body.useGravity = true;
    }

    private void Start()
    {
        if (!lockCursorOnStart)
        {
            return;
        }

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void Update()
    {
        if (!controlEnabled)
        {
            return;
        }

        LookAround();
    }

    private void FixedUpdate()
    {
        if (!controlEnabled)
        {
            return;
        }

        Move();
    }

    public void EnableControl(bool enabled)
    {
        controlEnabled = enabled;

        if (!enabled && body != null)
        {
#if UNITY_6000_0_OR_NEWER
            body.linearVelocity = Vector3.zero;
#else
            body.velocity = Vector3.zero;
#endif
            body.angularVelocity = Vector3.zero;
        }
    }

    private void Move()
    {
        Vector2 moveInput = GetMoveInput();
        Vector3 localMove = new Vector3(moveInput.x, 0f, moveInput.y);
        localMove = Vector3.ClampMagnitude(localMove, 1f);

        Vector3 worldMove = transform.TransformDirection(localMove) * moveSpeed;
        Vector3 targetPosition = body.position + worldMove * Time.fixedDeltaTime;
        body.MovePosition(targetPosition);
    }

    private void LookAround()
    {
        if (viewCamera == null)
        {
            return;
        }

        Vector2 lookInput = GetLookInput() * mouseSensitivity;

        transform.Rotate(Vector3.up * lookInput.x);
        pitch = Mathf.Clamp(pitch - lookInput.y, -80f, 80f);
        viewCamera.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    private Vector2 GetMoveInput()
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null)
        {
            Vector2 input = Vector2.zero;
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed)
            {
                input.x -= 1f;
            }

            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed)
            {
                input.x += 1f;
            }

            if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed)
            {
                input.y -= 1f;
            }

            if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed)
            {
                input.y += 1f;
            }

            return Vector2.ClampMagnitude(input, 1f);
        }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
        return new Vector2(Input.GetAxis("Horizontal"), Input.GetAxis("Vertical"));
#else
        return Vector2.zero;
#endif
    }

    private Vector2 GetLookInput()
    {
#if ENABLE_INPUT_SYSTEM
        if (Mouse.current != null)
        {
            return Mouse.current.delta.ReadValue() * 0.05f;
        }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
        return new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y"));
#else
        return Vector2.zero;
#endif
    }
}
