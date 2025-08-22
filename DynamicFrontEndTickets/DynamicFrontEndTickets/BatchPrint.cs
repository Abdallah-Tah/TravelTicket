using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using System.Data.SqlClient;
using Dymo;

namespace DynamicFrontEndTickets
{
    public partial class BatchPrint : Form
    {
        public Assy.FwAssy fwCon = new Assy.FwAssy();
        private const string TBCString = "Server=BSQL08;Database=TBC;Trusted_Connection=True;";
        public Font PrinterFont = new Font("Arial", 10);
        public Pen pen = Pens.Black;
        public int counter = 0;
        public int rectBase = 0;
        public int pageNum = 0;
        public List<string> steps = new List<string>();
        public String[] processSteps = new String[200];
        private const string lotTypeFE = "TBC_Production";

        private string batchFrameNumber, batchSON, batchPartNumber, batchSpecId, batchRouting, batchQty, batchDueDate;

        public BatchPrint()
        {
            InitializeComponent();
            txtPrintAllSpec.KeyDown += txtPrintAllSpec_KeyDown;
        }

        private void BatchPrint_Load(object sender, EventArgs e)
        {
            fwCon.Assy_Initialize("tanmes4", "fw_mbx_prod", "PCMBXsrv.3");
        }

        private void btnPrint_Click(object sender, EventArgs e)
        {
            btnPrint.Hide();
            string selectString = "";
            lblCountFramesToPrint.Text = "";
            ListViewItem Item = new ListViewItem();
            using (SqlConnection connection = new SqlConnection(TBCString))
            {

                if (cbPrintAllSeeding.Checked == true)
                {
                    selectString = "SELECT FrameNumber,ShopOrderNumber,SpecNumber,CatalogPartName,Routing,OrderQty,DueDate FROM TBCDispatch WHERE WORKCENTER = '00010023' AND DUPE IS NULL";  
                }
                else
                {
                    selectString = "SELECT FrameNumber,ShopOrderNumber,SpecNumber,CatalogPartName,Routing,OrderQty,DueDate FROM TBCDispatch WHERE SpecNumber = @spec AND DUPE IS NULL";
                }
                SqlCommand command = new SqlCommand(selectString, connection);
                if (cbPrintAllSeeding.Checked == false)
                {
                    command.Parameters.AddWithValue("@spec", txtPrintAllSpec.Text);
                }
                connection.Open();
                SqlDataReader reader = command.ExecuteReader();
                while (reader.Read())
                {
                    batchFrameNumber = Convert.ToString(reader[0]);
                    batchSON = Convert.ToString(reader[1]);
                    batchSpecId = Convert.ToString(reader[2]);
                    batchPartNumber = Convert.ToString(reader[3]);
                    batchRouting = Convert.ToString(reader[4]);
                    batchQty = Convert.ToString(reader[5]);
                    DateTime due = Convert.ToDateTime(reader[6]);
                    batchDueDate = Convert.ToString(due.ToShortDateString());

                    if (batchFrameNumber == "")
                    {
                        batchFrameNumber = createFrameNumbers();
                    }

                    string status = fwCon.Assy_GetLotStatus(batchFrameNumber).Substring(0, 6);
                    if (status != "Object")
                    {
                        MessageBox.Show("Frame number already exists in MES.");
                        return;
                    }
                    else
                    {
                        string created = fwCon.Assy_CreateFwLot(batchFrameNumber, batchPartNumber, lblOperator.Text, lotTypeFE, "B_TBC_ENGRAVER", batchQty);
                        if (created != "Lot created")
                        {
                            MessageBox.Show("Error creating lot in MES.");
                            return;
                        }
                        string started = fwCon.Assy_StartFwLot(batchFrameNumber, batchPartNumber, Convert.ToInt16(batchQty), batchQty, lblOperator.Text);
                        if (started != "Lot started")
                        {
                            MessageBox.Show("Error starting lot in MES.");
                        }
                        else { fwCon.Assy_ModifyLotAttribute(batchFrameNumber, lblOperator.Text, "Qty_Wafers", batchQty); }
                        //print ticket


                string[] plans = new string[3];
                plans = (String[])fwCon.Assy_GetProcessPlans(batchPartNumber);       
                processSteps = (String[])fwCon.Assy_GetProcessSteps(plans[0]);
                    for (int i = 0; i < processSteps.Count() - 1; i++)
                    {
                        string step = processSteps[i];
                        if (step != null)
                        {                           
                                steps.Add(step);                          
                        }
                        else { break; }
                        
                    }
                    steps.Add("SeedFooter");


                    printDialog1.Document = printDocument1;
                    printDocument1.Print();
                    printDocument1.DefaultPageSettings.PaperSize = new System.Drawing.Printing.PaperSize("standard", 850, 1100);
                        //print label **To do update to new format...
                printLabels(batchSON,batchFrameNumber,batchSpecId,batchPartNumber,batchDueDate);
                        //update tables
                updateTBCTables();        
                updateDispatch();
                        //add to listview
                Item = ListView1.Items.Add(batchFrameNumber);
                Item.SubItems.Add(batchSON);
                Item.SubItems.Add(batchPartNumber);
                Item.SubItems.Add("Printed");

                insertSeedPageNumberTable(batchFrameNumber,batchPartNumber,pageNum);
                       
                clearVariables();
                }
            }
        }
  }
        private void insertSeedPageNumberTable(string frame, string part, int pages)
        {
            using (SqlConnection connection = new SqlConnection(TBCString))
            {
                string queryString = "Insert Into TBCTravelTicketPages (FrameNumber,SeedPartNumber,SeedLastPageNumber) Values (@frame,@part,@pages)";
                SqlCommand command = new SqlCommand(queryString, connection);
                command.Parameters.AddWithValue("@frame", frame);
                command.Parameters.AddWithValue("@part", part);
                command.Parameters.AddWithValue("@pages", pages);    
                connection.Open();
                command.ExecuteNonQuery();
            }    
        }
        private void clearVariables()
        {
            batchFrameNumber = "";
            batchSON = "";
            batchPartNumber = "";
            batchSpecId = "";
            batchRouting = "";
            batchQty = "";
            batchDueDate = "";
        }
        private void txtPrintAllSpec_KeyDown(object sender, KeyEventArgs e)
        {
            //Entering Spec Number will tally available shop orders without frame numbers ready to print
            //No longer will automatically start printing on entry of Spec Number
            string selectString = "";int CountFramesToPrint=0;
            if (e.KeyCode == Keys.Enter)
            {
                using (SqlConnection connection = new SqlConnection(TBCString))
                {
                    selectString = "SELECT FrameNumber,ShopOrderNumber,SpecNumber,CatalogPartName,Routing,OrderQty,DueDate FROM TBCDispatch WHERE SpecNumber = @spec AND DUPE IS NULL";
                    SqlCommand command = new SqlCommand(selectString, connection);
                    command.Parameters.AddWithValue("@spec", txtPrintAllSpec.Text);
                    connection.Open();
                    SqlDataReader reader = command.ExecuteReader();
                    while (reader.Read())
                    {
                        batchFrameNumber = Convert.ToString(reader[0]);
                        batchSON = Convert.ToString(reader[1]);
                        batchSpecId = Convert.ToString(reader[2]);
                        batchPartNumber = Convert.ToString(reader[3]);

                        if (batchFrameNumber != "") { CountFramesToPrint++; }   //changed from ==; 5/17/2024-jp
                    }
                    connection.Close();
                    lblCountFramesToPrint.Text = "Numbers of frames to create & print = " + Convert.ToString(CountFramesToPrint);
                }
                btnPrint.Show();
            }
        }
        private void btnClear_Click(object sender, EventArgs e)
        {
            btnPrint.Hide();
            txtPrintAllSpec.Clear();
            ListView1.Clear();
            clearVariables();
        }
        private void btnExit_Click(object sender, EventArgs e)
        {
            this.Close();
        }
        //Update to new label**
        private void printLabels(string son, string frame, string spec, string part, string duedate)
        {
            DymoAddIn dymoAddin = new DymoAddIn();
            DymoLabels dymoLabel = new DymoLabels();
            dymoAddin.Open(@"\\Ms-foundation\apps\TBC\TBC Labels\TBCLabel-FrmNo.label");    //changed to short label  11/4/2020-JP
            //dymoLabel.SetField("ShopOrderNumber", son);       
            dymoLabel.SetField("FrameNumber", frame);
            //dymoLabel.SetField("SpecNumber", spec);
            dymoLabel.SetField("CatalogPartName", part);
            dymoLabel.SetField("DueDate", duedate);                                         //added DueDate 9/27/2021-jp
            //dymoLabel.SetField("KPAC", "");
            dymoAddin.Print(1, false);
        }
        public string createFrameNumbers()
        {
            string prefix = DateTime.Now.ToString("yy");
            string middle = DateTime.Now.DayOfYear.ToString("D3");
            int number = 2;
            string frameNumber = prefix + middle + "T" + "01";
            bool already = doesFrameNumberExist(frameNumber);
            while (already)
            {
                frameNumber = prefix + middle + "T" + number.ToString("00");
                already = doesFrameNumberExist(frameNumber);
                number++;
            }
            return frameNumber;
        }
        public bool doesFrameNumberExist(string frame)
        {
            bool exists = false;

            string queryString = "SELECT ShopOrdNum FROM TAC_FrameNumbers WHERE Frame_No = @frame";
            string open = "";
            using (SqlConnection connection = new SqlConnection(TBCString))
            {
                SqlCommand command = new SqlCommand(queryString, connection);
                command.Parameters.AddWithValue("@frame", frame);
                connection.Open();
                SqlDataReader reader = command.ExecuteReader();
                while (reader.Read())
                {
                    open = Convert.ToString(reader[0]);
                }
            }
            if (open == "") { exists = false; }
            else { exists = true; }

            return exists;
        }
        private void updateTBCTables()
        {
            int orderQty = Convert.ToInt32(batchQty); 
            using (SqlConnection con = new SqlConnection(TBCString))
            {
                using (SqlCommand cmd = new SqlCommand("spUpdateTBCDispatch", con))
                {
                    cmd.CommandType = CommandType.StoredProcedure;

                    cmd.Parameters.AddWithValue("@Frame", batchFrameNumber);
                    cmd.Parameters.AddWithValue("@SpecNum", batchSpecId);
                    cmd.Parameters.AddWithValue("@SONO", batchSON);
                    cmd.Parameters.AddWithValue("@CatPN", batchPartNumber);
                    cmd.Parameters.AddWithValue("@Routing", batchRouting);
                    cmd.Parameters.AddWithValue("@DueDate", batchDueDate);
                    cmd.Parameters.AddWithValue("@OrderQty", orderQty);
                    cmd.Parameters.AddWithValue("@WorkCenter", "00010023");
                    cmd.Parameters.AddWithValue("@Component", "");
                    cmd.Parameters.AddWithValue("@Comp_PN", "");
                    cmd.Parameters.AddWithValue("@SchedulerName", lblOperator.Text);
                    con.Open();
                    cmd.ExecuteReader();
                    con.Close();
                }
                  using (SqlCommand cmd = new SqlCommand("spUpdateTBCTablesSeeding", con))
                {
                    cmd.CommandType = CommandType.StoredProcedure;

                    cmd.Parameters.AddWithValue("@Frame", batchFrameNumber);
                    cmd.Parameters.AddWithValue("@SpecNum", batchSpecId);
                    cmd.Parameters.AddWithValue("@SONO", batchSON);
                    cmd.Parameters.AddWithValue("@CatPN", batchPartNumber);
                    cmd.Parameters.AddWithValue("@Routing", batchRouting);
                    cmd.Parameters.AddWithValue("@DueDate", batchDueDate);
                    cmd.Parameters.AddWithValue("@OrderQty", orderQty);
                    cmd.Parameters.AddWithValue("@WorkCenter", "0100");
                    cmd.Parameters.AddWithValue("@ComputerName",Environment.MachineName.ToString());
                    con.Open();
                    cmd.ExecuteReader();
                    con.Close();
                }
                using (SqlCommand cmd = new SqlCommand("spUpdateTBCTables", con))
                {
                    cmd.CommandType = CommandType.StoredProcedure;

                    cmd.Parameters.Add("@Frame", SqlDbType.NVarChar).Value = Convert.ToString(batchFrameNumber);
                    cmd.Parameters.Add("@SpecNum", SqlDbType.NVarChar).Value = Convert.ToString(batchSpecId);
                    cmd.Parameters.Add("@SONO", SqlDbType.NVarChar).Value = Convert.ToString(batchSON);
                    cmd.Parameters.Add("@CatPN", SqlDbType.NVarChar).Value = Convert.ToString(batchPartNumber);
                    cmd.Parameters.Add("@Routing", SqlDbType.NVarChar).Value = Convert.ToString(batchRouting);
                    cmd.Parameters.Add("@DueDate", SqlDbType.NVarChar).Value = Convert.ToString(batchDueDate);
                    cmd.Parameters.Add("@OrderQty", SqlDbType.Int).Value = orderQty;
                    cmd.Parameters.Add("@WorkCenter", SqlDbType.NVarChar).Value = "0100";
                    cmd.Parameters.Add("@Component", SqlDbType.NVarChar).Value = Convert.ToString("");
                    cmd.Parameters.Add("@Comp_PN", SqlDbType.NVarChar).Value = Convert.ToString("");

                    con.Open();
                    cmd.ExecuteNonQuery();
                    con.Close();
                }
            }
        }
        private void updateDispatch()
        {
            int orderQty = Convert.ToInt16(batchQty);
            using (SqlConnection con = new SqlConnection(TBCString))
            {
                using (SqlCommand cmd = new SqlCommand("spUpdateTBCDispatch", con))
                {
                    cmd.CommandType = CommandType.StoredProcedure;

                    cmd.Parameters.Add("@Frame", SqlDbType.NVarChar).Value = Convert.ToString(batchFrameNumber);
                    cmd.Parameters.Add("@SpecNum", SqlDbType.NVarChar).Value = Convert.ToString(batchSpecId);
                    cmd.Parameters.Add("@SONO", SqlDbType.NVarChar).Value = Convert.ToString(batchSON);
                    cmd.Parameters.Add("@CatPN", SqlDbType.NVarChar).Value = Convert.ToString(batchPartNumber);
                    cmd.Parameters.Add("@Routing", SqlDbType.NVarChar).Value = Convert.ToString(batchRouting);
                    cmd.Parameters.Add("@DueDate", SqlDbType.NVarChar).Value = Convert.ToString(batchDueDate);
                    cmd.Parameters.Add("@OrderQty", SqlDbType.Int).Value = orderQty;
                    cmd.Parameters.Add("@WorkCenter", SqlDbType.NVarChar).Value = Convert.ToString("00010023");
                    cmd.Parameters.Add("@Component", SqlDbType.NVarChar).Value = Convert.ToString("");
                    cmd.Parameters.Add("@Comp_PN", SqlDbType.NVarChar).Value = Convert.ToString("");
                    cmd.Parameters.Add("@SchedulerName", SqlDbType.NVarChar).Value = Convert.ToString(lblOperator.Text);

                    con.Open();
                    cmd.ExecuteNonQuery();
                    con.Close();
                }
            }
        }

