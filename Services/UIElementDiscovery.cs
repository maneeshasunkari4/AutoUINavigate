using FlaUI.Core.AutomationElements;
using FlaUI.Core;
using FlaUI.UIA3;
using UIAutoExeNavigator.Models;
using FlaUIApplication = FlaUI.Core.Application;

namespace UIAutoExeNavigator.Services;

public class UIElementDiscovery : IDisposable
{
    private UIA3Automation? _automation;
    private Window? _mainWindow;
    private List<AutomationElement> _discoveredElements = new();

    public UIElementDiscovery()
    {
    }

    public void InitializeApplication(FlaUIApplication app)
    {
        try
        {
            _automation = new UIA3Automation();
            Thread.Sleep(1500);
            
            var windows = app.GetAllTopLevelWindows(_automation);
            if (windows.Length > 0)
            {
                _mainWindow = windows[0];
                Console.WriteLine($"✓ Main window found: {_mainWindow.Title}");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"✗ Error initializing: {ex.Message}");
            throw;
        }
    }

    public List<UIElementInfo> DiscoverElements()
    {
        var elements = new List<UIElementInfo>();

        if (_mainWindow == null || _automation == null)
        {
            Console.WriteLine("✗ Window not initialized");
            return elements;
        }

        try
        {
            // Add extra delay to ensure window is fully rendered
            Thread.Sleep(1000);

            // Get all descendants with interactive control types
            var allDescendants = _mainWindow.FindAllDescendants(cf => 
                cf.ByControlType(FlaUI.Core.Definitions.ControlType.Button) 
                .Or(cf.ByControlType(FlaUI.Core.Definitions.ControlType.Edit))
                .Or(cf.ByControlType(FlaUI.Core.Definitions.ControlType.MenuItem))
                .Or(cf.ByControlType(FlaUI.Core.Definitions.ControlType.CheckBox))
                .Or(cf.ByControlType(FlaUI.Core.Definitions.ControlType.RadioButton))
                .Or(cf.ByControlType(FlaUI.Core.Definitions.ControlType.ComboBox))
                .Or(cf.ByControlType(FlaUI.Core.Definitions.ControlType.ListItem))
                .Or(cf.ByControlType(FlaUI.Core.Definitions.ControlType.Tab))
                .Or(cf.ByControlType(FlaUI.Core.Definitions.ControlType.Hyperlink))
                .Or(cf.ByControlType(FlaUI.Core.Definitions.ControlType.Menu))
                .Or(cf.ByControlType(FlaUI.Core.Definitions.ControlType.Spinner))
                .Or(cf.ByControlType(FlaUI.Core.Definitions.ControlType.DataGrid))
                .Or(cf.ByControlType(FlaUI.Core.Definitions.ControlType.Text)));

            _discoveredElements = new List<AutomationElement>(allDescendants);

            Console.WriteLine($"\n📊 Found {_discoveredElements.Count} UI elements\n");

            int index = 1;
            foreach (var element in _discoveredElements)
            {
                try
                {
                    var controlType = element.ControlType.ToString();
                    var name = element.Name ?? "[No Name]";
                    var automationId = element.AutomationId ?? "[No ID]";
                    var className = element.ClassName ?? "[No Class]";

                    if (name.Length > 50) name = name.Substring(0, 47) + "...";
                    if (automationId.Length > 30) automationId = automationId.Substring(0, 27) + "...";

                    elements.Add(new UIElementInfo
                    {
                        Index = index,
                        ControlType = controlType,
                        Name = name,
                        AutomationId = automationId,
                        ClassName = className,
                        Element = element
                    });

                    Console.WriteLine($"{index:D2}. [{controlType,-12}] Name: {name,-50} ID: {automationId}");
                    index++;
                }
                catch { }
            }

            Console.WriteLine($"\n✓ Discovered {elements.Count} interactive elements\n");
            return elements;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"✗ Error discovering elements: {ex.Message}");
            return elements;
        }
    }

    private bool IsInteractiveElement(string controlType)
    {
        // Exclude non-interactive elements
        var nonInteractive = new[] 
        { 
            "Image", "Pane", "Window", "Group", "Custom", "Thumb", "Separator"
        };

        // If it's explicitly non-interactive, exclude it
        if (nonInteractive.Any(t => controlType.Contains(t, StringComparison.OrdinalIgnoreCase)))
        {
            return false;
        }

        // Include all other elements (they're likely interactive or important)
        return true;
    }

    public UIElementInfo? GetElementByIndex(int index, List<UIElementInfo> elements)
    {
        return elements.FirstOrDefault(e => e.Index == index);
    }

    public void Dispose()
    {
        try
        {
            _mainWindow?.Close();
            _automation?.Dispose();
        }
        catch { }
    }
}

public class UIElementInfo
{
    public int Index { get; set; }
    public string ControlType { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string AutomationId { get; set; } = string.Empty;
    public string ClassName { get; set; } = string.Empty;
    public AutomationElement? Element { get; set; }
}
