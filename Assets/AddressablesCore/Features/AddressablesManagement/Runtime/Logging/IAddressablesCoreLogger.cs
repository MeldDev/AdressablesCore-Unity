namespace MeldDev.AddressablesCore
{
    public interface IAddressablesCoreLogger
    {
        bool IsEnabled { get; set; }
        void Log(string message);
        void Warning(string message);
        void Error(string message);
    }
}