        //this is the action 
        private void printDocument1_PrintPage(object sender, System.Drawing.Printing.PrintPageEventArgs e)
        {        
            counter = 0;
            Image i = Image.FromFile("//ms-foundation/Apps/MES/AssemblyTickets/KAVX-20C.BMP");
            e.Graphics.DrawImage(i, 10, 2, i.Width, i.Height);
            Point x = new Point(580, 10);  
            if (steps.Count() != 0)
            {
                //pageNum++;            'eliminate auto-indexed pageNum; always page1  JP 10-6-2020
                pageNum = 1;
                e.Graphics.DrawString("Page " + pageNum, PrinterFont, Brushes.Black, 750, 2);
                e.Graphics.DrawString(frmMain.seedForm, PrinterFont, Brushes.Black, x);
            }
            counter = i.Height;
            rectBase = i.Height;

            var boxOne = new List<PrintObject>();
            boxOne = SeedPageHeader(batchFrameNumber, batchPartNumber, batchRouting, batchDueDate, batchSpecId, batchQty, batchSON);

            renderFirstSection(boxOne, e);
            boxOne.Clear();
            rectBase += 10;
            if (steps.Count > 0)
            {
                boxOne = PageDescription();
                renderSection(boxOne, e);
                boxOne.Clear();
            }
            while (steps.Count() > 0)
            {
                var step = steps[0];
                switch (step)
                {
                    case "Engraving":
                        boxOne = Engraving(getEngravingParameters(step));
                        break;
                    case "Seeding":
                        boxOne = Seeding(getSeedingParameters(step));
                        break;
                    case "SeedFooter":
                        // counting up from the bottom
                        rectBase = 1050 - 200;
                        boxOne = SeedFooter(batchFrameNumber, batchSON);
                        break;
                    default:
                        break;
                }
                var nextBox = boxOne[0].getH();

                if ((rectBase + nextBox) > 1050)
                {
                    e.HasMorePages = true;
                    return;
                }
                else
                {
                    e.HasMorePages = false;

                }
                renderSection(boxOne, e);
                boxOne.Clear();
                steps.Remove(step);
                    
            }
                                    
            }

