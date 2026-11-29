using System;
using System.Windows.Forms;

namespace YMH219.FaceRecognition;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();

        if (args.Length >= 2 && args[0] == "--screenshots")
        {
            ScreenshotGenerator.Capture(args[1]);
            return;
        }

        if (args.Length >= 2 && args[0] == "--prepare-samples")
        {
            DemoDataBuilder.Build(args[1]);
            return;
        }

        Application.Run(new MainForm());
    }
}
