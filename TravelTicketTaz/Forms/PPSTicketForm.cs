using System;
using System.Drawing;
using System.Windows.Forms;

namespace TravelTicketTaz.Forms
{
    public partial class PPSTicketForm : Form
    {
        private Panel headerPanel;
        private TableLayoutPanel operationsTable;

        public PPSTicketForm()
        {
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            this.Text = "PPS Ticket - Pressing Process";
            this.Size = new Size(1200, 900);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.White;

            CreateLayout();
        }

        private void CreateLayout()
        {
            // Main container
            var mainPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                RowCount = 3,
                ColumnCount = 1,
                BackColor = Color.White
            };
            mainPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 120)); // Header
            mainPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));  // Operations
            mainPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 60));  // Buttons

            // Create header
            headerPanel = CreateHeader();
            mainPanel.Controls.Add(headerPanel, 0, 0);

            // Create operations scroll panel
            var scrollPanel = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Color.White };
            operationsTable = CreateOperationsTable();
            scrollPanel.Controls.Add(operationsTable);
            mainPanel.Controls.Add(scrollPanel, 0, 1);

            // Create buttons
            var buttonsPanel = CreateButtons();
            mainPanel.Controls.Add(buttonsPanel, 0, 2);

            this.Controls.Add(mainPanel);
        }

        private Panel CreateHeader()
        {
            var panel = new Panel
            {
                Dock = DockStyle.Fill,
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = Color.White
            };

            // Kyocera logo
            var logoLabel = new Label
            {
                Text = "KYOCERA\nAVX",
                Font = new Font("Arial", 12, FontStyle.Bold),
                ForeColor = Color.Red,
                Location = new Point(10, 10),
                Size = new Size(80, 40)
            };
            panel.Controls.Add(logoLabel);

            // Header table
            var headerTable = new TableLayoutPanel
            {
                Location = new Point(100, 10),
                Size = new Size(700, 100),
                RowCount = 4,
                ColumnCount = 4,
                BackColor = Color.White
            };

            // Add header fields
            AddHeaderField(headerTable, "Plan:", "TAZ Pressing Haberer", 0, 0);
            AddHeaderField(headerTable, "Frame:", "24087220", 0, 2);
            AddHeaderField(headerTable, "Order Qty:", "4554.0", 1, 0);
            AddHeaderField(headerTable, "Shop Order:", "2217875770", 1, 2);
            AddHeaderField(headerTable, "Due Date:", "07/26/2024", 2, 0);
            AddHeaderField(headerTable, "Part:", "No Parent", 2, 2);
            AddHeaderField(headerTable, "Routing:", "RA-001", 3, 0);
            AddHeaderField(headerTable, "Spec:", "No Parent", 3, 2);

            panel.Controls.Add(headerTable);

            // Barcode area
            var barcodePanel = new Panel
            {
                Location = new Point(850, 10),
                Size = new Size(150, 100),
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = Color.White
            };
            var barcodeLabel = new Label
            {
                Text = "|||||||||||||\nBarcode",
                TextAlign = ContentAlignment.MiddleCenter,
                Dock = DockStyle.Fill,
                Font = new Font("Arial", 8)
            };
            barcodePanel.Controls.Add(barcodeLabel);
            panel.Controls.Add(barcodePanel);

            return panel;
        }

        private void AddHeaderField(TableLayoutPanel table, string label, string value, int row, int col)
        {
            var lbl = new Label
            {
                Text = label,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Arial", 8, FontStyle.Bold)
            };
            table.Controls.Add(lbl, col, row);

            var textBox = new TextBox
            {
                Text = value,
                Dock = DockStyle.Fill,
                Font = new Font("Arial", 8)
            };
            table.Controls.Add(textBox, col + 1, row);
        }

        private TableLayoutPanel CreateOperationsTable()
        {
            var table = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                ColumnCount = 6,
                BackColor = Color.White,
                CellBorderStyle = TableLayoutPanelCellBorderStyle.Single
            };

            // Column styles
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120)); // Operation
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));  // Details
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 50));  // Oper
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 80));  // Date
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 50));  // Good
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 50));  // Scrap

            // Add header
            AddTableHeader(table);

            // Add operations
            AddPressingOperation(table, 1);
            AddDelubeOperation(table, 2);
            AddDelubeDryOperation(table, 3);
            AddCarbonAnalysisOperation(table, 4);
            AddSinterOperation(table, 5);
            AddWetTestRackUpOperation(table, 6);
            AddWetTestFormationOperation(table, 7);
            AddWetTestOperation(table, 8);
            AddSortingOperation(table, 9);
            AddWeightCountOperation(table, 10);

            return table;
        }

        private void AddTableHeader(TableLayoutPanel table)
        {
            var headers = new[] { "Operation", "Details", "Oper", "Date", "Good", "Scrap" };

            for (int i = 0; i < headers.Length; i++)
            {
                var header = new Label
                {
                    Text = headers[i],
                    Font = new Font("Arial", 9, FontStyle.Bold),
                    BackColor = Color.LightGray,
                    TextAlign = ContentAlignment.MiddleCenter,
                    Dock = DockStyle.Fill,
                    Margin = new Padding(1)
                };
                table.Controls.Add(header, i, 0);
            }
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, 25));
        }

        private void AddPressingOperation(TableLayoutPanel table, int row)
        {
            // Operation name
            var opPanel = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            var opLabel = new Label
            {
                Text = "Pressing\nSOP: 45204",
                Font = new Font("Arial", 8, FontStyle.Bold),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.TopLeft
            };
            opPanel.Controls.Add(opLabel);
            table.Controls.Add(opPanel, 0, row);

            // Details panel with multiple fields
            var detailsPanel = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, AutoScroll = true };
            var detailsTable = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                RowCount = 6,
                ColumnCount = 6,
                BackColor = Color.White
            };

            // Row 1
            AddDetailField(detailsTable, "Powder:", "C415", 0, 0);
            AddDetailField(detailsTable, "Press:", "H", 0, 2);
            AddDetailField(detailsTable, "Wire Diameter:", "10", 0, 4);

            // Row 2
            AddDetailField(detailsTable, "Height:", "0.125 ± 0.002", 1, 0);
            AddDetailField(detailsTable, "Weight:", "22.59 ± 1.1", 1, 2);
            AddDetailField(detailsTable, "Wire Length:", "0.373", 1, 4);

            // Row 3
            AddDetailField(detailsTable, "Width:", "0.08 ± 0.002", 2, 0);
            AddDetailField(detailsTable, "Pressed Density:", "5.5", 2, 2);
            AddDetailField(detailsTable, "Wire Length high:", "0.383", 2, 4);

            // Row 4
            AddDetailField(detailsTable, "Thickness:", "0.025 ± 0.002", 3, 0);
            AddDetailField(detailsTable, "CV/gram:", "26585", 3, 2);
            AddDetailField(detailsTable, "Wire Length low:", "0.343", 3, 4);

            // Row 5
            AddDetailField(detailsTable, "Fill Depth:", "9.53", 4, 0);
            AddDetailField(detailsTable, "Crucible #:", "", 4, 2);
            AddDetailField(detailsTable, "Powder Lot:", "", 4, 4);

            // Row 6
            AddDetailField(detailsTable, "Press #:", "", 5, 0);
            AddDetailField(detailsTable, "Pressed Density:", "", 5, 2);
            AddDetailField(detailsTable, "Wire IMIR:", "", 5, 4);

            detailsPanel.Controls.Add(detailsTable);
            table.Controls.Add(detailsPanel, 1, row);

            // Checkboxes and date
            AddOperationControls(table, row);

            table.RowStyles.Add(new RowStyle(SizeType.Absolute, 120));
        }

        private void AddDelubeOperation(TableLayoutPanel table, int row)
        {
            AddSimpleOperation(table, row, "Delube", "SOP: 45302", new[] { "Run#:" });
        }

        private void AddDelubeDryOperation(TableLayoutPanel table, int row)
        {
            AddSimpleOperation(table, row, "Delube Dry", "SOP: 45302",
                new[] { "Time In:", "Dry In:", "Time Out:", "Dry Out:" });
        }

        private void AddCarbonAnalysisOperation(TableLayoutPanel table, int row)
        {
            AddSimpleOperation(table, row, "Carbon Analysis", "SOP: 45212", new string[] { });
        }

        private void AddSinterOperation(TableLayoutPanel table, int row)
        {
            AddSimpleOperation(table, row, "Sinter", "SOP: 45401, 45403",
                new[] { "Run#:", "Temperature: 1525", "Crucible Position:", "Minutes: 20", "Furnace: V", "Comments:" });
        }

        private void AddWetTestRackUpOperation(TableLayoutPanel table, int row)
        {
            AddSimpleOperation(table, row, "Wet Test Rack-Up", "SOP: 45406", new[] { "Sample Size: 15" });
        }

        private void AddWetTestFormationOperation(TableLayoutPanel table, int row)
        {
            AddSimpleOperation(table, row, "Wet Test Formation", "SOP: 46003",
                new[] { "Volts: 50", "Soak: 90", "Tank#:", "A/Strip: 0.051", "Strip#:" });
        }

        private void AddWetTestOperation(TableLayoutPanel table, int row)
        {
            AddSimpleOperation(table, row, "Wet Test", "SOP: 55403",
                new[] { "Target Cap: 12.37", "Cap:" });
        }

        private void AddSortingOperation(TableLayoutPanel table, int row)
        {
            AddSimpleOperation(table, row, "Sorting", "SOP: 45406", new[] { "Comments:" });
        }

        private void AddWeightCountOperation(TableLayoutPanel table, int row)
        {
            AddSimpleOperation(table, row, "Weight Count", "",
                new[] { "Rack-Up Quantity: 4554", "Actual Tare Count:" });
        }

        private void AddSimpleOperation(TableLayoutPanel table, int row, string operationName, string sop, string[] fields)
        {
            // Operation name
            var opPanel = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            var opLabel = new Label
            {
                Text = $"{operationName}\n{sop}",
                Font = new Font("Arial", 8, FontStyle.Bold),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.TopLeft
            };
            opPanel.Controls.Add(opLabel);
            table.Controls.Add(opPanel, 0, row);

            // Details
            var detailsPanel = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            var detailsTable = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                RowCount = Math.Max(1, (fields.Length + 1) / 2),
                ColumnCount = 4,
                BackColor = Color.White
            };

            for (int i = 0; i < fields.Length; i++)
            {
                int row_pos = i / 2;
                int col_pos = (i % 2) * 2;
                AddDetailField(detailsTable, fields[i], "", row_pos, col_pos);
            }

            detailsPanel.Controls.Add(detailsTable);
            table.Controls.Add(detailsPanel, 1, row);

            // Checkboxes and date
            AddOperationControls(table, row);

            table.RowStyles.Add(new RowStyle(SizeType.Absolute, Math.Max(40, fields.Length * 15 + 10)));
        }

        private void AddDetailField(TableLayoutPanel table, string label, string value, int row, int col)
        {
            var lbl = new Label
            {
                Text = label,
                Font = new Font("Arial", 7),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft
            };
            table.Controls.Add(lbl, col, row);

            var textBox = new TextBox
            {
                Text = value,
                Font = new Font("Arial", 7),
                Dock = DockStyle.Fill,
                BorderStyle = BorderStyle.FixedSingle
            };
            table.Controls.Add(textBox, col + 1, row);
        }

        private void AddOperationControls(TableLayoutPanel table, int row)
        {
            // Oper checkbox
            var operCheck = new CheckBox
            {
                Dock = DockStyle.Fill,
                CheckAlign = ContentAlignment.MiddleCenter
            };
            table.Controls.Add(operCheck, 2, row);

            // Date picker
            var datePicker = new DateTimePicker
            {
                Dock = DockStyle.Fill,
                Format = DateTimePickerFormat.Short,
                ShowCheckBox = true,
                Font = new Font("Arial", 8)
            };
            table.Controls.Add(datePicker, 3, row);

            // Good checkbox
            var goodCheck = new CheckBox
            {
                Dock = DockStyle.Fill,
                CheckAlign = ContentAlignment.MiddleCenter
            };
            table.Controls.Add(goodCheck, 4, row);

            // Scrap checkbox
            var scrapCheck = new CheckBox
            {
                Dock = DockStyle.Fill,
                CheckAlign = ContentAlignment.MiddleCenter
            };
            table.Controls.Add(scrapCheck, 5, row);
        }

        private Panel CreateButtons()
        {
            var panel = new Panel { Dock = DockStyle.Fill, BackColor = Color.LightGray };

            var saveButton = new Button
            {
                Text = "Save PPS Ticket",
                Size = new Size(120, 35),
                Location = new Point(10, 12),
                BackColor = Color.LightBlue
            };
            saveButton.Click += SaveButton_Click;
            panel.Controls.Add(saveButton);

            var printButton = new Button
            {
                Text = "Print PDF",
                Size = new Size(100, 35),
                Location = new Point(140, 12),
                BackColor = Color.LightGreen
            };
            printButton.Click += PrintButton_Click;
            panel.Controls.Add(printButton);

            var closeButton = new Button
            {
                Text = "Close",
                Size = new Size(80, 35),
                Location = new Point(250, 12),
                BackColor = Color.LightCoral
            };
            closeButton.Click += (s, e) => this.Close();
            panel.Controls.Add(closeButton);

            return panel;
        }

        private void SaveButton_Click(object sender, EventArgs e)
        {
            MessageBox.Show("PPS Ticket saved successfully!", "Save",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void PrintButton_Click(object sender, EventArgs e)
        {
            MessageBox.Show("PPS Ticket PDF generated!", "Print",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}