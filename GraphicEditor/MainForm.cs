using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;

namespace ImageEditor
{
    public partial class MainForm : Form
    {
        private Bitmap? currentImage;
        private Bitmap? originalImage;
        private readonly Stack<Bitmap> undoStack = new();
        private readonly Stack<Bitmap> redoStack = new();

        private bool isDrawing = false;
        private Point lastPoint;
        private Color drawingColor = Color.Black;
        private int penSize = 3;

        private bool isSelecting = false;
        private Rectangle selectionRect;
        private Point selectionStart;

        private Tool currentTool = Tool.Select;

        private enum Tool
        {
            Select,
            Draw,
            Crop
        }

        private PictureBox? pictureBox;
        private MenuStrip? menuStrip;
        private ToolStrip? toolStrip;
        private Panel? propertiesPanel;

        public MainForm()
        {
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            Text = "Графический редактор";
            Size = new Size(1200, 800);
            StartPosition = FormStartPosition.CenterScreen;

            CreateMenu();
            CreateToolbar();
            CreatePictureBox();
            CreatePropertiesPanel();

            var splitContainer = new SplitContainer
            {
                Dock = DockStyle.Fill,
                SplitterDistance = 800
            };
            splitContainer.Panel1.Controls.Add(pictureBox);
            splitContainer.Panel2.Controls.Add(propertiesPanel);

            Controls.Add(splitContainer);
            Controls.Add(toolStrip);
            Controls.Add(menuStrip);
        }

        private void CreateMenu()
        {
            menuStrip = new MenuStrip();

            var fileMenu = new ToolStripMenuItem("Файл");
            fileMenu.DropDownItems.Add("Новый", null, NewFile_Click);
            fileMenu.DropDownItems.Add("Открыть", null, OpenFile_Click);
            fileMenu.DropDownItems.Add("Сохранить", null, SaveFile_Click);
            fileMenu.DropDownItems.Add("Сохранить как", null, SaveFileAs_Click);
            fileMenu.DropDownItems.Add(new ToolStripSeparator());
            fileMenu.DropDownItems.Add("Выход", null, (s, e) => Close());

            var editMenu = new ToolStripMenuItem("Правка");
            editMenu.DropDownItems.Add("Отменить Ctrl+Z", null, Undo_Click);
            editMenu.DropDownItems.Add("Повторить Ctrl+Y", null, Redo_Click);

            var toolsMenu = new ToolStripMenuItem("Инструменты");
            toolsMenu.DropDownItems.Add("Выделение", null, (s, e) => SetTool(Tool.Select));
            toolsMenu.DropDownItems.Add("Рисование", null, (s, e) => SetTool(Tool.Draw));
            toolsMenu.DropDownItems.Add("Обрезка", null, (s, e) => SetTool(Tool.Crop));
            toolsMenu.DropDownItems.Add("Поворот на 90°", null, Rotate_Click);

            var filtersMenu = new ToolStripMenuItem("Фильтры");
            filtersMenu.DropDownItems.Add("Яркость...", null, Brightness_Click);
            filtersMenu.DropDownItems.Add("Контраст...", null, Contrast_Click);
            filtersMenu.DropDownItems.Add("Размытие", null, Blur_Click);
            filtersMenu.DropDownItems.Add("Черно-белый", null, Grayscale_Click);
            filtersMenu.DropDownItems.Add("Сепия", null, Sepia_Click);
            filtersMenu.DropDownItems.Add("Негатив", null, Negative_Click);

            menuStrip.Items.Add(fileMenu);
            menuStrip.Items.Add(editMenu);
            menuStrip.Items.Add(toolsMenu);
            menuStrip.Items.Add(filtersMenu);
        }

