using UnityEngine;
using UnityEngine.InputSystem;

public class DesktopController : MonoBehaviour
{
    [SerializeField] float moveSpeed = 4f;    // metres per second
    [SerializeField] float lookSpeed = 0.1f;  // degrees per pixel of mouse movement

    float pitch; // up/down angle
    float yaw;   // left/right angle

    void Start()
    {
        // Begin from whatever rotation the camera was placed with in the scene.
        Vector3 e = transform.eulerAngles;
        yaw = e.y;
        pitch = e.x;
    }

    void Update()
    {
        Keyboard kb = Keyboard.current;
        Mouse mouse = Mouse.current;
        if (kb == null || mouse == null) return; // no keyboard or mouse (e.g. on the headset)

        // Hide and lock the cursor while looking around; show it again on release.
        if (mouse.rightButton.wasPressedThisFrame)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
        if (mouse.rightButton.wasReleasedThisFrame)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        if (TypedCommandBox.IsTyping) return; // do not move the camera while typing a command

        // Look: hold the right mouse button and move the mouse.
        if (mouse.rightButton.isPressed)
        {
            Vector2 delta = mouse.delta.ReadValue();
            yaw += delta.x * lookSpeed;
            pitch -= delta.y * lookSpeed;
            pitch = Mathf.Clamp(pitch, -89f, 89f); // stop the camera flipping over
            transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
        }

        // Move: WASD horizontally, Q down, E up.
        float x = (kb.dKey.isPressed ? 1 : 0) - (kb.aKey.isPressed ? 1 : 0);
        float z = (kb.wKey.isPressed ? 1 : 0) - (kb.sKey.isPressed ? 1 : 0);
        float y = (kb.eKey.isPressed ? 1 : 0) - (kb.qKey.isPressed ? 1 : 0);

        Vector3 move = transform.right * x + transform.forward * z + Vector3.up * y;
        transform.position += move * moveSpeed * Time.deltaTime; // deltaTime = same speed at any frame rate
    }
}
