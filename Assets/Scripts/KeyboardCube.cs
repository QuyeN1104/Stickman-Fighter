using UnityEngine;
using UnityEngine.InputSystem;

public class KeyboardCube : MonoBehaviour
{
    [SerializeField, Min(0f)] private float speed = 4f;

    private void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null) return;

        var direction = new Vector2(
            (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1f : 0f)
                - (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1f : 0f),
            (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed ? 1f : 0f)
                - (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed ? 1f : 0f));

        transform.position += (Vector3)Vector2.ClampMagnitude(direction, 1f) * speed * Time.deltaTime;
    }
}
