using System.Collections.Generic;
using UnityEngine;

public class TrackManager : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Để trống để tự tìm PlayerController (hoặc object có tag Player).")]
    [SerializeField] private Transform player;
    [SerializeField] private Transform segmentParent;

    [Header("Track Prefabs")]
    [Tooltip("Pivot của mỗi prefab nằm ở ĐẦU đoạn đường, đoạn đường kéo dài về phía +Z.")]
    [SerializeField] private GameObject[] trackPrefabs;
    [SerializeField] private float segmentLength = 30f;

    [Header("Spawning")]
    [SerializeField] private int segmentsAhead = 6;
    [SerializeField] private float despawnDistanceBehind = 20f;
    [SerializeField] private float startZ = -10f;
    [Tooltip("Số đoạn đầu tiên dùng prefab đầu tiên trong mảng (nên là đoạn đường trống).")]
    [SerializeField] private int safeStartSegments = 2;
    [SerializeField] private bool avoidImmediateRepeat = true;

    private readonly Queue<GameObject> activeSegments = new Queue<GameObject>();
    private readonly List<GameObject> validPrefabs = new List<GameObject>();

    private float nextSpawnZ;
    private int lastPrefabIndex = -1;
    private bool ready;

    private void Start()
    {
        for (int i = 0; i < trackPrefabs.Length; i++)
        {
            if (trackPrefabs[i] != null)
            {
                validPrefabs.Add(trackPrefabs[i]);
            }
        }

        if (validPrefabs.Count == 0)
        {
            Debug.LogError("TrackManager: chưa gán Track Prefab nào.", this);
            enabled = false;
            return;
        }

        if (segmentLength < 0.1f)
        {
            Debug.LogError("TrackManager: Segment Length phải lớn hơn 0.", this);
            enabled = false;
            return;
        }

        if (player == null)
        {
            PlayerController found = FindFirstObjectByType<PlayerController>();
            if (found != null)
            {
                player = found.transform;
            }
            else
            {
                GameObject tagged = GameObject.FindGameObjectWithTag("Player");
                if (tagged != null)
                {
                    player = tagged.transform;
                }
            }
        }

        if (player == null)
        {
            Debug.LogError("TrackManager: không tìm thấy Player.", this);
            enabled = false;
            return;
        }

        nextSpawnZ = startZ;
        segmentsAhead = Mathf.Max(2, segmentsAhead);

        for (int i = 0; i < segmentsAhead; i++)
        {
            SpawnSegment(i < safeStartSegments);
        }

        ready = true;
    }

    private void Update()
    {
        if (!ready)
        {
            return;
        }

        float playerZ = player.position.z;

        // Sinh thêm đường phía trước.
        while (playerZ + segmentsAhead * segmentLength > nextSpawnZ)
        {
            SpawnSegment(false);
        }

        // Xóa đoạn đường cũ phía sau.
        while (activeSegments.Count > 0)
        {
            GameObject oldest = activeSegments.Peek();
            if (oldest == null)
            {
                activeSegments.Dequeue();
                continue;
            }

            float segmentEndZ = oldest.transform.position.z + segmentLength;
            if (segmentEndZ < playerZ - despawnDistanceBehind)
            {
                activeSegments.Dequeue();
                Destroy(oldest);
            }
            else
            {
                break;
            }
        }
    }

    private void SpawnSegment(bool safe)
    {
        int index = safe ? 0 : PickPrefabIndex();
        lastPrefabIndex = index;

        Vector3 position = new Vector3(transform.position.x, transform.position.y, nextSpawnZ);
        Transform parent = segmentParent != null ? segmentParent : transform;
        GameObject segment = Instantiate(validPrefabs[index], position, Quaternion.identity, parent);

        activeSegments.Enqueue(segment);
        nextSpawnZ += segmentLength;
    }

    private int PickPrefabIndex()
    {
        int count = validPrefabs.Count;
        if (count == 1)
        {
            return 0;
        }

        int index = Random.Range(0, count);
        if (avoidImmediateRepeat && index == lastPrefabIndex)
        {
            index = (index + 1 + Random.Range(0, count - 1)) % count;
        }

        return index;
    }
}
