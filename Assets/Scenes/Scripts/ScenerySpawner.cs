using System.Collections.Generic;
using UnityEngine;

public class ScenerySpawner : MonoBehaviour
{
    [Header("Danh sách mẫu ngẫu nhiên")]
    [SerializeField] private GameObject[] housePrefabs; // Kéo tất cả mẫu nhà (SimpleTownLite) vào đây
    [SerializeField] private GameObject[] treePrefabs;  // Kéo tất cả mẫu cây (Anime Trees) vào đây

    [Header("Cấu hình khoảng cách & Vị trí")]
    [SerializeField] private float spawnStepZ = 12f;      // Khoảng cách giữa các hàng nhà (12m/căn)
    [SerializeField] private float viewDistance = 120f;   // Tầm nhìn sinh cảnh phía trước Player
    [SerializeField] private float destroyBehind = 25f;   // Xóa cảnh vật sau lưng Player 25m
    [SerializeField] private float houseOffsetX = 9.5f;   // Khoảng cách từ tim đường ra tới nhà
    [SerializeField] private float treeOffsetX = 5.5f;    // Cây mọc sát lề đường hơn nhà một chút
    [SerializeField, Range(0f, 1f)] private float treeChance = 0.7f; // 70% tỉ lệ mọc cây xen kẽ

    private Transform player;
    private float nextSpawnZ = 0f;
    private readonly Queue<GameObject> activeObjects = new Queue<GameObject>();

    private void Start()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;

        // Sinh sẵn cảnh vật cho đoạn đường đầu tiên ngay khi vào game
        while (nextSpawnZ < viewDistance)
        {
            SpawnRow(nextSpawnZ);
            nextSpawnZ += spawnStepZ;
        }
    }

    private void Update()
    {
        if (player == null) return;

        // 1. Sinh thêm nhà và cây ở phía trước khi Player chạy tới
        while (player.position.z + viewDistance > nextSpawnZ)
        {
            SpawnRow(nextSpawnZ);
            nextSpawnZ += spawnStepZ;
        }

        // 2. Xóa các nhà/cây đã lùi xa phía sau lưng để nhẹ máy
        while (activeObjects.Count > 0)
        {
            GameObject oldest = activeObjects.Peek();
            if (oldest == null)
            {
                activeObjects.Dequeue();
                continue;
            }

            if (oldest.transform.position.z < player.position.z - destroyBehind)
            {
                Destroy(activeObjects.Dequeue());
            }
            else
            {
                break;
            }
        }
    }

    private void SpawnRow(float zPos)
    {
        // --- SINH NHÀ HAI BÊN ĐƯỜNG ---
        if (housePrefabs != null && housePrefabs.Length > 0)
        {
            // Nhà bên trái (X âm): quay mặt sang phải (Y = 90) để hướng mặt tiền vào đường
            GameObject leftHouse = housePrefabs[Random.Range(0, housePrefabs.Length)];
            SpawnObject(leftHouse, new Vector3(-houseOffsetX, 0f, zPos), Quaternion.Euler(0f, 90f, 0f));

            // Nhà bên phải (X dương): quay mặt sang trái (Y = -90) để hướng mặt tiền vào đường
            GameObject rightHouse = housePrefabs[Random.Range(0, housePrefabs.Length)];
            SpawnObject(rightHouse, new Vector3(houseOffsetX, 0f, zPos), Quaternion.Euler(0f, -90f, 0f));
        }

        // --- SINH CÂY XANH XEN KẼ Ở LỀ ĐƯỜNG ---
        if (treePrefabs != null && treePrefabs.Length > 0)
        {
            if (Random.value < treeChance)
            {
                GameObject leftTree = treePrefabs[Random.Range(0, treePrefabs.Length)];
                // Xoay ngẫu nhiên góc Y cho cây trông tự nhiên
                SpawnObject(leftTree, new Vector3(-treeOffsetX, 0f, zPos + spawnStepZ * 0.5f), Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            }

            if (Random.value < treeChance)
            {
                GameObject rightTree = treePrefabs[Random.Range(0, treePrefabs.Length)];
                SpawnObject(rightTree, new Vector3(treeOffsetX, 0f, zPos + spawnStepZ * 0.5f), Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            }
        }
    }

    private void SpawnObject(GameObject prefab, Vector3 pos, Quaternion rot)
    {
        GameObject obj = Instantiate(prefab, pos, rot, transform);
        activeObjects.Enqueue(obj);
    }
}
