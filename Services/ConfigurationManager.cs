using Newtonsoft.Json;
using UIAutoExeNavigator.Models;

namespace UIAutoExeNavigator.Services;

public class ConfigurationManager
{
    public AutomationConfig LoadConfiguration(string jsonPath)
    {
        try
        {
            if (!File.Exists(jsonPath))
            {
                throw new FileNotFoundException($"Configuration file not found: {jsonPath}");
            }

            var jsonContent = File.ReadAllText(jsonPath);
            var config = JsonConvert.DeserializeObject<AutomationConfig>(jsonContent);

            if (config == null)
            {
                throw new InvalidOperationException("Failed to deserialize configuration");
            }

            Console.WriteLine($"✓ Configuration loaded: {jsonPath}");
            Console.WriteLine($"  Application: {Path.GetFileName(config.ExePath)}");
            Console.WriteLine($"  Total Steps: {config.Steps.Count}");

            return config;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"✗ Error loading configuration: {ex.Message}");
            throw;
        }
    }

    public void SaveConfiguration(AutomationConfig config, string jsonPath)
    {
        try
        {
            var jsonContent = JsonConvert.SerializeObject(config, Formatting.Indented);
            File.WriteAllText(jsonPath, jsonContent);
            Console.WriteLine($"✓ Configuration saved: {jsonPath}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"✗ Error saving configuration: {ex.Message}");
            throw;
        }
    }

    public static AutomationConfig CreateSampleConfig()
    {
        return new AutomationConfig
        {
            ExePath = "C:\\Path\\To\\Your\\Application.exe",
            LaunchWaitTimeMs = 3000,
            ReportOutputPath = "AutomationReport.docx",
            Steps = new List<UIStep>
            {
                new()
                {
                    StepNumber = 1,
                    Description = "Click on File menu",
                    Action = "Click",
                    ElementType = "MenuItem",
                    SearchCriteria = new Dictionary<string, string>
                    {
                        { "name", "File" }
                    },
                    TakeScreenshot = true,
                    ScreenshotCaption = "File menu clicked",
                    WaitTimeMs = 500
                },
                new()
                {
                    StepNumber = 2,
                    Description = "Click on New Document",
                    Action = "Click",
                    ElementType = "MenuItem",
                    SearchCriteria = new Dictionary<string, string>
                    {
                        { "name", "New" }
                    },
                    TakeScreenshot = true,
                    ScreenshotCaption = "New Document menu item",
                    WaitTimeMs = 1000
                },
                new()
                {
                    StepNumber = 3,
                    Description = "Type in document",
                    Action = "Type",
                    ElementType = "TextBox",
                    SearchCriteria = new Dictionary<string, string>
                    {
                        { "automationid", "DocumentTextBox" }
                    },
                    InputText = "Hello, World!",
                    TakeScreenshot = true,
                    ScreenshotCaption = "Text entered in document",
                    WaitTimeMs = 500
                }
            }
        };
    }
}
