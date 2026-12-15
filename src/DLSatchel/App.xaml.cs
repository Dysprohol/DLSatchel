using System;
using System.Diagnostics;
using System.IO;
using System.Windows;

namespace DDV_SaveEditor_G
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        private int _unhandledCount;

        /// <summary>%LocalAppData%\DDVSaveEditor\error.log: every unhandled error, with its stack trace.</summary>
        internal static string ErrorLogPath => Path.Combine(
            ErrorLogDirectoryOverride ?? Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DDVSaveEditor"),
            "error.log");

        /// <summary>Tests keep their error log out of the user's profile.</summary>
        internal static string? ErrorLogDirectoryOverride { get; set; }

        /// <summary>Appends an unhandled error to <see cref="ErrorLogPath"/>; returns the path. Never throws.</summary>
        internal static string LogUnhandled(Exception? ex, string where)
        {
            string path = ErrorLogPath;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                File.AppendAllText(path,
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} [{where}] {ex?.GetType().FullName}: {ex?.Message}\n{ex}\n\n");
            }
            catch
            {
                // logging must never become the error that closes the editor
            }
            return path;
        }

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            DarkTitleBar.RegisterForAllWindows();
            this.DispatcherUnhandledException += (s, args) =>
            {
                // Forum, 1.6.5: downloading/adding an item list closed the editor instantly.
                // An error that reaches this handler used to shut the app down at once, so the
                // player saw only a closing window. Now: write it down, say so, stay open -
                // the step that failed shows its own message or reports in the status line.
                // Only if errors keep coming (something is looping) does the editor close.
                int count = ++_unhandledCount;
                Debug.WriteLine($"UNHANDLED: {args.Exception}");
                string log = LogUnhandled(args.Exception, "UI thread");
                args.Handled = true;
                try
                {
                    MessageBox.Show(
                        $"Something went wrong: {args.Exception.Message}\n\n" +
                        (count > 1
                            ? "This keeps happening, so the editor will close now. Nothing was saved by the failed step.\n\n"
                            : "The editor stays open. Nothing was saved by the failed step.\n\n") +
                        $"Details were written to:\n{log}",
                        "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
                catch
                {
                    // even the message box must not crash the crash handler
                }
                if (count > 1) Shutdown(-1);
            };
            AppDomain.CurrentDomain.UnhandledException += (s, args) =>
            {
                var ex = args.ExceptionObject as Exception;
                Debug.WriteLine($"DOMAIN UNHANDLED: {ex}");
                string log = LogUnhandled(ex, "background thread");
                try
                {
                    MessageBox.Show($"Something went wrong: {ex?.Message}\n\nDetails were written to:\n{log}",
                                    "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
                catch
                {
                    // the process is ending either way; the log above is what counts
                }
            };
        }
    }
}
