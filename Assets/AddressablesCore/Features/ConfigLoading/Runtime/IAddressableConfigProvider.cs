using System.Threading.Tasks;
using UnityEngine;

namespace MeldDev.AddressablesCore
{
    public interface IAddressableConfigProvider
    {
        Task<T> LoadAsync<T>() where T : ScriptableObject;
        T GetLoaded<T>() where T : ScriptableObject;
        bool IsLoaded<T>() where T : ScriptableObject;
    }
}
