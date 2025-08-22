using System;
using System.Windows.Forms;
using TravelTicketTaz.Services;
using TravelTicketTaz.Forms;
using Microsoft.Data.SqlClient;

namespace TravelTicketTaz
{
    public partial class Form1 : Form
    {
        public Form1()
        {
            InitializeComponent();
            SetupBasicUI();
        }

        private void SetupBasicUI()
        {
            // Basic form setup
            this.Text = "Kyocera Travel Ticket System";
            this.Size = new System.Drawing.Size(1000, 700);
            this.StartPosition = FormStartPosition.CenterScreen;

            // Add a test database button
            Button testDbButton = new Button();
            testDbButton.Text = "Test Database Connection";
            testDbButton.Size = new System.Drawing.Size(200, 50);
            testDbButton.Location = new System.Drawing.Point(50, 50);
            testDbButton.Click += TestDbButton_Click;
            this.Controls.Add(testDbButton);

            // Add PPS ticket button
            Button ppsButton = new Button();
            ppsButton.Text = "Create PPS Ticket";
            ppsButton.Size = new System.Drawing.Size(200, 50);
            ppsButton.Location = new System.Drawing.Point(270, 50);
            ppsButton.BackColor = System.Drawing.Color.LightGreen;
            ppsButton.Click += PpsButton_Click;
            this.Controls.Add(ppsButton);

            // Add APS ticket button
            Button apsButton = new Button();
            apsButton.Text = "Create APS Ticket";
            apsButton.Size = new System.Drawing.Size(200, 50);
            apsButton.Location = new System.Drawing.Point(490, 50);
            apsButton.BackColor = System.Drawing.Color.LightBlue;
            apsButton.Click += ApsButton_Click;
            this.Controls.Add(apsButton);

            // Add direct SQL test button
            Button directSqlButton = new Button();
            directSqlButton.Text = "Test Direct SQL";
            directSqlButton.Size = new System.Drawing.Size(150, 50);
            directSqlButton.Location = new System.Drawing.Point(710, 50);
            directSqlButton.Click += DirectSqlButton_Click;
            this.Controls.Add(directSqlButton);

            // Add view tickets button
            Button viewTicketsButton = new Button();
            viewTicketsButton.Text = "View All Tickets";
            viewTicketsButton.Size = new System.Drawing.Size(150, 50);
            viewTicketsButton.Location = new System.Drawing.Point(50, 120);
            viewTicketsButton.BackColor = System.Drawing.Color.LightYellow;
            viewTicketsButton.Click += ViewTicketsButton_Click;
            this.Controls.Add(viewTicketsButton);

            // Add a label
            Label titleLabel = new Label();
            titleLabel.Text = "Kyocera Travel Ticket Management System";
            titleLabel.Font = new System.Drawing.Font("Arial", 16, System.Drawing.FontStyle.Bold);
            titleLabel.Size = new System.Drawing.Size(500, 30);
            titleLabel.Location = new System.Drawing.Point(50, 10);
            this.Controls.Add(titleLabel);

            // Add description label
            Label descLabel = new Label();
            descLabel.Text = "PPS = Pressing Process (Pressing, Delube, Sinter, etc.)\n" +
                            "APS = Assembly Process (Rack-Up, First Form, Teflon Oven, etc.)";
            descLabel.Font = new System.Drawing.Font("Arial", 10);
            descLabel.Size = new System.Drawing.Size(600, 40);
            descLabel.Location = new System.Drawing.Point(50, 190);
            this.Controls.Add(descLabel);
        }

        private void PpsButton_Click(object sender, EventArgs e)
        {
            try
            {
                var ppsForm = new PPSTicketForm();
                ppsForm.Show();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error opening PPS Ticket form:\n{ex.Message}", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ApsButton_Click(object sender, EventArgs e)
        {
            try
            {
                var apsForm = new APSTicketForm();
                apsForm.Show();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error opening APS Ticket form:\n{ex.Message}", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async void ViewTicketsButton_Click(object sender, EventArgs e)
        {
            try
            {
                this.Cursor = Cursors.WaitCursor;
                var service = new TravelTicketTaz.Services.SqlServerOperationsService();
                var tickets = await service.GetAllTicketsAsync();

                string message = $"📋 Database Tickets Summary:\n\n";
                message += $"Total Tickets: {tickets.Count}\n\n";

                if (tickets.Count > 0)
                {
                    message += "Recent tickets:\n";
                    for (int i = 0; i < Math.Min(5, tickets.Count); i++)
                    {
                        var ticket = tickets[i];
                        string ticketType = ticket.TicketType == 0 ? "PPS" : "APS";
                        message += $"• {ticket.FrameNumber} ({ticketType}) - {ticket.CreatedDate:MM/dd/yyyy}\n";
                    }
                }
                else
                {
                    message += "No tickets found. Create your first PPS or APS ticket!";
                }

                MessageBox.Show(message, "All Tickets", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading tickets:\n{ex.Message}", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                this.Cursor = Cursors.Default;
            }
        }

        private void TestDirectSqlConnection()
        {
            try
            {
                using (var connection = new Microsoft.Data.SqlClient.SqlConnection(
                    "Data Source=10.1.1.140;Initial Catalog=TRAVEL_TICKET_DEV;Integrated Security=true;TrustServerCertificate=true"))
                {
                    connection.Open();
                    MessageBox.Show("✅ Direct SQL connection successful!", "Success");
                    connection.Close();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"❌ Direct SQL connection failed:\n{ex}", "Direct Connection Test");
            }
        }

        private async void TestDbButton_Click(object sender, EventArgs e)
        {
            try
            {
                this.Cursor = Cursors.WaitCursor;
                var service = new TravelTicketTaz.Services.SqlServerOperationsService();
                bool connected = await service.TestConnectionAsync();

                if (connected)
                {
                    var tickets = await service.GetAllTicketsAsync();
                    string message = $"✅ Database connection successful!\n\n" +
                                     $"Server: 10.1.1.140\n" +
                                     $"Database: TRAVEL_TICKET_DEV\n" +
                                     $"Found {tickets.Count} existing tickets\n\n" +
                                     $"Ready to create new travel tickets!";
                    MessageBox.Show(message, "Database Connection Success",
                                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    MessageBox.Show("❌ Database connection failed!\n\nPlease check:\n" +
                                    "1. SQL Server is running\n" +
                                    "2. Database TRAVEL_TICKET_DEV exists\n" +
                                    "3. You have access permissions\n" +
                                    "4. Server IP: 10.1.1.140",
                                    "Database Connection Failed",
                                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"❌ Database Error:\n\n{ex}", "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                this.Cursor = Cursors.Default;
            }
        }

        private void DirectSqlButton_Click(object sender, EventArgs e)
        {
            TestDirectSqlConnection();
        }
    }
}