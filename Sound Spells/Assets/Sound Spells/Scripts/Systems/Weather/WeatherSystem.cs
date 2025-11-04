using System;
using UnityEngine;
using DG.Tweening;
using SoundSpells.Systems.Time;

namespace Sound_Spells.Systems.Weather
{
    public enum WeatherType
    {
        Sunny,
        Rainy,
        Cloudy,
        Stormy
    }

    public class WeatherSystem : MonoBehaviour
    {
        [Header("Weather Elements")]
        public ParticleSystem rainParticles;
        public ParticleSystem stormParticles;
        public SpriteRenderer cloudCover;
        public SpriteRenderer nightCover;
        public SpriteRenderer thunderEffect;

        [Header("Cloud Settings")]
        [SerializeField] private float _cloudAnimationDuration = 2f;
        [SerializeField] private Ease _cloudEaseType = Ease.InOutQuart;

        [Header("Cloud Alpha Values")]
        [SerializeField] private float _sunnyAlpha;
        [SerializeField] private float _cloudyAlpha = 0.3f;
        [SerializeField] private float _rainyAlpha = 0.6f;
        [SerializeField] private float _stormyAlpha = 0.8f;

        [Header("Thunder Settings")]
        [SerializeField] private float _thunderFlashDuration = 0.15f;
        [SerializeField] private float _thunderFlashIntensity = 0.9f;
        [SerializeField] private float _minThunderInterval = 2f;
        [SerializeField] private float _maxThunderInterval = 6f;

        [Header("Sun Intensity Settings")]
        [SerializeField] private AnimationCurve _sunIntensityCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
        [SerializeField] private float _sunnyWeatherMultiplier = 1.0f;
        [SerializeField] private float _cloudyWeatherMultiplier = 0.6f;
        [SerializeField] private float _rainyWeatherMultiplier = 0.3f;
        [SerializeField] private float _stormyWeatherMultiplier = 0.1f;

        [Header("Night Lighting Settings")]
        [SerializeField] private Color _nightColor = new Color(0.1f, 0.1f, 0.3f, 1f); // Dark blue tint
        [SerializeField] private float _maxNightAlpha = 0.7f; // Maximum opacity at midnight
        [SerializeField] private AnimationCurve _nightIntensityCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        public WeatherType CurrentWeather { get; private set; }
        public float SunIntensity { get; private set; }
        public static event Action<WeatherType> OnWeatherChanged;

        private Coroutine _thunderCoroutine;

        private void Start()
        {
            // Initialize particles and cloud alpha
            rainParticles?.Stop();
            stormParticles?.Stop();

            if (cloudCover)
            {
                // Start with transparent clouds
                var color = cloudCover.color;
                color.a = _sunnyAlpha;
                cloudCover.color = color;
            }

            if (thunderEffect)
            {
                // Start with transparent thunder effect
                var color = thunderEffect.color;
                color.a = 0f;
                thunderEffect.color = color;
            }

            if (nightCover)
            {
                // Initialize night cover with color and transparent alpha
                nightCover.color = _nightColor;
                var color = nightCover.color;
                color.a = 0f;
                nightCover.color = color;
            }

            SetWeather(WeatherType.Sunny);
        }

        private void Update()
        {
            CalculateSunIntensity();
            UpdateNightLighting();
        }

        private void CalculateSunIntensity()
        {
            // Get time manager instance
            if (!GameTimeManager.Instance)
            {
                SunIntensity = 1.0f; // Default to full sun if no time manager
                return;
            }

            // Get day progress (0-1) and convert to 24-hour time
            var dayProgress = GameTimeManager.Instance.DayProgress;
            var hourOfDay = dayProgress * 24f;

            // Calculate base sun intensity based on time of day
            var baseIntensity = CalculateTimeOfDayIntensity(hourOfDay);

            // Apply weather modifier
            var weatherMultiplier = CurrentWeather switch
            {
                WeatherType.Sunny => _sunnyWeatherMultiplier,
                WeatherType.Cloudy => _cloudyWeatherMultiplier,
                WeatherType.Rainy => _rainyWeatherMultiplier,
                WeatherType.Stormy => _stormyWeatherMultiplier,
                _ => 1.0f
            };

            SunIntensity = baseIntensity * weatherMultiplier;
        }

        private float CalculateTimeOfDayIntensity(float hour)
        {
            // Time bands:
            // Night: 21:00 (9pm) - 5:00 (5am) = 0.0 intensity
            // Dawn: 5:00 - 10:00 = 0.0 -> 1.0 transition
            // Day: 10:00 - 16:00 (4pm) = 1.0 intensity
            // Dusk: 16:00 - 21:00 (9pm) = 1.0 -> 0.0 transition

            switch (hour)
            {
                case >= 21f:
                case < 5f:
                    // Night time - no sun
                    return 0f;
                case >= 5f and < 10f:
                {
                    // Dawn - transition from 0 to 1
                    var dawnProgress = (hour - 5f) / 5f; // 0 to 1 over 5 hours
                    return _sunIntensityCurve.Evaluate(dawnProgress);
                }
                case >= 10f and < 16f:
                    // Day time - full sun
                    return 1f;
                // hour >= 16f && hour < 21f
                default:
                {
                    // Dusk - transition from 1 to 0
                    var duskProgress = (hour - 16f) / 5f; // 0 to 1 over 5 hours
                    return _sunIntensityCurve.Evaluate(1f - duskProgress);
                }
            }
        }

