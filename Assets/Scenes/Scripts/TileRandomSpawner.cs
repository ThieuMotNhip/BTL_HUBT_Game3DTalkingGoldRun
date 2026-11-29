using UnityEngine;

public class TileRandomSpawner : MonoBehaviour
{
    [Header("Danh sách Prefab sinh ngẫu nhiên")]
    [SerializeField] private GameObject[] obstaclePrefabs; // Kéo 6 vật cản mới vào đây
    [SerializeField] private GameObject goldPrefab;          // Kéo Prefab vàng vào đây (nếu có)
    [SerializeField] private GameObject[] powerUpPrefabs;  // Kéo 3 item mới vào đây (nếu có)

    [Header("Cấu hình làn đường & vị trí")]
    [SerializeField] private float[] lanes = { -2.5f, 0f, 2.5f };
    [SerializeField] private float[] spawnZPositions = { 8f, 20f, 32f }; // 3 hàng vật cản trên 1 đoạn đường
    [SerializeField, Range(0f, 1f)] private float obstacleChance = 0.65f;
    [SerializeField, Range(0f, 1f)] private float powerUpChance = 0.2f;

    private void Start()
    {
        SpawnRandomObjects();
    }

    private void SpawnRandomObjects()
    {
        if (obstaclePrefabs == null || obstaclePrefabs.Length == 0) return;

        foreach (float zPos in spawnZPositions)
        {
            // Chọn ngẫu nhiên 1 làn an toàn để rải vàng hoặc vật phẩm (luôn chừa đường thoát cho người chơi)
            int safeLane = Random.Range(0, lanes.Length);

            for (int lane = 0; lane < lanes.Length; lane++)
            {
                if (lane == safeLane)
                {
                    if (powerUpPrefabs != null && powerUpPrefabs.Length > 0 && Random.value < powerUpChance)
                    {
                        GameObject pPrefab = powerUpPrefabs[Random.Range(0, powerUpPrefabs.Length)];
                        SpawnChild(pPrefab, new Vector3(lanes[lane], 1f, zPos));
                    }
                    else if (goldPrefab != null)
                    {
                        for (int g = -1; g <= 1; g++)
                        {
                            SpawnChild(goldPrefab, new Vector3(lanes[lane], 1f, zPos + g * 1.5f));
                        }
                    }
                }
                else
                {
                    if (Random.value < obstacleChance)
                    {
                        GameObject obsPrefab = obstaclePrefabs[Random.Range(0, obstaclePrefabs.Length)];
                        float yPos = obsPrefab.transform.position.y;
                        SpawnChild(obsPrefab, new Vector3(lanes[lane], yPos, zPos));
                    }
                }
            }
        }
    }

    private void SpawnChild(GameObject prefab, Vector3 localPos)
    {
        GameObject obj = Instantiate(prefab, transform);
        obj.transform.localPosition = localPos;
    }
}
