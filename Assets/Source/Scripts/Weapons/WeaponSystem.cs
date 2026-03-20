using TestJobsTDS.Core;
using TestJobsTDS.Enemies;
using TestJobsTDS.Pools;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

namespace TestJobsTDS.Weapons
{
    public class WeaponSystem : GameSystem
    {
        [Header("Prefabs")]
        [SerializeField] GameObject bulletPrefab;
        [SerializeField] GameObject grenadePrefab;

        PoolObject _bulletPool;
        PoolObject _grenadePool;

        SpatialHash _spatialHash;
        NativeList<int> _queryResults;

        // Параллельные массивы Transform'ов — индекс = индекс в NativeArray
        Transform[] _bulletTransforms;
        Transform[] _grenadeTransforms;

        float _bulletTimer;
        float _grenadeTimer;

        NativeArray<int> _bulletTargetResult;
        NativeArray<int> _grenadeTargetResult;

        const int MaxBullets = 512;
        const int MaxGrenades = 64;

        public override void OnStart()
        {
            _bulletPool = new PoolObject(bulletPrefab, MaxBullets, transform);
            _grenadePool = new PoolObject(grenadePrefab, MaxGrenades, transform);

            _bulletTransforms = new Transform[MaxBullets];
            _grenadeTransforms = new Transform[MaxGrenades];

            _bulletTargetResult = new NativeArray<int>(1, Allocator.Persistent);
            _grenadeTargetResult = new NativeArray<int>(1, Allocator.Persistent);

            _spatialHash = new SpatialHash(config.enemyCollisionRadius * 4f, 500);
            _queryResults = new NativeList<int>(64, Allocator.Persistent);
        }

        public override void OnUpdate()
        {
            if (game.playerTransform == null) return;

            game.enemyManager.CompleteEnemyJob();

            _spatialHash.Rebuild(game.EnemyPositions, game.EnemyAlive, game.EnemyCapacity);

            UpdateBullets();
            UpdateGrenades();
            TryFire();
        }

        void TryFire()
        {
            if (game.EnemyCount == 0) return;

            _bulletTimer += Time.deltaTime;
            _grenadeTimer += Time.deltaTime;

            // Пули
            float bulletInterval = 1f / config.bulletFireRate;
            while (_bulletTimer >= bulletInterval)
            {
                _bulletTimer -= bulletInterval;
                int target = SelectTarget(_bulletTargetResult);
                if (target >= 0)
                    for (int i = 0; i < config.bulletsPerShot; i++)
                        FireBullet(target);
            }

            // Гранаты
            float grenadeInterval = 1f / config.grenadeFireRate;
            while (_grenadeTimer >= grenadeInterval)
            {
                _grenadeTimer -= grenadeInterval;
                int target = SelectTarget(_grenadeTargetResult);
                if (target >= 0)
                    for (int i = 0; i < config.grenadesPerShot; i++)
                        FireGrenade(target);
            }
        }

        int SelectTarget(NativeArray<int> result)
        {
            var job = new TargetSelectJob
            {
                Positions = game.EnemyPositions,
                Alive = game.EnemyAlive,
                Count = game.EnemyCapacity,
                PlayerPosition = (float3)game.playerTransform.position,
                RandomValue = UnityEngine.Random.value,
                ResultIndex = result,
            };

            job.Schedule(game.EnemyMoveJobHandle).Complete();
            return result[0];
        }

        void FireBullet(int targetIdx)
        {
            int slot = FindFreeSlot(game.BulletAlive, ref game.BulletCount, MaxBullets);
            if (slot < 0) return;

            float3 origin = (float3)game.playerTransform.position + new float3(0, 0.5f, 0);
            float3 target = game.EnemyPositions[targetIdx];
            float3 dir = math.normalize(target - origin);
            dir.y = 0f;
            if (math.lengthsq(dir) < 0.01f) dir = new float3(0, 0, 1);
            dir = math.normalize(dir);

            game.BulletPositions[slot] = origin;
            game.BulletVelocities[slot] = dir * config.bulletSpeed;
            game.BulletAlive[slot] = true;
            game.BulletCount++;

            var go = _bulletPool.Get((Vector3)origin, Quaternion.LookRotation((Vector3)dir));
            _bulletTransforms[slot] = go.transform;
        }

        void UpdateBullets()
        {
            float dt = Time.deltaTime;
            for (int i = 0; i < MaxBullets; i++)
            {
                if (!game.BulletAlive[i]) continue;

                game.BulletPositions[i] += game.BulletVelocities[i] * dt;

                var t = _bulletTransforms[i];
                if (t != null) t.position = (Vector3)game.BulletPositions[i];

                if (CheckBulletHit(i)) continue;

                float3 origin = (float3)game.playerTransform.position;
                if (math.distance(game.BulletPositions[i], origin)
                    > config.bulletSpeed * config.bulletLifetime)
                    KillBullet(i);
            }
        }

