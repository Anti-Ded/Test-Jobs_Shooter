using UnityEngine;
using TestJobsTDS.Core;

namespace TestJobsTDS.Core
{
    public class SystemsStarter : MonoBehaviour
    {
        [SerializeField] GameConfig gameConfig;
        [SerializeField] GameData gameData;
        [SerializeField] SaveData saveData;
        [SerializeField] UIScreen screen;

        GameSystem[] systems;

        void Start()
        {
            systems = FindObjectsByType<GameSystem>(FindObjectsSortMode.None);

            gameData.playerTransform = GameObject.FindWithTag("Player").transform;
            gameData.cameraRoot = GameObject.FindWithTag("MainCamera").transform;


            foreach (var s in systems)
                s.StartSystem(gameData, saveData, gameConfig, screen);
            foreach (var s in systems)
                s.OnStart();
        }

        void Update()
        {
            foreach (var s in systems) s.OnUpdate();
        }

        void LateUpdate()
        {
            foreach (var s in systems) s.OnLateUpdate();
        }

        void OnDestroy()
        {
            // ќсвобождаем всю нативную пам€ть при закрытии
            gameData.DisposeNativeArrays();
        }
    }
}