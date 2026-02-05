using System;
using System.Drawing;
using System.Windows.Forms;

namespace ImageEditor
{
    public class NewFileDialog : Form
    {
        public int Width { get; private set; } = 800;
        public int Height { get; private set; } = 600;

        public NewFileDialog()
        {
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            this.Text = "Новый файл";
            this.Size = new Size(300, 200);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;

            System.Windows.Forms.Label widthLabel = new System.Windows.Forms.Label
            {
                Text = "Ширина:",
                Location = new Point(20, 20),
                AutoSize = true
            };

            NumericUpDown widthBox = new NumericUpDown
            {
                Location = new Point(100, 20),
                Width = 150,
                Minimum = 100,
                Maximum = 5000,
                Value = Width
            };

            System.Windows.Forms.Label heightLabel = new System.Windows.Forms.Label
            {
                Text = "Высота:",
                Location = new Point(20, 60),
                AutoSize = true
            };

            NumericUpDown heightBox = new NumericUpDown
            {
                Location = new Point(100, 60),
                Width = 150,
                Minimum = 100,
                Maximum = 5000,
                Value = Height
            };

            Button okButton = new Button
            {
                Text = "Создать",
                Location = new Point(100, 110),
                Width = 80
            };

            Button cancelButton = new Button
            {
                Text = "Отмена",
                Location = new Point(190, 110),
                Width = 80
            };

            okButton.Click += (s, e) =>
            {
                Width = (int)widthBox.Value;
                Height = (int)heightBox.Value;
                DialogResult = DialogResult.OK;
                Close();
            };

            cancelButton.Click += (s, e) =>
            {
                DialogResult = DialogResult.Cancel;
                Close();
            };

            this.Controls.Add(widthLabel);
            this.Controls.Add(widthBox);
            this.Controls.Add(heightLabel);
            this.Controls.Add(heightBox);
            this.Controls.Add(okButton);
            this.Controls.Add(cancelButton);
        }
    }
}