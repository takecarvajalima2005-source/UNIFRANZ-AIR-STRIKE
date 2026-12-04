using UnityEngine;

namespace Shmup {
    public class DayNightCycle : MonoBehaviour {
        [SerializeField] float cycleDuration = 60f;
        [SerializeField] Color dayColor = new Color(0.53f, 0.81f, 0.92f);
        [SerializeField] Color afternoonColor = new Color(1f, 0.6f, 0.3f);
        [SerializeField] Color nightColor = new Color(0.2f, 0.2f, 0.4f);

        Camera cam;
        bool autoCycle = true;
        Color targetColor;

        void Start() {
            cam = Camera.main;
            targetColor = dayColor;
        }

        /// <summary>Locks the sky to a phase: 0 = day, 1 = afternoon, 2 = night.</summary>
        public void SetTimeOfDay(int index) {
            autoCycle = false;
            if (cam == null) cam = Camera.main;
            targetColor = index <= 0 ? dayColor : index == 1 ? afternoonColor : nightColor;
        }

        void Update() {
            if (cam == null) cam = Camera.main;
            if (cam == null) return;

            if (autoCycle) {
                float t = (Time.time % cycleDuration) / cycleDuration; // 0..1
                Color target;
                if (t < 1f / 3f) {
                    target = Color.Lerp(dayColor, afternoonColor, t * 3f);
                } else if (t < 2f / 3f) {
                    target = Color.Lerp(afternoonColor, nightColor, (t - 1f / 3f) * 3f);
                } else {
                    target = Color.Lerp(nightColor, dayColor, (t - 2f / 3f) * 3f);
                }

                cam.backgroundColor = target;
            } else {
                cam.backgroundColor = Color.Lerp(cam.backgroundColor, targetColor, Time.deltaTime * 1.5f);
            }
        }
    }
}
