using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OpenCvSharp;
using OpenCvSharp.Face;
using Size = OpenCvSharp.Size;

namespace YMH219.FaceRecognition;

/// <summary>
/// LBPH (Local Binary Patterns Histograms) tabanli yerel yuz tanima servisi.
/// samples/&lt;etiket&gt;/*.png klasorlerinden egitim yapar ve modeli diske kaydeder.
/// </summary>
public sealed class FaceRecognitionService : IDisposable
{
    private const int FaceSize = 100;

    private readonly Dictionary<int, string> _labels = new();
    private LBPHFaceRecognizer? _recognizer;

    public string SamplesRoot { get; }
    public string ModelPath { get; }
    public bool IsTrained => _recognizer is not null;
    public IReadOnlyList<string> TrainedLabels => _labels.Values.OrderBy(x => x).ToList();

    public FaceRecognitionService(string samplesRoot, string modelPath)
    {
        SamplesRoot = samplesRoot;
        ModelPath = modelPath;
    }

    /// <summary>samples/ altindaki tum etiketleri ve goruntuleri kullanarak modeli egitir.</summary>
    public int Train()
    {
        var images = new List<Mat>();
        var ids = new List<int>();
        _labels.Clear();

        Directory.CreateDirectory(SamplesRoot);

        var classId = 0;
        foreach (var directory in Directory.GetDirectories(SamplesRoot).OrderBy(d => d))
        {
            var files = Directory.GetFiles(directory)
                .Where(f => f.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ||
                            f.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) ||
                            f.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase))
                .ToList();

            if (files.Count == 0)
            {
                continue;
            }

            _labels[classId] = Path.GetFileName(directory);

            foreach (var file in files)
            {
                var image = Cv2.ImRead(file, ImreadModes.Grayscale);
                if (image.Empty())
                {
                    image.Dispose();
                    continue;
                }

                var resized = new Mat();
                Cv2.Resize(image, resized, new Size(FaceSize, FaceSize));
                Cv2.EqualizeHist(resized, resized);
                image.Dispose();

                images.Add(resized);
                ids.Add(classId);
            }

            classId++;
        }

        if (images.Count == 0)
        {
            throw new InvalidOperationException(
                "Egitim icin ornek bulunamadi. Once 'Ornek Ekle' ile en az iki etiket altinda " +
                "goruntu kaydedin.");
        }

        if (_labels.Count < 2)
        {
            throw new InvalidOperationException(
                "En az iki farkli etiket/orta gerekiyor. Su an " + _labels.Count + " etiket var.");
        }

        var recognizer = LBPHFaceRecognizer.Create();
        recognizer.Train(images, ids);

        foreach (var image in images)
        {
            image.Dispose();
        }

        _recognizer?.Dispose();
        _recognizer = recognizer;

        Directory.CreateDirectory(Path.GetDirectoryName(ModelPath) ?? ".");
        recognizer.Save(ModelPath);

        return ids.Count;
    }

    public bool TryLoadModel()
    {
        if (!File.Exists(ModelPath))
        {
            return false;
        }

        try
        {
            var recognizer = LBPHFaceRecognizer.Create();
            recognizer.Read(ModelPath);
            _recognizer?.Dispose();
            _recognizer = recognizer;

            _labels.Clear();
            var classId = 0;
            foreach (var directory in Directory.GetDirectories(SamplesRoot).OrderBy(d => d))
            {
                if (Directory.GetFiles(directory).Length > 0)
                {
                    _labels[classId++] = Path.GetFileName(directory);
                }
            }

            return true;
        }
        catch (OpenCVException)
        {
            return false;
        }
    }

    /// <summary>Verilen yuz bolgesi icin etiket ve 0-100 arasi guven skoru dondurur.</summary>
    public (string Label, double Score)? Predict(Mat bgrImage, Rect face)
    {
        if (_recognizer is null)
        {
            return null;
        }

        using var gray = new Mat();
        Cv2.CvtColor(bgrImage, gray, ColorConversionCodes.BGR2GRAY);

        var rect = ExpandRect(face, gray.Width, gray.Height, 0.12);
        if (rect.Width < 10 || rect.Height < 10)
        {
            return null;
        }

        using var crop = new Mat(gray, rect).Clone();
        using var resized = new Mat();
        Cv2.Resize(crop, resized, new Size(FaceSize, FaceSize));
        Cv2.EqualizeHist(resized, resized);

        _recognizer.Predict(resized, out var labelId, out var confidence);
        if (labelId < 0 || !_labels.TryGetValue(labelId, out var label))
        {
            return null;
        }

        // LBPH'de dusuk mesafe daha iyi eslesmedir.
        var score = Math.Clamp(100.0 - confidence, 0.0, 100.0);
        return (label, score);
    }

    /// <summary>Algilanan yuzu kirpip samples/&lt;etiket&gt;/ altina kaydeder.</summary>
    public string SaveSample(Mat bgrImage, Rect face, string label)
    {
        var safeLabel = SanitizeLabel(label);
        var directory = Path.Combine(SamplesRoot, safeLabel);
        Directory.CreateDirectory(directory);

        var rect = ExpandRect(face, bgrImage.Width, bgrImage.Height, 0.12);
        using var crop = new Mat(bgrImage, rect).Clone();
        using var gray = new Mat();
        Cv2.CvtColor(crop, gray, ColorConversionCodes.BGR2GRAY);
        using var resized = new Mat();
        Cv2.Resize(gray, resized, new Size(FaceSize, FaceSize));
        Cv2.EqualizeHist(resized, resized);

        var fileName = $"{DateTime.Now:yyyyMMdd-HHmmss-fff}.png";
        var path = Path.Combine(directory, fileName);
        Cv2.ImWrite(path, resized);

        return path;
    }

    public int CountSamples(string label)
    {
        var directory = Path.Combine(SamplesRoot, SanitizeLabel(label));
        return Directory.Exists(directory)
            ? Directory.GetFiles(directory, "*.png").Length
            : 0;
    }

    private static string SanitizeLabel(string label)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var clean = new string(label.Trim()
            .Select(c => invalid.Contains(c) || c == ' ' ? '_' : c)
            .ToArray());

        return string.IsNullOrWhiteSpace(clean) ? "isimsiz" : clean;
    }

    private static Rect ClampRect(Rect rect, int width, int height)
    {
        var x = Math.Clamp(rect.X, 0, Math.Max(0, width - 1));
        var y = Math.Clamp(rect.Y, 0, Math.Max(0, height - 1));
        var w = Math.Clamp(rect.Width, 1, width - x);
        var h = Math.Clamp(rect.Height, 1, height - y);
        return new Rect(x, y, w, h);
    }

    private static Rect ExpandRect(Rect rect, int width, int height, double ratio)
    {
        var marginX = (int)(rect.Width * ratio);
        var marginY = (int)(rect.Height * ratio);
        var expanded = new Rect(
            rect.X - marginX,
            rect.Y - marginY,
            rect.Width + marginX * 2,
            rect.Height + marginY * 2);

        return ClampRect(expanded, width, height);
    }

    public void Dispose() => _recognizer?.Dispose();
}
