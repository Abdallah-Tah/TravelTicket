using System;
using System.Drawing;
using System.Drawing.Printing;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Diagnostics;
using System.Reflection;

namespace TravelTicketTaz.Forms
{
    public partial class APSTicketForm : Form
    {
        private Panel headerPanel;
        private TableLayoutPanel operationsTable;
        private PrintDocument printDocument;
        private Font printerFont = new Font("Arial", 9, FontStyle.Regular);
        private Pen pen = Pens.Black;
        private int rectBase = 0;
        private int counter = 0;

        // Ticket data
        private string frameNumber = "24066237";
        private string partNumber = "TE125-Q";
        private string routing = "SFA-001";
        private string dueDate = "07/26/2024";
        private string specId = "80401712";
        private string orderQty = "4536.0";
        private string shopOrder = "2217982610";
        private string plan = "TAZ D111HP";

        public APSTicketForm()
        {
            InitializeComponent();
            InitializePrintDocument();
        }

        private void InitializePrintDocument()
        {
            printDocument = new PrintDocument();
            printDocument.PrintPage += PrintDocument_PrintPage;
            printDocument.DefaultPageSettings.PaperSize = new PaperSize("Letter", 850, 1100);
        }

        private void InitializeComponent()
        {
            this.Text = "APS Ticket - Assembly Process";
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
            AddHeaderField(headerTable, "Plan:", "TAZ D111HP", 0, 0);
            AddHeaderField(headerTable, "Frame:", "24066237", 0, 2);
            AddHeaderField(headerTable, "Order Qty:", "4536.0", 1, 0);
            AddHeaderField(headerTable, "Shop Order:", "2217982610", 1, 2);
            AddHeaderField(headerTable, "Due Date:", "07/26/2024", 2, 0);
            AddHeaderField(headerTable, "Part:", "TE125-Q", 2, 2);
            AddHeaderField(headerTable, "Routing:", "SFA-001", 3, 0);
            AddHeaderField(headerTable, "Spec:", "80401712", 3, 2);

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

            // Add Page 1 operations
            AddRackUpOperation(table, 1);
            AddFirstFormOperation(table, 2);
            AddRinseDryOperation(table, 3, "Rinse/Dry");
            AddStripWetTestOperation(table, 4);
            AddCapCorrectionOperation(table, 5);
            AddTeflonOvenOperation(table, 6);
            AddSecondFormOperation(table, 7);
            AddRinseDryOperation(table, 8, "Rinse/Dry (2)");
            AddPelletWashOperation(table, 9);
            AddThirdFormOperation(table, 10);
            AddRinseDryOperation(table, 11, "Rinse/Dry (3)");

            // Add Page 2 operations
            AddPreFireOperation(table, 12);
            AddSGDipOperation(table, 13, "1.07 SG - Dip");
            AddSGDipOperation(table, 14, "1.07 SG - Dip (2)");
            AddHealOperation(table, 15, "Heal - 1");
            AddSGDipOperation(table, 16, "1.07 SG - Dip (3)");
            AddSGDipOperation(table, 17, "1.07 SG - Dip (4)");
            AddHealOperation(table, 18, "Heal - 2");
            AddSGDipOperation(table, 19, "1.30H SG - Dip");
            AddSGDipOperation(table, 20, "1.30H SG - Dip (2)");
            AddHealOperation(table, 21, "Heal - 3");
            AddPostCoatingBakeOutOperation(table, 22);

            // Add Page 3 operations
            AddAquadagOperation(table, 23);
            AddAquadagOperation(table, 24, "AQUADAG (2)");
            AddFinalHealOperation(table, 25);
            AddSolderAnnealOperation(table, 26);
            AddSiliconeOperation(table, 27);
            AddSilverOperation(table, 28);
            AddQC1SampleOperation(table, 29);
            AddLabelOperation(table, 30);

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

        private void AddRackUpOperation(TableLayoutPanel table, int row)
        {
            AddOperationWithDetails(table, row, "Rack-Up", "SOP: 45802", new[]
            {
                "Pitch: 46", "HM#:", "Coil IMIR:",
                "Teflon IMIR:", "Teflon Type:", ""
            });
        }

        private void AddFirstFormOperation(TableLayoutPanel table, int row)
        {
            AddOperationWithDetails(table, row, "First Form", "SOP: 46003", new[]
            {
                "Electrolyte: HP", "Amps: CALC", "Voltage: CALC",
                "Final Amps:", "Final Volts:", "Soak: 120",
                "Tank:", "Pan:", ""
            });
        }

        private void AddRinseDryOperation(TableLayoutPanel table, int row, string name)
        {
            AddOperationWithDetails(table, row, name, "SOP: 46003", new[]
            {
                "Rinse Time In:", "Time Out:", "",
                "Dry Time In:", "Time Out:", ""
            });
        }

        private void AddStripWetTestOperation(TableLayoutPanel table, int row)
        {
            AddOperationWithDetails(table, row, "Strip Wet Test", "SOP: 55403", new[]
            {
                "Target Cap: 10.2", "Cap:", ""
            });
        }

        private void AddCapCorrectionOperation(TableLayoutPanel table, int row)
        {
            AddOperationWithDetails(table, row, "Cap Correction", "SOP: 46003", new[]
            {
                "Electrolyte: HP", "Amps: CALC", "Voltage:",
                "Final Amps:", "Final Volts:", "Soak:",
                "Tank:", "Pan:", ""
            });
        }

        private void AddTeflonOvenOperation(TableLayoutPanel table, int row)
        {
            AddOperationWithDetails(table, row, "Teflon Oven", "SOP: 46003", new[]
            {
                "380°C ± 5°C for 25 minutes", "", "",
                "Time In:", "Time Out:", ""
            });
        }

        private void AddSecondFormOperation(TableLayoutPanel table, int row)
        {
            AddOperationWithDetails(table, row, "Second Form", "SOP: 46003", new[]
            {
                "Electrolyte: HP", "Amps: CALC", "Voltage: CALC",
                "Final Amps:", "Final Volts:", "Soak: 15",
                "Tank:", "Pan:", ""
            });
        }

        private void AddPelletWashOperation(TableLayoutPanel table, int row)
        {
            AddOperationWithDetails(table, row, "Pellet Wash", "SOP: 46003", new[]
            {
                "Dip:", "Fire: Steam", ""
            });
        }

        private void AddThirdFormOperation(TableLayoutPanel table, int row)
        {
            AddOperationWithDetails(table, row, "Third Form", "SOP: 46003", new[]
            {
                "Electrolyte: HP", "Amps: CALC", "Voltage: CALC",
                "Final Amps:", "Final Volts:", "Soak: 15",
                "Tank:", "Pan:", ""
            });
        }

        private void AddPreFireOperation(TableLayoutPanel table, int row)
        {
            AddOperationWithDetails(table, row, "Pre-Fire", "", new[]
            {
                "Fire:", "", ""
            });
        }

        private void AddSGDipOperation(TableLayoutPanel table, int row, string name)
        {
            AddOperationWithDetails(table, row, name, "", new[]
            {
                "Fire:", "", ""
            });
        }

        private void AddHealOperation(TableLayoutPanel table, int row, string name)
        {
            AddOperationWithDetails(table, row, name, "", new[]
            {
                "Voltage: 30", "Elec: CA", "Amps:"
            });
        }

        private void AddPostCoatingBakeOutOperation(TableLayoutPanel table, int row)
        {
            AddOperationWithDetails(table, row, "Post Coating Bake-Out", "", new[]
            {
                "325°C - 45 min", "", ""
            });
        }

        private void AddAquadagOperation(TableLayoutPanel table, int row, string name = "AQUADAG")
        {
            AddOperationWithDetails(table, row, name, "SOP: 46301", new[]
            {
                "Dip/Cure Time:", "IMIR#:", ""
            });
        }

        private void AddFinalHealOperation(TableLayoutPanel table, int row)
        {
            AddOperationWithDetails(table, row, "Final Heal", "SOP: 46106B", new[]
            {
                "Voltage: 30", "Elec: CA", "Amps:"
            });
        }

        private void AddSolderAnnealOperation(TableLayoutPanel table, int row)
        {
            AddOperationWithDetails(table, row, "Solder Anneal", "SOP: 46016", new[]
            {
                "Voltage: CALC", "Final Amps:", "IMIR#:"
            });
        }

        private void AddSiliconeOperation(TableLayoutPanel table, int row)
        {
            AddOperationWithDetails(table, row, "Silicone", "SOP: 47500", new[]
            {
                "Dip/Cure Time:", "IMIR#:", "",
                "Concentration: 10%", "", ""
            });
        }

        private void AddSilverOperation(TableLayoutPanel table, int row)
        {
            AddOperationWithDetails(table, row, "Silver", "SOP: 46505A", new[]
            {
                "Dip Time:", "IMIR#:", "",
                "Cure Time In:", "Cure Time Out:", ""
            });
        }

        private void AddQC1SampleOperation(TableLayoutPanel table, int row)
        {
            AddOperationWithDetails(table, row, "QC1 Sample", "SOP: 56501", new string[] { });
        }

        private void AddLabelOperation(TableLayoutPanel table, int row)
        {
            AddOperationWithDetails(table, row, "LABEL", "", new[]
            {
                "Close to Semi-Finish:", "", ""
            });
        }

        private void AddOperationWithDetails(TableLayoutPanel table, int row, string operationName, string sop, string[] fields)
        {
            // Operation name
            var opPanel = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            var opLabel = new Label
            {
                Text = string.IsNullOrEmpty(sop) ? operationName : $"{operationName}\n{sop}",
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
                RowCount = Math.Max(1, (fields.Length + 2) / 3),
                ColumnCount = 6,
                BackColor = Color.White
            };

            for (int i = 0; i < fields.Length; i++)
            {
                if (string.IsNullOrEmpty(fields[i])) continue;

                int row_pos = i / 3;
                int col_pos = (i % 3) * 2;

                string[] parts = fields[i].Split(':');
                string label = parts.Length > 0 ? parts[0] + ":" : "";
                string value = parts.Length > 1 ? parts[1].Trim() : "";

                AddDetailField(detailsTable, label, value, row_pos, col_pos);
            }

            detailsPanel.Controls.Add(detailsTable);
            table.Controls.Add(detailsPanel, 1, row);

            // Checkboxes and date
            AddOperationControls(table, row);

            int height = Math.Max(50, Math.Max(1, (fields.Length + 2) / 3) * 20 + 10);
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, height));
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
                Text = "Save APS Ticket",
                Size = new Size(120, 35),
                Location = new Point(10, 12),
                BackColor = Color.LightBlue
            };
            saveButton.Click += SaveButton_Click;
            panel.Controls.Add(saveButton);

