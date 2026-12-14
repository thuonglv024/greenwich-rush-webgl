using System.Collections.Generic;
using UnityEngine;

public class ObstacleGenerator : MonoBehaviour
{
    [System.Serializable]
    public struct SpawnableObject
    {
        public GameObject prefab;

        [Range(0f, 1f)]
        public float spawnChance;
    }

    [System.Serializable]
    public struct SpawnableItem
    {
        public GameObject prefab;
        public ItemType itemType;

        [Range(0f, 1f)]
        public float spawnChance;
    }

    [Header("Obstacles")]
    public SpawnableObject[] objects;

    [Header("Items")]
    public SpawnableItem[] items;

    [Header("Item Spawn Settings")]
    public float itemSpawnInterval = 40f;

    [Tooltip("Khoảng cách tối thiểu sau obstacle")]
    public float minDistanceAfterObstacle = 5f;

    [Tooltip("Khoảng cách tối đa sau obstacle")]
    public float maxDistanceAfterObstacle = 8f;

    [Tooltip("Độ cao thấp nhất player có thể nhặt")]
    public float minItemHeight = 1.0f;

    [Tooltip("Độ cao cao nhất player có thể nhặt")]
    public float maxItemHeight = 2.0f;

    [Header("Item Collision Check")]
    public float itemCheckRadius = 1f;

    public Transform itemParent;


    [Header("Dynamic Difficulty")]

    [Tooltip("Khoảng cách obstacle khi game dễ")]
    public float easySpawnDistance = 14f;

    [Tooltip("Khoảng cách obstacle khi game khó")]
    public float hardSpawnDistance = 7f;

    [Tooltip("Game speed bắt đầu tăng difficulty")]
    public float minDifficultySpeed = 5f;

    [Tooltip("Game speed đạt max difficulty")]
    public float maxDifficultySpeed = 20f;

    [Tooltip("Khoảng cách an toàn tối thiểu")]
    public float absoluteMinDistance = 6f;

    [Tooltip("Stress mode giảm khoảng cách")]
    public float stressDistanceMultiplier = 0.8f;

    // Runtime
    private float distanceCounter;
    private float nextSpawnDistance;

    private GameObject lastSpawnedObject;
    [Min(0.5f)] public float landingMargin = 2f;
    private PlayerController runner;
    private Camera view;
    private float widest;
    private float spawnX;
    private bool first;
    [Tooltip("Overhead obstacles leave the opening chase clear at ground level.")]
    [SerializeField] private GameObject[] openingObstacles;
    private int openingIndex;
    private float itemTimer;
    private bool armorGap;
    private readonly Dictionary<GameObject, List<GameObject>> pools = new Dictionary<GameObject, List<GameObject>>();

    private void Awake()
    {
        runner = FindObjectOfType<PlayerController>();
        view = Camera.main;
        foreach (var entry in objects)
        {
            if (!entry.prefab || !entry.prefab.TryGetComponent(out BoxCollider box) ||
                !entry.prefab.TryGetComponent(out SpriteRenderer sprite) || !sprite.sprite) continue;
            widest = Mathf.Max(widest, box.size.x * Mathf.Abs(box.transform.localScale.x));
            Warm(entry.prefab, 2, null);
        }
        foreach (var entry in items) Warm(entry.prefab, 1, itemParent);
    }

    private void Warm(GameObject prefab, int count, Transform parent)
    {
        if (!prefab || pools.ContainsKey(prefab)) return;
        var pool = new List<GameObject>(count);
        pools.Add(prefab, pool);
        for (int i = 0; i < count; i++)
        {
            var instance = Instantiate(prefab, parent);
            instance.SetActive(false);
            pool.Add(instance);
        }
    }

    private void Spawn(GameObject prefab, Vector3 position, Transform parent)
    {
        var pool = pools[prefab];
        foreach (var instance in pool)
        {
            if (instance.activeSelf) continue;
            instance.transform.position = position;
            instance.SetActive(true);
            return;
        }
        pool.Add(Instantiate(prefab, position, prefab.transform.rotation, parent));
    }

    private void OnEnable()
    {
        distanceCounter = 0f;
        itemTimer = 0f;
        lastSpawnedObject = null;
        armorGap = false;
        first = true;
        openingIndex = 0;
        nextSpawnDistance = 0f;
    }

    private void OnDisable()
    {
        foreach (var pool in pools.Values)
            foreach (var instance in pool)
                if (instance) instance.SetActive(false);
    }

