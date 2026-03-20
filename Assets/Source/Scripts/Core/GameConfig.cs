using UnityEngine;

[CreateAssetMenu(fileName = "GameConfig", menuName = "TestJobsTDS/GameConfig")]
public class GameConfig : ScriptableObject
{
    [Header("Enemies")]
    public int maxEnemies = 100;
    public float spawnRate = 5f;
    public float enemySpeed = 4f;
    public float enemyMaxHp = 5f;
    public float spawnRadius = 22f;
    public float enemyCollisionRadius = 0.6f;

    [Header("Bullets")]
    public float bulletFireRate = 20f;
    public int bulletsPerShot = 1;
    public float bulletDamage = 2f;
    public float bulletSpeed = 18f;
    public float bulletLifetime = 3f;

    [Header("Grenades")]
    public float grenadeFireRate = 3f;
    public int grenadesPerShot = 1;
    public float grenadeDamage = 4f;
    public float grenadeAoeRadius = 3f;
    public float grenadeSpeed = 10f;
    public float grenadeArcHeight = 5f;

    [Header("Player")]
    public float playerSpeed = 6f;

    [Header("Hit Reaction")]
    public float knockbackForce = 4f;
    public float knockbackDuration = 0.15f;
    public float flashDuration = 0.12f;
}