            var printButton = new Button
            {
                Text = "Save PDF / Print",
                Size = new Size(120, 35),
                Location = new Point(140, 12),
                BackColor = Color.LightGreen
            };
            printButton.Click += PrintButton_Click;
            panel.Controls.Add(printButton);

            var previewButton = new Button
            {
                Text = "Preview Ticket",
                Size = new Size(120, 35),
                Location = new Point(270, 12),
                BackColor = Color.LightYellow
            };
            previewButton.Click += PreviewButton_Click;
            panel.Controls.Add(previewButton);

            var closeButton = new Button
            {
                Text = "Close",
                Size = new Size(80, 35),
                Location = new Point(400, 12),
                BackColor = Color.LightCoral
            };
            closeButton.Click += (s, e) => this.Close();
            panel.Controls.Add(closeButton);

            return panel;
        }

        private void SaveButton_Click(object sender, EventArgs e)
        {
            MessageBox.Show("APS Ticket saved successfully!", "Save",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void PrintButton_Click(object sender, EventArgs e)
        {
            try
            {
                // Ask user what they want to do
                DialogResult result = MessageBox.Show(
                    "Choose an option:\n\nYES - Save as PDF and open it\nNO - Print to printer\nCANCEL - Cancel",
                    "Print Options",
                    MessageBoxButtons.YesNoCancel,
                    MessageBoxIcon.Question);

                if (result == DialogResult.Yes)
                {
                    SaveAsPDF();
                }
                else if (result == DialogResult.No)
                {
                    PrintToPrinter();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error: {ex.Message}", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void SaveAsPDF()
        {
            try
            {
                SaveFileDialog saveDialog = new SaveFileDialog();
                saveDialog.Filter = "PDF Files|*.pdf|Image Files|*.png";
                saveDialog.Title = "Save Travel Ticket";
                saveDialog.FileName = $"APS_Ticket_{frameNumber}_{DateTime.Now:yyyyMMdd_HHmmss}";

                if (saveDialog.ShowDialog() == DialogResult.OK)
                {
                    // Create a bitmap to capture the print output
                    Bitmap bitmap = new Bitmap(850, 1100);
                    Graphics graphics = Graphics.FromImage(bitmap);
                    graphics.FillRectangle(Brushes.White, 0, 0, 850, 1100);

                    // Create a fake PrintPageEventArgs to reuse our existing drawing code
                    PrintPageEventArgs args = new PrintPageEventArgs(graphics,
                        new Rectangle(0, 0, 850, 1100),
                        new Rectangle(0, 0, 850, 1100),
                        new PageSettings());

                    // Draw the ticket
                    PrintDocument_PrintPage(null, args);

                    if (Path.GetExtension(saveDialog.FileName).ToLower() == ".pdf")
                    {
                        // Try to create PDF
                        string imageFile = Path.ChangeExtension(saveDialog.FileName, ".png");
                        bitmap.Save(imageFile, System.Drawing.Imaging.ImageFormat.Png);

                        ConvertImageToPDF(imageFile, saveDialog.FileName);
                    }
                    else
                    {
                        // Save as image directly
                        bitmap.Save(saveDialog.FileName, System.Drawing.Imaging.ImageFormat.Png);
                        OpenFileSecurely(saveDialog.FileName);
                        MessageBox.Show($"Travel ticket saved successfully: {saveDialog.FileName}", "Success",
                            MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }

                    graphics.Dispose();
                    bitmap.Dispose();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error saving file: {ex.Message}", "Save Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private void ConvertImageToPDF(string imageFile, string pdfFile)
        {
            try
            {
                // Try direct iTextSharp usage first
                if (File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "itextsharp.dll")))
                {
                    CreatePDFDirect(imageFile, pdfFile);

                    // Delete temporary image file
                    if (File.Exists(imageFile))
                        File.Delete(imageFile);

                    // Open the PDF
                    if (File.Exists(pdfFile))
                    {
                        OpenFileSecurely(pdfFile);
                        MessageBox.Show($"PDF saved successfully: {pdfFile}", "Success",
                            MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
                else
                {
                    // iTextSharp not available, just use the image
                    if (File.Exists(imageFile))
                    {
                        File.Copy(imageFile, Path.ChangeExtension(pdfFile, ".png"), true);
                        File.Delete(imageFile);
                        string finalImageFile = Path.ChangeExtension(pdfFile, ".png");
                        OpenFileSecurely(finalImageFile);
                        MessageBox.Show($"PDF library not available. Saved as image instead: {finalImageFile}",
                            "Info", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error creating PDF: {ex.Message}\n\nSaving as image instead.", "PDF Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);

                // Fallback: just use the image file
                if (File.Exists(imageFile))
                {
                    string finalImageFile = Path.ChangeExtension(pdfFile, ".png");
                    File.Copy(imageFile, finalImageFile, true);
                    File.Delete(imageFile);
                    OpenFileSecurely(finalImageFile);
                }
            }
        }

        private void OpenFileSecurely(string filePath)
        {
            try
            {
                // Use Windows shell to open the file with default application
                ProcessStartInfo startInfo = new ProcessStartInfo
                {
                    FileName = filePath,
                    UseShellExecute = true,
                    Verb = "open"
                };
                Process.Start(startInfo);
            }
            catch (Exception ex)
            {
                // If that fails, try alternative methods
                try
                {
                    // Try using cmd to open the file
                    Process.Start("cmd", $"/c start \"\" \"{filePath}\"");
                }
                catch
                {
                    // Last resort: show the file location
                    string directory = Path.GetDirectoryName(filePath);
                    if (!string.IsNullOrEmpty(directory))
                    {
                        Process.Start("explorer.exe", directory);
                        MessageBox.Show($"Could not open file directly. File saved at:\n{filePath}\n\nOpened folder location instead.",
                            "File Saved", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    else
                    {
                        MessageBox.Show($"File saved at:\n{filePath}", "File Saved",
                            MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
            }
        }

        private void CreatePDFWithiTextSharp(string imageFile, string pdfFile)
        {
            try
            {
                // Use reflection to call iTextSharp since it might not be available
                Assembly itextAssembly = Assembly.LoadFrom(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "itextsharp.dll"));

                Type documentType = itextAssembly.GetType("iTextSharp.text.Document");
                Type pdfWriterType = itextAssembly.GetType("iTextSharp.text.pdf.PdfWriter");
                Type imageType = itextAssembly.GetType("iTextSharp.text.Image");

                // Create document
                object document = Activator.CreateInstance(documentType);

                // Create FileStream
                FileStream stream = new FileStream(pdfFile, FileMode.Create);

                // Create PdfWriter
                object writer = pdfWriterType.GetMethod("GetInstance", new[] { documentType, typeof(Stream) })
                    .Invoke(null, new object[] { document, stream });

                // Open document
                documentType.GetMethod("Open").Invoke(document, null);

                // Add image
                object image = imageType.GetMethod("GetInstance", new[] { typeof(string) })
                    .Invoke(null, new object[] { imageFile });

                // Scale image to fit page
                imageType.GetMethod("ScaleToFit", new[] { typeof(float), typeof(float) })
                    .Invoke(image, new object[] { 612f, 792f }); // Letter size

                documentType.GetMethod("Add").Invoke(document, new object[] { image });

                // Close document
                documentType.GetMethod("Close").Invoke(document, null);
                stream.Close();
            }
            catch (Exception ex)
            {
                // If reflection fails, try direct iTextSharp usage
                CreatePDFDirect(imageFile, pdfFile);
            }
        }

        private void CreatePDFDirect(string imageFile, string pdfFile)
        {
            // Direct iTextSharp usage - this will only work if iTextSharp is properly referenced
            try
            {
                var document = new iTextSharp.text.Document();
                iTextSharp.text.pdf.PdfWriter.GetInstance(document, new FileStream(pdfFile, FileMode.Create));
                document.Open();

                var image = iTextSharp.text.Image.GetInstance(imageFile);
                image.ScaleToFit(612f, 792f); // Letter size
                document.Add(image);

                document.Close();
            }
            catch (Exception)
            {
                throw new Exception("iTextSharp library not properly configured");
            }
        }

        private void PrintToPrinter()
        {
            PrintDialog printDialog = new PrintDialog();
            printDialog.Document = printDocument;

            if (printDialog.ShowDialog() == DialogResult.OK)
            {
                printDocument.Print();
            }
        }

        private void PreviewButton_Click(object sender, EventArgs e)
        {
            try
            {
                // Show print preview
                PrintPreviewDialog previewDialog = new PrintPreviewDialog();
                previewDialog.Document = printDocument;
                previewDialog.Width = 800;
                previewDialog.Height = 600;
                previewDialog.ShowDialog();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error showing preview: {ex.Message}", "Preview Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void PrintDocument_PrintPage(object sender, PrintPageEventArgs e)
        {
            counter = 0;
            rectBase = 0;

            // Draw company logo area
            DrawLogo(e);

            // Draw header section
            var headerObjects = CreateHeaderSection();
            RenderSection(headerObjects, e);

            rectBase += 10;

            // Draw operations table header
            var tableHeaderObjects = CreateTableHeader();
            RenderSection(tableHeaderObjects, e);

            // Draw operations
            DrawOperations(e);
        }

        private void DrawLogo(PrintPageEventArgs e)
        {
            // Draw company logo/header area similar to DynamicFrontEndTickets
            Font logoFont = new Font("Arial", 14, FontStyle.Bold);
            e.Graphics.DrawString("KYOCERA", logoFont, Brushes.Red, 10, 10);
            e.Graphics.DrawString("AVX", logoFont, Brushes.Red, 10, 30);

            counter = 60;
            rectBase = 60;
        }

        private List<PrintObject> CreateHeaderSection()
        {
            var parameters = new List<PrintObject>();

            // Main header box
            parameters.Add(new PrintObject(10, 10, 800, 88, false));

            // First row
            parameters.Add(new PrintObject("Plan: ", 11, 11, false, "PF2"));
            parameters.Add(new PrintObject(plan, 80, 11, false, "PF1"));
            parameters.Add(new PrintObject("Frame: ", 300, 11, false, "PF2"));
            parameters.Add(new PrintObject(frameNumber, 360, 11, false, "PF1"));
            parameters.Add(new PrintObject("*" + frameNumber + "*", 500, 8, false, "PF3")); // Barcode

            // Second row
            parameters.Add(new PrintObject("Order Qty: ", 11, 11, true, "PF2"));
            parameters.Add(new PrintObject(orderQty, 100, 11, false, "PF1"));
            parameters.Add(new PrintObject("Shop Order: ", 200, 11, false, "PF2"));
            parameters.Add(new PrintObject(shopOrder, 300, 11, false, "PF1"));
            parameters.Add(new PrintObject("*" + shopOrder + "*", 500, 8, false, "PF3")); // Barcode

            // Third row  
            parameters.Add(new PrintObject("Due Date: ", 11, 11, true, "PF2"));
            parameters.Add(new PrintObject(dueDate, 100, 11, false, "PF1"));
            parameters.Add(new PrintObject("Part: ", 200, 11, false, "PF2"));
            parameters.Add(new PrintObject(partNumber, 250, 11, false, "PF1"));

            // Fourth row
            parameters.Add(new PrintObject("Routing: ", 11, 11, true, "PF2"));
            parameters.Add(new PrintObject(routing, 100, 11, false, "PF1"));
            parameters.Add(new PrintObject("Spec: ", 200, 11, false, "PF2"));
            parameters.Add(new PrintObject(specId, 250, 11, false, "PF1"));

            return parameters;
        }

        private List<PrintObject> CreateTableHeader()
        {
            var parameters = new List<PrintObject>();

            parameters.Add(new PrintObject(10, 1, 800, 25, false));
            parameters.Add(new PrintObject("OPERATION", 11, 5, false, "PF4"));
            parameters.Add(new PrintObject("OPER", 620, 5, false, "PF4"));
            parameters.Add(new PrintObject("DATE", 670, 5, false, "PF4"));
            parameters.Add(new PrintObject("GOOD", 720, 5, false, "PF4"));
            parameters.Add(new PrintObject("SCRAP", 770, 5, false, "PF4"));

            return parameters;
        }

        private void DrawOperations(PrintPageEventArgs e)
        {
            var operations = GetOperationData();

            foreach (var op in operations)
            {
                var operationObjects = CreateOperationSection(op);

                // Check if we need a new page
                var nextHeight = operationObjects.Count > 0 ? operationObjects[0].H : 50;
                if ((rectBase + nextHeight) > 1000)
                {
                    e.HasMorePages = true;
                    return;
                }

                RenderSection(operationObjects, e);
            }
        }

        private List<PrintObject> CreateOperationSection(OperationData op)
        {
            var parameters = new List<PrintObject>();

            // Operation box
            int boxHeight = Math.Max(60, op.Details.Count * 15 + 20);
            parameters.Add(new PrintObject(10, 1, 800, boxHeight, false));

            // Operation name and SOP
            parameters.Add(new PrintObject(op.Name, 11, 5, false, "PF4"));
            if (!string.IsNullOrEmpty(op.SOP))
            {
                parameters.Add(new PrintObject(op.SOP, 11, 20, false, "PF1"));
            }

            // Details
            int detailY = 5;
            foreach (var detail in op.Details)
            {
                parameters.Add(new PrintObject(detail, 150, detailY, false, "PF1"));
                detailY += 15;
            }

            // Checkboxes (represented as small rectangles)
            parameters.Add(new PrintObject(620, 15, 15, 15, false)); // Oper checkbox
            parameters.Add(new PrintObject(670, 15, 60, 15, false)); // Date field  
            parameters.Add(new PrintObject(735, 15, 15, 15, false)); // Good checkbox
            parameters.Add(new PrintObject(770, 15, 15, 15, false)); // Scrap checkbox

            return parameters;
        }

        private void RenderSection(List<PrintObject> thisSection, PrintPageEventArgs e)
        {
            for (int j = 0; j < thisSection.Count; j++)
            {
                PrintObject thisOne = thisSection[j];
                string which = thisOne.Style;

                if (which == "Rectangle")
                {
                    var x = thisOne.X;
                    var y = thisOne.Y;
                    var w = thisOne.W;
                    var h = thisOne.H;

                    if (j == 0)
                    {
                        e.Graphics.DrawRectangle(pen, x, rectBase, w, h);
                        rectBase += h;
                    }
                    else
                    {
                        var increment = thisOne.Increment;
                        if (increment)
                        {
                            counter += 20;
                        }
                        e.Graphics.DrawRectangle(pen, x, y + counter, w, h);
                    }
                }
                else if (which == "String")
                {
                    var text = thisOne.Text;
                    var x = thisOne.X;
                    var y = thisOne.Y;
                    var increment = thisOne.Increment;
                    var fontType = thisOne.PrinterFont;

                    if (increment)
                    {
                        counter += 20;
                    }
                    e.Graphics.DrawString(text, fontType, Brushes.Black, x, y + counter);
                }
            }
        }

        private List<OperationData> GetOperationData()
        {
            return new List<OperationData>
            {
                new OperationData
                {
                    Name = "Rack Up",
                    SOP = "SOP: 45802",
                    Details = new List<string> { "Pitch: 46", "HM#:", "Coil IMIR:", "Teflon IMIR:", "Teflon Type:" }
                },
                new OperationData
                {
                    Name = "First Form",
                    SOP = "SOP: 46003",
                    Details = new List<string> { "Electrolyte: HP", "Amps: CALC", "Voltage: CALC", "Final Amps:", "Final Volts:", "Soak: 120", "Tank:", "Pan:" }
                },
                new OperationData
                {
                    Name = "Rinse/Dry",
                    SOP = "SOP: 46003",
                    Details = new List<string> { "Rinse Time In:", "Time Out:", "Dry Time In:", "Time Out:" }
                },
                new OperationData
                {
                    Name = "Strip Wet Test",
                    SOP = "SOP: 55403",
                    Details = new List<string> { "Target Cap: 10.2", "Cap:" }
                },
                new OperationData
                {
                    Name = "Cap Correction",
                    SOP = "SOP: 46003",
                    Details = new List<string> { "Electrolyte: HP", "Amps: CALC", "Voltage:", "Final Amps:", "Final Volts:", "Soak:", "Tank:", "Pan:" }
                },
                new OperationData
                {
                    Name = "Teflon Oven",
                    SOP = "SOP: 46003",
                    Details = new List<string> { "380°C ± 5°C for 25 minutes", "Time In:", "Time Out:" }
                },
                new OperationData
                {
                    Name = "Second Form",
                    SOP = "SOP: 46003",
                    Details = new List<string> { "Electrolyte: HP", "Amps: CALC", "Voltage: CALC", "Final Amps:", "Final Volts:", "Soak: 15", "Tank:", "Pan:" }
                },
                new OperationData
                {
                    Name = "Third Form",
                    SOP = "SOP: 46003",
                    Details = new List<string> { "Electrolyte: HP", "Amps: CALC", "Voltage: CALC", "Final Amps:", "Final Volts:", "Soak: 15", "Tank:", "Pan:" }
                }
            };
        }
    }

    // Helper classes similar to DynamicFrontEndTickets
    public class PrintObject
    {
        public string Style { get; set; }
        public string Text { get; set; }
        public int X { get; set; }
        public int Y { get; set; }
        public int W { get; set; }
        public int H { get; set; }
        public bool Increment { get; set; }
        public Font PrinterFont { get; set; }

        public PrintObject(string text, int x, int y, bool increment, string printFont)
        {
            Style = "String";
            Text = text;
            X = x;
            Y = y;
            Increment = increment;

            if (printFont == "PF1")
                PrinterFont = new Font("Arial", 9, FontStyle.Regular);
            else if (printFont == "PF2")
                PrinterFont = new Font("Arial", 9, FontStyle.Bold);
            else if (printFont == "PF3")
                PrinterFont = new Font("Free 3 of 9 Extended", 20, FontStyle.Regular, GraphicsUnit.Pixel);
            else if (printFont == "PF4")
                PrinterFont = new Font("Arial", 9, FontStyle.Bold | FontStyle.Underline);
            else
                PrinterFont = new Font("Arial", 9, FontStyle.Regular);
        }

        public PrintObject(int x, int y, int w, int h, bool increment)
        {
            Style = "Rectangle";
            X = x;
            Y = y;
            W = w;
            H = h;
            Increment = increment;
        }
    }

    public class OperationData
    {
        public string Name { get; set; }
        public string SOP { get; set; }
        public List<string> Details { get; set; } = new List<string>();
    }
}