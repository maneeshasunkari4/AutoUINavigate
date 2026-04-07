using UIAutoExeNavigator.Models;
using UIAutoExeNavigator.Services;
using System.Windows.Forms;

Console.WriteLine("╔═══════════════════════════════════════════════════════════╗");
Console.WriteLine("║       UI Automation Navigator for Desktop Apps            ║");
Console.WriteLine("║  Powered by FlaUI, Newtonsoft.Json & Open Standards     ║");
Console.WriteLine("╚═══════════════════════════════════════════════════════════╝\n");

string? exePath = null;

// Step 1: Get EXE path from user
Console.WriteLine("📋 UI AUTOMATION SETUP\n");
while (string.IsNullOrWhiteSpace(exePath) || !File.Exists(exePath))
{
    Console.Write("Enter the path to the Windows .exe file to automate:\n> ");
    exePath = Console.ReadLine();

    if (string.IsNullOrWhiteSpace(exePath) || !File.Exists(exePath))
    {
        Console.WriteLine("✗ Invalid path. Please provide a valid executable file.\n");
        exePath = null;
    }
}

Console.WriteLine($"✓ Application selected: {Path.GetFileName(exePath)}\n");

// Automatically run Auto-Click Mode
Console.WriteLine("🤖 AUTO-CLICK MODE - Automatically navigating through all UI interactive elements...\n");

AutomationConfig? config = null;
var configManager = new ConfigurationManager();
var screenshotsAdded = new HashSet<string>();

// AUTO-CLICK MODE - Automatically discover and click all buttons
await RunAutoClickMode(exePath, screenshotsAdded);

Console.WriteLine("\n✓ Automation session completed!");
Console.WriteLine("Press any key to exit...");
Console.ReadKey();

// ============================================================================
// HELPER FUNCTION - Open Document
// ============================================================================

void OpenDocument(string documentPath)
{
    try
    {
        if (File.Exists(documentPath))
        {
            Console.WriteLine($"\n📄 Opening generated document: {documentPath}");
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = documentPath,
                UseShellExecute = true
            });
            Thread.Sleep(2000);
        }
        else
        {
            Console.WriteLine($"⚠ Document not found: {documentPath}");
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"⚠ Error opening document: {ex.Message}");
    }
}

// ============================================================================
// INTERACTIVE MODE
// ============================================================================

