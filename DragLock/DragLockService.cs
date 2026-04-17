using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using Microsoft.VisualStudio.Shell;

namespace DragLock
{
    /// <summary>
    /// Prevents Visual Studio tool windows (panels) from being dragged.
    /// Covers two scenarios:
    ///   1. Floating tool windows — intercepts WM_NCLBUTTONDOWN(HTCAPTION) and SC_MOVE via a Win32 message filter.
    ///   2. Docked panel tabs — releases the VS Shell drag element's mouse capture via WPF mouse capture events.
    /// Both layers can be toggled independently via <see cref="DragLockOptions"/> and support hot-switching at runtime.
    /// </summary>
    internal sealed class DragLockService : IDisposable
    {
        // Win32 message constants
        private const int WM_NCLBUTTONDOWN = 0x00A1;
        private const int WM_SYSCOMMAND    = 0x0112;
        private const int HTCAPTION        = 2;
        private const int SC_MOVE          = 0xF010;

        private bool _installed;

        /// <summary>
        /// Currently active options. Can be replaced at runtime for hot-switching — assign directly; thread-safe (single UI thread read/write).
        /// </summary>
        public DragLockOptions Options { get; set; } = new DragLockOptions();

        /// <summary>Installs the interception hooks. Must be called on the UI thread.</summary>
        public void Install()
        {
            if (_installed) return;
            _installed = true;

            // Win32 layer: filter non-client area mouse messages to block dragging of floating tool window title bars
            ComponentDispatcher.ThreadFilterMessage += OnThreadFilterMessage;

            // WPF layer: listen for global mouse capture to block docked panel tab dragging
            // RegisterClassHandler is registered only once (class-level, cannot be unregistered); behavior is controlled via Options
            EventManager.RegisterClassHandler(
                typeof(UIElement),
                Mouse.GotMouseCaptureEvent,
                new MouseEventHandler(OnGotMouseCapture),
                handledEventsToo: true);
        }

        // ── Win32 message filtering ────────────────────────────────────────────

        private void OnThreadFilterMessage(ref MSG msg, ref bool handled)
        {
            if (handled || !Options.EnableWin32Layer) return;

            // Intercept left mouse button press on the title bar (starting point of floating window drag)
            if (msg.message == WM_NCLBUTTONDOWN && (int)msg.wParam == HTCAPTION)
            {
                handled = true;
                return;
            }

            // Intercept keyboard-triggered window move (Alt+Space → Move)
            if (msg.message == WM_SYSCOMMAND && ((int)msg.wParam & 0xFFF0) == SC_MOVE)
            {
                handled = true;
            }
        }

        // ── WPF mouse capture interception ──────────────────────────────────────

        private void OnGotMouseCapture(object sender, MouseEventArgs e)
        {
            if (!Options.EnableWpfLayer) return;

            if (!(e.OriginalSource is DependencyObject captured)) return;

            var typeName = captured.GetType().FullName ?? string.Empty;

            if (IsVsDockingDragElement(typeName))
            {
                // Release capture asynchronously to avoid re-entrancy inside the capture event
                Application.Current?.Dispatcher.InvokeAsync(() =>
                {
                    if (Mouse.Captured != null)
                        Mouse.Capture(null);
                });
            }
        }

        /// <summary>
        /// Determines whether an element is a VS Shell docking drag-related control.
        /// VS docking drag elements reside in the Microsoft.VisualStudio.PlatformUI namespace
        /// and their type names typically contain the keywords Drag, Float, or Tab.
        /// </summary>
        private static bool IsVsDockingDragElement(string typeName)
        {
            if (!typeName.StartsWith("Microsoft.VisualStudio.PlatformUI", StringComparison.Ordinal))
                return false;

            return typeName.IndexOf("Drag",  StringComparison.Ordinal) >= 0
                || typeName.IndexOf("Float", StringComparison.Ordinal) >= 0
                || typeName.IndexOf("Tab",   StringComparison.Ordinal) >= 0;
        }

        // ── IDisposable ─────────────────────────────────────────────────────────

        public void Dispose()
        {
            if (!_installed) return;
            _installed = false;

            // EventManager.RegisterClassHandler cannot be unregistered; actual behavior is disabled via Options
            ComponentDispatcher.ThreadFilterMessage -= OnThreadFilterMessage;
        }
    }
}
