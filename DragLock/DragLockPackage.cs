using Microsoft.VisualStudio;
using Microsoft.VisualStudio.Shell;
using System;
using System.Runtime.InteropServices;
using System.Threading;
using Task = System.Threading.Tasks.Task;

namespace DragLock
{
    [PackageRegistration(UseManagedResourcesOnly = true, AllowsBackgroundLoading = true)]
    [Guid(DragLockPackage.PackageGuidString)]
    [ProvideAutoLoad(VSConstants.UICONTEXT.ShellInitialized_string, PackageAutoLoadFlags.BackgroundLoad)]
    [ProvideOptionPage(typeof(DragLockOptionsPage), "Drag Lock", "General", 0, 0, true)]
    public sealed class DragLockPackage : AsyncPackage
    {
        public const string PackageGuidString = "62ad7093-17fb-4c27-902b-020b38a42392";

        private DragLockService _dragLockService;
        private DragLockOptionsPage _optionsPage;

        protected override async Task InitializeAsync(CancellationToken cancellationToken, IProgress<ServiceProgressData> progress)
        {
            await this.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);

            _optionsPage = (DragLockOptionsPage)GetDialogPage(typeof(DragLockOptionsPage));

            _dragLockService = new DragLockService
            {
                Options = _optionsPage.ToOptions()
            };
            _dragLockService.Install();

            _optionsPage.OptionsChanged += OnOptionsChanged;
        }

        private void OnOptionsChanged(object sender, EventArgs e)
        {
            if (_dragLockService != null)
                _dragLockService.Options = _optionsPage.ToOptions();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_optionsPage != null)
                    _optionsPage.OptionsChanged -= OnOptionsChanged;

                _dragLockService?.Dispose();
                _dragLockService = null;
            }
            base.Dispose(disposing);
        }
    }
}
