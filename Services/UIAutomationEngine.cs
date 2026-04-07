using FlaUI.Core;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Conditions;
using FlaUI.UIA3;
using UIAutoExeNavigator.Models;
using System.Windows.Forms;
using System.Text;
using System.Collections.Generic;
using FlaUIApplication = FlaUI.Core.Application;

namespace UIAutoExeNavigator.Services;

public class UIAutomationEngine : IDisposable
{
    private UIA3Automation? _automation;
    private FlaUIApplication? _application;
    private readonly ScreenshotManager _screenshotManager;
    private Window? _mainWindow;

    public UIAutomationEngine(ScreenshotManager screenshotManager)
    {
        _screenshotManager = screenshotManager;
    }

    public void LaunchApplication(string exePath, int waitTimeMs = 3000)
    {
        if (!File.Exists(exePath))
        {
            throw new FileNotFoundException($"Executable not found: {exePath}");
        }

        try
        {
            _automation = new UIA3Automation();
            _application = FlaUIApplication.Launch(exePath);

            if (_application == null)
            {
                throw new InvalidOperationException("Failed to launch application");
            }

            Console.WriteLine($"📱 Application process started, waiting for window to appear...");

            // Retry logic with exponential backoff
            int maxRetries = 6; // Maximum 6 retries
            int retryDelayMs = 500; // Start with 500ms
            int currentWaitTotal = 0;
            int maxTotalWaitMs = Math.Max(waitTimeMs, 15000); // At least 15 seconds total

            for (int attempt = 0; attempt < maxRetries; attempt++)
            {
                // Calculate wait time for this attempt (exponential backoff)
                int thisAttemptWaitMs = Math.Min(retryDelayMs, maxTotalWaitMs - currentWaitTotal);

                if (thisAttemptWaitMs <= 0)
                {
                    break; // Exceeded maximum total wait time
                }

                Thread.Sleep(thisAttemptWaitMs);
                currentWaitTotal += thisAttemptWaitMs;

                // Try to get window
                var windows = _application.GetAllTopLevelWindows(_automation);

                if (windows.Length > 0)
                {
                    _mainWindow = windows[0];

                    // Verify window is ready and responsive
                    if (_mainWindow != null)
                    {
                        // Give the window one more moment to fully initialize
                        Thread.Sleep(800);

                        Console.WriteLine($"✓ Application launched successfully: {Path.GetFileName(exePath)}");
                        Console.WriteLine($"  Main window title: {_mainWindow.Title}");
                        Console.WriteLine($"  Time to window: {currentWaitTotal}ms");
                        Console.WriteLine($"  Attempts: {attempt + 1}");
                        return; // Success!
                    }
                }

                // If not found, calculate next retry wait
                retryDelayMs = Math.Min(retryDelayMs * 2, 2000); // Double wait, max 2 seconds per attempt

                Console.WriteLine($"  ⏳ Window not found yet (attempt {attempt + 1}/{maxRetries}), retrying in {retryDelayMs}ms...");
            }

            // If we get here, we failed to find a window
            throw new InvalidOperationException(
                $"Application launched but window did not appear within {currentWaitTotal}ms. " +
                $"The application may have: 1) A very long initialization time, 2) A splash screen, " +
                $"3) Run in the background, or 4) Encountered an error during startup. " +
                $"Try running the application manually to verify it works correctly."
            );
        }
        catch (Exception ex)
        {
            Console.WriteLine($"✗ Error launching application: {ex.Message}");
            Dispose();
            throw;
        }
    }