        private void CreateToolbar()
        {
            toolStrip = new ToolStrip();

            toolStrip.Items.Add(new ToolStripButton("Новый", null, NewFile_Click) { ToolTipText = "Новый файл (Ctrl+N)" });
            toolStrip.Items.Add(new ToolStripButton("Открыть", null, OpenFile_Click) { ToolTipText = "Открыть файл (Ctrl+O)" });
            toolStrip.Items.Add(new ToolStripButton("Сохранить", null, SaveFile_Click) { ToolTipText = "Сохранить (Ctrl+S)" });
            toolStrip.Items.Add(new ToolStripSeparator());

            toolStrip.Items.Add(new ToolStripButton("Отменить", null, Undo_Click) { ToolTipText = "Отменить (Ctrl+Z)" });
            toolStrip.Items.Add(new ToolStripButton("Повторить", null, Redo_Click) { ToolTipText = "Повторить (Ctrl+Y)" });
            toolStrip.Items.Add(new ToolStripSeparator());

            var selectBtn = new ToolStripButton("Выделение", null, (s, e) => SetTool(Tool.Select))
            {
                ToolTipText = "Инструмент выделения",
                DisplayStyle = ToolStripItemDisplayStyle.ImageAndText
            };

            var drawBtn = new ToolStripButton("Рисование", null, (s, e) => SetTool(Tool.Draw))
            {
                ToolTipText = "Инструмент рисования",
                DisplayStyle = ToolStripItemDisplayStyle.ImageAndText
            };

            var cropBtn = new ToolStripButton("Обрезка", null, (s, e) => SetTool(Tool.Crop))
            {
                ToolTipText = "Инструмент обрезки",
                DisplayStyle = ToolStripItemDisplayStyle.ImageAndText
            };

            toolStrip.Items.Add(selectBtn);
            toolStrip.Items.Add(drawBtn);
            toolStrip.Items.Add(cropBtn);
            toolStrip.Items.Add(new ToolStripButton("Поворот", null, Rotate_Click) { ToolTipText = "Повернуть на 90°" });

            var toolButtons = new[] { selectBtn, drawBtn, cropBtn };
            foreach (var btn in toolButtons)
            {
                btn.CheckOnClick = true;
            }
        }

        private void CreatePictureBox()
        {
            pictureBox = new PictureBox
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                SizeMode = PictureBoxSizeMode.Zoom,
                BorderStyle = BorderStyle.FixedSingle
            };
            pictureBox.MouseDown += PictureBox_MouseDown;
            pictureBox.MouseMove += PictureBox_MouseMove;
            pictureBox.MouseUp += PictureBox_MouseUp;
            pictureBox.Paint += PictureBox_Paint;
        }

        private void PictureBox_Paint(object? sender, PaintEventArgs e)
        {
            if (isSelecting && selectionRect.Width > 0 && selectionRect.Height > 0)
            {
                using var pen = new Pen(Color.Red, 2) { DashStyle = DashStyle.Dash };
                e.Graphics.DrawRectangle(pen, selectionRect);
            }
        }

        private void CreatePropertiesPanel()
        {
            propertiesPanel = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(10),
                AutoScroll = true
            };

            var y = 10;

            var colorLabel = new Label
            {
                Text = "Цвет рисования:",
                Location = new Point(10, y),
                AutoSize = true
            };
            propertiesPanel.Controls.Add(colorLabel);
            y += 25;

            var colorButton = new Button
            {
                Text = "Выбрать цвет",
                Location = new Point(10, y),
                Size = new Size(150, 30),
                BackColor = drawingColor
            };
            colorButton.Click += ColorButton_Click;
            propertiesPanel.Controls.Add(colorButton);
            y += 40;

            var sizeLabel = new Label
            {
                Text = "Размер кисти:",
                Location = new Point(10, y),
                AutoSize = true
            };
            propertiesPanel.Controls.Add(sizeLabel);
            y += 25;

            var sizeTrackBar = new TrackBar
            {
                Location = new Point(10, y),
                Width = 150,
                Minimum = 1,
                Maximum = 50,
                Value = penSize,
                TickStyle = TickStyle.None
            };
            sizeTrackBar.ValueChanged += (s, e) => penSize = sizeTrackBar.Value;
            propertiesPanel.Controls.Add(sizeTrackBar);
            y += 50;

            var filterLabel = new Label
            {
                Text = "Быстрые фильтры:",
                Location = new Point(10, y),
                AutoSize = true
            };
            propertiesPanel.Controls.Add(filterLabel);
            y += 30;

            var buttons = new[]
            {
                ("Черно-белый", (Action)(() => ApplyGrayscale())),
                ("Сепия", (Action)(() => ApplySepia())),
                ("Негатив", (Action)(() => ApplyNegative())),
                ("Размытие", (Action)(() => ApplyBlur())),
                ("Яркость +20", (Action)(() => { SaveState(); AdjustBrightness(20); })),
                ("Контраст +30", (Action)(() => { SaveState(); AdjustContrast(30); }))
            };

