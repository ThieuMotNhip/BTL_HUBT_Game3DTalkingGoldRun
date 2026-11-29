using UnityEngine;

public class MovingObstacle : MonoBehaviour
{
    [Header("Cài đặt di chuyển")]
    [SerializeField] private float moveSpeed = 10f;
    [SerializeField] private float activateDistance = 70f;

    [Header("Danh sách các mẫu xe ngẫu nhiên")]
    [SerializeField] private GameObject[] carModels; // Kéo tất cả mẫu xe trong HyperCars vào đây
    [SerializeField] private Vector3 modelOffset = new Vector3(0f, -0.75f, 0f);
    [SerializeField] private Vector3 modelRotation = new Vector3(0f, 90f, 0f); // Góc xoay đầu xe ngược chiều

    private Transform player;

    private void Start()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;

        SpawnRandomCarModel();
    }

    private void SpawnRandomCarModel()
    {
        if (carModels == null || carModels.Length == 0) return;

        // 1. Xóa mẫu xe cũ (nếu có)
        foreach (Transform child in transform)
        {
            Destroy(child.gameObject);
        }

        // 2. Chọn ngẫu nhiên 1 mẫu xe trong danh sách và gắn vào làm con
        GameObject selectedPrefab = carModels[Random.Range(0, carModels.Length)];
        GameObject carInstance = Instantiate(selectedPrefab, transform);
        carInstance.transform.localPosition = modelOffset;
        carInstance.transform.localRotation = Quaternion.Euler(modelRotation);
    }

    private void Update()
    {
        if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing)
            return;

        if (player == null) return;

        float distanceZ = transform.position.z - player.position.z;
        if (distanceZ <= activateDistance && distanceZ > -10f)
        {
            transform.Translate(Vector3.back * moveSpeed * Time.deltaTime, Space.World);
        }
    }
}
