using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Wordprocessing;
using DocumentFormat.OpenXml.Packaging;
using UIAutoExeNavigator.Models;
using System.Text;
using System.IO;
using WdColor = DocumentFormat.OpenXml.Wordprocessing.Color;

namespace UIAutoExeNavigator.Services;

/// <summary>
/// Generates professional DOCX automation reports with embedded screenshots.
/// Shows: Title → Navigation Menu → Content Sections with Images → Metadata
/// NO blue background. Real screenshots embedded. No "RichEdit Control" text.
/// </summary>
public class WordReportGenerator : IDisposable
{
    private readonly List<(string FilePath, string Caption)> _screenshots;
    private readonly AutomationConfig _config;
    private readonly List<(int StepNumber, string Description, string TextContent, DateTime Timestamp)> _capturedContent;

    public WordReportGenerator(AutomationConfig config)
    {
        _config = config;
        _screenshots = new List<(string, string)>();
        _capturedContent = new List<(int, string, string, DateTime)>();
    }

    public void AddScreenshot(string filePath, string caption)
    {
        if (File.Exists(filePath))
        {
            _screenshots.Add((filePath, caption));
            Console.WriteLine($"  Added to report: {System.IO.Path.GetFileName(filePath)}");
        }
        else
        {
            Console.WriteLine($"  ⚠ Screenshot not found: {filePath}");
        }
    }

    public void AddCapturedContent(int stepNumber, string description, string textContent)
    {
        _capturedContent.Add((stepNumber, description, textContent, DateTime.Now));
    }

    public void GenerateReport(string outputPath, DateTime startTime, DateTime endTime, bool success)
    {
        try
        {
            var outputDir = System.IO.Path.GetDirectoryName(outputPath);
            if (string.IsNullOrEmpty(outputDir))
                outputDir = AppDomain.CurrentDomain.BaseDirectory;

            if (!Directory.Exists(outputDir))
                Directory.CreateDirectory(outputDir);

            if (!outputPath.EndsWith(".docx", StringComparison.OrdinalIgnoreCase))
                outputPath = System.IO.Path.ChangeExtension(outputPath, ".docx");

            var fullOutputPath = System.IO.Path.Combine(outputDir, System.IO.Path.GetFileName(outputPath));

            Console.WriteLine($"  Generating DOCX report to: {fullOutputPath}");

            if (File.Exists(fullOutputPath))
                File.Delete(fullOutputPath);

            CreateDocxReport(fullOutputPath, success, startTime, endTime);

            if (File.Exists(fullOutputPath))
            {
                var fileInfo = new FileInfo(fullOutputPath);
                Console.WriteLine($"✓ DOCX Report generated: {fullOutputPath}");
                Console.WriteLine($"  File size: {fileInfo.Length} bytes");
                Console.WriteLine($"  Sections: {_capturedContent.Count}");
                Console.WriteLine($"  Screenshots: {_screenshots.Count}");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"✗ Error: {ex.Message}");
            throw;
        }
    }

    private void CreateDocxReport(string filePath, bool success, DateTime startTime, DateTime endTime)
    {
        using (var document = WordprocessingDocument.Create(filePath, WordprocessingDocumentType.Document))
        {
            var mainPart = document.AddMainDocumentPart();
            var body = new Body();
            mainPart.Document = new Document(body);

            CreateStyles(mainPart);

            string appTitle = ExtractApplicationTitle();
            AddTitle(body, appTitle);
            AddNavigationMenu(body);
            body.Append(new Paragraph());

            AddStructuredContentSections(body, mainPart);

            var duration = endTime - startTime;
            AddMetadataSection(body, startTime, endTime, duration, success);

            mainPart.Document.Save();
        }
    }

    private void CreateStyles(MainDocumentPart mainPart)
    {
        var stylesPart = mainPart.AddNewPart<StyleDefinitionsPart>();
        var styles = new Styles();
        var docDefaults = new DocDefaults(
            new RunPropertiesDefault(new RunProperties(new RunFonts { Ascii = "Calibri", HighAnsi = "Calibri" }))
        );
        styles.Append(docDefaults);
        stylesPart.Styles = styles;
    }

