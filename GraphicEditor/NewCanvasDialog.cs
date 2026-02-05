namespace ImageEditor
{
    public partial class NewCanvasDialog : Form
    {
        public int CanvasWidth { get; private set; } = 800;
        public int CanvasHeight { get; private set; } = 600;

        public NewCanvasDialog()
        {
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            Text = "Новый холст";
            Size = new Size(300, 200);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;

            var widthLabel = new Label
            {
                Text = "Ширина:",
                Location = new Point(20, 20),
                AutoSize = true
            };

            var widthBox = new NumericUpDown
            {
                Location = new Point(100, 20),
                Width = 150,
                Minimum = 100,
                Maximum = 5000,
                Value = CanvasWidth
            };

            var heightLabel = new Label
            {
                Text = "Высота:",
                Location = new Point(20, 60),
                AutoSize = true
            };

            var heightBox = new NumericUpDown
            {
                Location = new Point(100, 60),
                Width = 150,
                Minimum = 100,
                Maximum = 5000,
                Value = CanvasHeight
            };

            var okButton = new Button
            {
                Text = "Создать",
                Location = new Point(100, 110),
                Width = 80
            };

            var cancelButton = new Button
            {
                Text = "Отмена",
                Location = new Point(190, 110),
                Width = 80
            };

            okButton.Click += (s, e) =>
            {
                CanvasWidth = (int)widthBox.Value;
                CanvasHeight = (int)heightBox.Value;
                DialogResult = DialogResult.OK;
                Close();
            };

            cancelButton.Click += (s, e) =>
            {
                DialogResult = DialogResult.Cancel;
                Close();
            };

            Controls.AddRange(new Control[] {
                widthLabel, widthBox, heightLabel, heightBox, okButton, cancelButton
            });
        }
    }
}