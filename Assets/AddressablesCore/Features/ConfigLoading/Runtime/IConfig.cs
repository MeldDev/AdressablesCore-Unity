using UnityEngine;

namespace MeldDev.AddressablesCore
{
    public interface IConfig<out T> where T : ScriptableObject
    {
        T Value { get; }
    }
}
