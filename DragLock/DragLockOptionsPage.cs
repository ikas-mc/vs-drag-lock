using Microsoft.VisualStudio.Shell;
using System;
using System.ComponentModel;

namespace DragLock
{

    internal sealed class DragLockOptionsPage : DialogPage
    {
        private bool _enableWin32Layer = true;
        private bool _enableWpfLayer = true;

        [Category("Drag Lock")]
        [DisplayName("Enable Win32 Layer")]
        [DefaultValue(true)]
        public bool EnableWin32Layer
        {
            get => _enableWin32Layer;
            set
            {
                if (_enableWin32Layer == value) return;
                _enableWin32Layer = value;
                OptionsChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        [Category("Drag Lock")]
        [DisplayName("Enable WPF Layer")]
        [DefaultValue(true)]
        public bool EnableWpfLayer
        {
            get => _enableWpfLayer;
            set
            {
                if (_enableWpfLayer == value) return;
                _enableWpfLayer = value;
                OptionsChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        public event EventHandler OptionsChanged;

        public DragLockOptions ToOptions()
        {
            return new DragLockOptions
            {
                EnableWin32Layer = _enableWin32Layer,
                EnableWpfLayer = _enableWpfLayer,
            };
        }
    }
}
