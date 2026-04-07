using UIAutoExeNavigator.Models;

namespace UIAutoExeNavigator.Services;

public class InteractiveAutomationRecorder
{
    private List<UIStep> _recordedSteps = new();
    private int _stepCounter = 1;

    public List<UIStep> RecordedSteps => _recordedSteps;

    public void RecordClick(UIElementInfo element)
    {
        var step = new UIStep
        {
            StepNumber = _stepCounter++,
            Description = $"Click on {element.Name}",
            Action = "Click",
            ElementType = element.ControlType,
            SearchCriteria = GetSearchCriteria(element),
            WaitTimeMs = 500,
            TakeScreenshot = true,
            ScreenshotCaption = $"Step {_stepCounter - 1}: Clicked {element.Name}"
        };

        _recordedSteps.Add(step);
        Console.WriteLine($"✓ Recorded: Click on {element.Name}");
    }

    public void RecordType(UIElementInfo element, string text)
    {
        var step = new UIStep
        {
            StepNumber = _stepCounter++,
            Description = $"Type '{text}' in {element.Name}",
            Action = "Type",
            ElementType = element.ControlType,
            SearchCriteria = GetSearchCriteria(element),
            InputText = text,
            WaitTimeMs = 500,
            TakeScreenshot = true,
            ScreenshotCaption = $"Step {_stepCounter - 1}: Typed text"
        };

        _recordedSteps.Add(step);
        Console.WriteLine($"✓ Recorded: Type '{text}' in {element.Name}");
    }

    public void RecordWait(int milliseconds)
    {
        var step = new UIStep
        {
            StepNumber = _stepCounter++,
            Description = $"Wait for {milliseconds}ms",
            Action = "Wait",
            ElementType = "Window",
            SearchCriteria = new Dictionary<string, string>(),
            WaitTimeMs = milliseconds,
            TakeScreenshot = true,
            ScreenshotCaption = $"Step {_stepCounter - 1}: After waiting"
        };

        _recordedSteps.Add(step);
        Console.WriteLine($"✓ Recorded: Wait {milliseconds}ms");
    }

    private Dictionary<string, string> GetSearchCriteria(UIElementInfo element)
    {
        var criteria = new Dictionary<string, string>();

        // Use AutomationId if available (most reliable)
        if (!string.IsNullOrEmpty(element.AutomationId) && !element.AutomationId.Contains("[No ID]"))
        {
            criteria["automationid"] = element.AutomationId;
        }
        // Fall back to Name
        else if (!string.IsNullOrEmpty(element.Name) && !element.Name.Contains("[No Name]"))
        {
            criteria["name"] = element.Name;
        }
        // Fall back to ClassName
        else if (!string.IsNullOrEmpty(element.ClassName) && !element.ClassName.Contains("[No Class]"))
        {
            criteria["classname"] = element.ClassName;
        }

        return criteria;
    }

    public void DisplayRecordedSteps()
    {
        Console.WriteLine("\n📋 RECORDED STEPS:\n");
        
        foreach (var step in _recordedSteps)
        {
            Console.WriteLine($"Step {step.StepNumber}: {step.Description}");
            Console.WriteLine($"  Action: {step.Action}");
            Console.WriteLine($"  Element: {step.ElementType}");
            if (!string.IsNullOrEmpty(step.InputText))
            {
                Console.WriteLine($"  Input: {step.InputText}");
            }
            Console.WriteLine();
        }

        Console.WriteLine($"Total steps recorded: {_recordedSteps.Count}\n");
    }

    public void Clear()
    {
        _recordedSteps.Clear();
        _stepCounter = 1;
    }
}
