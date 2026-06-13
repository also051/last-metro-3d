// VERTICAL SLICE - NOT FOR PRODUCTION
// Date: 2026-06-12
// Source: station-generation GDD

using UnityEngine;
using LastMetro.Foundation;
using LastMetro.Events;

namespace LastMetro.Core
{
    /// <summary>
    /// VS station setup: initializes the single test station.
    /// Production uses Addressables + StationGenerator (ADR-0006).
    /// </summary>
    public class StationSetup : MonoBehaviour
    {
        [SerializeField] private string _stationName = "Echo Alley";
        [SerializeField] private int _stationIndex = 0;

        private void Start()
        {
            EventBus.Publish(new StationEnteredEvent(_stationIndex, _stationName));
        }
    }
}
