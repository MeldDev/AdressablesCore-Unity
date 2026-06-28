using UnityEngine;

namespace MeldDev.AddressablesCore.Demo
{
    [CreateAssetMenu(menuName = "MeldDev/Addressables Core/Demo/Balance Config", fileName = nameof(DemoBalanceConfig))]
    public sealed class DemoBalanceConfig : ScriptableObject
    {
        [SerializeField] private float _spawnIntervalSeconds = 2f;
        [SerializeField] private int _maxActiveItems = 5;

        public float SpawnIntervalSeconds => _spawnIntervalSeconds;
        public int MaxActiveItems => _maxActiveItems;
    }
}
