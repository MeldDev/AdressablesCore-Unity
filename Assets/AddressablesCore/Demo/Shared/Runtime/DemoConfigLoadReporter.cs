using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;

namespace MeldDev.AddressablesCore.Demo
{
    public static class DemoConfigLoadReporter
    {
        public static async Task<IReadOnlyList<ConfigLoadReport>> LoadWithReportAsync(
            IAddressablesLoader addressablesLoader,
            IAddressableConfigProvider configProvider,
            params Type[] configTypes)
        {
            if (addressablesLoader == null)
                throw new ArgumentNullException(nameof(addressablesLoader));

            if (configProvider == null)
                throw new ArgumentNullException(nameof(configProvider));

            if (configTypes == null)
                throw new ArgumentNullException(nameof(configTypes));

            var reports = new List<ConfigLoadReport>(configTypes.Length + 1);
            var initializationStopwatch = Stopwatch.StartNew();
            await addressablesLoader.InitializeAsync();
            initializationStopwatch.Stop();
            reports.Add(new ConfigLoadReport("Addressables initialization", initializationStopwatch.ElapsedMilliseconds));

            foreach (var configType in configTypes)
            {
                if (!typeof(ScriptableObject).IsAssignableFrom(configType))
                    throw new InvalidOperationException($"Config type '{configType.FullName}' must inherit ScriptableObject.");

                var stopwatch = Stopwatch.StartNew();
                await LoadByTypeAsync(configProvider, configType);
                stopwatch.Stop();

                reports.Add(new ConfigLoadReport(configType.Name, stopwatch.ElapsedMilliseconds));
            }

            return reports;
        }

        private static Task LoadByTypeAsync(IAddressableConfigProvider configProvider, Type configType)
        {
            var method = typeof(IAddressableConfigProvider)
                .GetMethod(nameof(IAddressableConfigProvider.LoadAsync))
                ?.MakeGenericMethod(configType);

            if (method == null)
                throw new MissingMethodException(nameof(IAddressableConfigProvider), nameof(IAddressableConfigProvider.LoadAsync));

            try
            {
                return (Task)method.Invoke(configProvider, Array.Empty<object>());
            }
            catch (TargetInvocationException exception) when (exception.InnerException != null)
            {
                throw exception.InnerException;
            }
        }
    }
}