            foreach (var (text, action) in buttons)
            {
                var btn = new Button
                {
                    Text = text,
                    Location = new Point(10, y),
                    Size = new Size(150, 30)
                };
                btn.Click += (s, e) => action();
                propertiesPanel.Controls.Add(btn);
                y += 35;
            }
        }

        private void NewFile_Click(object? sender, EventArgs e)
        {
            using var dialog = new NewCanvasDialog();
            if (dialog.ShowDialog() == DialogResult.OK)
            {
                SaveState();
                currentImage = new Bitmap(dialog.CanvasWidth, dialog.CanvasHeight);
                using var g = Graphics.FromImage(currentImage);
                g.Clear(Color.White);
                pictureBox!.Image = currentImage;
                undoStack.Clear();
                redoStack.Clear();
            }
        }

        private void OpenFile_Click(object? sender, EventArgs e)
        {
            using var dialog = new OpenFileDialog
            {
                Filter = "Изображения|*.jpg;*.jpeg;*.png;*.bmp;*.gif|Все файлы|*.*"
            };

            if (dialog.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    SaveState();
                    currentImage = new Bitmap(dialog.FileName);
                    originalImage = (Bitmap)currentImage.Clone();
                    pictureBox!.Image = currentImage;
                    undoStack.Clear();
                    redoStack.Clear();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка загрузки файла: {ex.Message}", "Ошибка",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void SaveFile_Click(object? sender, EventArgs e)
        {
            if (currentImage == null)
            {
                MessageBox.Show("Нет изображения для сохранения", "Внимание",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            SaveFile();
        }

        private void SaveFileAs_Click(object? sender, EventArgs e)
        {
            SaveFile();
        }

        private void SaveFile()
        {
            using var dialog = new SaveFileDialog
            {
                Filter = "JPEG Image|*.jpg|PNG Image|*.png|Bitmap Image|*.bmp|GIF Image|*.gif"
            };

            if (dialog.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    var format = Path.GetExtension(dialog.FileName).ToLower() switch
                    {
                        ".jpg" or ".jpeg" => System.Drawing.Imaging.ImageFormat.Jpeg,
                        ".png" => System.Drawing.Imaging.ImageFormat.Png,
                        ".bmp" => System.Drawing.Imaging.ImageFormat.Bmp,
                        ".gif" => System.Drawing.Imaging.ImageFormat.Gif,
                        _ => System.Drawing.Imaging.ImageFormat.Png
                    };

                    currentImage!.Save(dialog.FileName, format);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка сохранения: {ex.Message}", "Ошибка",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void Undo_Click(object? sender, EventArgs e)
        {
            if (undoStack.Count > 0)
            {
                redoStack.Push((Bitmap)currentImage!.Clone());
                currentImage = undoStack.Pop();
                pictureBox!.Image = currentImage;
            }
        }

        private void Redo_Click(object? sender, EventArgs e)
        {
            if (redoStack.Count > 0)
            {
                undoStack.Push((Bitmap)currentImage!.Clone());
                currentImage = redoStack.Pop();
                pictureBox!.Image = currentImage;
            }
        }

        private void Rotate_Click(object? sender, EventArgs e)
        {
            if (currentImage == null) return;

            SaveState();
            currentImage.RotateFlip(RotateFlipType.Rotate90FlipNone);
            pictureBox!.Image = currentImage;
        }

        private void ColorButton_Click(object? sender, EventArgs e)
        {
            using var dialog = new ColorDialog { Color = drawingColor };
            if (dialog.ShowDialog() == DialogResult.OK)
            {
                drawingColor = dialog.Color;
                if (sender is Button btn)
                    btn.BackColor = drawingColor;
            }
        }


        private void Brightness_Click(object? sender, EventArgs e)
        {
            if (currentImage == null) return;

            using var dialog = new ValueDialog("Яркость", -100, 100, 0);
            if (dialog.ShowDialog() == DialogResult.OK)
            {
                SaveState();
                AdjustBrightness(dialog.Value);
            }
        }

        private void Contrast_Click(object? sender, EventArgs e)
        {
            if (currentImage == null) return;

            using var dialog = new ValueDialog("Контраст", -100, 100, 0);
            if (dialog.ShowDialog() == DialogResult.OK)
            {
                SaveState();
                AdjustContrast(dialog.Value);
            }
        }

        private void Blur_Click(object? sender, EventArgs e)
        {
            if (currentImage == null) return;

            SaveState();
            ApplyBlur();
        }

        private void Grayscale_Click(object? sender, EventArgs e)
        {
            if (currentImage == null) return;

            SaveState();
            ApplyGrayscale();
        }

        private void Sepia_Click(object? sender, EventArgs e)
        {
            if (currentImage == null) return;

            SaveState();
            ApplySepia();
        }

        private void Negative_Click(object? sender, EventArgs e)
        {
            if (currentImage == null) return;

            SaveState();
            ApplyNegative();
        }


        private void PictureBox_MouseDown(object? sender, MouseEventArgs e)
        {
            if (currentImage == null) return;

            if (currentTool == Tool.Draw && e.Button == MouseButtons.Left)
            {
                isDrawing = true;
                lastPoint = e.Location;
                SaveState();
            }
            else if ((currentTool == Tool.Select || currentTool == Tool.Crop) && e.Button == MouseButtons.Left)
            {
                isSelecting = true;
                selectionStart = e.Location;
                selectionRect = new Rectangle(e.Location, Size.Empty);
            }
        }

        private void PictureBox_MouseMove(object? sender, MouseEventArgs e)
        {
            if (currentImage == null) return;

            if (isDrawing && currentTool == Tool.Draw)
            {
                DrawOnImage(e.Location);
                lastPoint = e.Location;
            }
            else if (isSelecting)
            {
                selectionRect = new Rectangle(
                    Math.Min(selectionStart.X, e.X),
                    Math.Min(selectionStart.Y, e.Y),
                    Math.Abs(e.X - selectionStart.X),
                    Math.Abs(e.Y - selectionStart.Y));
                pictureBox!.Invalidate();
            }
        }

        private void PictureBox_MouseUp(object? sender, MouseEventArgs e)
        {
            if (currentTool == Tool.Draw)
            {
                isDrawing = false;
            }
            else if (currentTool == Tool.Crop && selectionRect.Width > 0 && selectionRect.Height > 0)
            {
                ApplyCrop();
            }
            else if (currentTool == Tool.Select)
            {
                isSelecting = false;
            }
        }


        private void DrawOnImage(Point currentPoint)
        {
            try
            {
                var startPoint = ConvertToImageCoordinates(lastPoint);
                var endPoint = ConvertToImageCoordinates(currentPoint);

                if (startPoint != Point.Empty && endPoint != Point.Empty)
                {
                    using (var g = Graphics.FromImage(currentImage!))
                    {
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        using (var pen = new Pen(drawingColor, penSize))
                        {
                            g.DrawLine(pen, startPoint, endPoint);
                        }
                    }

                    pictureBox!.Image = currentImage;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Ошибка рисования: {ex.Message}");
            }
        }

        private Point ConvertToImageCoordinates(Point screenPoint)
        {
            if (pictureBox?.Image == null || currentImage == null)
                return Point.Empty;

            var displayRect = GetImageDisplayRectangle();
            if (displayRect.Width == 0 || displayRect.Height == 0)
                return Point.Empty;

            if (!displayRect.Contains(screenPoint))
                return Point.Empty;

            float scaleX = (float)currentImage.Width / displayRect.Width;
            float scaleY = (float)currentImage.Height / displayRect.Height;

            int x = (int)((screenPoint.X - displayRect.X) * scaleX);
            int y = (int)((screenPoint.Y - displayRect.Y) * scaleY);

            x = Math.Clamp(x, 0, currentImage.Width - 1);
            y = Math.Clamp(y, 0, currentImage.Height - 1);

            return new Point(x, y);
        }

        private Rectangle GetImageDisplayRectangle()
        {
            if (pictureBox?.Image == null) return Rectangle.Empty;

            var imageSize = pictureBox.Image.Size;
            var containerSize = pictureBox.ClientSize;

            float imageAspect = imageSize.Width / (float)imageSize.Height;
            float containerAspect = containerSize.Width / (float)containerSize.Height;

            int width, height;

            if (containerAspect > imageAspect)
            {
                height = containerSize.Height;
                width = (int)(height * imageAspect);
            }
            else
            {
                width = containerSize.Width;
                height = (int)(width / imageAspect);
            }

            int x = (containerSize.Width - width) / 2;
            int y = (containerSize.Height - height) / 2;

            return new Rectangle(x, y, width, height);
        }

        private void SetTool(Tool tool)
        {
            currentTool = tool;
            isSelecting = false;
            selectionRect = Rectangle.Empty;
            pictureBox!.Invalidate();

            foreach (ToolStripItem item in toolStrip!.Items)
            {
                if (item is ToolStripButton btn && btn.Text is "Выделение" or "Рисование" or "Обрезка")
                {
                    btn.Checked = (btn.Text == tool.ToString());
                }
            }
        }


        private void SaveState()
        {
            if (currentImage != null)
            {
                undoStack.Push((Bitmap)currentImage.Clone());
                redoStack.Clear();
            }
        }

        private void ApplyCrop()
        {
            if (selectionRect.Width == 0 || selectionRect.Height == 0) return;

            SaveState();

            var displayRect = GetImageDisplayRectangle();
            var scaleX = (float)currentImage!.Width / displayRect.Width;
            var scaleY = (float)currentImage.Height / displayRect.Height;

            var cropRect = new Rectangle(
                (int)((selectionRect.X - displayRect.X) * scaleX),
                (int)((selectionRect.Y - displayRect.Y) * scaleY),
                (int)(selectionRect.Width * scaleX),
                (int)(selectionRect.Height * scaleY));

            cropRect.Intersect(new Rectangle(0, 0, currentImage.Width, currentImage.Height));

            if (cropRect.Width > 0 && cropRect.Height > 0)
            {
                var croppedImage = new Bitmap(cropRect.Width, cropRect.Height);
                using var g = Graphics.FromImage(croppedImage);
                g.DrawImage(currentImage, new Rectangle(0, 0, cropRect.Width, cropRect.Height),
                    cropRect, GraphicsUnit.Pixel);

                currentImage = croppedImage;
                pictureBox!.Image = currentImage;
                selectionRect = Rectangle.Empty;
            }
        }

        private void AdjustBrightness(int brightness)
        {
            var bitmap = new Bitmap(currentImage!.Width, currentImage.Height);

            for (int x = 0; x < bitmap.Width; x++)
            {
                for (int y = 0; y < bitmap.Height; y++)
                {
                    var pixel = currentImage.GetPixel(x, y);
                    int r = Clamp(pixel.R + brightness);
                    int g = Clamp(pixel.G + brightness);
                    int b = Clamp(pixel.B + brightness);
                    bitmap.SetPixel(x, y, Color.FromArgb(pixel.A, r, g, b));
                }
            }

            currentImage = bitmap;
            pictureBox!.Image = currentImage;
        }

        private void AdjustContrast(int contrast)
        {
            var bitmap = new Bitmap(currentImage!.Width, currentImage.Height);
            double factor = (259.0 * (contrast + 255)) / (255.0 * (259 - contrast));

            for (int x = 0; x < bitmap.Width; x++)
            {
                for (int y = 0; y < bitmap.Height; y++)
                {
                    var pixel = currentImage.GetPixel(x, y);
                    int r = Clamp((int)(factor * (pixel.R - 128) + 128));
                    int g = Clamp((int)(factor * (pixel.G - 128) + 128));
                    int b = Clamp((int)(factor * (pixel.B - 128) + 128));
                    bitmap.SetPixel(x, y, Color.FromArgb(pixel.A, r, g, b));
                }
            }

            currentImage = bitmap;
            pictureBox!.Image = currentImage;
        }

        private void ApplyBlur()
        {
            var bitmap = new Bitmap(currentImage!.Width, currentImage.Height);
            int radius = 2;

            for (int x = radius; x < currentImage.Width - radius; x++)
            {
                for (int y = radius; y < currentImage.Height - radius; y++)
                {
                    int r = 0, g = 0, b = 0;
                    int count = 0;

                    for (int i = -radius; i <= radius; i++)
                    {
                        for (int j = -radius; j <= radius; j++)
                        {
                            var pixel = currentImage.GetPixel(x + i, y + j);
                            r += pixel.R;
                            g += pixel.G;
                            b += pixel.B;
                            count++;
                        }
                    }

                    r /= count;
                    g /= count;
                    b /= count;
                    bitmap.SetPixel(x, y, Color.FromArgb(currentImage.GetPixel(x, y).A, r, g, b));
                }
            }

            currentImage = bitmap;
            pictureBox!.Image = currentImage;
        }

        private void ApplyGrayscale()
        {
            var bitmap = new Bitmap(currentImage!.Width, currentImage.Height);

            for (int x = 0; x < bitmap.Width; x++)
            {
                for (int y = 0; y < bitmap.Height; y++)
                {
                    var pixel = currentImage.GetPixel(x, y);
                    int gray = (int)(pixel.R * 0.299 + pixel.G * 0.587 + pixel.B * 0.114);
                    bitmap.SetPixel(x, y, Color.FromArgb(pixel.A, gray, gray, gray));
                }
            }

            currentImage = bitmap;
            pictureBox!.Image = currentImage;
        }

        private void ApplySepia()
        {
            var bitmap = new Bitmap(currentImage!.Width, currentImage.Height);

            for (int x = 0; x < bitmap.Width; x++)
            {
                for (int y = 0; y < bitmap.Height; y++)
                {
                    var pixel = currentImage.GetPixel(x, y);
                    int r = (int)(pixel.R * 0.393 + pixel.G * 0.769 + pixel.B * 0.189);
                    int g = (int)(pixel.R * 0.349 + pixel.G * 0.686 + pixel.B * 0.168);
                    int b = (int)(pixel.R * 0.272 + pixel.G * 0.534 + pixel.B * 0.131);

                    r = Clamp(r);
                    g = Clamp(g);
                    b = Clamp(b);
                    bitmap.SetPixel(x, y, Color.FromArgb(pixel.A, r, g, b));
                }
            }

            currentImage = bitmap;
            pictureBox!.Image = currentImage;
        }

        private void ApplyNegative()
        {
            var bitmap = new Bitmap(currentImage!.Width, currentImage.Height);

            for (int x = 0; x < bitmap.Width; x++)
            {
                for (int y = 0; y < bitmap.Height; y++)
                {
                    var pixel = currentImage.GetPixel(x, y);
                    bitmap.SetPixel(x, y, Color.FromArgb(
                        pixel.A, 255 - pixel.R, 255 - pixel.G, 255 - pixel.B));
                }
            }

            currentImage = bitmap;
            pictureBox!.Image = currentImage;
        }

        private static int Clamp(int value) => Math.Clamp(value, 0, 255);


        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            switch (keyData)
            {
                case Keys.Control | Keys.Z:
                    Undo_Click(null, EventArgs.Empty);
                    return true;

                case Keys.Control | Keys.Y:
                    Redo_Click(null, EventArgs.Empty);
                    return true;

                case Keys.Control | Keys.N:
                    NewFile_Click(null, EventArgs.Empty);
                    return true;

                case Keys.Control | Keys.O:
                    OpenFile_Click(null, EventArgs.Empty);
                    return true;

                case Keys.Control | Keys.S:
                    SaveFile_Click(null, EventArgs.Empty);
                    return true;

                case Keys.Delete when currentTool == Tool.Select && !selectionRect.IsEmpty:
                    SaveState();
                    using (var g = Graphics.FromImage(currentImage!))
                    {
                        g.FillRectangle(Brushes.White, selectionRect);
                    }
                    pictureBox!.Invalidate();
                    return true;

                case Keys.Escape: 
                    if (currentTool == Tool.Select || currentTool == Tool.Crop)
                    {
                        isSelecting = false;
                        selectionRect = Rectangle.Empty;
                        pictureBox!.Invalidate();
                        return true;
                    }
                    break;

                case Keys.Control | Keys.A: 
                    if (currentImage != null && currentTool == Tool.Select)
                    {
                        var displayRect = GetImageDisplayRectangle();
                        if (displayRect.Width > 0 && displayRect.Height > 0)
                        {
                            selectionRect = displayRect;
                            pictureBox!.Invalidate();
                            return true;
                        }
                    }
                    break;

                case Keys.Control | Keys.C: 
                    if (currentTool == Tool.Select && !selectionRect.IsEmpty)
                    {
                        return true;
                    }
                    break;
            }

            return base.ProcessCmdKey(ref msg, keyData);
        }

    }
}