async Task RunInteractiveMode(string exePath, HashSet<string> screenshotsAdded, ConfigurationManager configManager)
{
    Console.WriteLine("🚀 STARTING INTERACTIVE MODE\n");

    var screenshotManager = new ScreenshotManager();
    var discovery = new UIElementDiscovery();
    var recorder = new InteractiveAutomationRecorder();
    var automationEngine = new UIAutomationEngine(screenshotManager);
    var startTime = DateTime.Now;

    try
    {
        // Launch application
        Console.WriteLine($"Launching: {Path.GetFileName(exePath)}");
        var app = FlaUI.Core.Application.Launch(exePath);

        Thread.Sleep(2000);
        discovery.InitializeApplication(app);

        // Capture initial screenshot
        var initialScreenshot = screenshotManager.CaptureScreenshot("00_Initial_Window");
        if (!string.IsNullOrEmpty(initialScreenshot))
        {
            screenshotsAdded.Add(initialScreenshot);
        }

        // Discover elements
        Console.WriteLine("\n🔍 DISCOVERING UI ELEMENTS...\n");
        var elements = discovery.DiscoverElements();

        if (elements.Count == 0)
        {
            Console.WriteLine("⚠ No interactive elements found.\n");
            return;
        }

        // Interactive loop
        bool recording = true;
        while (recording)
        {
            Console.WriteLine("\n📋 OPTIONS:");
            Console.WriteLine("1) Click an element (enter element number)");
            Console.WriteLine("2) Type in an element (enter element number)");
            Console.WriteLine("3) Wait (enter milliseconds)");
            Console.WriteLine("4) Take screenshot");
            Console.WriteLine("5) Refresh element discovery");
            Console.WriteLine("6) View recorded steps");
            Console.WriteLine("7) Save and run automation");
            Console.WriteLine("8) Exit without saving");
            Console.Write("Enter option: ");

            string? input = Console.ReadLine();

            switch (input)
            {
                case "1": // Click
                    Console.Write("Enter element number to click: ");
                    if (int.TryParse(Console.ReadLine(), out int clickIdx))
                    {
                        var elem = discovery.GetElementByIndex(clickIdx, elements);
                        if (elem != null)
                        {
                            try
                            {
                                elem.Element?.Click();
                                recorder.RecordClick(elem);
                                Thread.Sleep(800);
                                var screenshot = screenshotManager.CaptureScreenshot($"{recorder.RecordedSteps.Count:D2}_After_Click");
                                if (!string.IsNullOrEmpty(screenshot))
                                    screenshotsAdded.Add(screenshot);
                            }
                            catch (Exception ex)
                            {
                                Console.WriteLine($"✗ Error clicking element: {ex.Message}");
                            }
                        }
                    }
                    break;

                case "2": // Type
                    Console.Write("Enter element number to type in: ");
                    if (int.TryParse(Console.ReadLine(), out int typeIdx))
                    {
                        var elem = discovery.GetElementByIndex(typeIdx, elements);
                        if (elem != null)
                        {
                            Console.Write("Enter text to type: ");
                            var textToType = Console.ReadLine();
                            if (!string.IsNullOrEmpty(textToType))
                            {
                                try
                                {
                                    elem.Element?.Focus();
                                    SendKeys.SendWait("^a"); // Select all
                                    SendKeys.SendWait(textToType);
                                    recorder.RecordType(elem, textToType);
                                    Thread.Sleep(800);
                                    var screenshot = screenshotManager.CaptureScreenshot($"{recorder.RecordedSteps.Count:D2}_After_Type");
                                    if (!string.IsNullOrEmpty(screenshot))
                                        screenshotsAdded.Add(screenshot);
                                }
                                catch (Exception ex)
                                {
                                    Console.WriteLine($"✗ Error typing: {ex.Message}");
                                }
                            }
                        }
                    }
                    break;

                case "3": // Wait
                    Console.Write("Enter milliseconds to wait: ");
                    if (int.TryParse(Console.ReadLine(), out int waitMs))
                    {
                        recorder.RecordWait(waitMs);
                        Thread.Sleep(waitMs);
                        var screenshot = screenshotManager.CaptureScreenshot($"{recorder.RecordedSteps.Count:D2}_After_Wait");
                        if (!string.IsNullOrEmpty(screenshot))
                            screenshotsAdded.Add(screenshot);
                    }
                    break;

                case "4": // Screenshot
                    var manualScreenshot = screenshotManager.CaptureScreenshot("Manual_Screenshot");
                    if (!string.IsNullOrEmpty(manualScreenshot))
                        screenshotsAdded.Add(manualScreenshot);
                    break;

                case "5": // Refresh
                    Console.WriteLine("\n🔍 REFRESHING ELEMENT DISCOVERY...\n");
                    elements = discovery.DiscoverElements();
                    break;

                case "6": // View steps
                    recorder.DisplayRecordedSteps();
                    break;

                case "7": // Save and run
                    recording = false;
                    break;

                case "8": // Exit
                    Console.WriteLine("✓ Exiting without saving.");
                    return;

                default:
                    Console.WriteLine("✗ Invalid option.");
                    break;
            }
        }

        // Create config from recorded steps
        if (recorder.RecordedSteps.Count > 0)
        {
            var autoConfig = new AutomationConfig
            {
                ExePath = exePath,
                LaunchWaitTimeMs = 2000,
                ReportOutputPath = "AutomationReport.docx",
                Steps = recorder.RecordedSteps
            };

            // Final screenshot
            var finalScreenshot = screenshotManager.CaptureScreenshot("99_Final_State");
            if (!string.IsNullOrEmpty(finalScreenshot))
                screenshotsAdded.Add(finalScreenshot);

            // Generate report
            var endTime = DateTime.Now;
            var reportGenerator = new WordReportGenerator(autoConfig);

            foreach (var screenshot in screenshotsAdded)
            {
                reportGenerator.AddScreenshot(screenshot, Path.GetFileName(screenshot));
            }

            Console.WriteLine($"\n📊 GENERATING REPORT\n");
            string reportPath = "AutomationReport.docx";
            reportGenerator.GenerateReport(reportPath, startTime, endTime, true);

            // Open the generated document
            OpenDocument(reportPath);

            reportGenerator.Dispose();
        }

        app.Close();
        discovery.Dispose();
    }
    catch (Exception ex)
    {
        Console.WriteLine($"\n✗ Error: {ex.Message}");
    }
}

// ============================================================================
// CONFIGURATION MODE
// ============================================================================