        bool CheckBulletHit(int bulletIdx)
        {
            float3 bpos = game.BulletPositions[bulletIdx];
            float hitR = config.enemyCollisionRadius;

            // Запрашиваем только врагов рядом с пулей — обычно 0-5 вместо 100
            _spatialHash.Query(bpos, hitR, _queryResults);

            for (int q = 0; q < _queryResults.Length; q++)
            {
                int e = _queryResults[q];
                if (!game.EnemyAlive[e]) continue;
                if (math.distance(bpos, game.EnemyPositions[e]) < hitR)
                {
                    float3 dir = math.normalize(
                        game.EnemyPositions[e] - (float3)game.playerTransform.position);
                    game.enemyManager.DamageEnemy(e, config.bulletDamage, dir);
                    KillBullet(bulletIdx);
                    return true;
                }
            }
            return false;
        }

        void KillBullet(int i)
        {
            game.BulletAlive[i] = false;
            game.BulletCount--;
            if (_bulletTransforms[i] != null)
            {
                _bulletPool.Return(_bulletTransforms[i].gameObject);
                _bulletTransforms[i] = null;
            }
        }

        void FireGrenade(int targetIdx)
        {
            int slot = FindFreeSlot(game.GrenadeAlive, ref game.GrenadeCount, MaxGrenades);
            if (slot < 0) return;

            float3 origin = (float3)game.playerTransform.position + new float3(0, 0.5f, 0);
            float3 target = game.EnemyPositions[targetIdx];

            float3 delta = target - origin;
            float flatDist = math.length(new float3(delta.x, 0, delta.z));
            float speed = config.grenadeSpeed;

            float3 horizDir = math.normalizesafe(new float3(delta.x, 0, delta.z));
            float horizV = flatDist > 0.1f ? speed * 0.8f : 0f;

            // Вертикальная скорость — параболический бросок vy = sqrt(2 * g * arcHeight)
            float g = 9.8f;
            float vy = math.sqrt(2f * g * config.grenadeArcHeight);

            game.GrenadePositions[slot] = origin;
            game.GrenadeVelocities[slot] = horizDir * horizV + new float3(0, vy, 0);
            game.GrenadeTimer[slot] = 0f;
            game.GrenadeAlive[slot] = true;
            game.GrenadeCount++;

            var go = _grenadePool.Get((Vector3)origin, Quaternion.identity);
            _grenadeTransforms[slot] = go.transform;
        }

        void UpdateGrenades()
        {
            float dt = Time.deltaTime;
            float g = 9.8f;

            for (int i = 0; i < MaxGrenades; i++)
            {
                if (!game.GrenadeAlive[i]) continue;

                game.GrenadeTimer[i] += dt;

                float3 vel = game.GrenadeVelocities[i];
                vel.y -= g * dt;
                game.GrenadeVelocities[i] = vel;

                game.GrenadePositions[i] += vel * dt;

                var t = _grenadeTransforms[i];
                if (t != null) t.position = (Vector3)game.GrenadePositions[i];

                if (game.GrenadePositions[i].y <= 0f)
                {
                    ExplodeGrenade(i);
                    continue;
                }

                _spatialHash.Query(game.GrenadePositions[i], config.enemyCollisionRadius, _queryResults);
                for (int q = 0; q < _queryResults.Length; q++)
                {
                    int e = _queryResults[q];
                    if (!game.EnemyAlive[e]) continue;
                    if (math.distance(game.GrenadePositions[i], game.EnemyPositions[e])
                        < config.enemyCollisionRadius)
                    {
                        ExplodeGrenade(i);
                        break;
                    }
                }
            }
        }

        void ExplodeGrenade(int i)
        {
            float3 center = game.GrenadePositions[i];
            float radius = config.grenadeAoeRadius;

            for (int e = 0; e < game.EnemyCapacity; e++)
            {
                if (!game.EnemyAlive[e]) continue;
                float dist = math.distance(center, game.EnemyPositions[e]);
                if (dist < radius)
                {
                    float3 knockDir = math.normalizesafe(
                        game.EnemyPositions[e] - center);
                    game.enemyManager.DamageEnemy(e, config.grenadeDamage, knockDir);
                }
            }

            KillGrenade(i);
        }

        void KillGrenade(int i)
        {
            game.GrenadeAlive[i] = false;
            game.GrenadeCount--;
            if (_grenadeTransforms[i] != null)
            {
                _grenadePool.Return(_grenadeTransforms[i].gameObject);
                _grenadeTransforms[i] = null;
            }
        }

        static int FindFreeSlot(NativeArray<bool> alive, ref int count, int max)
        {
            if (count >= max) return -1;
            for (int i = 0; i < max; i++)
                if (!alive[i]) return i;
            return -1;
        }

        void OnDestroy()
        {
            if (_bulletTargetResult.IsCreated) _bulletTargetResult.Dispose();
            if (_grenadeTargetResult.IsCreated) _grenadeTargetResult.Dispose();
            _spatialHash?.Dispose();
            if (_queryResults.IsCreated) _queryResults.Dispose();
        }
    }
}