using System;
using UnityEngine;

namespace MeldDev.AddressablesCore
{
    public sealed class ConfigRef<T> : IConfig<T> where T : ScriptableObject
    {
        private readonly IAddressableConfigProvider _provider;

        public ConfigRef(IAddressableConfigProvider provider)
        {
            _provider = provider ?? throw new ArgumentNullException(nameof(provider));
        }

        public T Value => _provider.GetLoaded<T>();
    }
}
