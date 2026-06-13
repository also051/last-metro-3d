// VERTICAL SLICE - NOT FOR PRODUCTION
// Date: 2026-06-12
// Source: post-processing GDD, ADR-0008

using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using LastMetro.Foundation;
using LastMetro.Events;

namespace LastMetro.Presentation
{
    /// <summary>
    /// Minimal post-processing for VS: vignette + color adjustments driven by sanity.
    /// Full 11-channel system in production (ADR-0008).
    /// </summary>
    public class PostProcessingManager : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Volume _globalVolume;

        [Header("Sanity Effects")]
        [SerializeField] private float _vignetteNormal = 0.15f;
        [SerializeField] private float _vignetteCollapsed = 0.6f;
        [SerializeField] private float _saturationNormal = 0f;
        [SerializeField] private float _saturationCollapsed = -60f;
        [SerializeField] private float _transitionSpeed = 3f;

        private Vignette _vignette;
        private ColorAdjustments _colorAdjustments;
        private float _targetVignette;
        private float _targetSaturation;

        private void Awake()
        {
            if (_globalVolume.profile.TryGet(out _vignette))
            {
                _vignette.intensity.value = _vignetteNormal;
            }
            if (_globalVolume.profile.TryGet(out _colorAdjustments))
            {
                _colorAdjustments.saturation.value = _saturationNormal;
            }
        }

        private void OnEnable()
        {
            EventBus.Subscribe<SanityChangedEvent>(OnSanityChanged);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<SanityChangedEvent>(OnSanityChanged);
        }

        private void Update()
        {
            // Smoothstep transition
            float t = 1f - Mathf.Exp(-_transitionSpeed * Time.deltaTime);

            if (_vignette != null)
                _vignette.intensity.value = Mathf.Lerp(_vignette.intensity.value, _targetVignette, t);

            if (_colorAdjustments != null)
                _colorAdjustments.saturation.value = Mathf.Lerp(_colorAdjustments.saturation.value, _targetSaturation, t);
        }

        private void OnSanityChanged(SanityChangedEvent evt)
        {
            float ratio = evt.NewSanity / 100f; // Assuming max 100
            _targetVignette = Mathf.Lerp(_vignetteCollapsed, _vignetteNormal, ratio);
            _targetSaturation = Mathf.Lerp(_saturationCollapsed, _saturationNormal, ratio);
        }
    }
}
