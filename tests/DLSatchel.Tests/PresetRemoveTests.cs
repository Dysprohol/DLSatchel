using System.IO;
using System.Runtime.CompilerServices;
using DDV_SaveEditor_G.Modules;
using Newtonsoft.Json.Linq;
using Xunit;

namespace DDV.SaveEditor.Tests
{
    /// <summary>GitHub issue #1: some presets break saves, so the editor can take them out again.</summary>
    public class PresetRemoveTests
    {
        private static JObject Save() => JObject.Parse(
            "{\"Player\":{\"PremadeDecorationPresets\":{\"DecorationPresets\":[2050500001,2050500002,2050500003],\"Favorites\":[2050500002,2050500003]}}}");

        private static long[] List(JObject save, string key) =>
            ((JArray)save["Player"]!["PremadeDecorationPresets"]![key]!).ToObject<long[]>()!;

        [Fact]
        public void Remove_TakesThePresetOutOfTheListAndTheFavourites()
        {
            var save = Save();
            Assert.Equal(2, PresetModule.Remove(save, new long[] { 2050500002, 2050500003 }));
            Assert.Equal(new long[] { 2050500001 }, List(save, "DecorationPresets"));
            Assert.Empty(List(save, "Favorites"));
        }

        [Fact]
        public void Remove_LeavesOtherPresetsAndIgnoresUnknownIds()
        {
            var save = Save();
            Assert.Equal(0, PresetModule.Remove(save, new long[] { 999 }));
            Assert.Equal(new long[] { 2050500001, 2050500002, 2050500003 }, List(save, "DecorationPresets"));
            Assert.Equal(new long[] { 2050500002, 2050500003 }, List(save, "Favorites"));
        }

        [Fact]
        public void Remove_WithoutAPresetListChangesNothing()
        {
            var save = JObject.Parse("{\"Player\":{}}");
            Assert.Equal(0, PresetModule.Remove(save, new long[] { 2050500001 }));
            Assert.Equal("{\"Player\":{}}", save.ToString(Newtonsoft.Json.Formatting.None));
        }

        [Fact]
        public void PresetsTab_AllowsRemoveSelected()
        {
            string code = File.ReadAllText(Path.Combine(RepoRoot(), "src", "DLSatchel", "Views", "MainWindow.xaml.cs"));
            Assert.DoesNotContain("Presets can be added, but not removed", code);
            Assert.Contains("CurrentTab is not (\"Tools\" or \"Mounts\")", code);
        }

        private static string RepoRoot([CallerFilePath] string here = "") =>
            Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here)!, "..", ".."));
    }
}
