using System;
using System.Collections.Generic;
using TestJobsTDS.Enemies;
using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.EventSystems;

namespace TestJobsTDS.Core
{
    [Serializable]
    public class GameData
    {
        public Transform cameraRoot;
        public Transform playerTransform;
        public EnemyManager enemyManager;

        public int EnemyCapacity;

        public Vector3 joystick;

        [Header("NativeArrays")]
        public NativeArray<float3> EnemyPositions;
        public NativeArray<float3> EnemyVelocities;
        public NativeArray<float> EnemyHp;
        public NativeArray<bool> EnemyAlive;
        public NativeArray<float> EnemyFlashTimer;   // > 0 — враг мигает
        public NativeArray<float3> EnemyKnockback;    // текущий knockback вектор
        public int EnemyCount;        // сколько сейчас живых
        public Unity.Jobs.JobHandle EnemyMoveJobHandle;

        // ─── Данные пуль для Jobs ────────────────────────────────────────
        public NativeArray<float3> BulletPositions;
        public NativeArray<float3> BulletVelocities;
        public NativeArray<bool> BulletAlive;
        public int BulletCount;

        // ─── Данные гранат (небольшое кол-во, Jobs не нужны) ────────────
        public NativeArray<float3> GrenadePositions;
        public NativeArray<float3> GrenadeVelocities;
        public NativeArray<float> GrenadeTimer;
        public NativeArray<bool> GrenadeAlive;
        public int GrenadeCount;

        // ─── Результат выбора цели (пишет TargetSelectJob) ──────────────
        public NativeArray<int> WeaponTargetIndices; // индекс выбранного врага

        #region INIT/DISPOSE ARRAYS
        public void InitNativeArrays(int maxEnemies, int maxBullets, int maxGrenades)
        {
            EnemyPositions = new NativeArray<float3>(maxEnemies, Allocator.Persistent);
            EnemyVelocities = new NativeArray<float3>(maxEnemies, Allocator.Persistent);
            EnemyHp = new NativeArray<float>(maxEnemies, Allocator.Persistent);
            EnemyAlive = new NativeArray<bool>(maxEnemies, Allocator.Persistent);
            EnemyFlashTimer = new NativeArray<float>(maxEnemies, Allocator.Persistent);
            EnemyKnockback = new NativeArray<float3>(maxEnemies, Allocator.Persistent);

            BulletPositions = new NativeArray<float3>(maxBullets, Allocator.Persistent);
            BulletVelocities = new NativeArray<float3>(maxBullets, Allocator.Persistent);
            BulletAlive = new NativeArray<bool>(maxBullets, Allocator.Persistent);

            GrenadePositions = new NativeArray<float3>(maxGrenades, Allocator.Persistent);
            GrenadeVelocities = new NativeArray<float3>(maxGrenades, Allocator.Persistent);
            GrenadeTimer = new NativeArray<float>(maxGrenades, Allocator.Persistent);
            GrenadeAlive = new NativeArray<bool>(maxGrenades, Allocator.Persistent);

            WeaponTargetIndices = new NativeArray<int>(2, Allocator.Persistent); // 0=bullet, 1=grenade
        }

        public void DisposeNativeArrays()
        {
            if (EnemyPositions.IsCreated) EnemyPositions.Dispose();
            if (EnemyVelocities.IsCreated) EnemyVelocities.Dispose();
            if (EnemyHp.IsCreated) EnemyHp.Dispose();
            if (EnemyAlive.IsCreated) EnemyAlive.Dispose();
            if (EnemyFlashTimer.IsCreated) EnemyFlashTimer.Dispose();
            if (EnemyKnockback.IsCreated) EnemyKnockback.Dispose();

            if (BulletPositions.IsCreated) BulletPositions.Dispose();
            if (BulletVelocities.IsCreated) BulletVelocities.Dispose();
            if (BulletAlive.IsCreated) BulletAlive.Dispose();

            if (GrenadePositions.IsCreated) GrenadePositions.Dispose();
            if (GrenadeVelocities.IsCreated) GrenadeVelocities.Dispose();
            if (GrenadeTimer.IsCreated) GrenadeTimer.Dispose();
            if (GrenadeAlive.IsCreated) GrenadeAlive.Dispose();

            if (WeaponTargetIndices.IsCreated) WeaponTargetIndices.Dispose();
        }
        #endregion
        public bool PointerOverUI()
        {
            if (EventSystem.current == null) return false;
            var ed = new PointerEventData(EventSystem.current)
            { position = new Vector2(Input.mousePosition.x, Input.mousePosition.y) };
            var results = new List<RaycastResult>();
            EventSystem.current.RaycastAll(ed, results);
            return results.Count > 0;
        }
    }
}