        private void renderFirstSection(List<PrintObject> thisSection, System.Drawing.Printing.PrintPageEventArgs e)
        {

            for (int j = 0; j < thisSection.Count(); j++)
            {
                PrintObject thisOne = thisSection[j];
                string which = thisOne.getStyle();
                if (which == "Rectangle")
                {
                    var x = thisOne.getX();
                    var y = thisOne.getY();
                    var w = thisOne.getW();
                    var h = thisOne.getH();

                    rectBase += y;

                    var increment = thisOne.getIncrement();
                    if (increment)
                    {
                        counter += 20;
                    }
                    e.Graphics.DrawRectangle(pen, x, rectBase, w, h);
                    rectBase += (h - y);
                }
                else if (which == "String")
                {
                    var text = thisOne.getText();
                    var x = thisOne.getX();
                    var y = thisOne.getY();
                    var increment = thisOne.getIncrement();
                    var fontType = thisOne.getFontType();
                    if (increment)
                    {
                        counter += 20;
                    }
                    e.Graphics.DrawString(text, fontType, Brushes.Black, x, y + counter);
                }
            }
        }
        private void renderSection(List<PrintObject> thisSection, System.Drawing.Printing.PrintPageEventArgs e)
        {
            counter = rectBase;
            for (int j = 0; j < thisSection.Count(); j++)
            {
                string cc = "";
                if (steps.Count > 0) { cc = steps[0].Substring(steps[0].Length - 2, 2); }
                PrintObject thisOne = thisSection[j];
                string which = thisOne.getStyle();
                if (which == "Rectangle")
                {
                    var x = thisOne.getX();
                    var y = thisOne.getY();
                    var w = thisOne.getW();
                    var h = thisOne.getH();

                    if (j == 0)
                    {
                        if (cc == "CC")
                        {
                            Pen dashed = new Pen(Color.Black, 2);
                            dashed.DashStyle = System.Drawing.Drawing2D.DashStyle.DashDotDot;
                            e.Graphics.DrawRectangle(dashed, x, rectBase, w, h);
                            rectBase += h;
                        }
                        else
                        {
                            e.Graphics.DrawRectangle(pen, x, rectBase, w, h);
                            rectBase += h;
                        }
                    }
                    else
                    {
                        var increment = thisOne.getIncrement();
                        if (increment)
                        {
                            counter += 20;
                        }
                        e.Graphics.DrawRectangle(pen, x, y + counter, w, h);
                    }
                }
                else if (which == "String")
                {
                    var text = thisOne.getText();
                    var x = thisOne.getX();
                    var y = thisOne.getY();
                    var increment = thisOne.getIncrement();
                    var fontType = thisOne.getFontType();
                    if (increment)
                    {
                        counter += 20;
                    }
                    e.Graphics.DrawString(text, fontType, Brushes.Black, x, y + counter);
                }
            }
        }
        #region"Seeded Parts"
        private string[] getEngravingParameters(string stepHandle)
        {
            string[] engraving = new string[7];
            string frame = batchFrameNumber;
            string part = batchPartNumber;

            String[,] productAttrs = (String[,])fwCon.Assy_GetProductAttributes(part);
            for (int i = 0; i < productAttrs.GetLength(0); i++)
            {
                if (productAttrs[i, 0] == "EngraveDrive_Pressure")
                {
                    engraving[0] = productAttrs[i, 1];
                }
                if (productAttrs[i, 0] == "EngraveDrive_PressureTolerance")
                {
                    engraving[1] = productAttrs[i, 1];
                }
                if (productAttrs[i, 0] == "EngraveReturn_Pressure")
                {
                    engraving[2] = productAttrs[i, 1];
                }
                if (productAttrs[i, 0] == "EngraveReturn_PressureTolerance")
                {
                    engraving[3] = productAttrs[i, 1];
                }
                if (productAttrs[i, 0] == "Substrate_Geometry")
                {
                    engraving[4] = productAttrs[i, 1];
                }
                if (productAttrs[i, 0] == "Substrate_Supplier")
                {
                    engraving[5] = productAttrs[i, 1];
                }
                if (productAttrs[i, 0] == "Substrate_Thickness")
                {
                    engraving[6] = productAttrs[i, 1];
                }
            }
            return engraving;
        }
        private string[] getSeedingParameters(string stepHandle)
        {
            string[] seeding = new string[11];
            string frame = batchFrameNumber;
            string part = batchPartNumber;
            String[,] productAttrs = (String[,])fwCon.Assy_GetProductAttributes(part);
            for (int i = 0; i < productAttrs.GetLength(0); i++)
            {
                if (productAttrs[i, 0] == "SeedMass_Target")
                {
                    seeding[0] = productAttrs[i, 1];
                }
                if (productAttrs[i, 0] == "SeedMass_Tolerance")
                {
                    seeding[1] = productAttrs[i, 1];
                }
                if (productAttrs[i, 0] == "SeedPowder_Type")
                {
                    seeding[2] = productAttrs[i, 1];
                }
                if (productAttrs[i, 0] == "SeedSinter_Temperature")
                {
                    seeding[3] = productAttrs[i, 1];
                }
                if (productAttrs[i, 0] == "SeedSinter_TemperatureTolerance")
                {
                    seeding[4] = productAttrs[i, 1];
                }
                if (productAttrs[i, 0] == "SieveSize")
                {
                    seeding[5] = productAttrs[i, 1];
                }
                if (productAttrs[i, 0] == "Sinter_BeltSpeed")
                {
                    seeding[6] = productAttrs[i, 1];
                }
                if (productAttrs[i, 0] == "Sinter_BeltSpeedSetting")
                {
                    seeding[7] = productAttrs[i, 1];
                }
                if (productAttrs[i, 0] == "Sinter_BeltSpeedTolerance")
                {
                    seeding[8] = productAttrs[i, 1];
                }
                if (productAttrs[i, 0] == "SeedMaskUse")
                {
                    seeding[9] = productAttrs[i, 1];
                }
            }
            seeding[10] = batchPartNumber;
            return seeding;
        }
        #endregion
#region"Seeding"
        private static List<PrintObject> SeedPageHeader(string lot, string part,string routing, string duedate, string specId,string orderQty,string SON)
        {
            var parameters = new List<PrintObject>();

            parameters.Add(new PrintObject(10, 10, 800, 88, false));
            parameters.Add(new PrintObject("Routing: ", 11, 11, false, "PF2"));
            parameters.Add(new PrintObject(routing, 100, 11, false, "PF1"));
            parameters.Add(new PrintObject("Shop Order #: ", 325, 11, false, "PF2"));
            parameters.Add(new PrintObject(SON, 425, 11, false, "PF1"));
            parameters.Add(new PrintObject("Lot #: ", 600, 11, false, "PF2"));
            parameters.Add(new PrintObject(lot, 650, 11, false, "PF1"));
            parameters.Add(new PrintObject("Due Date: ", 11, 11, true, "PF2"));
            parameters.Add(new PrintObject(duedate, 100, 11, false, "PF1"));
            parameters.Add(new PrintObject("Order Qty: ", 175, 11, false, "PF2"));
            parameters.Add(new PrintObject(orderQty, 250, 11, false, "PF1"));
            parameters.Add(new PrintObject("*" + SON + "*", 325, 11, false, "PF3"));
            parameters.Add(new PrintObject("*" + lot + "*", 600, 11, false, "PF3"));
            parameters.Add(new PrintObject("Part Number: ", 600, 14, true, "PF2"));
            parameters.Add(new PrintObject(part, 700, 14, false, "PF1"));
            parameters.Add(new PrintObject("Spec ID #: ", 11, 11, true, "PF2"));
            parameters.Add(new PrintObject(specId, 100, 11, false, "PF1"));
            parameters.Add(new PrintObject("*" + part + "*", 600, 12, false, "PF3"));

            return parameters;
        }
        private static List<PrintObject> Engraving(string[] engraving)
        {
            var parameters = new List<PrintObject>();
            //engraving[0] = EngraveDrive_Pressure
            //engraving[1] = EngraveReturn_PressureTolerance
            //engraving[2] = EngraveReturn_Pressure
            //engraving[3] = EngraveReturn_PressureTolerance
            //engraving[4] = Substrate_Geometry
            //engraving[5] = Substrate_Supplier
            //engraving[6] = Substrate_Thickness

            parameters.Add(new PrintObject(10, 1, 800, 310, false));
            parameters.Add(new PrintObject("Engraving", 11, 1, false, "PF4"));
            parameters.Add(new PrintObject(615, 5, 50, 25, false));
            parameters.Add(new PrintObject(668, 5, 50, 25, false));
            parameters.Add(new PrintObject(721, 5, 30, 25, false));
            parameters.Add(new PrintObject(765, 5, 30, 25, false));
            parameters.Add(new PrintObject("Substrate Description: ", 110, 1, false, "PF1"));
            parameters.Add(new PrintObject(engraving[5] + "    " + engraving[4], 275, 1, false, "PF1"));
            parameters.Add(new PrintObject("Substrate Thickness(in): ", 110, 1, true, "PF1"));
            parameters.Add(new PrintObject(engraving[6], 275, 1, false, "PF1"));
            parameters.Add(new PrintObject("Drive Pressure(psi): ", 110, 1, true, "PF1"));
            parameters.Add(new PrintObject(engraving[0] + " (±) " + engraving[1], 275, 1, false, "PF1"));
            parameters.Add(new PrintObject("Return Pressure(psi): ", 110, 1, true, "PF1"));
            parameters.Add(new PrintObject(engraving[2] + " (±) " + engraving[3], 275, 1, false, "PF1"));
            parameters.Add(new PrintObject("Comments: ", 21, 200, true, "PF2"));
            parameters.Add(new PrintObject(100, 200, 600, 25, false));

            return parameters;
        }
        private static List<PrintObject> Seeding(string[] seeding)
        {
            var parameters = new List<PrintObject>();

            //seeding[0] = SeedMass_Target
            //seeding[1] = SeedMass_Tolerance
            //seeding[2] = SeedPowder_Type
            //seeding[3] = SeedSinter_Temperature
            //seeding[4] = SeedSinter_TemperatureTolerance
            //seeding[5] = SieveSize
            //seeding[6] = Sinter_BeltSpeed
            //seeding[7] = Sinter_BeltSpeedSetting
            //seeding[8] = Sinter_BeltSpeedTolerance
            //seeding[9] = SeedMaskUse
            //seeding[10] = WaferType

            parameters.Add(new PrintObject(10, 1, 800, 95, false));
            parameters.Add(new PrintObject("Seeding", 11, 1, false, "PF4"));
            parameters.Add(new PrintObject(615, 5, 50, 25, false));
            parameters.Add(new PrintObject(668, 5, 50, 25, false));
            parameters.Add(new PrintObject(721, 5, 30, 25, false));
            parameters.Add(new PrintObject(765, 5, 30, 25, false));
            parameters.Add(new PrintObject("Wafer Type: ", 75, 1, false, "PF1"));
            parameters.Add(new PrintObject(seeding[10], 155, 1, false, "PF1"));
            parameters.Add(new PrintObject("Target Wt(g): ", 225, 1, false, "PF1"));
            parameters.Add(new PrintObject(seeding[0] + " (±) " + seeding[1], 315, 1, false, "PF1"));
            parameters.Add(new PrintObject("Sieve Size(um): ", 400, 1, false, "PF1"));
            parameters.Add(new PrintObject(seeding[5], 525, 1, false, "PF1"));
            parameters.Add(new PrintObject("Powder Type: ", 75, 1, true, "PF1"));
            parameters.Add(new PrintObject(seeding[2], 158, 1, false, "PF1"));
            parameters.Add(new PrintObject("Sinter Temp(C): ", 225, 1, false, "PF1"));
            parameters.Add(new PrintObject(seeding[3] + " (±) " + seeding[4], 325, 1, false, "PF1"));
            parameters.Add(new PrintObject("Belt Speed(ipm): ", 400, 1, false, "PF1"));
            parameters.Add(new PrintObject(seeding[6] + " (±) " + seeding[8], 525, 1, false, "PF1"));
            if (seeding[9] != "")
            {
                parameters.Add(new PrintObject(seeding[9], 75, 1, true, "PF1"));
                parameters.Add(new PrintObject("Belt Speed Setting: ", 400, 1, false, "PF1"));
                parameters.Add(new PrintObject(seeding[7], 525, 1, false, "PF1"));
            }
            else
            {
                parameters.Add(new PrintObject("Belt Speed Setting: ", 400, 1, true, "PF1"));
                parameters.Add(new PrintObject(seeding[7], 525, 1, false, "PF1"));
            }
            parameters.Add(new PrintObject("Comments: ", 21, 10, true, "PF2"));
            parameters.Add(new PrintObject(100, 5, 600, 25, false));
            parameters.Add(new PrintObject("Copics Move", 735, 5, false, "PF5"));

            return parameters;
        }
        private static List<PrintObject> SeedFooter(string frame,string SON)
        {
            var parameters = new List<PrintObject>();

            parameters.Add(new PrintObject(100, 10, 600, 90, false));
            parameters.Add(new PrintObject("Shop Order #: ", 325, 111, true, "PF2"));
            parameters.Add(new PrintObject(SON, 425, 111, false, "PF1"));
            parameters.Add(new PrintObject("Lot #: ", 600, 111, false, "PF2"));
            parameters.Add(new PrintObject(frame, 650, 111, false, "PF1"));
            parameters.Add(new PrintObject("*" + frame + "*", 600, 111, true, "PF3"));

            return parameters;
        }
        private static List<PrintObject> PageDescription()
        {
            var parameters = new List<PrintObject>();

            parameters.Add(new PrintObject(10, 1, 800, 20, false));
            parameters.Add(new PrintObject("OPERATION", 11, 1, false, "PF4"));
            parameters.Add(new PrintObject("OPER", 620, 1, false, "PF4"));
            parameters.Add(new PrintObject("DATE", 670, 1, false, "PF4"));
            parameters.Add(new PrintObject("START", 725, 1, false, "PF4"));
            parameters.Add(new PrintObject("END", 775, 1, false, "PF4"));

            return parameters;
        }
        #endregion


    }
}