    // Move existing objects first. Carry overshoot into the next gap even on slow frames.
    private void LateUpdate()
    {
        var game = GameManager.Instance;
        if (!game) return;
        if (runner.ChangingArmor)
        {
            if (!armorGap)
            {
                // Leave collectibles alone, including a second Shield pickup.
                foreach (var entry in objects)
                    if (entry.prefab && pools.TryGetValue(entry.prefab, out var pool))
                        foreach (var obstacle in pool)
                            if (obstacle.activeSelf) obstacle.SetActive(false);
                armorGap = true;
            }
            return;
        }
        if (game.FrameDistance <= 0f) return;
        itemTimer += Time.deltaTime;
        float right = view.transform.position.x + view.orthographicSize * view.aspect;
        float previousX = spawnX;
        spawnX = Mathf.Max(transform.position.x, right + 2f);
        if (armorGap)
        {
            // Resume offscreen without repaying missed spawns. At extreme speeds
            // allow at least .75 seconds before the next obstacle reaches the runner.
            armorGap = first = false;
            distanceCounter = 0f;
            float lead = spawnX - runner.transform.position.x - widest;
            nextSpawnDistance = Mathf.Max(0f, game.GetFinalGameSpeed() * .75f - lead);
            return;
        }
        if (!first) distanceCounter += spawnX - previousX;
        if (first)
        {
            first = false;
            distanceCounter = spawnX - (right - 1.9f);
        }
        distanceCounter += game.FrameDistance;
        while (distanceCounter >= nextSpawnDistance)
        {
            distanceCounter -= nextSpawnDistance;
            SpawnNext();
        }
    }

    private void SpawnNext()
    {
        GameObject prefab = null;
        if (openingObstacles != null && openingIndex < openingObstacles.Length)
            prefab = openingObstacles[openingIndex++];
        if (!prefab || !pools.ContainsKey(prefab)) prefab = SelectObstacle();
        Vector3 origin = transform.position;
        origin.x = spawnX - distanceCounter;
        if (prefab)
        {
            Spawn(prefab, origin + prefab.transform.position, null);
            lastSpawnedObject = prefab;
        }
        GenerateNextSpawnDistance();

        // Reserve a slot in the upcoming gap. Future obstacles cannot overlap the pickup.
        if (itemSpawnInterval <= 0f || itemTimer < itemSpawnInterval) return;
        float clearance = 2f + itemCheckRadius;
        float low = Mathf.Max(minDistanceAfterObstacle, clearance);
        float high = Mathf.Min(maxDistanceAfterObstacle, nextSpawnDistance - clearance);
        if (high < low) return;
        var item = SelectItem();
        if (!item) return;
        itemTimer %= itemSpawnInterval;
        Spawn(item, new Vector3(origin.x + Random.Range(low, high),
            Random.Range(minItemHeight, maxItemHeight), 0f), itemParent);
    }

    private void GenerateNextSpawnDistance()
    {
        var game = GameManager.Instance;
        float difficulty = Mathf.InverseLerp(minDifficultySpeed, maxDifficultySpeed, game.GetFinalGameSpeed());
        float desired = Mathf.Lerp(easySpawnDistance, hardSpawnDistance, difficulty)
            * Mathf.Lerp(1f, stressDistanceMultiplier, game.StressBlend);
        // A normal jump lasts the same time even when the road accelerates.
        float flightTime = 2f * runner.jumpForce / runner.gravity;
        float travel = Mathf.Max(runner.maxJumpDistance, game.GetFinalGameSpeed() * flightTime);
        float floor = Mathf.Max(absoluteMinDistance, travel + landingMargin);
        // Keep another obstacle visible before the previous one reaches the player.
        float visible = view.transform.position.x + view.orthographicSize * view.aspect
            - runner.transform.position.x - widest - 0.6f;
        float ceiling = Mathf.Max(floor, visible);
        float low = Mathf.Clamp(desired - 1.4f, floor, ceiling);
        float high = Mathf.Clamp(Mathf.Max(desired + 1.4f,
            floor + Mathf.Lerp(1.8f, 0.5f, game.StressBlend)), low, ceiling);
        nextSpawnDistance = Random.Range(low, high);
    }

    private GameObject SelectObstacle()
    {
        float total = 0f;
        foreach (var obj in objects)
            if (obj.prefab && obj.prefab != lastSpawnedObject && pools.ContainsKey(obj.prefab))
                total += obj.spawnChance;

        float roll = Random.value * total;
        foreach (var obj in objects)
        {
            if (!obj.prefab || obj.prefab == lastSpawnedObject || !pools.ContainsKey(obj.prefab)
                || obj.spawnChance <= 0f) continue;
            roll -= obj.spawnChance;
            if (roll <= 0f) return obj.prefab;
        }
        return lastSpawnedObject;
    }

    private GameObject SelectItem()
    {
        if (items == null || items.Length == 0)
        {
            return null;
        }

        float totalChance = 0f;

        foreach (SpawnableItem item in items)
        {
            totalChance += item.spawnChance;
        }

        if (totalChance <= 0f)
        {
            return null;
        }

        float random = Random.Range(0f, totalChance);

        foreach (SpawnableItem item in items)
        {
            if (random < item.spawnChance)
            {
                return item.prefab;
            }

            random -= item.spawnChance;
        }

        return null;
    }
}
