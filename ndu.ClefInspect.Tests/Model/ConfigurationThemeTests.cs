using Microsoft.Extensions.Configuration;
using static ndu.ClefInspect.Model.Configuration;

namespace ndu.ClefInspect.Tests.Model
{
    [TestClass]
    public class ConfigurationThemeTests
    {
        [TestMethod]
        public void Theme_DefaultsToSystem()
        {
            Assert.AreEqual("System", new ViewSettingsOptions().Theme);
        }

        [TestMethod]
        public void Theme_BindsFromJsonString()
        {
            string path = Path.Combine(Path.GetTempPath(), $"clef-cfg-{Guid.NewGuid():N}.json");
            File.WriteAllText(path, "{ \"viewSettings\": { \"Theme\": \"Dark\" } }");
            try
            {
                IConfigurationRoot config = new ConfigurationBuilder().AddJsonFile(path).Build();
                ViewSettingsOptions viewSettings = new();
                config.GetSection(ViewSettingsOptions.ViewSettings).Bind(viewSettings);

                Assert.AreEqual("Dark", viewSettings.Theme);
            }
            finally
            {
                File.Delete(path);
            }
        }
    }
}
