# UI Automation Navigator

A comprehensive Windows desktop application automation tool that uses FlaUI to automate UI interactions and generates detailed Word reports with screenshots.

## Features

✅ **Application Launcher** - Launch any Windows .exe with customizable wait times
✅ **FlaUI Integration** - Use UIA3 to find and interact with UI elements
✅ **Multiple Actions** - Click, Type, DoubleClick, RightClick, Wait actions
✅ **Screenshot Capture** - Automatic screenshots after each step
✅ **Word Reports** - Generate professional .docx reports with embedded screenshots
✅ **JSON Configuration** - Define automation steps in JSON format
✅ **Error Handling** - Robust error handling with detailed logging

## Requirements

- .NET 10.0 or higher
- Windows OS (for FlaUI/UIA3)
- Visual Studio 2026 or later (recommended)

## NuGet Packages

The following packages are automatically included:

```xml
<PackageReference Include="FlaUI.Core" Version="4.0.1" />
<PackageReference Include="FlaUI.UIA3" Version="4.0.1" />
<PackageReference Include="Newtonsoft.Json" Version="13.0.3" />
<PackageReference Include="Xceed.Words.NET" Version="2.7.1" />
```

## Installation & Setup

### 1. Clone or Open the Project
```bash
cd UIAutoExeNavigator
```

### 2. Restore NuGet Packages
```bash
dotnet restore
```

### 3. Build the Project
```bash
dotnet build
```

## Usage

### Quick Start

```bash
dotnet run
```

The application will prompt you for:
1. **EXE Path**: Full path to the Windows application you want to automate
2. **Configuration Option**: 
   - Load existing JSON configuration file
   - Generate a sample configuration file

### Create Your Automation Steps

Create a JSON file with your automation steps (e.g., `my_automation.json`):

```json
{
  "exePath": "C:\\Path\\To\\Your\\Application.exe",
  "launchWaitTimeMs": 3000,
  "reportOutputPath": "AutomationReport.docx",
  "steps": [
    {
      "stepNumber": 1,
      "description": "Click OK button",
      "action": "Click",
      "elementType": "Button",
      "searchCriteria": {
        "name": "OK"
      },
      "waitTimeMs": 500,
      "takeScreenshot": true,
      "screenshotCaption": "Step 1: OK button clicked"
    },
    {
      "stepNumber": 2,
      "description": "Enter username",
      "action": "Type",
      "elementType": "TextBox",
      "searchCriteria": {
        "automationId": "UsernameTextBox"
      },
      "inputText": "TestUser",
      "waitTimeMs": 500,
      "takeScreenshot": true,
      "screenshotCaption": "Step 2: Username entered"
    }
  ]
}
```

### Configuration Options

#### AutomationConfig Properties

| Property | Type | Description |
|----------|------|-------------|
| `exePath` | string | Full path to the executable to automate |
| `launchWaitTimeMs` | int | Wait time (ms) after launching app |
| `reportOutputPath` | string | Output path for the generated .docx report |
| `steps` | List<UIStep> | List of automation steps |

#### UIStep Properties

| Property | Type | Default | Description |
|----------|------|---------|-------------|
| `stepNumber` | int | - | Sequential step number |
| `description` | string | - | Human-readable step description |
| `action` | string | - | Action to perform (Click, Type, Wait, DoubleClick, RightClick) |
| `elementType` | string | - | Type of UI element (Button, TextBox, MenuItem, etc.) |
| `searchCriteria` | Dictionary | {} | Key-value pairs to find element (name, automationId, className, controlType) |
| `inputText` | string? | null | Text to type (for Type action) |
| `waitTimeMs` | int | 500 | Wait time after action (ms) |
| `takeScreenshot` | bool | true | Whether to capture screenshot after step |
| `screenshotCaption` | string? | - | Caption for the screenshot in report |

### Search Criteria

Find UI elements using these criteria:

```json
"searchCriteria": {
  "name": "Button Text or Label",
  "automationId": "ControlId",
  "className": "WindowClassName",
  "controlType": "Button"
}
```

### Supported Actions

- **Click** - Single click on an element
- **Type** - Enter text into a text field
- **DoubleClick** - Double-click on an element
- **RightClick** - Right-click on an element
- **Wait** - Wait for specified duration (uses `waitTimeMs`)

## Example Workflow

### Test Notepad Application

1. **Run the application**:
   ```bash
   dotnet run
   ```

2. **Enter EXE path**:
   ```
   C:\Windows\notepad.exe
   ```

3. **Choose to generate sample configuration**