    public bool ExecuteStep(UIStep step)
    {
        if (_mainWindow == null)
        {
            Console.WriteLine("✗ Main window not initialized");
            return false;
        }

        try
        {
            Console.WriteLine($"\n--- Step {step.StepNumber}: {step.Description} ---");

            // Find the element
            var element = FindElement(step.ElementType, step.SearchCriteria);
            if (element == null)
            {
                Console.WriteLine($"✗ Element not found: {step.ElementType}");
                return false;
            }

            Console.WriteLine($"✓ Element found: {step.ElementType}");

            // Perform action
            switch (step.Action.ToLower())
            {
                case "click":
                    try
                    {
                        var invokePattern = element.Patterns.Invoke;
                        if (invokePattern != null && invokePattern.IsSupported)
                        {
                            invokePattern.Pattern.Invoke();
                        }
                        else
                        {
                            element.Click();
                        }
                    }
                    catch
                    {
                        element.Click();
                    }
                    Console.WriteLine("✓ Click executed");
                    break;

                case "type":
                    if (string.IsNullOrEmpty(step.InputText))
                    {
                        Console.WriteLine("⚠ No input text provided for Type action");
                        return false;
                    }
                    try
                    {
                        var valuePattern = element.Patterns.Value;
                        if (valuePattern != null && valuePattern.IsSupported)
                        {
                            valuePattern.Pattern.SetValue(step.InputText);
                            Console.WriteLine($"✓ Text typed: {step.InputText}");
                        }
                        else
                        {
                            element.Focus();
                            SendTextToElement(step.InputText);
                            Console.WriteLine($"✓ Text entered: {step.InputText}");
                        }
                    }
                    catch
                    {
                        element.Focus();
                        SendTextToElement(step.InputText);
                        Console.WriteLine($"✓ Text entered: {step.InputText}");
                    }
                    break;

                case "wait":
                    Thread.Sleep(step.WaitTimeMs);
                    Console.WriteLine($"✓ Waited {step.WaitTimeMs}ms");
                    break;

                case "doubleclick":
                    element.DoubleClick();
                    Console.WriteLine("✓ Double-click executed");
                    break;

                case "rightclick":
                    element.RightClick();
                    Console.WriteLine("✓ Right-click executed");
                    break;

                default:
                    Console.WriteLine($"✗ Unknown action: {step.Action}");
                    return false;
            }

            // Wait and take screenshot
            if (step.WaitTimeMs > 0)
            {
                Thread.Sleep(step.WaitTimeMs);
            }

            if (step.TakeScreenshot)
            {
                var caption = step.ScreenshotCaption ?? $"Step {step.StepNumber}: {step.Description}";
                _screenshotManager.CaptureScreenshot($"{step.StepNumber:D2}_{caption.Replace(" ", "_")}");
            }

            return true;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"✗ Error executing step: {ex.Message}");
            return false;
        }
    }

    private AutomationElement? FindElement(string elementType, Dictionary<string, string> criteria)
    {
        if (_mainWindow == null || _automation == null)
        {
            return null;
        }

        try
        {
            foreach (var (key, value) in criteria)
            {
                switch (key.ToLower())
                {
                    case "name":
                        return _mainWindow.FindFirstDescendant(cf => cf.ByName(value));

                    case "automationid":
                        return _mainWindow.FindFirstDescendant(cf => cf.ByAutomationId(value));

                    case "classname":
                        return _mainWindow.FindFirstDescendant(cf => cf.ByClassName(value));

                    case "controltype":
                        // Skip controltype as it needs ControlType enum instead of string
                        break;
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"⚠ Error finding element: {ex.Message}");
        }

        return null;
    }

    private void SendTextToElement(string text)
    {
        foreach (char c in text)
        {
            if (c == '\n')
            {
                SendKeys.SendWait("{ENTER}");
            }
            else if (c == '\t')
            {
                SendKeys.SendWait("{TAB}");
            }
            else if (c == ' ')
            {
                SendKeys.SendWait(" ");
            }
            else if (char.IsUpper(c))
            {
                SendKeys.SendWait("+" + char.ToLower(c));
            }
            else
            {
                SendKeys.SendWait(c.ToString());
            }
        }
    }

    public List<AutomationElement> FindAllElements(string elementType, Dictionary<string, string> criteria)
    {
        var results = new List<AutomationElement>();
        
        if (_mainWindow == null || _automation == null)
        {
            return results;
        }

        try
        {
            foreach (var (key, value) in criteria)
            {
                switch (key.ToLower())
                {
                    case "name":
                        results = _mainWindow.FindAllDescendants(cf => cf.ByName(value)).ToList();
                        break;

                    case "automationid":
                        results = _mainWindow.FindAllDescendants(cf => cf.ByAutomationId(value)).ToList();
                        break;

                    case "classname":
                        results = _mainWindow.FindAllDescendants(cf => cf.ByClassName(value)).ToList();
                        break;
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"⚠ Error finding elements: {ex.Message}");
        }

        return results;
    }

    public List<AutomationElement> DiscoverAllClickableElements()
    {
        var clickableElements = new List<AutomationElement>();

        if (_mainWindow == null || _automation == null)
        {
            return clickableElements;
        }

        try
        {
            Thread.Sleep(500);
            var allElements = _mainWindow.FindAllDescendants(cf =>
                cf.ByControlType(FlaUI.Core.Definitions.ControlType.Button)
                .Or(cf.ByControlType(FlaUI.Core.Definitions.ControlType.MenuItem))
                .Or(cf.ByControlType(FlaUI.Core.Definitions.ControlType.Tab))
                .Or(cf.ByControlType(FlaUI.Core.Definitions.ControlType.Hyperlink))
                .Or(cf.ByControlType(FlaUI.Core.Definitions.ControlType.Menu)));

            foreach (var element in allElements)
            {
                try
                {
                    var name = element.Name ?? "";
                    var className = element.ClassName ?? "";
                    var automationId = element.AutomationId ?? "";

                    // Filter out window system controls
                    if (ShouldExcludeElement(name, className, automationId))
                    {
                        continue;
                    }

                    // Add all clickable elements (Button, MenuItem, Tab, Hyperlink, Menu)
                    // We'll try both Invoke pattern and direct Click() when executing
                    clickableElements.Add(element);
                }
                catch { }
            }

            Console.WriteLine($"✓ Discovered {clickableElements.Count} clickable elements (filtered out system controls)");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"⚠ Error discovering clickable elements: {ex.Message}");
        }

        return clickableElements;
    }

    /// <summary>
    /// Filters out window system controls and non-application elements.
    /// Excludes: minimize, maximize, restore, close buttons, system menus, etc.
    /// </summary>
    private bool ShouldExcludeElement(string name, string className, string automationId)
    {
        // Exclude empty names
        if (string.IsNullOrWhiteSpace(name))
            return true;

        // System window control names to exclude
        var systemControlNames = new[]
        {
            "Minimize", "Maximized", "Restore", "Close", "Maximize",
            "Help", "System Menu", "Application Menu",
            "Close Window", "Restore Down", "Minimize Button", "Maximize Button",
            "Title Bar", "Menu Bar", "Tool Bar", "Status Bar",
            "Scroll Bar", "Scrollbar", "Up", "Down",
            "Windows", "File", "Edit", "View", // Common system menus
            "OK", "Cancel", "Yes", "No" // System dialog buttons (we want app buttons instead)
        };

        // Check if name matches system control patterns
        foreach (var sysName in systemControlNames)
        {
            if (name.Equals(sysName, StringComparison.OrdinalIgnoreCase) ||
                name.Contains(sysName, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        // Exclude elements with system-related automation IDs
        var systemAutomationIds = new[] 
        { 
            "MinimizeButton", "MaximizeButton", "RestoreButton", "CloseButton",
            "TitleBar", "MenuBar", "ToolBar", "StatusBar",
            "HorizontalScrollBar", "VerticalScrollBar"
        };

        foreach (var sysId in systemAutomationIds)
        {
            if (automationId.Contains(sysId, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        // Exclude based on class names
        var systemClassNames = new[]
        {
            "TitleBar", "MenuBar", "ToolBar", "StatusBar",
            "ScrollBar", "SysButton", "ComboLBox"
        };

        foreach (var sysClass in systemClassNames)
        {
            if (className.Contains(sysClass, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    public void AutoClickAllButtons(ScreenshotManager screenshotManager, WordReportGenerator reportGenerator, int maxClicks = 50)
    {
        if (_mainWindow == null || _automation == null)
        {
            Console.WriteLine("✗ Application not initialized");
            return;
        }

        Console.WriteLine("\n🤖 STARTING AUTOMATIC BUTTON CLICKING MODE\n");
        Console.WriteLine("📝 Note: System controls (minimize, maximize, close buttons) will be excluded.\n");

        // **CRITICAL: Bring application window to focus**
        try
        {
            _mainWindow.Focus();
            Thread.Sleep(500);
            Console.WriteLine("✓ Application window brought to focus");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"⚠ Could not focus window: {ex.Message}");
        }

        var clickedCount = 0;
        var errorCount = 0;
        var skippedCount = 0;
        var globallyClicked = new HashSet<string>();

        try
        {
            // Discover initial clickable elements to get a list of what to click
            Console.WriteLine("🔍 Discovering clickable elements...");
            var initialElements = DiscoverAllClickableElements();

            if (initialElements.Count == 0)
            {
                Console.WriteLine("⚠ No clickable elements found");
                return;
            }

            Console.WriteLine($"Found {initialElements.Count} clickable application elements\n");

            // Store element properties (not references) so we can re-find them
            var elementProperties = new List<(string ControlType, string Name, string AutomationId)>();
            foreach (var elem in initialElements)
            {
                try
                {
                    elementProperties.Add((
                        elem.ControlType.ToString(),
                        elem.Name ?? "[Unnamed]",
                        elem.AutomationId ?? ""
                    ));
                }
                catch { }
            }

            Console.WriteLine($"Starting to click {elementProperties.Count} elements...\n");

            // Click each element by re-discovering it (fresh reference)
            foreach (var (controlType, name, automationId) in elementProperties)
            {
                if (clickedCount >= maxClicks)
                {
                    Console.WriteLine($"\n⚠ Reached maximum clicks limit ({maxClicks})");
                    break;
                }

                var elementKey = $"{controlType}:{name}:{automationId}";

                // Skip if already clicked globally
                if (globallyClicked.Contains(elementKey))
                {
                    Console.WriteLine($"  ⊘ Skipping (already clicked): {name}");
                    skippedCount++;
                    continue;
                }

                Console.WriteLine($"  ► Clicking: [{controlType}] {name}");

                try
                {
                    // **CRITICAL: Re-discover the element to get a fresh reference**
                    AutomationElement? element = null;

                    // Try to find by AutomationId first (most reliable)
                    if (!string.IsNullOrEmpty(automationId))
                    {
                        try
                        {
                            element = _mainWindow.FindFirstDescendant(cf => cf.ByAutomationId(automationId));
                        }
                        catch { }
                    }

                    // Fallback to finding by name
                    if (element == null && !string.IsNullOrEmpty(name) && name != "[Unnamed]")
                    {
                        try
                        {
                            element = _mainWindow.FindFirstDescendant(cf => cf.ByName(name));
                        }
                        catch { }
                    }

                    // Fallback to control type
                    if (element == null)
                    {
                        try
                        {
                            var controlTypeEnum = (FlaUI.Core.Definitions.ControlType)Enum.Parse(typeof(FlaUI.Core.Definitions.ControlType), controlType);
                            var elements = _mainWindow.FindAllDescendants(cf => cf.ByControlType(controlTypeEnum)).ToList();

                            if (!string.IsNullOrEmpty(name) && name != "[Unnamed]")
                            {
                                element = elements.FirstOrDefault(e => e.Name == name);
                            }

                            if (element == null && elements.Count > 0)
                            {
                                element = elements[0];
                            }
                        }
                        catch { }
                    }

                    // If element still not found, skip it
                    if (element == null)
                    {
                        Console.WriteLine($"    ⚠ Element not found");
                        errorCount++;
                        continue;
                    }

                    // Validate element before clicking
                    if (element.IsOffscreen)
                    {
                        Console.WriteLine($"    ⚠ Element is off-screen");
                        skippedCount++;
                        continue;
                    }

                    // **FIRST: Move cursor visibly to the button (so user can see which button is being clicked)**
                    try
                    {
                        var clickablePoint = element.GetClickablePoint();
                        var currentPos = System.Windows.Forms.Cursor.Position;

                        // Only move if target is different from current position
                        if (Math.Abs(currentPos.X - clickablePoint.X) > 5 || Math.Abs(currentPos.Y - clickablePoint.Y) > 5)
                        {
                            Console.WriteLine($"    ℹ Moving cursor to button at: ({(int)clickablePoint.X}, {(int)clickablePoint.Y})");

                            // Gradually move cursor in smooth steps
                            int steps = 8;
                            int stepDelayMs = 75;

                            for (int step = 0; step <= steps; step++)
                            {
                                double progress = (double)step / steps;
                                int newX = (int)(currentPos.X + (clickablePoint.X - currentPos.X) * progress);
                                int newY = (int)(currentPos.Y + (clickablePoint.Y - currentPos.Y) * progress);

                                System.Windows.Forms.Cursor.Position = new System.Drawing.Point(newX, newY);
                                Thread.Sleep(stepDelayMs);
                            }

                            Console.WriteLine($"    ✓ Cursor moved to button");
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"    ⚠ Cursor movement failed: {ex.GetType().Name}");
                    }

                    // **THEN: Try to click with multiple methods**
                    bool clickSuccessful = false;

                    // Method 1: Try Invoke pattern
                    try
                    {
                        var invokePattern = element.Patterns.Invoke;
                        if (invokePattern != null && invokePattern.IsSupported)
                        {
                            invokePattern.Pattern.Invoke();
                            clickSuccessful = true;
                            Console.WriteLine($"    ✓ Clicked via Invoke pattern");
                        }
                    }
                    catch { }

                    // Method 2: Try direct click with focus
                    if (!clickSuccessful)
                    {
                        try
                        {
                            element.Focus();
                            Thread.Sleep(100);
                            element.Click();
                            clickSuccessful = true;
                            Console.WriteLine($"    ✓ Clicked via direct Click()");
                        }
                        catch { }
                    }

                    // Method 3: Try clicking at element center coordinates with Win32 mouse events
                    if (!clickSuccessful)
                    {
                        try
                        {
                            Console.WriteLine($"    ℹ Executing mouse click at cursor position");
                            Thread.Sleep(200); // Pause so user can see cursor on button

                            // Send mouse click using Win32
                            mouse_event(MOUSEEVENTF_LEFTDOWN, 0, 0, 0, UIntPtr.Zero);
                            Thread.Sleep(75);
                            mouse_event(MOUSEEVENTF_LEFTUP, 0, 0, 0, UIntPtr.Zero);

                            clickSuccessful = true;
                            Console.WriteLine($"    ✓ Clicked via Win32 mouse event");
                        }
                        catch { }
                    }

                    // Method 4: Try keyboard (Space key - activates buttons)
                    if (!clickSuccessful)
                    {
                        try
                        {
                            element.Focus();
                            Thread.Sleep(100);
                            SendKeys.SendWait(" ");
                            clickSuccessful = true;
                            Console.WriteLine($"    ✓ Activated via Space key");
                        }
                        catch { }
                    }

                    if (!clickSuccessful)
                    {
                        Console.WriteLine($"    ✗ All click methods failed");
                        errorCount++;
                        continue;
                    }

                    clickedCount++;
                    globallyClicked.Add(elementKey);

                    // Wait for UI to update
                    Thread.Sleep(1000);

                    // **Capture the content AFTER the click**
                    string capturedContent = "[Content not captured]";
                    try
                    {
                        capturedContent = CaptureVisibleTextContent();
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"    ⚠ Content capture error: {ex.GetType().Name}");
                        capturedContent = "[Error capturing content]";
                    }

                    // Add to report with content
                    try
                    {
                        reportGenerator.AddCapturedContent(clickedCount, $"Clicked: {name}", capturedContent);
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"    ⚠ Failed to add content to report: {ex.GetType().Name}");
                    }

                    // **Take screenshot and add to report**
                    try
                    {
                        var safeFileName = name.Replace(" ", "_")
                                               .Replace(":", "")
                                               .Replace("/", "_")
                                               .Replace("\\", "_");
                        var screenshotName = $"{clickedCount:D2}_Click_{safeFileName.Substring(0, Math.Min(25, safeFileName.Length))}";
                        var screenshotPath = screenshotManager.CaptureScreenshot(screenshotName);

                        if (!string.IsNullOrEmpty(screenshotPath))
                        {
                            reportGenerator.AddScreenshot(screenshotPath, $"Step {clickedCount}: Clicked {name}");
                            Console.WriteLine($"    ✓ Screenshot saved: {screenshotName}");
                        }
                        else
                        {
                            Console.WriteLine($"    ⚠ Screenshot path is empty");
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"    ⚠ Failed to capture/add screenshot: {ex.GetType().Name}");
                    }

                    // Delay between clicks
                    Thread.Sleep(300);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"    ✗ Error: {ex.GetType().Name}");
                    errorCount++;
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"✗ Error in auto-click mode: {ex.Message}");
        }

        Console.WriteLine($"\n✓ Auto-click session completed!");
        Console.WriteLine($"  Total clicks performed:    {clickedCount}");
        Console.WriteLine($"  Skipped (off-screen):      {skippedCount}");
        Console.WriteLine($"  Errors encountered:        {errorCount}");
    }

    // Win32 API for mouse events
    [System.Runtime.InteropServices.DllImport("user32.dll", SetLastError = true)]
    private static extern void mouse_event(int dwFlags, int dx, int dy, int cButtons, UIntPtr dwExtraInfo);

    private const int MOUSEEVENTF_LEFTDOWN = 0x0002;
    private const int MOUSEEVENTF_LEFTUP = 0x0004;

    /// <summary>
    /// Captures all visible text content from the current window.
    /// Extracts comprehensive page content - excludes ALL buttons and interactive controls.
    /// </summary>
    public string CaptureVisibleTextContent()
    {
        if (_mainWindow == null || _automation == null)
        {
            return "[Window not initialized]";
        }

        try
        {
            var textContent = new StringBuilder();
            var processedText = new HashSet<string>();
            var contentLines = new List<string>();

            try
            {
                // Get ALL descendants from the window
                var allElements = _mainWindow.FindAllDescendants();
                var elementCount = allElements.Length;

                Console.WriteLine($"    [Content Capture] Found {elementCount} total elements");

                var debugElements = new List<string>();

                foreach (var element in allElements)
                {
                    try
                    {
                        var name = element.Name;
                        var automationId = element.AutomationId ?? "";
                        var className = element.ClassName ?? "";
                        var controlType = element.ControlType.ToString();

                        // Skip if no name
                        if (string.IsNullOrWhiteSpace(name) || name.Length < 1)
                            continue;

                        // Skip if already have this exact text
                        if (processedText.Contains(name))
                            continue;

                        // Skip window title (it's redundant)
                        if (name == _mainWindow.Title)
                            continue;

                        // Skip system controls and window chrome
                        if (ShouldExcludeElement(name, className, automationId))
                            continue;

                        // DEBUG: Track emoji/special char buttons for exclusion
                        if (name.Contains("📄") || name.Contains("⚙️") || name.Contains("🔬") || name.Contains("🏗️") || 
                            name.Contains("💰") || name.Contains("📊") || name.Contains("🔧") || name.Contains("📈"))
                        {
                            debugElements.Add($"[EMOJI BUTTON] '{name}' -> ControlType: {controlType}, ClassName: {className}");
                            continue; // Skip emoji buttons - these are navigation, not content
                        }

                        // EXCLUDE ALL BUTTONS AND INTERACTIVE CONTROLS
                        // These are NOT page content
                        if (controlType.Contains("Button") || 
                            controlType.Contains("MenuItem") || 
                            controlType.Contains("Tab") || 
                            controlType.Contains("Menu") ||
                            controlType.Contains("Hyperlink") ||
                            controlType.Contains("Spinner") ||
                            controlType.Contains("Slider") ||
                            controlType.Contains("CheckBox") ||
                            controlType.Contains("RadioButton") ||
                            controlType.Contains("ComboBox") ||
                            controlType.Contains("ListItem") ||
                            controlType.Contains("ScrollBar") ||
                            controlType.Contains("AppBar") ||
                            controlType.Contains("TitleBar") ||
                            controlType.Contains("MenuBar"))
                            continue;

                        // Skip pure control type names (no actual content)
                        if (name.Equals(controlType) || name.Equals(className))
                            continue;

                        // Skip control class names (e.g., "RichEdit Control", "Button Control", etc.)
                        if (className.EndsWith("Control"))
                            continue;

                        // Generic control placeholder check
                        if (name.StartsWith("Control") || 
                            name.StartsWith("Pane") || 
                            name.StartsWith("Custom") ||
                            name.Equals("") ||
                            name.Length < 2)
                            continue;

                        // INCLUDE: Everything else is page content
                        // This includes text, labels, data, descriptions, paragraphs, etc.
                        contentLines.Add(name);
                        processedText.Add(name);
                    }
                    catch { }
                }

                // Debug output for emoji buttons
                if (debugElements.Count > 0)
                {
                    Console.WriteLine($"    [Content Capture] Skipped {debugElements.Count} emoji navigation buttons:");
                    foreach (var debug in debugElements.Take(3))
                    {
                        Console.WriteLine($"      {debug}");
                    }
                }

                Console.WriteLine($"    [Content Capture] Extracted {contentLines.Count} content lines (after filtering)");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"    [Content Capture] Error during extraction: {ex.Message}");
            }

            // Build the final text content
            if (contentLines.Count > 0)
            {
                // Remove duplicates while preserving order using HashSet
                var uniqueLines = new HashSet<string>(contentLines);
                foreach (var line in uniqueLines)
                {
                    textContent.AppendLine(line);
                }

                var result = textContent.ToString().Trim();
                if (result.Length > 0)
                {
                    Console.WriteLine($"    [Content Capture] ✓ Captured {result.Length} characters of content");
                    return result;
                }
            }

            // If we still have nothing, try specific content control types only
            try
            {
                var contentControls = _mainWindow.FindAllDescendants(cf =>
                    cf.ByControlType(FlaUI.Core.Definitions.ControlType.Text)
                    .Or(cf.ByControlType(FlaUI.Core.Definitions.ControlType.Edit))
                    .Or(cf.ByControlType(FlaUI.Core.Definitions.ControlType.Document))
                    .Or(cf.ByControlType(FlaUI.Core.Definitions.ControlType.Custom))
                    .Or(cf.ByControlType(FlaUI.Core.Definitions.ControlType.Pane)));

                Console.WriteLine($"    [Content Capture] Trying fallback - found {contentControls.Length} content controls");

                foreach (var element in contentControls)
                {
                    try
                    {
                        var name = element.Name;
                        var className = element.ClassName ?? "";

                        // Skip "RichEdit Control" and similar class names
                        if (className.EndsWith("Control"))
                            continue;

                        if (!string.IsNullOrWhiteSpace(name) && name.Length > 2)
                        {
                            if (!processedText.Contains(name))
                            {
                                textContent.AppendLine(name);
                                processedText.Add(name);
                            }
                        }

                        // Try to extract text from Edit/RichEdit controls using Text Pattern
                        try
                        {
                            var textPattern = element.Patterns.Text;
                            if (textPattern != null && textPattern.Pattern != null)
                            {
                                var textRange = textPattern.Pattern.DocumentRange;
                                if (textRange != null)
                                {
                                    var extractedText = textRange.GetText(-1) ?? "";
                                    if (!string.IsNullOrWhiteSpace(extractedText) && extractedText.Length > 2)
                                    {
                                        if (!processedText.Contains(extractedText))
                                        {
                                            textContent.AppendLine(extractedText.Trim());
                                            processedText.Add(extractedText);
                                        }
                                    }
                                }
                            }
                        }
                        catch { }
                    }
                    catch { }
                }
            }
            catch { }

            if (textContent.Length > 0)
            {
                return textContent.ToString().Trim();
            }

            Console.WriteLine($"    [Content Capture] ⚠ No content captured");
            return "[No page content available]";
        }
        catch (Exception ex)
        {
            Console.WriteLine($"    [Content Capture] ✗ Exception: {ex.Message}");
            return $"[Error: {ex.Message}]";
        }
    }

    public void Dispose()
    {
        try
        {
            _mainWindow?.Close();
            _application?.Close();
            _automation?.Dispose();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"⚠ Error disposing automation: {ex.Message}");
        }
    }
}
