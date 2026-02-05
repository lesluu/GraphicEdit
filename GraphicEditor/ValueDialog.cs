namespace ImageEditor
{
    public class ValueDialog : Form
    {
        public int Value { get; private set; }

        public ValueDialog(string title, int min, int max, int defaultValue)
        {
            InitializeComponent(title, min, max, defaultValue);
        }

        private void InitializeComponent(string title, int min, int max, int defaultValue)
        {
            Text = title;
            Size = new Size(300, 150);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;

            var label = new Label
            {
                Text = $"Установите значение ({min}...{max}):",
                Location = new Point(20, 20),
                AutoSize = true
            };

            var trackBar = new TrackBar
            {
                Location = new Point(20, 50),
                Width = 250,
                Minimum = min,
                Maximum = max,
                Value = defaultValue
            };

            var valueLabel = new Label
            {
                Text = defaultValue.ToString(),
                Location = new Point(20, 90),
                AutoSize = true
            };

            trackBar.ValueChanged += (s, e) =>
            {
                valueLabel.Text = trackBar.Value.ToString();
            };

            var okButton = new Button
            {
                Text = "OK",
                Location = new Point(100, 85),
                Width = 80
            };

            var cancelButton = new Button
            {
                Text = "Отмена",
                Location = new Point(190, 85),
                Width = 80
            };

            okButton.Click += (s, e) =>
            {
                Value = trackBar.Value;
                DialogResult = DialogResult.OK;
                Close();
            };

            cancelButton.Click += (s, e) =>
            {
                DialogResult = DialogResult.Cancel;
                Close();
            };

            Controls.Add(label);
            Controls.Add(trackBar);
            Controls.Add(valueLabel);
            Controls.Add(okButton);
            Controls.Add(cancelButton);
        }
    }
}