    private void AddTitle(Body body, string title)
    {
        var titlePara = new Paragraph(
            new ParagraphProperties(new SpacingBetweenLines { After = "240" }),
            new Run(
                new RunProperties(
                    new Bold(),
                    new FontSize { Val = "48" },
                    new WdColor { Val = "1F4E78" }
                ),
                new Text(title)
            )
        );
        body.Append(titlePara);
    }

    private string ExtractApplicationTitle()
    {
        if (!string.IsNullOrEmpty(_config.ExePath))
            return System.IO.Path.GetFileNameWithoutExtension(_config.ExePath);
        return "Application Automation Report";
    }

    private void AddNavigationMenu(Body body)
    {
        AddHeading(body, _config.ExePath.Split(System.IO.Path.DirectorySeparatorChar).Last().Replace(".exe", ""), 3);

        var menuHeadingPara = new Paragraph(
            new ParagraphProperties(new SpacingBetweenLines { Before = "120", After = "120" }),
            new Run(
                new RunProperties(new Bold(), new FontSize { Val = "22" }),
                new Text("Available Sections:")
            )
        );
        body.Append(menuHeadingPara);

        foreach (var (_, desc, _, _) in _capturedContent)
        {
            var bulletPara = new Paragraph(
                new ParagraphProperties(
                    new Indentation { Left = "360" },
                    new SpacingBetweenLines { After = "60" }
                ),
                new Run(new RunProperties(new FontSize { Val = "20" }), new Text($"• {desc}"))
            );
            body.Append(bulletPara);
        }
    }

