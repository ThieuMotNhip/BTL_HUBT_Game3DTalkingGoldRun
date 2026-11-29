using UnityEngine;

public class GoldBar : MonoBehaviour
{
    [Header("Gold")]
    [SerializeField] private int goldValue = 1;

    [Header("Visual")]
    [Tooltip("Object con chứa mô hình. Để trống sẽ xoay chính object này.")]
    [SerializeField] private Transform visual;
    [SerializeField] private float rotateSpeed = 180f;
    [SerializeField] private float bobHeight = 0.12f;
    [SerializeField] private float bobSpeed = 3f;

    [Header("Magnet")]
    [SerializeField] private float magnetSpeed = 18f;
    [SerializeField] private float collectDistance = 0.6f;
    [SerializeField] private float attractHeight = 0.9f;

    [Header("Collect")]
    [SerializeField] private string playerTag = "Player";

    private static PlayerController cachedPlayer;

    private Vector3 visualBaseLocalPosition;
    private float bobOffset;
    private bool attracting;
    private bool collected;

    private void Awake()
    {
        if (visual == null)
        {
            visual = transform;
        }

        visualBaseLocalPosition = visual.localPosition;
        bobOffset = Random.Range(0f, 6.2831f);

        Collider col = GetComponent<Collider>();
        if (col != null)
        {
            col.isTrigger = true;
        }
    }

    private void Update()
    {
        float dt = Time.deltaTime;

        // Xoay quanh trục dọc và nhấp nhô nhẹ.
        visual.Rotate(0f, rotateSpeed * dt, 0f, Space.World);
        if (visual != transform)
        {
            float bob = Mathf.Sin((Time.time + bobOffset) * bobSpeed) * bobHeight;
            visual.localPosition = visualBaseLocalPosition + Vector3.up * bob;
        }

        UpdateMagnet(dt);
    }

    private void UpdateMagnet(float dt)
    {
        if (collected)
        {
            return;
        }

        GameManager gm = GameManager.Instance;
        if (gm == null || !gm.IsPlaying || !gm.IsMagnetActive)
        {
            attracting = false;
            return;
        }

        PlayerController player = GetPlayer();
        if (player == null || player.IsDead)
        {
            attracting = false;
            return;
        }

        Vector3 target = player.transform.position + Vector3.up * attractHeight;
        Vector3 offset = target - transform.position;

        if (!attracting)
        {
            float radius = gm.MagnetRadius;
            if (offset.sqrMagnitude > radius * radius)
            {
                return;
            }

            attracting = true;
        }

        if (offset.magnitude <= collectDistance)
        {
            Collect();
            return;
        }

        float speed = magnetSpeed + player.CurrentSpeed;
        transform.position = Vector3.MoveTowards(transform.position, target, speed * dt);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag(playerTag))
        {
            Collect();
        }
    }

    private void Collect()
    {
        if (collected)
        {
            return;
        }

        collected = true;

        GameManager gm = GameManager.Instance;
        if (gm != null)
        {
            gm.AddGold(goldValue);
        }

        Destroy(gameObject);
    }

    private static PlayerController GetPlayer()
    {
        if (cachedPlayer == null)
        {
            cachedPlayer = Object.FindFirstObjectByType<PlayerController>();
        }

        return cachedPlayer;
    }

    /// <summary>Dùng bởi AutoProjectBuilder để cấu hình thỏi vàng khi tạo prefab.</summary>
    public void Configure(int value, Transform visualTransform)
    {
        goldValue = Mathf.Max(1, value);
        visual = visualTransform;
    }
}
