namespace MeldDev.AddressablesCore
{
    public sealed class NullAddressablesCoreLogger : IAddressablesCoreLogger
    {
        public static readonly NullAddressablesCoreLogger Instance = new();

        private NullAddressablesCoreLogger()
        {
        }

        public bool IsEnabled
        {
            get => false;
            set { }
        }

        public void Log(string message)
        {
        }

        public void Warning(string message)
        {
        }

        public void Error(string message)
        {
        }
    }
}