4. **Edit `sample_automation_steps.json`** with your steps

5. **Re-run** and select option 1 to load your configuration

### Output

The application generates:

- **Screenshots Folder**: `Screenshots/` containing all captured images
- **Word Report**: `AutomationReport.docx` with:
  - Execution status (SUCCESS/FAILED)
  - Test metadata (start time, duration, etc.)
  - All screenshots with captions
  - Summary statistics

## Advanced Features

### Finding Elements Using UI Automation Inspect

Use **Accessibility Insights** or **UI Automation Inspect** (part of Windows SDK) to find element properties:

1. Download and install **Accessibility Insights for Windows**
2. Point to elements in your application
3. Note the properties (Name, AutomationId, ClassName)
4. Use these values in your JSON configuration

### Debugging Steps

To debug which elements are available:

```csharp
// Modify UIAutomationEngine to enumerate all elements
var allElements = automationEngine.FindAllElements("*", new Dictionary<string, string>());
foreach (var elem in allElements)
{
    Console.WriteLine($"Name: {elem.Name}, Id: {elem.AutomationId}");
}
```

## Troubleshooting

### "Element not found"
- Verify the search criteria match the actual element properties
- Increase `launchWaitTimeMs` if the application takes time to load
- Use UI Automation Inspect to identify correct element properties

### "Application launched but main window not found"
- Some applications may have delayed window creation
- Increase `launchWaitTimeMs` in your configuration

### "Screenshot not embedding in report"
- Ensure screenshot files are saved before report generation
- Verify file permissions in the Screenshots folder

### NuGet Package Installation Issues
```bash
dotnet restore --no-cache
```

## Project Structure

```
UIAutoExeNavigator/
├── Models/
│   └── UIStep.cs              # Data models for automation config
├── Services/
│   ├── UIAutomationEngine.cs   # FlaUI wrapper for automation
│   ├── ScreenshotManager.cs    # Screenshot capture utility
│   ├── WordReportGenerator.cs  # Word report generation
│   └── ConfigurationManager.cs # JSON configuration handling
├── Program.cs                  # Main entry point
├── UIAutoExeNavigator.csproj   # Project file with NuGet packages
└── sample_automation_steps.json # Example configuration
```

## Key Classes

### UIAutomationEngine
Handles application launching and UI element interaction using FlaUI.

```csharp
var engine = new UIAutomationEngine(screenshotManager);
engine.LaunchApplication("app.exe", 3000);
engine.ExecuteStep(uiStep);
```

### ScreenshotManager
Captures and manages screenshots.

```csharp
var manager = new ScreenshotManager();
string path = manager.CaptureScreenshot("step_name");
```

### WordReportGenerator
Generates Word documents with embedded screenshots.

```csharp
var generator = new WordReportGenerator(config);
generator.AddScreenshot(filePath, caption);
generator.GenerateReport(outputPath, startTime, endTime, success);
```

### ConfigurationManager
Loads/saves JSON automation configurations.

```csharp
var manager = new ConfigurationManager();
var config = manager.LoadConfiguration("steps.json");
```

## Testing

### Run Sample Test
The application includes a sample configuration for Notepad:

1. Launch the app: `dotnet run`
2. Enter: `C:\Windows\notepad.exe`
3. Choose: Generate sample configuration
4. The application will execute sample steps and generate a report

### Create Custom Test
1. Edit `sample_automation_steps.json`
2. Run: `dotnet run`
3. Select: Load existing automation steps
4. Provide path to your modified JSON file

## Performance Notes

- Initial application launch: ~2-3 seconds
- Element search: ~100-500ms depending on UI complexity
- Screenshot capture: ~500-800ms
- Report generation: ~1-2 seconds for 10+ screenshots

## Limitations

- Currently supports single-window automation
- Dialog boxes may require explicit element targeting
- Complex animations might need increased wait times
- FlaUI is Windows-only (UIA3 requires Windows 7+)

## Future Enhancements

- [ ] Multi-window support
- [ ] Keyboard shortcuts automation
- [ ] Advanced element matching (regex, partial text)
- [ ] Test result assertions/validations
- [ ] Performance metrics collection
- [ ] Parallel automation runs
- [ ] HTML report generation

## Support

For issues with FlaUI:
- [FlaUI GitHub](https://github.com/FlaUI/FlaUI)
- [FlaUI Documentation](https://github.com/FlaUI/FlaUI/wiki)

## License

This project is provided as-is for educational and testing purposes.

---

**Created**: 2025
**Target Framework**: .NET 10.0
**IDE**: Visual Studio Community 2026
