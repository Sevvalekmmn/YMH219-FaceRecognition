using System;
using System.IO;
using OpenCvSharp;
using Size = OpenCvSharp.Size;

namespace YMH219.FaceRecognition;

/// <summary>
/// Haar cascade tabanli yuz algilama servisi. Goruntuyu gri tona cevirip
/// histogram esitlemesi uyguladiktan sonra yuzleri arar.
/// </summary>
public sealed class FaceDetectionService : IDisposable
{
    private readonly CascadeClassifier _cascade;

    public FaceDetectionService(string cascadePath)
    {
        if (!File.Exists(cascadePath))
        {
            throw new FileNotFoundException(
                $"Haar cascade dosyasi bulunamadi: {cascadePath}", cascadePath);
        }

        _cascade = new CascadeClassifier(cascadePath);
        if (_cascade.Empty())
        {
            throw new InvalidOperationException("Haar cascade dosyasi yuklenemedi.");
        }
    }

    public Rect[] Detect(Mat bgrImage)
    {
        using var gray = new Mat();
        Cv2.CvtColor(bgrImage, gray, ColorConversionCodes.BGR2GRAY);
        Cv2.EqualizeHist(gray, gray);

        return _cascade.DetectMultiScale(
            gray,
            scaleFactor: 1.1,
            minNeighbors: 6,
            flags: HaarDetectionTypes.ScaleImage,
            minSize: new Size(40, 40));
    }

    public void Dispose() => _cascade.Dispose();
}
