using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Media;
using vmPing.Interop;
using vmPing.Views;

namespace vmPing
{
    internal static class Util
    {
        // Safe to call from any thread. Like a message box, it waits until the dialog is closed.
        public static void ShowError(string message)
        {
            if (!Application.Current.Dispatcher.CheckAccess())
            {
                Application.Current.Dispatcher.Invoke(() => ShowError(message));
                return;
            }

            DialogWindow errorWindow = DialogWindow.ErrorWindow(message);
            Window owner = Application.Current.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive && w != errorWindow);
            if (owner != null)
            {
                errorWindow.Owner = owner;
            }
            else
            {
                // There's no window to show it over, such as while vmPing is starting.
                errorWindow.WindowStartupLocation = WindowStartupLocation.CenterScreen;
                errorWindow.ShowInTaskbar = true;
            }
            errorWindow.ShowDialog();
        }

        public static bool IsValidHtmlColor(string htmlColor)
        {
            return Regex.IsMatch(htmlColor, "^#([0-9A-Fa-f]{3}|[0-9A-Fa-f]{6}|[0-9A-Fa-f]{8})$");
        }

        private const int MaxFileNameLength = 100;

        // Device names Windows reserves. A file can't be named one of these, even with an extension.
        private static readonly HashSet<string> s_reservedFileNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "CON", "PRN", "AUX", "NUL",
            "COM0", "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
            "LPT0", "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9"
        };

        // Makes text safe to use as a file name, without the extension. Characters Windows doesn't
        // allow become underscores, a reserved name such as CON gets an underscore in front, and
        // long text is cut short. Returns an empty string for blank text.
        public static string GetSafeFilename(string filename)
        {
            if (string.IsNullOrWhiteSpace(filename))
            {
                return string.Empty;
            }

            string safeName = filename.Trim();
            if (safeName.Length > MaxFileNameLength)
            {
                safeName = safeName.Substring(0, MaxFileNameLength).TrimEnd();
            }

            // The list has < > : " / \ | ? * and the control characters, such as tab.
            foreach (char c in Path.GetInvalidFileNameChars())
            {
                safeName = safeName.Replace(c, '_');
            }

            // Windows goes by the part before the first dot, so "con.txt" and "con .txt" are reserved too.
            int dotIndex = safeName.IndexOf('.');
            string baseName = dotIndex < 0 ? safeName : safeName.Substring(0, dotIndex).TrimEnd();
            if (s_reservedFileNames.Contains(baseName))
            {
                safeName = "_" + safeName;
            }

            return safeName;
        }

        // Centers a window over the main window without making it an owned window.
        // The window is kept inside the work area of the main window's monitor.
        // Call before the window is shown.
        public static void CenterOverMainWindow(Window window)
        {
            Window mainWindow = Application.Current.MainWindow;

            // Use the center of the screen when the main window is hidden or minimized.
            if (mainWindow == null || !mainWindow.IsVisible || mainWindow.WindowState == WindowState.Minimized)
            {
                window.WindowStartupLocation = WindowStartupLocation.CenterScreen;
                return;
            }

            // A maximized window fills the work area. Left and Top can't be used
            // because they hold the restored position while maximized.
            Rect workArea = NativeMethods.GetWorkArea(mainWindow);
            Rect bounds = mainWindow.WindowState == WindowState.Maximized
                ? workArea
                : new Rect(mainWindow.Left, mainWindow.Top, mainWindow.ActualWidth, mainWindow.ActualHeight);

            double left = bounds.Left + (bounds.Width - window.Width) / 2;
            double top = bounds.Top + (bounds.Height - window.Height) / 2;

            // Move the window back if it would go past an edge of the work area.
            left = Math.Max(workArea.Left, Math.Min(left, workArea.Right - window.Width));
            top = Math.Max(workArea.Top, Math.Min(top, workArea.Bottom - window.Height));

            window.WindowStartupLocation = WindowStartupLocation.Manual;
            window.Left = left;
            window.Top = top;
        }

        public static IEnumerable<Visual> GetChildren(this Visual parent, bool recurse = true)
        {
            if (parent == null)
            {
                yield break;
            }

            int count = VisualTreeHelper.GetChildrenCount(parent);
            for (int i = 0; i < count; i++)
            {
                // Retrieve child visual at specified index value.
                if (VisualTreeHelper.GetChild(parent, i) is Visual child)
                {
                    yield return child;

                    if (recurse)
                    {
                        foreach (Visual grandChild in child.GetChildren(true))
                        {
                            yield return grandChild;
                        }
                    }
                }
            }
        }
    }
}
