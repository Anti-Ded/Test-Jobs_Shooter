using TestJobsTDS.Core;
using UnityEngine;
using UnityEngine.UI;

namespace TestJobsTDS.UI
{
    public class DebugPanelSystem : GameSystem
    {
        [SerializeField] GameObject graphy;
        // Рантаймовые копии настроек
        float _spawnRate;
        int _maxEnemies;
        float _bulletFireRate;
        float _grenadeFireRate;
        int _bulletsPerShot;
        int _grenadesPerShot;

        public override void OnStart()
        {
            _spawnRate = config.spawnRate;
            _maxEnemies = config.maxEnemies;
            _bulletFireRate = config.bulletFireRate;
            _grenadeFireRate = config.grenadeFireRate;
            _bulletsPerShot = config.bulletsPerShot;
            _grenadesPerShot = config.grenadesPerShot;

            InitSlider(screen.spawnRateSlider, 1f, 100f, _spawnRate, OnSpawnRateChanged);
            InitSlider(screen.maxEnemiesSlider, 10f, 500f, _maxEnemies, OnMaxEnemiesChanged);
            InitSlider(screen.bulletFireRateSlider, 1f, 40f, _bulletFireRate, OnBulletFireRateChanged);
            InitSlider(screen.grenadeFireRateSlider, 0.5f, 20f, _grenadeFireRate, OnGrenadeFireRateChanged);
            InitSlider(screen.bulletsPerShotSlider, 1f, 10f, _bulletsPerShot, OnBulletsPerShotChanged);
            InitSlider(screen.grenadesPerShotSlider, 1f, 10f, _grenadesPerShot, OnGrenadesPerShotChanged);

            screen.debugToggleButton.onClick.AddListener(TogglePanel);
            screen.debugPanel.SetActive(false);
            graphy.SetActive(false);

            RefreshLabels();
        }

        void TogglePanel()
        {
            bool active = screen.debugPanel.activeSelf;
            screen.debugPanel.SetActive(!active);
            graphy.SetActive(!active);
        }

        void InitSlider(Slider slider, float min, float max, float value,
            UnityEngine.Events.UnityAction<float> callback)
        {
            if (slider == null) return;
            slider.minValue = min;
            slider.maxValue = max;
            slider.value = value;
            slider.onValueChanged.AddListener(callback);
        }

        void OnSpawnRateChanged(float v)
        {
            _spawnRate = v;
            config.spawnRate = v;
            RefreshLabels();
        }

        void OnMaxEnemiesChanged(float v)
        {
            _maxEnemies = Mathf.RoundToInt(v);
            config.maxEnemies = _maxEnemies;
            RefreshLabels();
        }

        void OnBulletFireRateChanged(float v)
        {
            _bulletFireRate = v;
            config.bulletFireRate = v;
            RefreshLabels();
        }

        void OnGrenadeFireRateChanged(float v)
        {
            _grenadeFireRate = v;
            config.grenadeFireRate = v;
            RefreshLabels();
        }

        void OnBulletsPerShotChanged(float v)
        {
            _bulletsPerShot = Mathf.RoundToInt(v);
            config.bulletsPerShot = _bulletsPerShot;
            RefreshLabels();
        }

        void OnGrenadesPerShotChanged(float v)
        {
            _grenadesPerShot = Mathf.RoundToInt(v);
            config.grenadesPerShot = _grenadesPerShot;
            RefreshLabels();
        }

        void RefreshLabels()
        {
            SetLabel(screen.spawnRateLabel, $"Spawn rate: {_spawnRate:F1}/s");
            SetLabel(screen.maxEnemiesLabel, $"Max enemies: {_maxEnemies}");
            SetLabel(screen.bulletFireRateLabel, $"Bullet rate: {_bulletFireRate:F1}/s");
            SetLabel(screen.grenadeFireRateLabel, $"Grenade rate: {_grenadeFireRate:F1}/s");
            SetLabel(screen.bulletsPerShotLabel, $"Bullets/shot: {_bulletsPerShot}");
            SetLabel(screen.grenadesPerShotLabel, $"Grenades/shot: {_grenadesPerShot}");
        }

        static void SetLabel(Text t, string s)
        {
            if (t != null) t.text = s;
        }
    }
}