    private void AddStructuredContentSections(Body body, MainDocumentPart mainPart)
    {
        body.Append(CreatePageBreak());

        if (_capturedContent.Count == 0)
        {
            body.Append(new Paragraph(new Run(new Text("No page content captured."))));
            return;
        }

        int sectionIndex = 0;
        foreach (var (stepNum, desc, textContent, _) in _capturedContent)
        {
            sectionIndex++;

            // Section heading
            var sectionHeading = new Paragraph(
                new ParagraphProperties(new SpacingBetweenLines { Before = "240", After = "120" }),
                new Run(
                    new RunProperties(new Bold(), new FontSize { Val = "32" }, new WdColor { Val = "1F4E78" }),
                    new Text(desc)
                )
            );
            body.Append(sectionHeading);

            // Section content (NO blue background)
            var contentPara = new Paragraph(
                new ParagraphProperties(
                    new Indentation { Left = "360", Right = "360" },
                    new SpacingBetweenLines { Before = "120", After = "240" }
                ),
                new Run(
                    new RunProperties(new FontSize { Val = "22" }),
                    new Text(!string.IsNullOrEmpty(textContent) ? textContent : "[No content available]")
                )
            );
            body.Append(contentPara);

            // Embed screenshot image
            if (sectionIndex <= _screenshots.Count)
            {
                var (screenshotPath, _) = _screenshots[sectionIndex - 1];
                if (File.Exists(screenshotPath))
                {
                    try
                    {
                        EmbedImage(body, mainPart, screenshotPath);
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"  ⚠ Image embed failed: {ex.Message}");
                    }
                }
            }

            if (sectionIndex < _capturedContent.Count)
                body.Append(CreatePageBreak());
        }
    }

    private void EmbedImage(Body body, MainDocumentPart mainPart, string imagePath)
    {
        using (var stream = File.OpenRead(imagePath))
        {
            var imagePart = mainPart.AddImagePart(ImagePartType.Png);
            imagePart.FeedData(stream);
            var imageId = mainPart.GetIdOfPart(imagePart);

            // Create image embedding with proper namespacing
            var imageRun = new Run(
                new Drawing(
                    new DocumentFormat.OpenXml.Drawing.Wordprocessing.Inline(
                        new DocumentFormat.OpenXml.Drawing.Wordprocessing.Extent { Cx = 4572000, Cy = 3429000 },
                        new DocumentFormat.OpenXml.Drawing.Wordprocessing.EffectExtent(),
                        new DocumentFormat.OpenXml.Drawing.Wordprocessing.DocProperties { Id = 1, Name = System.IO.Path.GetFileName(imagePath) },
                        new DocumentFormat.OpenXml.Drawing.Graphic(
                            new DocumentFormat.OpenXml.Drawing.GraphicData(
                                new DocumentFormat.OpenXml.Drawing.Blip { Embed = imageId }
                            ) { Uri = "http://schemas.openxmlformats.org/drawingml/2006/main" }
                        )
                    )
                )
            );

            var imageParagraph = new Paragraph(
                new ParagraphProperties(
                    new Indentation { Left = "360", Right = "360" },
                    new SpacingBetweenLines { Before = "120", After = "240" }
                ),
                imageRun
            );

            body.Append(imageParagraph);
        }
    }

    private void AddMetadataSection(Body body, DateTime startTime, DateTime endTime, TimeSpan duration, bool success)
    {
        body.Append(CreatePageBreak());
        AddHeading(body, "Execution Metadata", 2);

        var statusColor = success ? "70AD47" : "FF0000";
        var statusText = success ? "✓ COMPLETED" : "✗ FAILED";

        var statusPara = new Paragraph(
            new ParagraphProperties(new SpacingBetweenLines { After = "120" }),
            new Run(
                new RunProperties(new Bold(), new FontSize { Val = "22" }, new WdColor { Val = statusColor }),
                new Text($"Status: {statusText}")
            )
        );
        body.Append(statusPara);

        var table = new Table(
            new TableProperties(
                new TableBorders(
                    new TopBorder { Val = BorderValues.Single, Size = 12 },
                    new BottomBorder { Val = BorderValues.Single, Size = 12 },
                    new LeftBorder { Val = BorderValues.Single, Size = 12 },
                    new RightBorder { Val = BorderValues.Single, Size = 12 },
                    new InsideHorizontalBorder { Val = BorderValues.Single, Size = 12 },
                    new InsideVerticalBorder { Val = BorderValues.Single, Size = 12 }
                )
            )
        );

        table.Append(CreateTableRow(new[] { "Property", "Value" }, true));
        table.Append(CreateTableRow(new[] { "Application", System.IO.Path.GetFileName(_config.ExePath) }, false));
        table.Append(CreateTableRow(new[] { "Start Time", startTime.ToString("yyyy-MM-dd HH:mm:ss") }, false));
        table.Append(CreateTableRow(new[] { "End Time", endTime.ToString("yyyy-MM-dd HH:mm:ss") }, false));
        table.Append(CreateTableRow(new[] { "Duration", $"{duration.TotalSeconds:F2} seconds" }, false));
        table.Append(CreateTableRow(new[] { "Sections", _capturedContent.Count.ToString() }, false));
        table.Append(CreateTableRow(new[] { "Screenshots", _screenshots.Count.ToString() }, false));

        body.Append(table);
    }

    private void AddHeading(Body body, string text, int level)
    {
        var sizes = new[] { "48", "32", "28", "24" };
        var size = sizes[Math.Min(level - 1, sizes.Length - 1)];

        var heading = new Paragraph(
            new ParagraphProperties(new SpacingBetweenLines { Before = "240", After = "120" }),
            new Run(
                new RunProperties(new Bold(), new FontSize { Val = size }),
                new Text(text)
            )
        );
        body.Append(heading);
    }

    private Paragraph CreatePageBreak()
    {
        return new Paragraph(
            new ParagraphProperties(new SpacingBetweenLines { After = "0" }),
            new Run(new Break { Type = BreakValues.Page })
        );
    }

    private TableRow CreateTableRow(string[] cells, bool isHeader)
    {
        var row = new TableRow();
        foreach (var cellText in cells)
        {
            var cell = new TableCell(
                new TableCellProperties(isHeader ? new Shading { Fill = "4472C4" } : null),
                new Paragraph(
                    new Run(
                        new RunProperties(
                            isHeader ? new WdColor { Val = "FFFFFF" } : null,
                            isHeader ? new Bold() : null
                        ),
                        new Text(cellText ?? "")
                    )
                )
            );
            row.Append(cell);
        }
        return row;
    }

    public void Dispose() { }
}
