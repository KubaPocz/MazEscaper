using UnityEngine;

namespace World
{
    /// <summary>
    /// Rola: światło ognia albo lampy: zapala się i gaśnie płynnie, a w trakcie lekko drży.
    /// Zmienia: tylko własne światło. Używane przez: SettlementAtmosphere.
    /// </summary>
    [RequireComponent(typeof(Light))]
    public class MoodLamp : MoodEffect
    {
        private const float FlickerSpeed = 3;
        // Dalej światło jest już za słabe, żeby zatrzymać cień.
        private const float SafeShare = 0.62f;

        [SerializeField] private float power = 30;
        [Range(0, 1)] [SerializeField] private float flicker = 0.1f;
        [SerializeField] private float seconds = 1.2f;
        [Tooltip("Część mocy, z jaką lampa świeci w pochmurny dzień.")]
        [Range(0, 1)] [SerializeField] private float dayShare = 0.55f;

        private Light lamp;
        private float lit;
        private float target;
        private float share = 1;

        /// <summary>Promień w metrach, do którego nie wchodzi cień labiryntu; 0, gdy lampa nie świeci.</summary>
        public float SafeRadius => lamp.range * SafeShare * Mathf.Clamp01(lit * 2);

        private void Awake()
        {
            lamp = GetComponent<Light>();
            lamp.enabled = false;
        }

        public override void Apply(Mood mood, bool atOnce)
        {
            share = mood.Time == DayTime.Day ? dayShare : 1;
            base.Apply(mood, atOnce);
        }

        protected override void Show(bool visible, bool atOnce)
        {
            target = visible ? 1 : 0;
            if (atOnce)
                lit = target * share;
        }

        private void Update()
        {
            lit = Mathf.MoveTowards(lit, target * share, Time.deltaTime / seconds);
            lamp.enabled = lit > 0;
            // Pozycja w szumie: każda lampa drży inaczej.
            float noise = Mathf.PerlinNoise(Time.time * FlickerSpeed, transform.position.x + transform.position.z);
            lamp.intensity = power * lit * (1 - flicker * noise);
        }
    }
}
