using CMS;
using CMS.Base;
using CMS.Core;
using Core;
using Core.Installers;
using Microsoft.Extensions.DependencyInjection;

[assembly: RegisterModule(typeof(BaselineCoreModule))]

namespace Core
{
    public class BaselineCoreModule : Module
    {
        private IServiceProvider? _services = null;
        private BaselineModuleInstaller? _installer = null;

        public BaselineCoreModule() : base("BaselineCoreModule")
        {

        }

        protected override void OnInit(ModuleInitParameters parameters)
        {
            ApplicationEvents.Initialized.Execute += Initialized_Execute;
            _services = parameters.Services;

            _installer = _services.GetService<BaselineModuleInstaller>();

            base.OnInit();
        }

        private void Initialized_Execute(object? sender, EventArgs e)
        {
            if (_installer != null) {
                _installer?.Install();
            }
        }


    }
}
