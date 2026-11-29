using UnityEngine;

public class RaccoonBoss : MonoBehaviour
{
    [Header("Follow")]
    public Transform player;
    public float zOffset = 15f;      // khoảng cách cố định phía trước Player
    public float groundY = 0f;

    [Header("Lanes")]
    public float laneDistance = 2.5f;
    public int laneCount = 3;
    public float laneChangeSpeed = 8f;
    public Vector2 laneChangeInterval = new Vector2(2f, 5f);

    [Header("Drop Gold / Obstacle")]
    public GameObject dropPrefab;     // Kéo Prefab Vàng (hoặc Vật cản) vào đây
    public float dropHeight = 1f;     // Đặt 1.0 nếu thả Vàng (lơ lửng dễ ăn), đặt 0 nếu thả Vật cản
    public Vector2 dropInterval = new Vector2(0.8f, 1.8f); // Vàng rơi liên tục hơn vật cản
    public float dropBehind = 2f;
    public float itemLifetime = 20f;


    int targetLane;
    float laneTimer, dropTimer;
    SimpleChibiAnimator chibiAnim;

    void Start()
    {
        if (player == null)
        {
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.transform;
        }

        chibiAnim = GetComponentInChildren<SimpleChibiAnimator>();

        targetLane = laneCount / 2;
        laneTimer = Random.Range(laneChangeInterval.x, laneChangeInterval.y);
        dropTimer = Random.Range(dropInterval.x, dropInterval.y);
        if (player != null) transform.position = GetPos(player.position.z + zOffset, LaneToX(targetLane));
    }

    void Update()
    {
        if (player == null) return;
        var gm = GameManager.Instance;
        bool isRunning = (gm != null && gm.isGameStarted && !gm.isGameOver);
        if (chibiAnim != null) chibiAnim.SetRunning(isRunning);

        if (!isRunning) return;

        // Giữ khoảng cách Z cố định + trượt X sang làn mục tiêu
        float x = Mathf.Lerp(transform.position.x, LaneToX(targetLane), laneChangeSpeed * Time.deltaTime);
        transform.position = GetPos(player.position.z + zOffset, x);

        laneTimer -= Time.deltaTime;
        if (laneTimer <= 0f)
        {
            int newLane;
            do { newLane = Random.Range(0, laneCount); } while (newLane == targetLane && laneCount > 1);
            targetLane = newLane;
            laneTimer = Random.Range(laneChangeInterval.x, laneChangeInterval.y);
        }

        dropTimer -= Time.deltaTime;
        if (dropTimer <= 0f)
        {
            DropObstacle();
            dropTimer = Random.Range(dropInterval.x, dropInterval.y);
        }
    }

    void DropObstacle()
    {
        if (dropPrefab == null) return;
        Vector3 pos = new Vector3(LaneToX(targetLane), groundY + dropHeight, transform.position.z - dropBehind);
        var obj = Instantiate(dropPrefab, pos, Quaternion.identity);
        // KHÔNG gán đè obj.tag = "Obstacle" nữa để giữ nguyên Tag gốc ("Gold" hoặc "Obstacle") của Prefab!
        Destroy(obj, itemLifetime);
    }


    float LaneToX(int lane) => (lane - (laneCount - 1) * 0.5f) * laneDistance;
    Vector3 GetPos(float z, float x) => new Vector3(x, groundY, z);
}
