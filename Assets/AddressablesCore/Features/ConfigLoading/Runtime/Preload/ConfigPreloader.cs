using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

namespace MeldDev.AddressablesCore.Configs
{
    public sealed class ConfigPreloader : IConfigsPreloader
    {
        private readonly IAddressableConfigProvider _configProvider;
        private readonly IReadOnlyList<Type> _configTypes;
        private readonly IAddressablesCoreLogger _logger;

        public ConfigPreloader(
            IAddressableConfigProvider configProvider,
            IEnumerable<Type> configTypes,
            IAddressablesCoreLogger logger = null)
        {
            _configProvider = configProvider ?? throw new ArgumentNullException(nameof(configProvider));
            _configTypes = configTypes?.ToArray() ?? throw new ArgumentNullException(nameof(configTypes));
            _logger = logger ?? NullAddressablesCoreLogger.Instance;
        }

        public Task PreloadAsync()
        {
            EnsureNoDuplicateTypes();

            var loadTasks = new List<Task>(_configTypes.Count);

            foreach (var configType in _configTypes)
            {
                if (!typeof(ScriptableObject).IsAssignableFrom(configType))
                    throw new InvalidOperationException($"Config type '{configType.FullName}' must inherit ScriptableObject.");

                _logger.Log($"Preloading config '{configType.Name}'.");
                loadTasks.Add(LoadByTypeAsync(configType));
            }

            return Task.WhenAll(loadTasks);
        }

        private void EnsureNoDuplicateTypes()
        {
            var duplicatedTypes = _configTypes
                .GroupBy(type => type)
                .Where(group => group.Count() > 1)
                .Select(group => group.Key.FullName)
                .ToArray();

            if (duplicatedTypes.Length == 0)
                return;

            throw new InvalidOperationException(
                $"Config preload list contains duplicated types: {string.Join(", ", duplicatedTypes)}.");
        }

        private Task LoadByTypeAsync(Type configType)
        {
            var method = typeof(IAddressableConfigProvider)
                .GetMethod(nameof(IAddressableConfigProvider.LoadAsync))
                ?.MakeGenericMethod(configType);

            if (method == null)
                throw new MissingMethodException(nameof(IAddressableConfigProvider), nameof(IAddressableConfigProvider.LoadAsync));

            return (Task)method.Invoke(_configProvider, Array.Empty<object>());
        }
    }
}
