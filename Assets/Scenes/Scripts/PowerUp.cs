using UnityEngine;

// Lưu ý: enum PowerUpType (Magnet, Shield, DoubleGold) đã được khai báo trong GameManager.cs (Phần 1).
// Không khai báo lại ở đây để tránh lỗi trùng tên (CS0101).
public class PowerUp : MonoBehaviour
{
    [Header("Power-up")]
    [SerializeField] private PowerUpType type = PowerUpType.Magnet;
    [Tooltip("Nhỏ hơn hoặc bằng 0: dùng thời gian mặc định cấu hình trong GameManager.")]
    [SerializeField] private float duration = -1f;

    [Header("Visual")]
    [SerializeField] private Transform visual;
    [SerializeField] private float rotateSpeed = 120f;
    [SerializeField] private float bobHeight = 0.15f;
    [SerializeField] private float bobSpeed = 3f;
    [SerializeField] private float pulseAmount = 0.1f;

    [Header("Collect")]
    [SerializeField] private string playerTag = "Player";

    public PowerUpType Type => type;

    private Vector3 visualBaseLocalPosition;
    private Vector3 visualBaseScale;
    private float timeOffset;
    private bool collected;

    private void Awake()
    {
        if (visual == null)
        {
            visual = transform;
        }

        visualBaseLocalPosition = visual.localPosition;
        visualBaseScale = visual.localScale;
        timeOffset = Random.Range(0f, 6.2831f);

        Collider col = GetComponent<Collider>();
        if (col != null)
        {
            col.isTrigger = true;
        }
    }

    private void Update()
    {
        visual.Rotate(0f, rotateSpeed * Time.deltaTime, 0f, Space.World);

        float t = (Time.time + timeOffset) * bobSpeed;
        if (visual != transform)
        {
            visual.localPosition = visualBaseLocalPosition + Vector3.up * (Mathf.Sin(t) * bobHeight);
        }

        visual.localScale = visualBaseScale * (1f + Mathf.Sin(t * 1.5f) * pulseAmount);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (collected || !other.CompareTag(playerTag))
        {
            return;
        }

        collected = true;

        GameManager gm = GameManager.Instance;
        if (gm != null)
        {
            gm.ActivatePowerUp(type, duration > 0f ? duration : -1f);
        }

        Destroy(gameObject);
    }

    /// <summary>Dùng bởi AutoProjectBuilder để cấu hình power-up khi tạo prefab.</summary>
    public void Configure(PowerUpType powerUpType, float customDuration, Transform visualTransform)
    {
        type = powerUpType;
        duration = customDuration;
        visual = visualTransform;
    }
}
