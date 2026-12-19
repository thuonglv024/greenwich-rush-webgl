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
    // Ground groups are independent jumps. Overhead obstacles occupy the
    // intervening slots so the player never needs to jump twice in midair.
    private float untilGround, groupInterval;
    private float previousGap, trailingGap;
    private int airCount, lastAirCount, repeatedCount;
    private const float MinAirGap = 2.9f;
    private bool lastItemHigh;
    private int sameHeightCount;
    private float itemTimer;
    private float clearUntilTime;
    private RunLandscape landscape;

    public void ClearLane(float seconds)
    {
        clearUntilTime = Mathf.Max(clearUntilTime, Time.time + seconds);
        first = true;
        // Keep collectibles alive across overlapping effects.
        foreach (var entry in objects)
            if (entry.prefab && pools.TryGetValue(entry.prefab, out var pool))
                foreach (var obstacle in pool)
                    if (obstacle.activeSelf) obstacle.SetActive(false);
    }
    private readonly Dictionary<GameObject, List<GameObject>> pools = new Dictionary<GameObject, List<GameObject>>();

    private void Awake()
    {
        landscape = FindObjectOfType<RunLandscape>();
        runner = FindObjectOfType<PlayerController>();
        view = Camera.main;
        foreach (var entry in objects)
        {
            if (!entry.prefab || !entry.prefab.TryGetComponent(out BoxCollider box) ||
                !entry.prefab.TryGetComponent(out SpriteRenderer sprite) || !sprite.sprite) continue;
            widest = Mathf.Max(widest, box.size.x * Mathf.Abs(box.transform.localScale.x));
            Warm(entry.prefab, IsOverhead(entry.prefab) ? 5 : 2, null);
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
        clearUntilTime = 0f;
        first = true;
        sameHeightCount = 0;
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
            if (!first) ClearLane(0f);
            return;
        }
        if (Time.time < clearUntilTime || game.FrameDistance <= 0f) return;
        itemTimer += Time.deltaTime;
        float right = view.transform.position.x + view.orthographicSize * view.aspect;
        float previousX = spawnX;
        spawnX = Mathf.Max(transform.position.x, right + 2f);
        float speed = game.GetFinalGameSpeed();
        // Any two consecutive gaps must fit ahead of the runner, even if a
        // collision removes the nearest obstacle before it leaves the screen.
        float budget = Mathf.Max(7.6f, right - runner.transform.position.x - widest * .5f - 1f);
        float gapLimit = budget * .5f;
        if (first)
        {
            // Re-enter from beyond the right edge after a chase or power change.
            lastAirCount = -1;
            airCount = repeatedCount = 0;
            previousGap = gapLimit;
            trailingGap = 0f;
            float front = right + 1.5f;
            groupInterval = untilGround = Mathf.Max(gapLimit, speed * .85f - (front - runner.transform.position.x));
            SpawnOverhead(front, speed, untilGround);
            nextSpawnDistance = untilGround / Mathf.CeilToInt(untilGround / gapLimit);
            distanceCounter = spawnX - front;
            first = false;
        }
        else
        {
            distanceCounter += spawnX - previousX + game.FrameDistance;
            nextSpawnDistance = Mathf.Min(nextSpawnDistance, Mathf.Max(MinAirGap, budget - previousGap));
        }
        while (distanceCounter >= nextSpawnDistance)
        {
            distanceCounter -= nextSpawnDistance;
            untilGround -= nextSpawnDistance;
            previousGap = nextSpawnDistance;
            float x = spawnX - distanceCounter;
            if (untilGround <= .001f)
                SpawnGroup(x, speed, game.StressBlend, budget);
            else
            {
                airCount++;
                SpawnOverhead(x, speed, untilGround, groupInterval - untilGround);
            }

            nextSpawnDistance = PlanGap(budget);
        }
    }

    float PlanGap(float budget)
    {
        // A short gap before a ground obstacle can pay for an uninterrupted
        // stretch to the next one. The following gap then has to be short too.
        float available = Mathf.Max(MinAirGap, budget - previousGap);
        if (untilGround <= available && trailingGap == 0f) return untilGround;
        if (untilGround <= trailingGap + .001f)
        {
            trailingGap = 0f;
            return untilGround;
        }

        float remaining = untilGround - trailingGap;
        float limit = Mathf.Min(available, budget * .5f);
        if (remaining <= limit) return remaining;
        int slots = Mathf.CeilToInt(remaining / limit);
        float min = Mathf.Max(MinAirGap, remaining - (slots - 1) * limit);
        float max = Mathf.Min(limit, remaining - MinAirGap);
        return Random.Range(Mathf.Min(min, max), max);
    }

    bool IsOverhead(GameObject prefab)
    {
        return openingObstacles != null && System.Array.IndexOf(openingObstacles, prefab) >= 0;
    }

    void SpawnOverhead(float x, float speed, float toNext, float fromPrevious = float.PositiveInfinity)
    {
        if (openingObstacles == null || openingObstacles.Length == 0) return;
        var prefab = openingObstacles[Random.Range(0, openingObstacles.Length)];
        if (!prefab || !pools.ContainsKey(prefab)) return;
        Vector3 position = prefab.transform.position;
        position.x = x;
        // A long jump crosses more than one slot. Leave room for the head
        // during ascent and descent instead of trapping it under a deadline.
        float halfFlight = speed * runner.jumpForce / runner.gravity;
        float peak = runner.jumpForce * runner.jumpForce / (2f * runner.gravity);
        // At extreme speeds the obstacle enters view less than half a jump
        // before contact. Allow the apex to fall beyond that ground obstacle.
        float visibleLead = view.transform.position.x + view.orthographicSize * view.aspect
            - runner.transform.position.x - widest;
        float lateApex = Mathf.Max(0f, halfFlight - visibleLead);
        float fromGround = Mathf.Min(toNext, fromPrevious - lateApex);
        float phase = Mathf.Clamp01((fromGround - 3.4f) / Mathf.Max(.1f, halfFlight));
        position.y += peak * (1f - phase * phase);
        // Pickups survive armor transitions. Check their actual positions,
        // including room for a full bob cycle, when rebuilding the lane.
        foreach (var item in items)
        {
            if (!item.prefab || !pools.TryGetValue(item.prefab, out var pool)) continue;
            foreach (var pickup in pool)
            {
                if (!pickup.activeSelf) continue;
                Vector3 pos = pickup.transform.position;
                if (Mathf.Abs(x - pos.x) < 2.4f)
                    position.y = Mathf.Max(position.y, pos.y + 2.5f);
            }
        }
        position.y += Random.Range(0f, .45f);
        Spawn(prefab, position, null);
    }

    void SpawnGroup(float x, float speed, float stress, float budget)
    {
        float flight = 2f * runner.jumpForce / runner.gravity;
        float difficulty = Mathf.InverseLerp(minDifficultySpeed, maxDifficultySpeed, speed);
        float desired = Mathf.Lerp(easySpawnDistance, hardSpawnDistance, difficulty)
            * Mathf.Lerp(1f, stressDistanceMultiplier, stress);
        float travel = Mathf.Max(runner.maxJumpDistance, speed * flight);
        float safe = Mathf.Max(absoluteMinDistance, travel + landingMargin);
        float interval = Mathf.Max(safe, desired + Random.Range(-1.4f, 1.4f));

        // At high speed two close obstacles fit under one arc. Space the next
        // jump from the trailing obstacle, not from the front of this pair.
        SpawnGround(x);
        if (speed >= 21f && Random.value < .65f)
        {
            float pairGap = widest + 1.1f;
            SpawnGround(x + pairGap);
            distanceCounter -= pairGap;
            x += pairGap;
            previousGap = pairGap;
        }
        repeatedCount = airCount == lastAirCount ? repeatedCount + 1 : 1;
        lastAirCount = airCount;
        airCount = 0;
        float available = budget - Mathf.Max(previousGap, MinAirGap);
        trailingGap = 0f;
        if (safe <= available && (repeatedCount >= 2 || Random.value < .85f))
        {
            interval = Mathf.Min(interval, available);
        }
        else
        {
            // Sometimes place the final aerial obstacle near the next jump,
            // leaving room for two independent ground obstacles in a row.
            float tailMax = Mathf.Min(budget - safe, budget * .5f);
            if (tailMax >= MinAirGap && Random.value < .55f)
                trailingGap = Random.Range(MinAirGap, tailMax);
        }
        // Break repeated rhythms even when the flight time rules out two
        // independent ground jumps in the visible stretch of road.
        float limit = budget * .5f;
        int usualCount = Mathf.CeilToInt(interval / limit) - 1;
        if (repeatedCount >= 2 && lastAirCount == usualCount && interval > available &&
            trailingGap == 0f && previousGap <= limit)
        {
            // Reserve a final slot while leaving the preceding slots intact.
            float extra = MinAirGap + Random.Range(0f, 1f);
            interval = Mathf.Max(interval, usualCount * limit + extra + .1f);
            trailingGap = extra;
        }
        groupInterval = untilGround = interval;
        TrySpawnItem(x, interval, speed * flight);
    }

    void SpawnGround(float x)
    {
        // Leave a reserved slot empty rather than shortening either jump interval.
        if (landscape && landscape.OnRoadJoin(x)) return;
        var prefab = SelectObstacle();
        if (!prefab) return;
        Spawn(prefab, prefab.transform.position + Vector3.right * x, null);
        lastSpawnedObject = prefab;
    }

    private void TrySpawnItem(float x, float interval, float flightDistance)
    {
        if (itemSpawnInterval <= 0f || itemTimer < itemSpawnInterval) return;
        var item = SelectItem();
        if (!item) return;

        // Allow repeats, but avoid a whole run of pickups at the same height.
        bool high = sameHeightCount >= 2 ? !lastItemHigh : Random.value < .5f;
        // At speed the descent moves beyond the original 5-8 unit window.
        // Keep low items near landing and high ones on the descending arc.
        float clearance = 2f + itemCheckRadius;
        float lead = flightDistance * (high ? .32f : .5f);
        float lowX = Mathf.Max(Mathf.Max(minDistanceAfterObstacle, clearance), lead);
        float highX = Mathf.Min(lowX + maxDistanceAfterObstacle - minDistanceAfterObstacle,
            interval - clearance);
        if (high)
        {
            // On short jumps the runner has already landed at the usual item gap.
            highX = Mathf.Min(highX, Mathf.Max(clearance + .5f, flightDistance * .42f));
            lowX = Mathf.Min(lowX, Mathf.Max(clearance, highX - 1.5f));
        }
        if (highX < lowX) return;

        sameHeightCount = high == lastItemHigh ? sameHeightCount + 1 : 1;
        lastItemHigh = high;
        itemTimer %= itemSpawnInterval;
        float itemOffset = Random.Range(lowX, highX);
        float band = high ? Random.Range(.73f, 1f) : Random.Range(0f, .32f);
        float itemY = Mathf.Lerp(minItemHeight, maxItemHeight, band);
        Spawn(item, new Vector3(x + itemOffset, itemY, 0f), itemParent);
    }

    private GameObject SelectObstacle()
    {
        float total = 0f;
        foreach (var obj in objects)
            if (obj.prefab && !IsOverhead(obj.prefab) && obj.prefab != lastSpawnedObject && pools.ContainsKey(obj.prefab))
                total += obj.spawnChance;

        float roll = Random.value * total;
        foreach (var obj in objects)
        {
            if (!obj.prefab || IsOverhead(obj.prefab) || obj.prefab == lastSpawnedObject || !pools.ContainsKey(obj.prefab)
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
