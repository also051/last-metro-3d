// VERTICAL SLICE - NOT FOR PRODUCTION
// Date: 2026-06-12
// Source: player-hud GDD, ADR-0011

using UnityEngine;
using UnityEngine.UI;
using TMPro;
using LastMetro.Foundation;
using LastMetro.Events;

namespace LastMetro.Presentation
{
    /// <summary>
    /// Minimal HUD for VS: sanity bar + interaction prompt + rule display.
    /// Production uses UGUI (ADR-0011).
    /// </summary>
    public class PlayerHUD : MonoBehaviour
    {
        [Header("Sanity")]
        [SerializeField] private Slider _sanityBar;
        [SerializeField] private Image _sanityFill;
        [SerializeField] private Color _sanityNormal = Color.green;
        [SerializeField] private Color _sanityDisturbed = Color.yellow;
        [SerializeField] private Color _sanityUnstable = new(1f, 0.5f, 0f);
        [SerializeField] private Color _sanityCollapsed = Color.red;

        [Header("Interaction Prompt")]
        [SerializeField] private GameObject _interactPrompt;
        [SerializeField] private TextMeshProUGUI _interactText;

        [Header("Rule Display")]
        [SerializeField] private Transform _ruleListParent;
        [SerializeField] private GameObject _ruleEntryPrefab;

        [Header("Game State")]
        [SerializeField] private GameObject _gameOverPanel;
        [SerializeField] private GameObject _victoryPanel;

        private void OnEnable()
        {
            EventBus.Subscribe<SanityChangedEvent>(OnSanityChanged);
            EventBus.Subscribe<RuleDiscoveredEvent>(OnRuleDiscovered);
            EventBus.Subscribe<GameStateChangedEvent>(OnGameStateChanged);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<SanityChangedEvent>(OnSanityChanged);
            EventBus.Unsubscribe<RuleDiscoveredEvent>(OnRuleDiscovered);
            EventBus.Unsubscribe<GameStateChangedEvent>(OnGameStateChanged);
        }

        private void Start()
        {
            if (_interactPrompt) _interactPrompt.SetActive(false);
            if (_gameOverPanel) _gameOverPanel.SetActive(false);
            if (_victoryPanel) _victoryPanel.SetActive(false);
        }

        private void OnSanityChanged(SanityChangedEvent evt)
        {
            if (_sanityBar)
            {
                _sanityBar.value = evt.NewSanity / 100f;
            }
            if (_sanityFill)
            {
                _sanityFill.color = evt.NewTier switch
                {
                    SanityTier.Normal => _sanityNormal,
                    SanityTier.Disturbed => _sanityDisturbed,
                    SanityTier.Unstable => _sanityUnstable,
                    SanityTier.Collapsed => _sanityCollapsed,
                    _ => _sanityNormal
                };
            }
        }

        private void OnRuleDiscovered(RuleDiscoveredEvent evt)
        {
            if (_ruleListParent && _ruleEntryPrefab)
            {
                var entry = Instantiate(_ruleEntryPrefab, _ruleListParent);
                var text = entry.GetComponentInChildren<TextMeshProUGUI>();
                if (text) text.text = evt.RuleText;
            }
        }

        private void OnGameStateChanged(GameStateChangedEvent evt)
        {
            if (evt.NewState == GameState.GameOver && _gameOverPanel)
                _gameOverPanel.SetActive(true);
            if (evt.NewState == GameState.Victory && _victoryPanel)
                _victoryPanel.SetActive(true);
        }

        public void ShowInteractPrompt(string text)
        {
            if (_interactPrompt)
            {
                _interactPrompt.SetActive(true);
                if (_interactText) _interactText.text = text;
            }
        }

        public void HideInteractPrompt()
        {
            if (_interactPrompt) _interactPrompt.SetActive(false);
        }
    }
}
