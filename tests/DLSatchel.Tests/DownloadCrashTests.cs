using System;
using System.IO;
using System.Runtime.CompilerServices;
using DDV_SaveEditor_G;
using Xunit;

namespace DDV.SaveEditor.Tests
{
    /// <summary>
    /// Forum, 1.6.5: "it just instantly closes when I try to add a source. Every time it tries to
    /// download the sources lists it just instantly closes." The download engine itself never throws
    /// (SourceDownloader returns a result), so the close came from the UI around it reaching the
    /// app-wide handler, which shut the editor down. These tests pin the guards that keep a failed
    /// step from closing the editor, and the error log that says what actually failed.
    /// </summary>
    public class DownloadCrashTests
    {
        [Fact]
        public void UnhandledError_IsWrittenToTheLog_WithItsStackTrace()
        {
            string dir = Path.Combine(Path.GetTempPath(), "ddv-errorlog-" + Path.GetRandomFileName());
            App.ErrorLogDirectoryOverride = dir;
            try
            {
                Exception caught;
                try { throw new InvalidOperationException("download blew up"); }
                catch (Exception ex) { caught = ex; }

                string path = App.LogUnhandled(caught, "UI thread");

                Assert.Equal(Path.Combine(dir, "error.log"), path);
                string text = File.ReadAllText(path);
                Assert.Contains("UI thread", text);
                Assert.Contains("System.InvalidOperationException: download blew up", text);
                Assert.Contains("DownloadCrashTests", text);   // stack trace, not just the message
            }
            finally
            {
                App.ErrorLogDirectoryOverride = null;
                if (Directory.Exists(dir)) Directory.Delete(dir, recursive: true);
            }
        }

        [Fact]
        public void Logging_NeverThrows_EvenWhenTheLogFolderCannotBeCreated()
        {
            string file = Path.Combine(Path.GetTempPath(), "ddv-errorlog-file-" + Path.GetRandomFileName());
            File.WriteAllText(file, "not a folder");
            App.ErrorLogDirectoryOverride = file;   // CreateDirectory under a file must fail quietly
            try
            {
                string path = App.LogUnhandled(new IOException("nope"), "UI thread");
                Assert.EndsWith("error.log", path);
            }
            finally
            {
                App.ErrorLogDirectoryOverride = null;
                File.Delete(file);
            }
        }

        /* ================================================================= */
        /*  The guards themselves (same source check DataGridSortingTests   */
        /*  uses for the app-wide DataGrid style).                          */
        /* ================================================================= */

        private static string RepoRoot([CallerFilePath] string here = "") =>
            Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here)!, "..", ".."));

        private static string Slice(string file, string fromMarker, string toMarker)
        {
            string text = File.ReadAllText(file);
            int from = text.IndexOf(fromMarker, StringComparison.Ordinal);
            Assert.True(from >= 0, $"marker not found in {file}: {fromMarker}");
            int to = text.IndexOf(toMarker, from + fromMarker.Length, StringComparison.Ordinal);
            return to < 0 ? text[from..] : text[from..to];
        }

        [Fact]
        public void SourcesWindow_AddFileAndOpening_AreGuarded()
        {
            string file = Path.Combine(RepoRoot(), "src", "DLSatchel", "Views", "SourcesWindow.xaml.cs");

            string loaded = Slice(file, "SourcesWindow_Loaded", "RefreshAsync()");
            Assert.Contains("GuardAsync", loaded);

            string addFile = Slice(file, "BtnAddFile_Click", "BtnReplaceFile_Click");
            Assert.Contains("GuardAsync", addFile);

            string replaceFile = Slice(file, "BtnReplaceFile_Click", "PickAndLoadAsync(string title");
            Assert.Contains("GuardAsync", replaceFile);

            // RefreshAsync used to run outside PickAndLoadAsync's try: a failure there closed the editor.
            string pick = Slice(file, "PickAndLoadAsync(string title", "CurrentConfig()");
            Assert.Contains("SetBusy(true", pick);
            Assert.True(pick.IndexOf("finally", StringComparison.Ordinal) <
                        pick.IndexOf("await RefreshAsync()", StringComparison.Ordinal),
                        "RefreshAsync must run after the guarded load, not inside its try");
        }

        [Fact]
        public void MainWindow_AfterSourcesDialog_RefreshingIsGuarded()
        {
            string file = Path.Combine(RepoRoot(), "src", "DLSatchel", "Views", "MainWindow.xaml.cs");

            // After the Sources dialog closes, ApplyCatalogTable ran unguarded: any failure
            // there (e.g. with a save open) closed the whole editor right after adding a source.
            string sources = Slice(file, "private void Sources_Click", "private async Task LoadConfiguredDatabaseAsync");
            int tryAt = sources.IndexOf("try", StringComparison.Ordinal);
            int applyAt = sources.IndexOf("ApplyCatalogTable(table)", StringComparison.Ordinal);
            int catchAt = sources.IndexOf("catch", StringComparison.Ordinal);
            Assert.True(0 <= tryAt && tryAt < applyAt && applyAt < catchAt,
                        "Sources_Click must refresh the main window inside try/catch");

            string loadedBody = Slice(file, "MainWindow_Loaded", "Loads the configured lists");
            Assert.Contains("catch", loadedBody);
            Assert.Contains("OfferFirstDownloadAsync", loadedBody);
            Assert.Contains("CheckListsAtStartAsync", loadedBody);
        }

        [Fact]
        public void DownloadProgress_CannotThrowOutOfItsCallback()
        {
            // Progress<T> callbacks run outside the awaited task; a failure there used to reach
            // the app-wide handler mid-download.
            string sources = File.ReadAllText(Path.Combine(RepoRoot(), "src", "DLSatchel", "Views", "SourcesWindow.xaml.cs"));
            string lists = File.ReadAllText(Path.Combine(RepoRoot(), "src", "DLSatchel", "Views", "MainWindow.Lists.cs"));
            Assert.Contains("List download progress failed", sources);
            Assert.Contains("List download progress failed", lists);
        }

        [Fact]
        public void AppWideHandler_LogsStaysOpenOnceAndOnlyThenCloses()
        {
            string file = Path.Combine(RepoRoot(), "src", "DLSatchel", "App.xaml.cs");
            string text = File.ReadAllText(file);

            Assert.Contains("error.log", text);
            Assert.Contains("args.Handled = true", text);
            Assert.Contains("count > 1", text);

            int handledAt = text.IndexOf("args.Handled = true", StringComparison.Ordinal);
            int shutdownAt = text.IndexOf("Shutdown(-1)", StringComparison.Ordinal);
            Assert.True(handledAt >= 0 && shutdownAt > handledAt,
                        "the editor must stay open on the first unhandled error");
        }
    }
}
