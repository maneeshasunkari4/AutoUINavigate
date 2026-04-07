using System.Drawing;
using System.Drawing.Imaging;

namespace UIAutoExeNavigator.Services;

public class ScreenshotManager : IDisposable
{
    private readonly string _screenshotDirectory;

    public ScreenshotManager(string? customDirectory = null)
    {
        _screenshotDirectory = customDirectory ?? Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Screenshots");

        if (!Directory.Exists(_screenshotDirectory))
        {
            Directory.CreateDirectory(_screenshotDirectory);
        }
    }

    public string CaptureScreenshot(string stepName)
    {
        try
        {
            var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss_fff");
            var fileName = $"Step_{stepName}_{timestamp}.png";
            var filePath = Path.Combine(_screenshotDirectory, fileName);

            // Get actual screen dimensions
            int width = Screen.PrimaryScreen?.Bounds.Width ?? 1920;
            int height = Screen.PrimaryScreen?.Bounds.Height ?? 1080;

            // Capture screenshot
            using (var bitmap = new Bitmap(width, height))
            {
                using (var graphics = Graphics.FromImage(bitmap))
                {
                    graphics.CopyFromScreen(0, 0, 0, 0, new System.Drawing.Size(width, height));
                }

                // Save with high quality
                var encoder = ImageCodecInfo.GetImageEncoders().FirstOrDefault(e => e.MimeType == "image/png");
                var encoderParams = new EncoderParameters(1);
                encoderParams.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 90L);

                if (encoder != null)
                {
                    bitmap.Save(filePath, encoder, encoderParams);
                }
                else
                {
                    bitmap.Save(filePath, ImageFormat.Png);
                }
            }

            // Verify file was created
            if (File.Exists(filePath))
            {
                var fileInfo = new FileInfo(filePath);
                Console.WriteLine($"✓ Screenshot saved: {fileName} ({fileInfo.Length} bytes)");
                return filePath;
            }
            else
            {
                Console.WriteLine($"✗ Screenshot file was not created: {filePath}");
                return string.Empty;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"✗ Error capturing screenshot: {ex.Message}");
            ex.Data["StackTrace"] = ex.StackTrace;
            return string.Empty;
        }
    }

    public string GetScreenshotDirectory() => _screenshotDirectory;

    public List<string> GetCapturedScreenshots()
    {
        try
        {
            if (!Directory.Exists(_screenshotDirectory))
            {
                return new List<string>();
            }

            return Directory.GetFiles(_screenshotDirectory, "*.png")
                .OrderBy(f => f)
                .ToList();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"✗ Error retrieving screenshots: {ex.Message}");
            return new List<string>();
        }
    }

    public void Dispose()
    {
        // Cleanup if needed
    }
}
