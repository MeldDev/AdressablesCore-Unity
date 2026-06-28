namespace MeldDev.AddressablesCore.Demo
{
    public readonly struct ConfigLoadReport
    {
        public ConfigLoadReport(string configName, long elapsedMilliseconds)
        {
            ConfigName = configName;
            ElapsedMilliseconds = elapsedMilliseconds;
        }

        public string ConfigName { get; }
        public long ElapsedMilliseconds { get; }
    }
}
