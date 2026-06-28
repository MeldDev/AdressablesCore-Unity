using System;
using MeldDev.AddressablesCore.Configs;
using MeldDev.AddressablesCore.Demo;
using UnityEngine;

namespace MeldDev.AddressablesCore.Demo.PlainIntegration
{
    public sealed class PlainBootstrapExample : MonoBehaviour
    {
        [SerializeField] private AddressableConfigsCatalog _catalog;
        [SerializeField] private bool _showConsoleLogs = true;
        [SerializeField] private ConfigLoadReportView _reportView;

        private async void Start()
        {
            try
            {
                var logger = new UnityConsoleAddressablesCoreLogger(_showConsoleLogs);
                var loader = new AddressablesLoader(logger);
                var assetProvider = new AddressableAssetProvider(loader, logger);
                var configProvider = new AddressableConfigProvider(_catalog, assetProvider, logger);

                var reports = await DemoConfigLoadReporter.LoadWithReportAsync(
                    loader,
                    configProvider,
                    typeof(DemoEconomyConfig),
                    typeof(DemoBalanceConfig));

                var economy = new ConfigRef<DemoEconomyConfig>(configProvider);
                var balance = new ConfigRef<DemoBalanceConfig>(configProvider);

                var reportView = _reportView != null ? _reportView : ConfigLoadReportView.CreateDefault();
                reportView.Show(reports);

                Debug.Log($"Economy starts with {economy.Value.StartingCoins} coins.");
                Debug.Log($"Spawn interval is {balance.Value.SpawnIntervalSeconds:0.##} seconds.");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }
    }
}
