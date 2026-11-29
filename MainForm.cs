using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using OpenCvSharp;
using OpenCvSharp.Extensions;
using Point = System.Drawing.Point;
using Size = System.Drawing.Size;

namespace YMH219.FaceRecognition;

/// <summary>
/// Ana arayuz: kamera veya dosyadan goruntu alir, yuzleri isaretler ve
/// egitilmis LBPH modeli ile etiket tahmini yapar.
/// </summary>
public sealed class MainForm : Form
{
    private readonly FaceDetectionService _detector;
    private readonly FaceRecognitionService _recognition;
    private readonly System.Windows.Forms.Timer _cameraTimer = new() { Interval = 40 };
    private readonly Font _overlayFont = new("Segoe UI", 10f, FontStyle.Bold);

    private readonly PictureBox _picture = new();
    private readonly Button _startCameraButton = new();
    private readonly Button _stopCameraButton = new();
    private readonly Button _selectImageButton = new();
    private readonly ListBox _resultList = new();
    private readonly TextBox _labelInput = new();
    private readonly Button _addSampleButton = new();
    private readonly Button _trainButton = new();
    private readonly Label _sampleInfo = new();
    private readonly Label _statusLabel = new();
    private readonly Label _modelLabel = new();

    private VideoCapture? _capture;
    private Mat? _lastFrame;
    private Rect[] _lastFaces = Array.Empty<Rect>();

