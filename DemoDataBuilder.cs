using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using OpenCvSharp;
using Size = OpenCvSharp.Size;

namespace YMH219.FaceRecognition;

/// <summary>
/// README/demo icin, docs/demo klasorundeki kamuya acik portre
/// fotograflarindan ornek yuz kumesi uretir ve modeli egitir.
/// Kullanim: YMH219.FaceRecognition.exe --prepare-samples docs/demo
/// </summary>
internal static class DemoDataBuilder
{
    public static void Build(string demoFolder)
    {
        var root = AppContext.BaseDirectory;
        var samplesRoot = Path.Combine(root, "samples");
        var cascadePath = Path.Combine(root, "models", "haarcascade_frontalface_default.xml");
        var modelPath = Path.Combine(root, "models", "face_model.yml");

        if (!Directory.Exists(demoFolder))
        {
            demoFolder = Path.Combine(Directory.GetCurrentDirectory(), demoFolder);
        }

        if (!Directory.Exists(demoFolder))
        {
            Console.WriteLine($"Demo klasoru bulunamadi: {demoFolder}");
            return;
        }

        using var detector = new FaceDetectionService(cascadePath);
        var total = 0;

        foreach (var file in Directory.GetFiles(demoFolder, "*.jpg").OrderBy(f => f))
        {
            var label = DisplayName(file);
            var directory = Path.Combine(samplesRoot, label);
            Directory.CreateDirectory(directory);

            using var image = Cv2.ImRead(file);
            if (image.Empty())
            {
                continue;
            }

            var faces = detector.Detect(image);
            if (faces.Length == 0)
            {
                Console.WriteLine($"Yuz bulunamadi: {Path.GetFileName(file)}");
                continue;
            }

            var face = faces.OrderByDescending(f => f.Width * f.Height).First();
            var margin = (int)(face.Width * 0.12);
            var rect = new Rect(
                Math.Max(0, face.X - margin),
                Math.Max(0, face.Y - margin),
                Math.Min(image.Width - Math.Max(0, face.X - margin), face.Width + margin * 2),
                Math.Min(image.Height - Math.Max(0, face.Y - margin), face.Height + margin * 2));

            using var crop = new Mat(image, rect).Clone();
            using var gray = new Mat();
            Cv2.CvtColor(crop, gray, ColorConversionCodes.BGR2GRAY);

            var count = SaveVariants(gray, directory);
            total += count;
            Console.WriteLine($"{label}: {count} ornek yazildi -> {directory}");
        }

        using var recognition = new FaceRecognitionService(samplesRoot, modelPath);
        var trained = recognition.Train();
        Console.WriteLine($"Model egitildi. Toplam ornek: {trained}, etiket: {recognition.TrainedLabels.Count}");
    }

    private static int SaveVariants(Mat faceGray, string directory)
    {
        using var baseImage = new Mat();
        Cv2.Resize(faceGray, baseImage, new Size(100, 100));

        var variants = new List<Mat>();

        variants.Add(baseImage.Clone());

        var flipped = new Mat();
        Cv2.Flip(baseImage, flipped, FlipMode.Y);
        variants.Add(flipped);

        var brighter = new Mat();
        baseImage.ConvertTo(brighter, MatType.CV_8UC1, 1.0, 30);
        variants.Add(brighter);

        var darker = new Mat();
        baseImage.ConvertTo(darker, MatType.CV_8UC1, 1.0, -30);
        variants.Add(darker);

        var blurred = new Mat();
        Cv2.GaussianBlur(baseImage, blurred, new Size(5, 5), 0);
        variants.Add(blurred);

        var lowContrast = new Mat();
        baseImage.ConvertTo(lowContrast, MatType.CV_8UC1, 0.75, 20);
        variants.Add(lowContrast);

        var written = 0;
        foreach (var variant in variants)
        {
            var path = Path.Combine(directory, $"ornek-{written + 1:00}.png");
            if (Cv2.ImWrite(path, variant))
            {
                written++;
            }
        }

        foreach (var variant in variants)
        {
            variant.Dispose();
        }

        return written;
    }

    private static string DisplayName(string file) =>
        Path.GetFileNameWithoutExtension(file).ToLowerInvariant() switch
        {
            "obama" => "Barack Obama",
            "biden" => "Joe Biden",
            _ => CultureInfo.CurrentCulture.TextInfo.ToTitleCase(
                Path.GetFileNameWithoutExtension(file).Replace('_', ' ')),
        };
}