        private void UpdateNightLighting()
        {
            if (!nightCover) return;

            // Get time manager instance
            if (!GameTimeManager.Instance) return;

            // Get current hour
            var dayProgress = GameTimeManager.Instance.DayProgress;
            var hourOfDay = dayProgress * 24f;

            // Calculate night intensity (inverse of sun intensity essentially)
            var nightIntensity = CalculateNightIntensity(hourOfDay);

            // Apply the night cover alpha
            var currentColor = nightCover.color;
            currentColor.a = nightIntensity * _maxNightAlpha;
            nightCover.color = currentColor;
        }

        private float CalculateNightIntensity(float hour)
        {
            // Night intensity is opposite of day - darkest at midnight, lightest during day
            // Midnight (0:00 or 24:00) = 1.0 (full darkness)
            // Noon (12:00) = 0.0 (no darkness)

            switch (hour)
            {
                case >= 10f and < 16f:
                    // Day time - no night cover
                    return 0f;
                case >= 5f and < 10f:
                {
                    // Dawn - transition from dark to light (1 to 0)
                    var dawnProgress = (hour - 5f) / 5f; // 0 to 1 over 5 hours
                    return _nightIntensityCurve.Evaluate(1f - dawnProgress);
                }
                case >= 16f and < 21f:
                {
                    // Dusk - transition from light to dark (0 to 1)
                    var duskProgress = (hour - 16f) / 5f; // 0 to 1 over 5 hours
                    return _nightIntensityCurve.Evaluate(duskProgress);
                }
                // hour >= 21f || hour < 5f
                default:
                {
                    // Full night - stay at consistent darkness
                    return 1f;
                }
            }
        }

        public void SetWeather(WeatherType newWeather)
        {
            if (CurrentWeather == newWeather)
            {
                return;
            }

            CurrentWeather = newWeather;
            Debug.Log($"Weather has changed to: {CurrentWeather}");
            OnWeatherChanged?.Invoke(CurrentWeather);

            // Call appropriate weather change method
            switch (CurrentWeather)
            {
                case WeatherType.Sunny:
                    ChangeToSunny();
                    break;
                case WeatherType.Rainy:
                    ChangeToRainy();
                    break;
                case WeatherType.Cloudy:
                    ChangeToCloudy();
                    break;
                case WeatherType.Stormy:
                    ChangeToStormy();
                    break;
            }
        }

        private void ChangeToSunny()
        {
            rainParticles.Stop();
            stormParticles.Stop();
            StopThunder();
            AnimateCloudAlpha(_sunnyAlpha);
        }

        private void ChangeToRainy()
        {
            stormParticles.Stop();
            StopThunder();
            AnimateCloudAlpha(_rainyAlpha, () => rainParticles.Play());
        }

        private void ChangeToCloudy()
        {
            rainParticles.Stop();
            stormParticles.Stop();
            StopThunder();
            AnimateCloudAlpha(_cloudyAlpha);
        }

        private void ChangeToStormy()
        {
            rainParticles.Stop();
            AnimateCloudAlpha(_stormyAlpha, () =>
            {
                stormParticles.Play();
                StartThunder();
            });
        }

        private void AnimateCloudAlpha(float targetAlpha, Action onComplete = null)
        {
            if (!cloudCover) return;

            // Animate the alpha channel of the cloud cover
            cloudCover.DOFade(targetAlpha, _cloudAnimationDuration)
                .SetEase(_cloudEaseType)
                .OnComplete(() => onComplete?.Invoke());
        }

        private void StartThunder()
        {
            if (_thunderCoroutine != null)
                StopCoroutine(_thunderCoroutine);

            _thunderCoroutine = StartCoroutine(ThunderRoutine());
        }

        private void StopThunder()
        {
            if (_thunderCoroutine != null)
            {
                StopCoroutine(_thunderCoroutine);
                _thunderCoroutine = null;
            }

            // Ensure thunder effect is hidden
            if (thunderEffect)
            {
                thunderEffect.DOKill();
                var color = thunderEffect.color;
                color.a = 0f;
                thunderEffect.color = color;
            }
        }

        private System.Collections.IEnumerator ThunderRoutine()
        {
            while (CurrentWeather == WeatherType.Stormy)
            {
                // Wait for random interval
                var waitTime = UnityEngine.Random.Range(_minThunderInterval, _maxThunderInterval);
                yield return new WaitForSeconds(waitTime);

                // Trigger thunder flash
                if (CurrentWeather == WeatherType.Stormy) // Check again in case weather changed
                {
                    TriggerThunderFlash();
                }
            }
        }

        private void TriggerThunderFlash()
        {
            if (!thunderEffect) return;

            // Quick flash: 0 -> intensity -> 0
            var sequence = DOTween.Sequence();
            sequence.Append(thunderEffect.DOFade(_thunderFlashIntensity, _thunderFlashDuration * 0.3f))
                    .Append(thunderEffect.DOFade(0f, _thunderFlashDuration * 0.7f));
        }
    }
}
