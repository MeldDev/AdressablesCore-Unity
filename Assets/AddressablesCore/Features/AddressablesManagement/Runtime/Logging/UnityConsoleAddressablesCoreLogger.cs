using UnityEngine;

namespace MeldDev.AddressablesCore
{
    public sealed class UnityConsoleAddressablesCoreLogger : IAddressablesCoreLogger
    {
        public UnityConsoleAddressablesCoreLogger(bool isEnabled = false)
        {
            IsEnabled = isEnabled;
        }

        public bool IsEnabled { get; set; }

        public void Log(string message)
        {
            if (IsEnabled)
                Debug.Log(Format(message));
        }

        public void Warning(string message)
        {
            if (IsEnabled)
                Debug.LogWarning(Format(message));
        }

        public void Error(string message)
        {
            if (IsEnabled)
                Debug.LogError(Format(message));
        }

        private static string Format(string message)
        {
            return $"[MeldDev.AddressablesCore] {message}";
        }
    }
}
