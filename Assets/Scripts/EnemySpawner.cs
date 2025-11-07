using UnityEngine;
using TMPro;

public class EnemySpawner : MonoBehaviour
{
    [SerializeField] GameObject enemyPrefab;
    [SerializeField] float spawnRate = 2f;
    [SerializeField] float spawnDistance = 1f;
    [SerializeField] int totalEnemies = 5;
    [SerializeField] TextMeshProUGUI enemyCountText;

    Transform player;
    int spawnedCount = 0;
    int enemiesRemaining;

    void Start()
    {
        player = GameObject.FindGameObjectWithTag("Player").transform;
        enemiesRemaining = totalEnemies;
        InvokeRepeating(nameof(SpawnEnemy), 1f, spawnRate);
        UpdateEnemyCountUI();
    }

    void SpawnEnemy()
    {
        if (player == null || spawnedCount >= totalEnemies)
        {
            CancelInvoke(nameof(SpawnEnemy));
            return;
        }

        int side = Random.Range(0, 2) == 0 ? -1 : 1;
        Vector2 spawnPos = new Vector2(player.position.x + side * spawnDistance, player.position.y);

        GameObject enemy = Instantiate(enemyPrefab, spawnPos, Quaternion.identity);
        spawnedCount++;
        enemy.AddComponent<EnemyTracker>().Initialize(this);
    }

    public void OnEnemyDestroyed()
    {
        enemiesRemaining--;
        UpdateEnemyCountUI();

        // Optional: check if round is over
        if (enemiesRemaining <= 0)
        {
            Debug.Log("All enemies defeated! Round complete!");
            CancelInvoke(nameof(SpawnEnemy));
        }
    }

    void UpdateEnemyCountUI()
    {
        if (enemyCountText != null)
        {
            enemyCountText.text = $"Enemies Left: {Mathf.Max(0, enemiesRemaining)}";
        }
    }
}

public class EnemyTracker : MonoBehaviour
{
    EnemySpawner spawner;

    public void Initialize(EnemySpawner spawner)
    {
        this.spawner = spawner;
    }

    void OnDestroy()
    {
        if (spawner != null)
            spawner.OnEnemyDestroyed();
    }
}
