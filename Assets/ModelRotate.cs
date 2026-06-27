using UnityEngine;
using UnityEngine.InputSystem;

public class ModelRotate : MonoBehaviour
{
    [Header("Rotation Speed")]
    public float rotationSpeed = 0.2f;

    private bool isDragging = false;
    private Vector2 lastMousePosition;

    void Update()
    {
        if (Mouse.current == null)
            return;

        // Nhấn chuột trái
        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            isDragging = true;
            lastMousePosition = Mouse.current.position.ReadValue();
        }

        // Thả chuột
        if (Mouse.current.leftButton.wasReleasedThisFrame)
        {
            isDragging = false;
        }

        // Kéo để xoay
        if (isDragging)
        {
            Vector2 currentMousePosition = Mouse.current.position.ReadValue();
            Vector2 delta = currentMousePosition - lastMousePosition;

            // Chỉ xoay quanh trục Y để model không bị lật
            transform.Rotate(0f, -delta.x * rotationSpeed, 0f, Space.World);

            lastMousePosition = currentMousePosition;
        }
    }
}