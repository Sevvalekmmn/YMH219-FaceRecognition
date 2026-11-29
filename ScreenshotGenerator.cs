using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;

namespace YMH219.FaceRecognition;

/// <summary>README icin uygulama ekran goruntuleri uretir.</summary>
internal static class ScreenshotGenerator
{
    public static void Capture(string folder)
    {
        Directory.CreateDirectory(folder);

        var demoFolder = Path.Combine(Directory.GetCurrentDirectory(), "docs", "demo");
        if (!Directory.Exists(demoFolder))
        {
            demoFolder = Path.Combine(AppContext.BaseDirectory, "docs", "demo");
        }

        using var form = new MainForm();

        form.PrepareDemo(Path.Combine(demoFolder, "obama.jpg"));
        Save(form, Path.Combine(folder, "01-yuz-algilama.png"));

        form.PrepareDemo(Path.Combine(demoFolder, "biden.jpg"));
        Save(form, Path.Combine(folder, "02-yuz-tanima.png"));
    }

    private static void Save(Form form, string path)
    {
        form.StartPosition = FormStartPosition.Manual;
        form.Location = new Point(-4000, -4000);
        form.ShowInTaskbar = false;
        form.Show();
        Application.DoEvents();
        form.Refresh();
        Application.DoEvents();

        using var bitmap = new Bitmap(form.Width, form.Height);
        form.DrawToBitmap(bitmap, new Rectangle(0, 0, form.Width, form.Height));
        bitmap.Save(path, ImageFormat.Png);
        Console.WriteLine($"Kaydedildi: {path}");

        form.Hide();
    }
}
