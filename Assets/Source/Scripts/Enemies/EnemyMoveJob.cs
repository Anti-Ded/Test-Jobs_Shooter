using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

namespace TestJobsTDS.Enemies
{
    [BurstCompile]
    public struct EnemyMoveJob : IJobParallelFor
    {
        [ReadOnly] public NativeArray<bool> Alive;
        [ReadOnly] public float3 PlayerPosition;
        [ReadOnly] public float Speed;
        [ReadOnly] public float DeltaTime;

        public NativeArray<float3> Positions;
        public NativeArray<float3> Velocities;
        public NativeArray<float3> Knockbacks;

        public void Execute(int i)
        {
            if (!Alive[i]) return;

            float3 kb = Knockbacks[i];
            if (math.lengthsq(kb) > 0.01f)
            {
                kb = math.lerp(kb, float3.zero, DeltaTime * 8f);
                Knockbacks[i] = kb;
            }
            else
            {
                kb = float3.zero;
                Knockbacks[i] = float3.zero;
            }

            float3 pos = Positions[i];
            float3 toPlayer = PlayerPosition - pos;
            toPlayer.y = 0f;

            float3 move = float3.zero;
            if (math.lengthsq(toPlayer) > 0.01f)
            {
                float3 dir = math.normalize(toPlayer);
                move = dir * Speed;
                Velocities[i] = move;
            }

            Positions[i] = pos + (move + kb) * DeltaTime;
        }
    }
}