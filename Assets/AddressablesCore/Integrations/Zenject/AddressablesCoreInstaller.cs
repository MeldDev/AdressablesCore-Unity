using System;
using System.Collections.Generic;
using MeldDev.AddressablesCore.Configs;
using UnityEngine;
using Zenject;

namespace MeldDev.AddressablesCore.ZenjectIntegration
{
    public sealed class AddressablesCoreInstaller : MonoInstaller
    {
        [SerializeField] private AddressableConfigsCatalog _catalog;
        [SerializeField] private bool _showConsoleLogs;
        [SerializeField] private List<ConfigTypeReference> _preloadedConfigTypes = new();

        public override void InstallBindings()
        {
            if (_catalog == null)
                throw new InvalidOperationException($"{nameof(AddressablesCoreInstaller)} requires an {nameof(AddressableConfigsCatalog)}.");

            var logger = new UnityConsoleAddressablesCoreLogger(_showConsoleLogs);
            Container.Bind<IAddressablesCoreLogger>().FromInstance(logger).AsSingle();
            Container.Bind<IAddressablesLoader>().To<AddressablesLoader>().AsSingle();
            Container.Bind<IAddressableAssetProvider>().To<AddressableAssetProvider>().AsSingle();
            Container.BindInstance(_catalog).AsSingle();
            Container.Bind<IAddressableConfigProvider>().To<AddressableConfigProvider>().AsSingle();

            var resolvedTypes = ResolveConfigTypes();
            Container.Bind<IConfigsPreloader>()
                .FromMethod(context => new ConfigPreloader(
                    context.Container.Resolve<IAddressableConfigProvider>(),
                    resolvedTypes,
                    context.Container.Resolve<IAddressablesCoreLogger>()))
                .AsSingle();

            foreach (var configType in resolvedTypes)
                BindConfigRef(configType);
        }

        private IReadOnlyList<Type> ResolveConfigTypes()
        {
            var result = new List<Type>();
            var uniqueTypes = new HashSet<Type>();

            foreach (var reference in _preloadedConfigTypes)
            {
                var type = reference.Resolve();
                if (type != null && uniqueTypes.Add(type))
                    result.Add(type);
            }

            return result;
        }

        private void BindConfigRef(Type configType)
        {
            var contractType = typeof(IConfig<>).MakeGenericType(configType);
            var implementationType = typeof(ConfigRef<>).MakeGenericType(configType);
            Container.Bind(contractType).To(implementationType).AsSingle();
        }

        [Serializable]
        private sealed class ConfigTypeReference
        {
            [SerializeField] private ScriptableObject _configAsset;
            [SerializeField] private string _assemblyQualifiedName;

            public Type Resolve()
            {
                return string.IsNullOrEmpty(_assemblyQualifiedName)
                    ? null
                    : Type.GetType(_assemblyQualifiedName);
            }

#if UNITY_EDITOR
            public void RefreshType()
            {
                if (_configAsset != null)
                    _assemblyQualifiedName = _configAsset.GetType().AssemblyQualifiedName;
            }
#endif
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            foreach (var reference in _preloadedConfigTypes)
                reference?.RefreshType();
        }
#endif
    }
}
