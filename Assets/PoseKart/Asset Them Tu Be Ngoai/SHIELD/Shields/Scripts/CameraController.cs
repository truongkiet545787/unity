using UnityEngine;
using UnityEngine.InputSystem;

public class CameraController : MonoBehaviour
{
    [SerializeField] private float _RotationSpeed = 100f;
    [SerializeField] private float _MoveSpeed = 10f;
    [SerializeField] private float _ScrollSpeed = 10f;

    private Camera _cam;

    private void Start()
    {
        _cam = Camera.main;
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        Mouse mouse = Mouse.current;

        if (mouse != null && mouse.rightButton.isPressed)
        {
            Vector2 mouseDelta = mouse.delta.ReadValue();

            transform.Rotate(
                new Vector3(0f, mouseDelta.x, -mouseDelta.y)
                    * Time.deltaTime * _RotationSpeed);

            transform.rotation = Quaternion.Euler(
                0f,
                transform.rotation.eulerAngles.y,
                transform.rotation.eulerAngles.z);
        }

        float translateForward = 0f;
        float translateRight = 0f;
        float translateUp = 0f;

        if (keyboard != null)
        {
            if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed)
                translateForward += 1f;
            if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed)
                translateForward -= 1f;

            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed)
                translateRight += 1f;
            if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed)
                translateRight -= 1f;

            if (keyboard.spaceKey.isPressed)
                translateUp = 1f;
            if (keyboard.leftShiftKey.isPressed)
                translateUp = -1f;
        }

        if (_cam == null)
            _cam = Camera.main;

        if (_cam != null)
        {
            float scrollDelta = mouse != null
                ? mouse.scroll.ReadValue().y / 120f
                : 0f;

            Vector3 camLocalPos = _cam.transform.localPosition;
            camLocalPos.x = Mathf.Clamp(
                camLocalPos.x + scrollDelta * _ScrollSpeed, 0f, 100f);
            _cam.transform.localPosition = camLocalPos;
        }

        Vector3 forward = _cam != null
            ? Vector3.ProjectOnPlane(_cam.transform.forward, Vector3.up).normalized
            : transform.forward;

        Vector3 right = Quaternion.Euler(0f, 90f, 0f) * forward;

        Vector3 translation =
            (forward * translateForward
            + right * translateRight
            + Vector3.up * translateUp)
            * Time.deltaTime * _MoveSpeed;

        transform.position += translation;
    }
}