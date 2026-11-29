using UnityEngine;

/// <summary>Xoay tròn nhẹ vật phẩm quanh trục Y khi chơi.</summary>
public class PowerUpSpinner : MonoBehaviour
{
    [Tooltip("Tốc độ xoay (độ/giây). Số âm để xoay ngược chiều.")]
    public float degreesPerSecond = 90f;

    private void Update()
    {
        transform.Rotate(0f, degreesPerSecond * Time.deltaTime, 0f, Space.World);
    }
}