async Task RunConfigurationMode(AutomationConfig config, HashSet<string> screenshotsAdded)
{
    Console.WriteLine("🚀 STARTING CONFIGURATION MODE\n");

    var startTime = DateTime.Now;
    var screenshotManager = new ScreenshotManager();
    var automationEngine = new UIAutomationEngine(screenshotManager);
    var reportGenerator = new WordReportGenerator(config);

    try
    {
        // Launch application
        Console.WriteLine($"Launching: {Path.GetFileName(config.ExePath)}");
        automationEngine.LaunchApplication(config.ExePath, config.LaunchWaitTimeMs);

        // Initial screenshot
        Console.WriteLine("📸 Capturing initial screenshot...");
        var initialScreenshot = screenshotManager.CaptureScreenshot("00_Initial_Window");
        if (!string.IsNullOrEmpty(initialScreenshot))
        {
            reportGenerator.AddScreenshot(initialScreenshot, "Initial Application State");
            screenshotsAdded.Add(initialScreenshot);
        }

        // Execute steps
        int successCount = 0;
        foreach (var step in config.Steps)
        {
            if (!automationEngine.ExecuteStep(step))
            {
                Console.WriteLine($"⚠ Step {step.StepNumber} encountered an issue.");
            }
            else
            {
                successCount++;
            }
        }

        // Final screenshot
        Console.WriteLine("📸 Capturing final screenshot...");
        var finalScreenshot = screenshotManager.CaptureScreenshot("99_Final_State");
        if (!string.IsNullOrEmpty(finalScreenshot))
        {
            reportGenerator.AddScreenshot(finalScreenshot, "Final Application State");
            screenshotsAdded.Add(finalScreenshot);
        }

        Console.WriteLine($"\n✓ Automation completed: {successCount}/{config.Steps.Count} steps");

        // Generate report
        var endTime = DateTime.Now;
        Console.WriteLine($"\n📊 GENERATING REPORT\n");
        string reportPath = "AutomationReport.docx";
        reportGenerator.GenerateReport(reportPath, startTime, endTime, true);

        // Open the generated document
        OpenDocument(reportPath);

        automationEngine.Dispose();
        screenshotManager.Dispose();
        reportGenerator.Dispose();

    }
    catch (Exception ex)
    {
        Console.WriteLine($"✗ Error: {ex.Message}");
    }
}

// ============================================================================
// AUTO-CLICK MODE
// ============================================================================

async Task RunAutoClickMode(string exePath, HashSet<string> screenshotsAdded)
{
    Console.WriteLine("🤖 STARTING AUTO-CLICK MODE\n");

    var startTime = DateTime.Now;
    var screenshotManager = new ScreenshotManager();
    var automationEngine = new UIAutomationEngine(screenshotManager);

    var autoConfig = new AutomationConfig
    {
        ExePath = exePath,
        LaunchWaitTimeMs = 3000,
        ReportOutputPath = "AutomationReport.docx"
    };

    var reportGenerator = new WordReportGenerator(autoConfig);

    try
    {
        // Launch application with extended wait time for slower apps
        Console.WriteLine($"Launching: {Path.GetFileName(exePath)}");
        automationEngine.LaunchApplication(exePath, 5000); // Increased from 3000ms to 5000ms

        // Initial screenshot
        Console.WriteLine("📸 Capturing initial screenshot...");
        var initialScreenshot = screenshotManager.CaptureScreenshot("00_Initial_Window");
        if (!string.IsNullOrEmpty(initialScreenshot))
        {
            reportGenerator.AddScreenshot(initialScreenshot, "Initial Application State");
            screenshotsAdded.Add(initialScreenshot);
        }

        // Auto-click all buttons
        automationEngine.AutoClickAllButtons(screenshotManager, reportGenerator, maxClicks: 30);

        // Final screenshot
        Console.WriteLine("📸 Capturing final screenshot...");
        var finalScreenshot = screenshotManager.CaptureScreenshot("99_Final_State");
        if (!string.IsNullOrEmpty(finalScreenshot))
        {
            reportGenerator.AddScreenshot(finalScreenshot, "Final Application State");
            screenshotsAdded.Add(finalScreenshot);
        }

        // Generate report
        var endTime = DateTime.Now;
        Console.WriteLine($"\n📊 GENERATING REPORT\n");
        string reportPath = "AutomationReport.docx";
        reportGenerator.GenerateReport(reportPath, startTime, endTime, true);

        // Open the generated document
        OpenDocument(reportPath);

        automationEngine.Dispose();
        screenshotManager.Dispose();
        reportGenerator.Dispose();
    }
    catch (Exception ex)
    {
        Console.WriteLine($"✗ Error: {ex.Message}");
    }
}


