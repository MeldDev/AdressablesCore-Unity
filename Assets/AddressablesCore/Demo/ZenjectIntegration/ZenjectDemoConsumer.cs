using MeldDev.AddressablesCore.Demo;
using UnityEngine;
using Zenject;

namespace MeldDev.AddressablesCore.Demo.ZenjectIntegration
{
    public class ZenjectDemoConsumer : IInitializable
    {
        private readonly IAddressablesLoader _addressablesLoader;
        private readonly IAddressableConfigProvider _configProvider;
        private readonly IConfig<DemoEconomyConfig> _economyConfig;
        private readonly IConfig<DemoBalanceConfig> _balanceConfig;

        public ZenjectDemoConsumer(
            IAddressablesLoader addressablesLoader,
            IAddressableConfigProvider configProvider,
            IConfig<DemoEconomyConfig> economyConfig,
            IConfig<DemoBalanceConfig> balanceConfig)
        {
            _addressablesLoader = addressablesLoader;
            _configProvider = configProvider;
            _economyConfig = economyConfig;
            _balanceConfig = balanceConfig;
        }

        public async void Initialize()
        {
            var reports = await DemoConfigLoadReporter.LoadWithReportAsync(
                _addressablesLoader,
                _configProvider,
                typeof(DemoEconomyConfig),
                typeof(DemoBalanceConfig));

            ConfigLoadReportView.CreateDefault().Show(reports);

            Debug.Log($"[Zenject demo] Starting coins: {_economyConfig.Value.StartingCoins}");
            Debug.Log($"[Zenject demo] Max active items: {_balanceConfig.Value.MaxActiveItems}");
        }
    }
}