    public MainForm()
    {
        var root = AppContext.BaseDirectory;
        var cascadePath = Path.Combine(root, "models", "haarcascade_frontalface_default.xml");
        var samplesPath = Path.Combine(root, "samples");
        var modelPath = Path.Combine(root, "models", "face_model.yml");

        Text = "YMH219 - OpenCV Yuz Algilama ve Tanima";
        ClientSize = new Size(1120, 780);
        MinimumSize = new Size(980, 720);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(246, 248, 251);
        Font = new Font("Segoe UI", 9.5f);

        try
        {
            _detector = new FaceDetectionService(cascadePath);
        }
        catch (Exception ex) when (ex is FileNotFoundException or InvalidOperationException)
        {
            MessageBox.Show(
                $"Yuz algilama modeli yuklenemedi.\n\n{ex.Message}\n\n" +
                "models/haarcascade_frontalface_default.xml dosyasinin uygulama klasorunde oldugundan emin olun.",
                "Model hatasi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            throw;
        }

        _recognition = new FaceRecognitionService(samplesPath, modelPath);
        _recognition.TryLoadModel();

        BuildLayout();
        WireEvents();
        UpdateModelInfo();
        SetStatus("Hazir. Kamera baslatin veya bir goruntu secin.");
    }

    private void BuildLayout()
    {
        var header = new Panel
        {
            Dock = DockStyle.Top,
            Height = 64,
            BackColor = Color.FromArgb(33, 47, 61),
        };

        header.Controls.Add(new Label
        {
            Text = "OpenCV ile Yuz Algilama ve Tanima",
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 15f, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(24, 18),
        });

        _picture.Location = new Point(20, 84);
        _picture.Size = new Size(700, 520);
        _picture.BorderStyle = BorderStyle.FixedSingle;
        _picture.BackColor = Color.FromArgb(24, 28, 32);
        _picture.SizeMode = PictureBoxSizeMode.Zoom;

        _startCameraButton.Text = "Kamerayi Baslat";
        _startCameraButton.Location = new Point(20, 618);
        _startCameraButton.Size = new Size(160, 36);
        Style(_startCameraButton, Color.FromArgb(39, 174, 96));

        _stopCameraButton.Text = "Kamerayi Durdur";
        _stopCameraButton.Location = new Point(190, 618);
        _stopCameraButton.Size = new Size(160, 36);
        Style(_stopCameraButton, Color.FromArgb(192, 57, 43));
        _stopCameraButton.Enabled = false;

        _selectImageButton.Text = "Goruntu Sec";
        _selectImageButton.Location = new Point(360, 618);
        _selectImageButton.Size = new Size(140, 36);
        Style(_selectImageButton, Color.FromArgb(41, 128, 185));

        var privacy = new Label
        {
            Text = "Kapsam: yalnizca yerel ve gonullu ornekler. Goruntuler ag uzerinden gonderilmez.",
            AutoSize = true,
            Location = new Point(20, 664),
            ForeColor = Color.FromArgb(120, 128, 136),
        };

        var recognitionGroup = new GroupBox
        {
            Text = "  Tanima ve Ornekler  ",
            Location = new Point(744, 84),
            Size = new Size(356, 336),
            Font = new Font("Segoe UI", 10f, FontStyle.Bold),
        };

        recognitionGroup.Controls.Add(new Label
        {
            Text = "Sonuclar",
            AutoSize = true,
            Location = new Point(14, 26),
            Font = new Font("Segoe UI", 9.5f),
        });

        _resultList.Location = new Point(14, 48);
        _resultList.Size = new Size(328, 108);
        _resultList.Font = new Font("Segoe UI", 10f);
        _resultList.BorderStyle = BorderStyle.FixedSingle;

        recognitionGroup.Controls.Add(new Label
        {
            Text = "Etiket (kisi adi):",
            AutoSize = true,
            Location = new Point(14, 170),
            Font = new Font("Segoe UI", 9.5f),
        });

        _labelInput.Location = new Point(14, 194);
        _labelInput.Size = new Size(328, 26);
        _labelInput.PlaceholderText = "Ornek: Ali Veli";

        _addSampleButton.Text = "Ornek Ekle";
        _addSampleButton.Location = new Point(14, 230);
        _addSampleButton.Size = new Size(150, 36);
        Style(_addSampleButton, Color.FromArgb(41, 128, 185));

        _trainButton.Text = "Modeli Egit";
        _trainButton.Location = new Point(174, 230);
        _trainButton.Size = new Size(168, 36);
        Style(_trainButton, Color.FromArgb(230, 150, 30));

        _sampleInfo.AutoSize = false;
        _sampleInfo.Size = new Size(328, 46);
        _sampleInfo.Location = new Point(14, 276);
        _sampleInfo.ForeColor = Color.FromArgb(120, 128, 136);
        _sampleInfo.Text = "Kayitli ornek yok.";

        recognitionGroup.Controls.Add(_resultList);
        recognitionGroup.Controls.Add(_labelInput);
        recognitionGroup.Controls.Add(_addSampleButton);
        recognitionGroup.Controls.Add(_trainButton);
        recognitionGroup.Controls.Add(_sampleInfo);

        var statusGroup = new GroupBox
        {
            Text = "  Durum  ",
            Location = new Point(744, 432),
            Size = new Size(356, 172),
            Font = new Font("Segoe UI", 10f, FontStyle.Bold),
        };

        _statusLabel.AutoSize = false;
        _statusLabel.Size = new Size(328, 70);
        _statusLabel.Location = new Point(14, 28);
        _statusLabel.Font = new Font("Segoe UI", 9.5f);
        _statusLabel.ForeColor = Color.FromArgb(60, 70, 80);

        _modelLabel.AutoSize = false;
        _modelLabel.Size = new Size(328, 50);
        _modelLabel.Location = new Point(14, 104);
        _modelLabel.Font = new Font("Segoe UI", 9f);
        _modelLabel.ForeColor = Color.FromArgb(120, 128, 136);

        statusGroup.Controls.Add(_statusLabel);
        statusGroup.Controls.Add(_modelLabel);

        Controls.Add(header);
        Controls.Add(_picture);
        Controls.Add(_startCameraButton);
        Controls.Add(_stopCameraButton);
        Controls.Add(_selectImageButton);
        Controls.Add(privacy);
        Controls.Add(recognitionGroup);
        Controls.Add(statusGroup);
    }

    private static void Style(Button button, Color color)
    {
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = 0;
        button.BackColor = color;
        button.ForeColor = Color.White;
        button.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        button.Cursor = Cursors.Hand;
    }

    private void WireEvents()
    {
        _startCameraButton.Click += (_, _) => StartCamera();
        _stopCameraButton.Click += (_, _) => StopCamera();
        _selectImageButton.Click += (_, _) => SelectImage();
        _addSampleButton.Click += (_, _) => AddSample();
        _trainButton.Click += (_, _) => TrainModel();
        _cameraTimer.Tick += (_, _) => ReadCameraFrame();
        FormClosing += (_, _) => Cleanup();
    }

    private void StartCamera()
    {
        try
        {
            _capture = new VideoCapture(0, VideoCaptureAPIs.DSHOW);
            if (!_capture.IsOpened())
            {
                _capture.Dispose();
                _capture = null;
                ShowError("Kamera acilamadi. Cihazin bagli ve baska bir uygulama tarafindan kullanilmiyor oldugundan emin olun.");
                return;
            }

            _cameraTimer.Start();
            _startCameraButton.Enabled = false;
            _stopCameraButton.Enabled = true;
            SetStatus("Kamera acik. Yuzler otomatik olarak isaretleniyor.");
        }
        catch (Exception ex) when (ex is OpenCVException or InvalidOperationException)
        {
            ShowError($"Kamera baslatilamadi: {ex.Message}");
        }
    }

    private void StopCamera()
    {
        _cameraTimer.Stop();
        _capture?.Release();
        _capture?.Dispose();
        _capture = null;

        _startCameraButton.Enabled = true;
        _stopCameraButton.Enabled = false;
        SetStatus("Kamera durduruldu.");
    }

    private void ReadCameraFrame()
    {
        if (_capture is null)
        {
            return;
        }

        using var frame = new Mat();
        if (!_capture.Read(frame) || frame.Empty())
        {
            return;
        }

        ProcessFrame(frame);
    }

    private void SelectImage()
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Yuz iceren bir goruntu secin",
            Filter = "Goruntu dosyalari|*.jpg;*.jpeg;*.png;*.bmp|Tum dosyalar|*.*",
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            var image = Cv2.ImRead(dialog.FileName);
            if (image.Empty())
            {
                ShowError("Goruntu okunamadi. Desteklenen bir dosya secin.");
                return;
            }

            using (image)
            {
                ProcessFrame(image);
            }

            SetStatus($"Goruntu yuklendi: {Path.GetFileName(dialog.FileName)}");
        }
        catch (OpenCVException ex)
        {
            ShowError($"Goruntu islenemedi: {ex.Message}");
        }
    }

    private void ProcessFrame(Mat frame)
    {
        Rect[] faces;
        try
        {
            faces = _detector.Detect(frame);
        }
        catch (OpenCVException ex)
        {
            SetStatus($"Algilama hatasi: {ex.Message}");
            return;
        }

        _lastFrame?.Dispose();
        _lastFrame = frame.Clone();
        _lastFaces = faces;

        using var bitmap = BitmapConverter.ToBitmap(frame);
        using (var graphics = Graphics.FromImage(bitmap))
        {
            graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

            foreach (var face in faces)
            {
                var (label, color) = DescribeFace(frame, face);

                using var pen = new Pen(color, 3f);
                graphics.DrawRectangle(pen, face.X, face.Y, face.Width, face.Height);

                var textSize = graphics.MeasureString(label, _overlayFont);
                var textY = Math.Max(0f, face.Y - textSize.Height - 2f);

                using var background = new SolidBrush(Color.FromArgb(190, 0, 0, 0));
                graphics.FillRectangle(background, face.X, textY, textSize.Width + 8f, textSize.Height + 2f);
                graphics.DrawString(label, _overlayFont, Brushes.White, face.X + 4f, textY + 1f);
            }
        }

        _picture.Image?.Dispose();
        _picture.Image = new Bitmap(bitmap);

        UpdateResults(faces.Length);
    }

    private (string Label, Color Color) DescribeFace(Mat frame, Rect face)
    {
        if (!_recognition.IsTrained)
        {
            return ("Yuz", Color.FromArgb(46, 204, 113));
        }

        var prediction = _recognition.Predict(frame, face);
        if (prediction is null)
        {
            return ("Bilinmeyen", Color.FromArgb(230, 150, 30));
        }

        var (label, score) = prediction.Value;
        if (score < 45)
        {
            return ("Bilinmeyen", Color.FromArgb(230, 150, 30));
        }

        var color = score >= 55 ? Color.FromArgb(46, 204, 113) : Color.FromArgb(230, 150, 30);
        return ($"{label}  %{score:0}", color);
    }

    private void UpdateResults(int faceCount)
    {
        _resultList.BeginUpdate();
        _resultList.Items.Clear();
        _resultList.Items.Add($"Algilanan yuz: {faceCount}");

        if (_recognition.IsTrained && _lastFrame is not null)
        {
            foreach (var face in _lastFaces)
            {
                var prediction = _recognition.Predict(_lastFrame, face);
                if (prediction is null || prediction.Value.Score < 45)
                {
                    _resultList.Items.Add("Tahmin: bilinmeyen");
                }
                else
                {
                    _resultList.Items.Add(
                        $"Tahmin: {prediction.Value.Label}  (guven %{prediction.Value.Score:0})");
                }
            }
        }
        else if (faceCount > 0)
        {
            _resultList.Items.Add("Tanima modeli egitilmedi.");
        }

        _resultList.EndUpdate();
    }

    private void AddSample()
    {
        var label = _labelInput.Text.Trim();
        if (label.Length == 0)
        {
            MessageBox.Show(this, "Lutfen bir etiket (kisi adi) girin.", "Eksik bilgi",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (_lastFrame is null || _lastFaces.Length == 0)
        {
            MessageBox.Show(this, "Once kamera veya goruntu uzerinde bir yuz algilanmali.", "Yuz bulunamadi",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            var face = _lastFaces.OrderByDescending(f => f.Width * f.Height).First();
            var path = _recognition.SaveSample(_lastFrame, face, label);
            UpdateModelInfo();
            SetStatus($"Ornek kaydedildi: {Path.GetFileName(Path.GetDirectoryName(path))}/{Path.GetFileName(path)}");
        }
        catch (Exception ex) when (ex is IOException or OpenCVException or UnauthorizedAccessException)
        {
            ShowError($"Ornek kaydedilemedi: {ex.Message}");
        }
    }

    private void TrainModel()
    {
        try
        {
            var count = _recognition.Train();
            UpdateModelInfo();
            SetStatus($"Model egitildi. {count} ornek, {_recognition.TrainedLabels.Count} etiket.");
            UpdateResults(_lastFaces.Length);
        }
        catch (InvalidOperationException ex)
        {
            MessageBox.Show(this, ex.Message, "Egitim yapilamadi",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        catch (OpenCVException ex)
        {
            ShowError($"Model egitilemedi: {ex.Message}");
        }
    }

    private void UpdateModelInfo()
    {
        var labels = Directory.Exists(_recognition.SamplesRoot)
            ? Directory.GetDirectories(_recognition.SamplesRoot)
                .Where(d => Directory.GetFiles(d, "*.png").Length > 0)
                .Select(Path.GetFileName)
                .Where(n => !string.IsNullOrWhiteSpace(n))
                .OrderBy(n => n)
                .ToList()
            : new System.Collections.Generic.List<string?>();

        var total = Directory.Exists(_recognition.SamplesRoot)
            ? Directory.GetDirectories(_recognition.SamplesRoot).Sum(d => Directory.GetFiles(d, "*.png").Length)
            : 0;

        _sampleInfo.Text = labels.Count == 0
            ? "Kayitli ornek yok. Etiket girip 'Ornek Ekle' ile baslayin."
            : $"Etiketler ({labels.Count}): {string.Join(", ", labels)}\nToplam ornek: {total}";

        _modelLabel.Text = _recognition.IsTrained
            ? "Model durumu: egitilmis (LBPH). Tahminler aktif."
            : "Model durumu: egitilmemis. 'Modeli Egit' ile olusturun.";
    }

    private void SetStatus(string message) => _statusLabel.Text = message;

    private void ShowError(string message)
    {
        SetStatus(message);
        MessageBox.Show(this, message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }

    private void Cleanup()
    {
        _cameraTimer.Stop();
        _cameraTimer.Dispose();
        _capture?.Dispose();
        _detector.Dispose();
        _recognition.Dispose();
        _lastFrame?.Dispose();
        _overlayFont.Dispose();
    }

    /// <summary>README ekran goruntusu icin verilen goruntuyu isler.</summary>
    internal void PrepareDemo(string imagePath)
    {
        using var image = Cv2.ImRead(imagePath);
        if (image.Empty())
        {
            SetStatus($"Demo goruntusu okunamadi: {imagePath}");
            return;
        }

        ProcessFrame(image);
        SetStatus($"Ornek goruntu: {Path.GetFileName(imagePath)}  |  {_lastFaces.Length} yuz algilandi.");
    }
}
