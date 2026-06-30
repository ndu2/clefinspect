using System.Collections.ObjectModel;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using ndu.ClefInspect.Model;
using static ndu.ClefInspect.Model.Configuration;

namespace ndu.ClefInspect.Tests.Model
{
    /// <summary>
    /// Guards the backward-compatibility contract for pin-preset colours in
    /// <c>ClefInspect.defaults.json</c>: a hex string must bind onto the neutral <see cref="ClefColor"/>
    /// (read path, via the type converter the configuration binder uses) and must serialise back to the
    /// WPF-compatible <c>#AARRGGBB</c> form (write path).
    /// </summary>
    [TestClass]
    public class ConfigurationColorTests
    {
        [TestMethod]
        public void PinPresetColor_BindsFromJsonString()
        {
            string path = Path.Combine(Path.GetTempPath(), $"clef-cfg-{Guid.NewGuid():N}.json");
            File.WriteAllText(path,
                "{ \"pinPresets\": [ { \"Name\": \"P1\", \"Color\": \"#4DA84D\", \"Enabled\": true, \"SearchText\": [\"boom\"] } ] }");
            try
            {
                IConfigurationRoot config = new ConfigurationBuilder().AddJsonFile(path).Build();
                ObservableCollection<PinPresetOptions> presets = [];
                config.GetSection(PinPresetOptions.PinPresets).Bind(presets);

                Assert.AreEqual(1, presets.Count);
                Assert.AreEqual("P1", presets[0].Name);
                Assert.IsTrue(presets[0].Enabled);
                Assert.AreEqual(ClefColor.Parse("#4DA84D"), presets[0].Color);
            }
            finally
            {
                File.Delete(path);
            }
        }

        [TestMethod]
        public void PinPresetColor_SerialisesToWpfArgbString()
        {
            JsonSerializerOptions options = new();
            options.Converters.Add(new ClefColorJsonConverter());

            PinPresetOptions preset = new() { Name = "P1", Color = ClefColor.Parse("#4DA84D") };
            string json = JsonSerializer.Serialize(preset, options);

            // SolidColorBrush.ToString() in the WPF build emitted #FF4DA84D; existing configs rely on it.
            StringAssert.Contains(json, "\"#FF4DA84D\"");
        }
    }
}
