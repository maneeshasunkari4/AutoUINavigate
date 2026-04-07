namespace UIAutoExeNavigator.Models;

public class UIStep
{
    public int StepNumber { get; set; }
    public string Description { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty; // Click, Type, Wait, etc.
    public string ElementType { get; set; } = string.Empty; // Button, TextBox, ComboBox, etc.
    public Dictionary<string, string> SearchCriteria { get; set; } = new();
    public string? InputText { get; set; }
    public int WaitTimeMs { get; set; } = 500;
    public bool TakeScreenshot { get; set; } = true;
    public string? ScreenshotCaption { get; set; }
}

public class AutomationConfig
{
    public string ExePath { get; set; } = string.Empty;
    public int LaunchWaitTimeMs { get; set; } = 3000;
    public List<UIStep> Steps { get; set; } = new();
    public string ReportOutputPath { get; set; } = "AutomationReport.docx";
}
