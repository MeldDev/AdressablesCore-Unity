using UnityEngine;

namespace MeldDev.AddressablesCore.Demo
{
    [CreateAssetMenu(menuName = "MeldDev/Addressables Core/Demo/Economy Config", fileName = nameof(DemoEconomyConfig))]
    public sealed class DemoEconomyConfig : ScriptableObject
    {
        [SerializeField] private int _startingCoins = 100;
        [SerializeField] private int _rewardPerAction = 10;

        public int StartingCoins => _startingCoins;
        public int RewardPerAction => _rewardPerAction;
    }
}
