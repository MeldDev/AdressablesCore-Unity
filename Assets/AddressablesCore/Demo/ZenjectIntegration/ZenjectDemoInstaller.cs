using Zenject;

namespace MeldDev.AddressablesCore.Demo.ZenjectIntegration
{
    public class ZenjectDemoInstaller : MonoInstaller
    {
        public override void InstallBindings()
        {
            Container.BindInterfacesTo<ZenjectDemoConsumer>().AsSingle();
        }
    }
}
