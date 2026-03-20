using UnityEngine;
using UnityEngine.UI;

namespace TestJobsTDS.Core
{
    public class UIScreen : MonoBehaviour
    {
        public RectTransform background; // большой круг
        public RectTransform handle;     // маленький кружок внутри

        [Header("DEBUG")]
        public GameObject debugPanel;
        public Button debugToggleButton;

        public Slider spawnRateSlider;
        public Slider maxEnemiesSlider;
        public Slider bulletFireRateSlider;
        public Slider grenadeFireRateSlider;
        public Slider bulletsPerShotSlider;
        public Slider grenadesPerShotSlider;

        public Text spawnRateLabel;
        public Text maxEnemiesLabel;
        public Text bulletFireRateLabel;
        public Text grenadeFireRateLabel;
        public Text bulletsPerShotLabel;
        public Text grenadesPerShotLabel;
    }
}
