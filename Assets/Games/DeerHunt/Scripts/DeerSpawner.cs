using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class DeerSpawner : MonoBehaviour
{
    [Header("Deer Prefab")]
    public GameObject deerPrefab;

    [Header("Spawn Limits")]
    public int maxDeerOnScreen = 6;
    public float spawnCheckInterval = 3f;

    [Header("Spawn Area")]
    public float leftEdge = -8f;
    public float rightEdge = 8f;
    public float backY = 0.5f;
    public float frontY = -2f;

    [Header("Spawn Rates (seconds between spawns)")]
    public float spawnIntervalPreNight = 0f;
    public float spawnIntervalDawn = 4f;
    public float spawnIntervalMidday = 12f;
    public float spawnIntervalDusk = 3f;

    [Header("Group Settings")]
    public float groupChance = 0.35f;
    public int groupSizeMin = 2;
    public int groupSizeMax = 4;
    public float groupSpreadX = 0.8f;
    public float groupSpreadY = 0.4f;

    [Header("Type Weights by Phase")]
    public DeerTypeWeights dawnWeights;
    public DeerTypeWeights middayWeights;
    public DeerTypeWeights duskWeights;

    private List<GameObject> activeDeer = new List<GameObject>();
    private float spawnTimer;

    [System.Serializable]
    public class DeerTypeWeights
    {
        public float fawn = 10f;
        public float doe = 35f;
        public float matureDoe = 20f;
        public float buttonBuck = 8f;
        public float youngBuck = 18f;
        public float matureBuck = 9f;
    }

    void Start()
    {
        spawnTimer = 2f;
    }

    void Update()
    {
        if (DayNightManager.Instance == null) return;

        // don't spawn during pre-night or night
        var phase = DayNightManager.Instance.CurrentPhase;
        if (phase == DayNightManager.TimePhase.PreNight ||
            phase == DayNightManager.TimePhase.Night) return;

        spawnTimer -= Time.deltaTime;
        if (spawnTimer <= 0f)
        {
            spawnTimer = GetCurrentInterval();
            TrySpawn();
        }
    }

    float GetCurrentInterval()
    {
        return DayNightManager.Instance.CurrentPhase switch
        {
            DayNightManager.TimePhase.Dawn => spawnIntervalDawn,
            DayNightManager.TimePhase.Midday => spawnIntervalMidday,
            DayNightManager.TimePhase.Dusk => spawnIntervalDusk,
            _ => 99f
        };
    }

    void TrySpawn()
    {
        // clean up destroyed deer from list
        activeDeer.RemoveAll(d => d == null);

        if (activeDeer.Count >= maxDeerOnScreen) return;

        bool isGroup = Random.value < groupChance;
        int count = isGroup
            ? Random.Range(groupSizeMin, groupSizeMax + 1)
            : 1;

        count = Mathf.Min(count, maxDeerOnScreen - activeDeer.Count);

        Vector2 origin = GetRandomSpawnPoint();
        DeerController.DeerType type = RollDeerType();

        for (int i = 0; i < count; i++)
        {
            Vector2 pos = origin + new Vector2(
                Random.Range(-groupSpreadX, groupSpreadX) * i,
                Random.Range(-groupSpreadY, groupSpreadY) * i);

            // for groups, keep same type family but allow variation
            DeerController.DeerType spawnType = i == 0 ? type : RollGroupMember(type);

            SpawnDeer(pos, spawnType);
        }
    }

    void SpawnDeer(Vector2 pos, DeerController.DeerType type)
    {
        GameObject deer = Instantiate(deerPrefab, pos, Quaternion.identity);
        DeerController dc = deer.GetComponent<DeerController>();
        if (dc != null)
        {
            dc.deerType = type;
            dc.InitializeSprites();
            if (pos.x < 0)
                dc.SendMessage("FaceRight", SendMessageOptions.DontRequireReceiver);
            else
                dc.SendMessage("FaceLeft", SendMessageOptions.DontRequireReceiver);
        }
        activeDeer.Add(deer);
    }

    Vector2 GetRandomSpawnPoint()
    {
        // pick a random edge: left, right, or back treeline
        int edge = Random.Range(0, 3);
        return edge switch
        {
            0 => new Vector2(leftEdge, Random.Range(frontY, backY)),   // left
            1 => new Vector2(rightEdge, Random.Range(frontY, backY)),  // right
            _ => new Vector2(Random.Range(leftEdge, rightEdge), backY) // back
        };
    }

    DeerController.DeerType RollDeerType()
    {
        var w = GetCurrentWeights();
        float total = w.fawn + w.doe + w.matureDoe + w.buttonBuck + w.youngBuck + w.matureBuck;
        float roll = Random.Range(0f, total);

        if (roll < w.fawn) return DeerController.DeerType.Fawn;
        roll -= w.fawn;
        if (roll < w.doe) return DeerController.DeerType.Doe;
        roll -= w.doe;
        if (roll < w.matureDoe) return DeerController.DeerType.MatureDoe;
        roll -= w.matureDoe;
        if (roll < w.buttonBuck) return DeerController.DeerType.ButtonBuck;
        roll -= w.buttonBuck;
        if (roll < w.youngBuck) return DeerController.DeerType.YoungBuck;
        return DeerController.DeerType.MatureBuck;
    }

    DeerController.DeerType RollGroupMember(DeerController.DeerType leader)
    {
        // groups are family units — does bring fawns, bucks travel alone or with does
        return leader switch
        {
            DeerController.DeerType.MatureDoe => Random.value < 0.5f
                ? DeerController.DeerType.Fawn
                : DeerController.DeerType.Doe,
            DeerController.DeerType.Doe => Random.value < 0.4f
                ? DeerController.DeerType.Fawn
                : DeerController.DeerType.Doe,
            _ => RollDeerType()
        };
    }

    DeerTypeWeights GetCurrentWeights()
    {
        return DayNightManager.Instance.CurrentPhase switch
        {
            DayNightManager.TimePhase.Dawn => dawnWeights,
            DayNightManager.TimePhase.Dusk => duskWeights,
            _ => middayWeights
        };
    }
}