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

//June 7,2021:  Additional solutions to Conditions Header; Silver Cure 2 'Time Out' boxes; 'Testing Delay' at QC1; PiecesPerWafer auto-populate
//May 7, 2024:  Changed DLL structure from AES.dll & FwCreateLot.dll to Assy.dll; FwCreateLot.dll allowed for mis-assignment of process plans (sp. Engraving)

namespace DynamicFrontEndTickets
{
    public partial class frmMain : Form
    {
        public Assy.FwAssy fwCon = new Assy.FwAssy();
        private const string TBCString = "Server=BSQL08;Database=TBC;Trusted_Connection=True;";
        private const string PartsString = "Server=BSQL08;Database=Parts;Trusted_Connection=True;";
        private const string TBCDataString = "Server=BSQL08;Database=TBCData;Trusted_Connection=True;";
        private const string ProductionString = "Server=BSQL08;Database=Production;Trusted_Connection=True;";
        private const string lotTypeFE = "TBC_Production";

        public Font PrinterFont = new Font("Arial", 10);
        public Pen pen = Pens.Black;
        public int counter = 0;
        public int rectBase = 0;
        public int pageNum = 0;
        public List<string> steps = new List<string>();
        public List<string> addendum = new List<string>();
        public List<Wafer> waferList = new List<Wafer>();
        public string previousStep = "";
        public String[] processSteps = new String[200];
        private int PrimarySolutions = 0;
        public bool onKebab = false;
        public string previousRating, copicsCompNo, copicsCompDesc;
        public string workCenter = "";
        public int waferCount;
        public bool waferPages = false;
        public bool reprint = false;
        public string qrForm = "";
        public static string seedForm = "QR45090F401  Rev1";
        public static string pressForm = "QR45090F402  Rev1";
        public static string frontEndForm = "QR45090F403  Rev1";

        public frmMain()
        {
            InitializeComponent();
            txtFrameNumber.KeyDown += txtFrameNumber_KeyDown;
            txtBadgeNumber.KeyDown += txtBadgeNumber_KeyDown;
            txtShopOrderNumber.KeyDown += txtShopOrderNumber_KeyDown;
            txtSpecNumber.KeyDown += txtSpecNumber_KeyDown;
            txtOrderQty.KeyDown += txtOrderQty_KeyDown;
            txtWaferQty.KeyDown += txtWaferQty_KeyDown;
        }

        private void frmMain_Load(object sender, EventArgs e)
        {
            fwCon.Assy_Initialize("tanmes4", "fw_mbx_prod", "PCMBXsrv.3");
            txtBadgeNumber.Select();
        }
        #region "Buttons"
        private void btnPrint_Click(object sender, EventArgs e)
        {
            string part = lblPartNumber.Text;
            if (part == "") { MessageBox.Show("Part number is required."); return; }
            //if reprint don't validate fields else if validate fails, do nothing
            if (!reprint)
            {
                bool validate = validateFields();
                if (!validate) { return; }
            }
          
            string[] plans = new string[3];
            plans = (String[])fwCon.Assy_GetProcessPlans(part);
            List<string> plansToOrder = new List<string>();
            plansToOrder = plans.ToList<string>();
            //Formation
            if ((part.Substring(0, 2) == "TB") || (part.Substring(0, 2) == "NS"))
            {
                int order = Convert.ToInt16(txtOrderQty.Text);
                if ((order < 1000) && (part.Substring(0, 3) == "TBC"))
                {
                    MessageBox.Show("Order quantity should not be less than 1000 for a Semi Finished Part.");
                    return;
                }
                if (!frontEndPageNumberLookup())
                {
                    pageNum = 2;
                }
                qrForm = frontEndForm;
                //reassign and start in MES
                string status = fwCon.Assy_GetLotStatus(txtFrameNumber.Text);
                if (!reprint)
                {
                    if (status == "Finished")
                    {
                        string reassigned = fwCon.Assy_ReassignFwLot(txtFrameNumber.Text, lblPartNumber.Text, lblOperator.Text);
                        if (reassigned != "Lot reassigned")
                        {
                            MessageBox.Show("Error reassigning lot in Factory Works.");
                            return;
                        }
                        string started = fwCon.Assy_StartFwLot(txtFrameNumber.Text, lblPartNumber.Text, Convert.ToInt16(txtOrderQty.Text), txtWaferQty.Text, lblOperator.Text);
                        if (started != "Lot started")
                        {
                            MessageBox.Show("Error starting lot in Factory Works.");
                            return;
                        }
                        else
                        {
                            fwCon.Assy_ModifyLotAttribute(txtFrameNumber.Text, lblOperator.Text, "Qty_Wafers", txtWaferQty.Text);
                        }
                    }
                    else
                    {
                        MessageBox.Show("Frame is not in finished status.");
                        return;
                    }
                }

                for (int z = 0; z < 3; z++)
                {
                    if (plansToOrder[z].Substring(0, 1) == "C")
                    {
                        plans[1] = plansToOrder[z];
                    }
                    else if (plansToOrder[z].Substring(0, 1) == "P")
                    {
                        if (plansToOrder[z].Substring(0, 2) == "Pr")
                        {
                            plans[0] = plansToOrder[z];
                        }
                        else if (plansToOrder[z].Substring(0, 2) == "Po")
                        {
                            plans[2] = plansToOrder[z];
                        }
                    }
                }
                for (int w = 0; w < 3; w++)
                {
                    processSteps = (String[])fwCon.Assy_GetProcessSteps(plans[w]);
                    for (int i = 0; i < processSteps.Count() - 1; i++)
                    {
                        string step = processSteps[i];
                        string next = "";   //change substring to (0,2) and shortened stepHandle 7/7/2020 jp
                        if (step != null)
                        {
                            if (((step.Substring(0, 2)) == "Ed") || ((step.Substring(0, 2)) == "AK") || ((step.Substring(0, 2)) == "Ce"))
                            {
                                int stepCounter = 0;
                                string trimmed = "";
                                do
                                {
                                    step = processSteps[i];
                                    steps.Add(step);
                                    stepCounter++;
                                    next = processSteps[i + 1];
                                    trimmed = next.Substring(0, 2); //change substring to (0,2) and shortened stepHandle 7/7/2020 jp
                                    if ((trimmed == "Ed") || (trimmed == "AK") || (trimmed == "Ce"))
                                    {
                                        i++;
                                    }
                                }
                                while ((trimmed == "Ed") || (trimmed == "AK") || (trimmed == "Ce"));
                                if (stepCounter == 3)
                                {
                                    steps.Insert((steps.Count - stepCounter), "DepoW3");
                                }
                                else if (stepCounter == 4)
                                {
                                    steps.Insert((steps.Count - stepCounter), "DepoW4");
                                }
                                else if (stepCounter == 5)
                                {
                                    steps.Insert((steps.Count - stepCounter), "DepoW5");
                                }
                                else if (stepCounter == 6)
                                {
                                    steps.Insert((steps.Count - stepCounter), "DepoW6");
                                }
                                else { MessageBox.Show("Program does not have a format for " + stepCounter + " dips."); }
                            }
                            else if (step == "Affix_Tape")
                            {
                                steps.Add(step);
                                steps.Add("ConditionsHeader");
                            }
                            else if (step == "Dry_WT")
                            {
                                steps.Add(step);
                                steps.Add("Form_CC");
                                steps.Add("Rinse_CC");
                                steps.Add("Dry_CC");
                            }
                            else if (step == "HVP_Deposition")
                            {
                                steps.Add("UnloadKebabNoCopics");
                                steps.Add(step);
                            }
                            else if (step == "HVP_PostCure")
                            {
                                steps.Add(step);
                                steps.Add("Load_Kebab");
                            }
                            else if (step == "1stCut")
                            {
                                steps.Add(step);
                                addendum.Add("FirstCutAdd");
                            }
                            else if (step == "2ndCut")
                            {
                                steps.Add(step);
                                addendum.Add("SecondCutAdd");
                            }
                            else
                            {
                                steps.Add(step);
                            }
                        }
                        else { break; }
                    }
                }
            }
            else
            {
                processSteps = (String[])fwCon.Assy_GetProcessSteps(plans[0]);  //correct logic around sinter; 9/12/2023-jp
                for (int i = 0; i < processSteps.Count() - 1; i++)
                {
                    string step = processSteps[i];
                    if (step != null)
                    {
                        if (step == "PreSinterReliefCut")
                        {
                            addendum.Add("ReliefCutAdd");
                            steps.Add(step);
                        }
                        else if (step == "1stCut")
                        {
                            addendum.Add("FirstCutAdd");
                            steps.Add(step);
                        }
                        else
                        {
                            steps.Add(step);
                        }
                    }
                    else { break; }
                }
                if (steps[0] == "Engraving") 
                { 
                    pageNum = 0;
                    qrForm = seedForm;
                    steps.Add("SeedFooter"); 
                    //create and start in MES
                    if (!reprint)
                    {                    
                        string created = fwCon.Assy_CreateFwLot(txtFrameNumber.Text, lblPartNumber.Text, lblOperator.Text, lotTypeFE, "B_TBC_ENGRAVER", txtOrderQty.Text);
                        if (created != "Lot created")
                        {
                            MessageBox.Show("Error creating lot in Factory Works.");
                            return;
                        }
                        string started = fwCon.Assy_StartFwLot(txtFrameNumber.Text, lblPartNumber.Text, Convert.ToInt16(txtOrderQty.Text), txtWaferQty.Text, lblOperator.Text);
                        if (started != "Lot started")
                        {
                            MessageBox.Show("Error starting lot in Factory Works.");
                            return;
                        }
                        else { fwCon.Assy_ModifyLotAttribute(txtFrameNumber.Text, lblOperator.Text, "Qty_Wafers", txtWaferQty.Text); }
                    }
                }
                else if (steps[0] == "Pressing")
                {
                    if (!pressPageNumberLookup())
                    {
                        pageNum = 1;
                    }
                    qrForm = pressForm;
                    steps.Add("Footer");
                    //reassign and start in MES
                    if (!reprint)
                    {
                        string status = fwCon.Assy_GetLotStatus(txtFrameNumber.Text);
                        if (status == "Finished")
                        {
                            string reassigned = fwCon.Assy_ReassignFwLot(txtFrameNumber.Text, lblPartNumber.Text, lblOperator.Text);
                            if (reassigned != "Lot reassigned")
                            {
                                MessageBox.Show("Error reassigning lot in Factory Works.");
                                return;
                            }
                            string started = fwCon.Assy_StartFwLot(txtFrameNumber.Text, lblPartNumber.Text, Convert.ToInt16(txtOrderQty.Text), txtWaferQty.Text, lblOperator.Text);
                            if (started != "Lot started")
                            {
                                MessageBox.Show("Error starting lot in Factory Works.");
                                return;
                            }
                            else { fwCon.Assy_ModifyLotAttribute(txtFrameNumber.Text, lblOperator.Text, "Qty_Wafers", txtWaferQty.Text); }
                        }
                        else
                        {
                            MessageBox.Show("Frame is not in finshed status.");
                            return;
                        }
                    }
                    string waferId = "";
                    bool scrapped = false;
                    //populate wafer list
                    string connectionString = "Server=BSQL08;Database=TBCData;Trusted_Connection=True;";
                    string queryString = "SELECT WaferIDNumber,IsScrapped FROM TBCEngraving WHERE FrameNumber = @frame Order by TBCEngravingID Asc";
                    using (SqlConnection connection = new SqlConnection(connectionString))
                    {
                        SqlCommand command = new SqlCommand(queryString, connection);
                        command.Parameters.AddWithValue("@frame", txtFrameNumber.Text);
                        connection.Open();
                        SqlDataReader reader = command.ExecuteReader();
                        while (reader.Read())
                        {
                            waferId = Convert.ToString(reader[0]);
                            scrapped = Convert.ToBoolean(reader[1]);
                            Wafer aWafer = new Wafer(waferId, scrapped);
                            waferList.Add(aWafer);
                        }
                    }
                }
            }
                printDialog1.Document = printDocument1;
                printDocument1.Print();
                printDocument1.DefaultPageSettings.PaperSize = new System.Drawing.Printing.PaperSize("standard", 850, 1100);

                //After printing ---

                //Update Tables
                if (!reprint)
                {
                    if((part.Substring(0,2) == "TB") || (part.Substring(0,2) == "NS"))  //FrontEnd
                    {
                        updateFrontEndPageNumberTable(txtFrameNumber.Text, lblPartNumber.Text, pageNum);
                        updateTBCTables("2000");
                        updateDispatch("2000");
                    }
                    else if(pageNum == 1)  //Seeding
                    {
                        insertSeedPageNumberTable(txtFrameNumber.Text, lblPartNumber.Text, pageNum);
                        updateTBCTables("0100");
                        updateDispatch("0100");
                    }
                    else  //Pressing
                    {
                        updatePressPageNumberTable(txtFrameNumber.Text, lblPartNumber.Text, pageNum);
                        updateTBCTables("0200");
                        updateDispatch("0200");
                    }
                }
                //Print Labels
                printLabels();
            //Update MES Wafer Qty
                fwCon.Assy_AddLotAttribute(txtFrameNumber.Text, lblOperator.Text, "Qty_Wafers", txtWaferQty.Text, "string");
                btnClearFrame.PerformClick();
        }
        private void btnPreview_Click(object sender, EventArgs e)
        {
            string part = lblPartNumber.Text;
            if (part == "") { MessageBox.Show("Part number is required."); return; }
           //if reprint don't validate fields else if validate fails, do nothing
            if (!reprint)
            {
                bool validate = validateFields();
                if (!validate) { return; }
            }

                string[] plans = new string[3];
                plans = (String[])fwCon.Assy_GetProcessPlans(part);
                List<string> plansToOrder = new List<string>();
                plansToOrder = plans.ToList<string>();
                //Formation
                if ((part.Substring(0, 2) == "TB") || (part.Substring(0,2) == "NS"))
                {
                    pageNum = 2;
                    qrForm = frontEndForm;
                    for (int z = 0; z < 3; z++)
                    {
                        if (plansToOrder[z].Substring(0, 1) == "C")
                        {
                            plans[1] = plansToOrder[z];
                        }
                        else if (plansToOrder[z].Substring(0, 1) == "P")
                        {
                            if (plansToOrder[z].Substring(0, 2) == "Pr")
                            {
                                plans[0] = plansToOrder[z];
                            }
                            else if (plansToOrder[z].Substring(0, 2) == "Po")
                            {
                                plans[2] = plansToOrder[z];
                            }
                        }
                    }
                    for (int w = 0; w < 3; w++)
                    {
                        processSteps = (String[])fwCon.Assy_GetProcessSteps(plans[w]);
                        for (int i = 0; i < processSteps.Count() - 1; i++)
                        {
                            string step = processSteps[i];
                            string next = "";   //change substring to (0,2) and shortened stepHandle 7/7/2020 jp
                            if (step != null)
                            {
                                if (((step.Substring(0, 2)) == "Ed") || ((step.Substring(0, 2)) == "AK") || ((step.Substring(0, 2)) == "Ce"))
                                {
                                    int stepCounter = 0;
                                    string trimmed = "";
                                    do
                                    {
                                        step = processSteps[i];
                                        steps.Add(step);
                                        stepCounter++;  //change substring to (0,2) and shortened stepHandle 7/7/2020 jp
                                        next = processSteps[i + 1];
                                        trimmed = next.Substring(0, 2);
                                        if ((trimmed == "Ed") || (trimmed == "AK") || (trimmed == "Ce"))
                                        {
                                            i++;
                                        }
                                    }
                                    while ((trimmed == "Ed") || (trimmed == "AK") || (trimmed == "Ce"));
                                    if (stepCounter == 3)
                                    {
                                        steps.Insert((steps.Count - stepCounter), "DepoW3");
                                    }
                                    else if (stepCounter == 4)
                                    {
                                        steps.Insert((steps.Count - stepCounter), "DepoW4");
                                    }
                                    else if (stepCounter == 5)
                                    {
                                        steps.Insert((steps.Count - stepCounter), "DepoW5");
                                    }
                                    else if (stepCounter == 6)
                                    {
                                        steps.Insert((steps.Count - stepCounter), "DepoW6");
                                    }
                                    else { MessageBox.Show("Program does not have a format for " + stepCounter + " dips."); }
                                }
                                else if (step == "Affix_Tape")
                                {
                                    steps.Add(step);
                                    steps.Add("ConditionsHeader");
                                }
                                else if (step == "Dry_WT")
                                {
                                    steps.Add(step);
                                    steps.Add("Form_CC");
                                    steps.Add("Rinse_CC");
                                    steps.Add("Dry_CC");
                                }
                                else if (step == "HVP_Deposition")
                                {
                                    steps.Add("UnloadKebabNoCopics");
                                    steps.Add(step);
                                }
                                else if (step == "HVP_PostCure")
                                {
                                    steps.Add(step);
                                    steps.Add("Load_Kebab");
                                }
                                else if (step == "1stCut")
                                {
                                    steps.Add(step);
                                    addendum.Add("FirstCutAdd");
                                }
                                else if (step == "2ndCut")
                                {
                                    steps.Add(step);
                                    addendum.Add("SecondCutAdd");
                                }
                                else
                                {
                                    steps.Add(step);
                                }
                            }
                            else { break; }
                        }
                    }
                }
                else
                {
                    processSteps = (String[])fwCon.Assy_GetProcessSteps(plans[0]);  //correct logic around sinter; 9/12/2023-jp
                    for (int i = 0; i < processSteps.Count() - 1; i++)
                    {
                        string step = processSteps[i];
                        if (step != null)
                        {
                            if (step == "PreSinterReliefCut")
                            {
                                addendum.Add("ReliefCutAdd");
                                steps.Add(step);
                            }
                            else if (step == "1stCut")
                            {
                                addendum.Add("FirstCutAdd");
                                steps.Add(step);
                            }
                            else
                            {
                                steps.Add(step);
                            }
                        }
                        else { break; }
                    }
                    if (steps[0] == "Engraving")
                    { 
                        pageNum = 0;
                        qrForm = seedForm;
                        steps.Add("SeedFooter");
                    }
                    else if (steps[0] == "Pressing")
                    {
                        pageNum = 1;
                        qrForm = pressForm;
                        steps.Add("Footer");
                        string waferId = "";
                        bool scrapped = false;
                        //populate wafer list
                        string connectionString = "Server=BSQL08;Database=TBCData;Trusted_Connection=True;";
                        string queryString = "SELECT WaferIDNumber,IsScrapped FROM TBCEngraving WHERE FrameNumber = @frame Order by TBCEngravingID Asc";
                        using (SqlConnection connection = new SqlConnection(connectionString))
                        {
                            SqlCommand command = new SqlCommand(queryString, connection);
                            command.Parameters.AddWithValue("@frame", txtFrameNumber.Text);
                            connection.Open();
                            SqlDataReader reader = command.ExecuteReader();
                            while (reader.Read())
                            {
                                waferId = Convert.ToString(reader[0]);
                                scrapped = Convert.ToBoolean(reader[1]);
                                Wafer aWafer = new Wafer(waferId, scrapped);
                                waferList.Add(aWafer);
                            }
                        }
                    }
                }
                printPreviewDialog1.Document = printDocument1;
                printDocument1.DefaultPageSettings.PaperSize = new System.Drawing.Printing.PaperSize("standard", 850, 1100);

                printPreviewDialog1.ShowDialog();

                btnClearFrame.PerformClick();
        }
        #endregion

        #region "Parameters"
        //Lot attributes are updated here
        #region"Seeded Parts"
        private string[] getEngravingParameters(string stepHandle)
        {
            string[] engraving = new string[7];
            string frame = txtFrameNumber.Text;
            string part = lblPartNumber.Text;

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
            string frame = txtFrameNumber.Text;
            string part = lblPartNumber.Text;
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
            seeding[10] = lblPartNumber.Text;
            return seeding;
        }
        #endregion      
        #region "Pressed Parts"
        private string[] getPressingParameters(string stepHandle)
        {
            string[] pressing = new string[5];
            string frame = txtFrameNumber.Text;
            string part = lblPartNumber.Text;
            String[,] productAttrs = (String[,])fwCon.Assy_GetProductAttributes(part);
            for (int i = 0; i < productAttrs.GetLength(0); i++)
            {
                if (productAttrs[i, 0] == "AnodePowder_Type")
                {
                    pressing[0] = productAttrs[i, 1];
                }
                if (productAttrs[i, 0] == "AnodeMass_Target")
                {
                    pressing[1] = productAttrs[i, 1];
                }
                if (productAttrs[i, 0] == "AnodeMass_Tolerance")
                {
                    pressing[2] = productAttrs[i, 1];
                }
                if (productAttrs[i, 0] == "AnodeHeight_Target")
                {
                    pressing[3] = productAttrs[i, 1];
                }
                if (productAttrs[i, 0] == "AnodeHeight_Tolerance")
                {
                    pressing[4] = productAttrs[i, 1];
                }
            }
            return pressing;
        }
        private string[] getLinearSinterParameters(string stepHandle)
        {
            string[] linearSinter = new string[5];
            string frame = txtFrameNumber.Text;
            string part = lblPartNumber.Text;

            String[,] productAttrs = (String[,])fwCon.Assy_GetProductAttributes(part);
            for (int i = 0; i < productAttrs.GetLength(0); i++)
            {
                if (productAttrs[i, 0] == "LinearSinter_Temperature")
                {
                    linearSinter[0] = productAttrs[i, 1];
                }
                if (productAttrs[i, 0] == "LinearSinter_TemperatureTolerance")
                {
                    linearSinter[1] = productAttrs[i, 1];
                }
                if (productAttrs[i, 0] == "Sinter_BeltSpeedSetting")
                {
                    linearSinter[2] = productAttrs[i, 1];
                }
                if (productAttrs[i, 0] == "Sinter_BeltSpeed")
                {
                    linearSinter[3] = productAttrs[i, 1];
                }
                if (productAttrs[i, 0] == "Sinter_BeltSpeedTolerance")
                {
                    linearSinter[4] = productAttrs[i, 1];
                }
            }
            if (linearSinter[1] == null){linearSinter[1] = "N/A";}
            else { fwCon.Assy_ModifyLotAttribute(txtFrameNumber.Text, lblOperator.Text, "LinearSinter_TemperatureTolerance", linearSinter[1]); }
            fwCon.Assy_ModifyLotAttribute(txtFrameNumber.Text, lblOperator.Text, "LinearSinter_Temperature", linearSinter[0]);
            return linearSinter;
        }
        private string[] getVacuumSinterParameters(string stepHandle)
        {
            string[] vacuumSinter = new string[1];
            string frame = txtFrameNumber.Text;
            string part = lblPartNumber.Text;

            String[,] productAttrs = (String[,])fwCon.Assy_GetProductAttributes(part); 
            for (int i = 0; i < productAttrs.GetLength(0); i++)
            {
                if (productAttrs[i, 0] == "1stSinter_Recipe")
                {
                    vacuumSinter[0] = productAttrs[i, 1];
                }
            }
            return vacuumSinter;
        }
        private string[] getHydrogenSinterParameters(string stepHandle)
        {
            string[] hydrogenSinter = new string[1];
            string frame = txtFrameNumber.Text;
            string part = lblPartNumber.Text;

            String[,] productAttrs = (String[,])fwCon.Assy_GetProductAttributes(part);
            for (int i = 0; i < productAttrs.GetLength(0); i++)
            {
                if (productAttrs[i, 0] == "2ndSinter_Recipe")
                {
                    hydrogenSinter[0] = productAttrs[i, 1];
                }
            }

            return hydrogenSinter;
        }
        private string[] getPreSinterDryParameters(string stepHandle)
        {
            string[] preSinterDry = new string[3];
            string frame = txtFrameNumber.Text;
            string part = lblPartNumber.Text;

            String[,] productAttrs = (String[,])fwCon.Assy_GetProductAttributes(part);
            for (int i = 0; i < productAttrs.GetLength(0); i++)
            {
                if (productAttrs[i, 0] == "PreSinterDry_MinTime")
                {
                    preSinterDry[0] = productAttrs[i, 1];
                }
                if (productAttrs[i, 0] == "PreSinterDry_Temperature")
                {
                    preSinterDry[1] = productAttrs[i, 1];
                }
                if (productAttrs[i, 0] == "PreSinterDry_Tolerance")
                {
                    preSinterDry[2] = productAttrs[i, 1];
                }
            }
            return preSinterDry;
        }
        #endregion
        #region"WaferSheets"
        //Build these....
        #endregion
        #region "Saw Cuts"
        private string[] getPreSinterReliefCutParameters(string stepHandle)
        {
            string[] preSinterReliefCut = new string[4];
            string frame = txtFrameNumber.Text;
            string part = lblPartNumber.Text;

            String[,] productAttrs = (String[,])fwCon.Assy_GetProductAttributes(part);
            for (int i = 0; i < productAttrs.GetLength(0); i++)
            {
                if (productAttrs[i, 0] == "PreSinter_WafersPerCut")
                {
                    preSinterReliefCut[0] = productAttrs[i, 1];
                }
                if (productAttrs[i, 0] == "ReliefCut_BladeNumber")
                {
                    preSinterReliefCut[1] = productAttrs[i, 1];
                }
                if (productAttrs[i, 0] == "ReliefCut_BladeWidth")
                {
                    preSinterReliefCut[2] = productAttrs[i, 1];
                }
                if (productAttrs[i, 0] == "ReliefCut_Recipe")
                {
                    preSinterReliefCut[3] = productAttrs[i, 1];
                }
            }
            return preSinterReliefCut;
        }
        private string[] getFirstCutParameters(string stepHandle)
        {
            string[] firstCut = new string[14];
            string frame = txtFrameNumber.Text;
            string part = lblPartNumber.Text;
            String[,] productAttrs = (String[,])fwCon.Assy_GetProductAttributes(part);
            for (int i = 0; i < productAttrs.GetLength(0); i++)
            {
                if (productAttrs[i, 0] == "1stCut_AnodeSizeX")
                {
                    firstCut[0] = productAttrs[i, 1];
                }
                if (productAttrs[i, 0] == "1stCut_AnodeSizeY")
                {
                    firstCut[1] = productAttrs[i, 1];
                }
                if (productAttrs[i, 0] == "1stCut_BladeGrit")
                {
                    firstCut[2] = productAttrs[i, 1];
                }
                if (productAttrs[i, 0] == "1stCut_BladeNumber")
                {
                    firstCut[3] = productAttrs[i, 1];
                }
                if (productAttrs[i, 0] == "1stCut_BladeWidth")
                {
                    firstCut[4] = productAttrs[i, 1];
                }
                if (productAttrs[i, 0] == "1stCut_Depth")
                {
                    firstCut[5] = productAttrs[i, 1];
                }
                if (productAttrs[i, 0] == "1stCut_DepthTolerance")
                {
                    firstCut[6] = productAttrs[i, 1];
                }
                if (productAttrs[i, 0] == "1stCut_KerfMax")
                {
                    firstCut[7] = productAttrs[i, 1];
                }
                if (productAttrs[i, 0] == "1stCut_KerfSize")
                {
                    firstCut[8] = productAttrs[i, 1];
                }
                if (productAttrs[i, 0] == "1stCut_PitchX")
                {
                    firstCut[9] = productAttrs[i, 1];
                }
                if (productAttrs[i, 0] == "1stCut_PitchY")
                {
                    firstCut[10] = productAttrs[i, 1];
                }
                if (productAttrs[i, 0] == "1stCut_Recipe")
                {
                    firstCut[11] = productAttrs[i, 1];
                }
                if (productAttrs[i, 0] == "1stCut_WafersPerCut")
                {
                    firstCut[12] = productAttrs[i, 1];
                }
                if (productAttrs[i, 0] == "WaferTapeType")      //added WaferTapeType to TT; jp 3/5/2021
                {
                    firstCut[13] = productAttrs[i, 1];
                }
            }
            return firstCut;
        }
        private string[] getSecondCutParameters(string stepHandle)
        {
            string[] secondCut = new string[11];
            string frame = txtFrameNumber.Text;
            string part = lblPartNumber.Text;
            String[,] productAttrs = (String[,])fwCon.Assy_GetProductAttributes(part);
            for (int i = 0; i < productAttrs.GetLength(0); i++)
            {
                if (productAttrs[i, 0] == "2ndCut_BladeGrit")
                {
                    secondCut[0] = productAttrs[i, 1];
                }
                if (productAttrs[i, 0] == "2ndCut_BladeNumber")
                {
                    secondCut[1] = productAttrs[i, 1];
                }
                if (productAttrs[i, 0] == "2ndCut_BladeWidth")
                {
                    secondCut[2] = productAttrs[i, 1];
                }
                if (productAttrs[i, 0] == "2ndCut_Depth")
                {
                    secondCut[3] = productAttrs[i, 1];
                }
                if (productAttrs[i, 0] == "2ndCut_DepthTolerance")
                {
                    secondCut[4] = productAttrs[i, 1];
                }
                if (productAttrs[i, 0] == "2ndCut_KerfMax")
                {
                    secondCut[5] = productAttrs[i, 1];
                }
                if (productAttrs[i, 0] == "2ndCut_KerfSize")
                {
                    secondCut[6] = productAttrs[i, 1];
                }
                if (productAttrs[i, 0] == "2ndCut_PitchX")
                {
                    secondCut[7] = productAttrs[i, 1];
                }
                if (productAttrs[i, 0] == "2ndCut_PitchY")
                {
                    secondCut[8] = productAttrs[i, 1];
                }
                if (productAttrs[i, 0] == "2ndCut_Recipe")
                {
                    secondCut[9] = productAttrs[i, 1];
                }
                if (productAttrs[i, 0] == "WaferTapeType2nd")    //added WaferTapeType to TT; jp 3/5/2021
                {
                    secondCut[10] = productAttrs[i, 1];
                }
            }
            return secondCut;
        }
        #endregion
        #region "Semi-Finished"
        private string[] getFormationDryParameters(string stepHandle)
        {
            string[] preFormDry = new string[4];
            string frame = txtFrameNumber.Text;
            string part = lblPartNumber.Text;
            string plan = "";
            //if doing the Preview...will need to get the will need to use a part # not the part # of the frame
            string[] plans = (string[])fwCon.Assy_GetProcessPlans(part);
            for (int i = 0; i < 4; i++)
            {
                if (plans[i] != null)
                {
                    if (plans[i].Substring(0, 1) == "P")
                    {
                        if (plans[i].Substring(0, 2) == "Pr")
                        {
                            plan = plans[i];
                        }
                    }
                }
            }
            String[,] stepAttrs = (String[,])fwCon.Assy_GetStepAttributes(plan, stepHandle);
            for (int i = 0; i < stepAttrs.GetLength(0); i++)
            {
                if (stepAttrs[i, 0] == "Temperature")
                {
                    preFormDry[0] = stepAttrs[i, 1];
                }
                if (stepAttrs[i, 0] == "TemperatureTolerance")
                {
                    preFormDry[1] = stepAttrs[i, 1];
                }
                if (stepAttrs[i, 0] == "TimeTolerance")
                {
                    preFormDry[2] = stepAttrs[i, 1];
                }
                if (stepAttrs[i, 0] == "Time")
                {
                    preFormDry[3] = stepAttrs[i, 1];
                }
            }
            return preFormDry;
        }
        private string[] getCoatingDryParameters(string stepHandle)
        {
            string[] preFormDry = new string[4];
            string frame = txtFrameNumber.Text;
            string part = lblPartNumber.Text;
            string plan = "";
            //if doing the Preview...will need to get the will need to use a part # not the part # of the frame
            string[] plans = (string[])fwCon.Assy_GetProcessPlans(part);
            for (int i = 0; i < 4; i++)
            {
                if (plans[i] != null)
                {
                    if (plans[i].Substring(0, 1) == "C")
                    {
                        plan = plans[i];
                    }
                }
            }
            String[,] stepAttrs = (String[,])fwCon.Assy_GetStepAttributes(plan, stepHandle);
            for (int i = 0; i < stepAttrs.GetLength(0); i++)
            {
                if (stepAttrs[i, 0] == "Temperature")
                {
                    preFormDry[0] = stepAttrs[i, 1];
                }
                if (stepAttrs[i, 0] == "TemperatureTolerance")
                {
                    preFormDry[1] = stepAttrs[i, 1];
                }
                if (stepAttrs[i, 0] == "TimeTolerance")
                {
                    preFormDry[2] = stepAttrs[i, 1];
                }
                if (stepAttrs[i, 0] == "Time")
                {
                    preFormDry[3] = stepAttrs[i, 1];
                }
            }
            return preFormDry;

        }
        private string[] getPostCoatDryParameters(string stepHandle)
        {
            string[] preFormDry = new string[4];
            string frame = txtFrameNumber.Text;
            string part = lblPartNumber.Text;
            string plan = "";
            //if doing the Preview...will need to get the will need to use a part # not the part # of the frame
            string[] plans = (string[])fwCon.Assy_GetProcessPlans(part);
            for (int i = 0; i < 4; i++)
            {
                if (plans[i] != null)
                {
                    if (plans[i].Substring(0, 1) == "P")
                    {
                        if (plans[i].Substring(0, 2) == "Po")
                        {
                            plan = plans[i];
                        }
                    }
                }
            }
            String[,] stepAttrs = (String[,])fwCon.Assy_GetStepAttributes(plan, stepHandle);
            for (int i = 0; i < stepAttrs.GetLength(0); i++)
            {
                if (stepAttrs[i, 0] == "Temperature")
                {
                    preFormDry[0] = stepAttrs[i, 1];
                }
                if (stepAttrs[i, 0] == "TemperatureTolerance")
                {
                    preFormDry[1] = stepAttrs[i, 1];
                }
                if (stepAttrs[i, 0] == "TimeTolerance")
                {
                    preFormDry[2] = stepAttrs[i, 1];
                }
                if (stepAttrs[i, 0] == "Time")
                {
                    preFormDry[3] = stepAttrs[i, 1];
                }
            }
            return preFormDry;

        }

        private string[] getHVPParameters(string stepHandle)
        {
            string[] hvp = new string[8];
            string frame = txtFrameNumber.Text;
            string part = lblPartNumber.Text;
            string plan = "";
            String[,] productAttrs = (String[,])fwCon.Assy_GetProductAttributes(part);
            for (int i = 0; i < productAttrs.GetLength(0); i++)
            {
                if (productAttrs[i, 0] == "HVP_Mass1")
                {
                    hvp[0] = productAttrs[i, 1];
                }
                if (productAttrs[i, 0] == "HVP_Mass2")
                {
                    hvp[1] = productAttrs[i, 1];
                }
                if (productAttrs[i, 0] == "HVP_MassTol")
                {
                    hvp[2] = productAttrs[i, 1];
                }
                if (productAttrs[i, 0] == "HVP_Thickness")
                {
                    hvp[3] = productAttrs[i, 1];
                }
                if (productAttrs[i, 0] == "HVP_ThicknessTolerance")
                {
                    hvp[4] = productAttrs[i, 1];
                }

            }
            //if doing the Preview...will need to get the will need to use a part # not the part # of the frame
            string[] plans = (string[])fwCon.Assy_GetProcessPlans(part);
            for (int i = 0; i < 4; i++)
            {
                if (plans[i] != null)
                {
                    if (plans[i].Substring(0, 1) == "P")
                    {
                        if (plans[i].Substring(0, 2) == "Pr")
                        {
                            plan = plans[i];
                        }
                    }
                }
            }
            String[,] stepAttrs = (String[,])fwCon.Assy_GetStepAttributes(plan, stepHandle);
            for (int i = 0; i < stepAttrs.GetLength(0); i++)
            {
                if (stepAttrs[i, 0] == "HVPpreDry_Temperature")
                {
                    hvp[5] = stepAttrs[i, 1];
                }
                if (stepAttrs[i, 0] == "HVPpreDry_TemperatureTol")
                {
                    hvp[6] = stepAttrs[i, 1];
                }
                if (stepAttrs[i, 0] == "HVPpreDry_minTime")
                {
                    hvp[7] = stepAttrs[i, 1];
                }
            }
            return hvp;
        }
        private string[] getHVPCureParameters(string stepHandle)
        {
            string[] hvpCure = new string[5];
            string frame = txtFrameNumber.Text;
            string part = lblPartNumber.Text;
            string plan = "";
            //if doing the Preview...will need to get the will need to use a part # not the part # of the frame
            string[] plans = (string[])fwCon.Assy_GetProcessPlans(part);
            for (int i = 0; i < 4; i++)
            {
                if (plans[i] != null)
                {
                    if (plans[i].Substring(0, 1) == "P")
                    {
                        if (plans[i].Substring(0, 2) == "Pr")
                        {
                            plan = plans[i];
                        }
                    }
                }
            }
            String[,] stepAttrs = (String[,])fwCon.Assy_GetStepAttributes(plan, stepHandle);
            for (int i = 0; i < stepAttrs.GetLength(0); i++)
            {
                if (stepAttrs[i, 0] == "HVP_PostCureTemperature")
                {
                    hvpCure[0] = stepAttrs[i, 1];
                }
                if (stepAttrs[i, 0] == "HVP_PostCureTemperatureTolerance")
                {
                    hvpCure[1] = stepAttrs[i, 1];
                }
                if (stepAttrs[i, 0] == "HVP_PostCureTime")
                {
                    hvpCure[2] = stepAttrs[i, 1];
                }
                if (stepAttrs[i, 0] == "HVP_PostCureTimeIncMin")
                {
                    hvpCure[3] = stepAttrs[i, 1];
                }
                if (stepAttrs[i, 0] == "HVP_PostCureTimeIncMax")
                {
                    hvpCure[4] = stepAttrs[i, 1];
                }
            }
            return hvpCure;

        }

        private string[] getFormationRinseParameters(string stepHandle)
        {
            string[] formRinse = new string[4];
            string frame = txtFrameNumber.Text;
            string part = lblPartNumber.Text;
            string plan = "";
            //if doing the Preview...will need to get the will need to use a part # not the part # of the frame
            string[] plans = (string[])fwCon.Assy_GetProcessPlans(part);
            for (int i = 0; i < 4; i++)
            {
                if (plans[i] != null)
                {
                    if (plans[i].Substring(0, 1) == "P")
                    {
                        if (plans[i].Substring(0, 2) == "Pr")
                        {
                            plan = plans[i];
                        }
                    }
                }
            }
            String[,] stepAttrs = (String[,])fwCon.Assy_GetStepAttributes(plan, stepHandle);
            for (int i = 0; i < stepAttrs.GetLength(0); i++)
            {
                //if (stepAttrs[i, 0] == "ConductivityMax")
                //{
                //    formRinse[0] = stepAttrs[i, 1];
                //}
                if (stepAttrs[i, 0] == "TimeMinimum")
                {
                    formRinse[1] = stepAttrs[i, 1];
                }
                if (stepAttrs[i, 0] == "TimeMinimumSec")
                {
                    formRinse[1] = stepAttrs[i, 1];
                }
                if (stepAttrs[i, 0] == "Temperature")
                {
                    formRinse[2] = stepAttrs[i, 1];
                }
                if (stepAttrs[i, 0] == "TemperatureTolerance")
                {
                    formRinse[3] = stepAttrs[i, 1];
                }
            }
            return formRinse;
        }
        private string[] getCoatingRinseParameters(string stepHandle)
        {
            string[] coatRinse = new string[4];
            string frame = txtFrameNumber.Text;
            string part = lblPartNumber.Text;
            string plan = "";
            //if doing the Preview...will need to get the will need to use a part # not the part # of the frame
            string[] plans = (string[])fwCon.Assy_GetProcessPlans(part);
            for (int i = 0; i < 4; i++)
            {
                if (plans[i] != null)
                {
                    if (plans[i].Substring(0, 1) == "C")
                    {
                        plan = plans[i];
                    }
                }
            }
            String[,] stepAttrs = (String[,])fwCon.Assy_GetStepAttributes(plan, stepHandle);
            for (int i = 0; i < stepAttrs.GetLength(0); i++)
            {
                //if (stepAttrs[i, 0] == "ConductivityMax")
                //{
                //    coatRinse[0] = stepAttrs[i, 1];
                //}
                if (stepAttrs[i, 0] == "TimeMinimum")
                {
                    coatRinse[1] = stepAttrs[i, 1];
                }
                if (stepAttrs[i, 0] == "Temperature")
                {
                    coatRinse[2] = stepAttrs[i, 1];
                }
                if (stepAttrs[i, 0] == "TemperatureTolerance")
                {
                    coatRinse[3] = stepAttrs[i, 1];
                }
            }
            return coatRinse;
        }
        private string[] getPostCoatRinseParameters(string stepHandle)
        {
            string[] postCoatRinse = new string[4];
            string frame = txtFrameNumber.Text;
            string part = lblPartNumber.Text;
            string plan = "";
            //if doing the Preview...will need to get the will need to use a part # not the part # of the frame
            string[] plans = (string[])fwCon.Assy_GetProcessPlans(part);
            for (int i = 0; i < 4; i++)
            {
                if (plans[i] != null)
                {
                    if (plans[i].Substring(0, 1) == "P")
                    {
                        if (plans[i].Substring(0, 2) == "Po")
                        {
                            plan = plans[i];
                        }
                    }
                }
            }
            String[,] stepAttrs = (String[,])fwCon.Assy_GetStepAttributes(plan, stepHandle);
            for (int i = 0; i < stepAttrs.GetLength(0); i++)
            {
                if (stepAttrs[i, 0] == "ConductivityMax")
                {
                    postCoatRinse[0] = stepAttrs[i, 1];
                }
                if (stepAttrs[i, 0] == "TimeMinimum")
                {
                    postCoatRinse[1] = stepAttrs[i, 1];
                }
                if (stepAttrs[i, 0] == "Temperature")
                {
                    postCoatRinse[2] = stepAttrs[i, 1];
                }
                if (stepAttrs[i, 0] == "TemperatureTolerance")
                {
                    postCoatRinse[3] = stepAttrs[i, 1];
                }
            }
            return postCoatRinse;
        }

        private string[] getFormationParameters(string stepHandle)
        {
            string[] formation = new string[11];
            string frame = txtFrameNumber.Text;
            string part = lblPartNumber.Text;
            string plan = "";
            String[,] productAttrs = (String[,])fwCon.Assy_GetProductAttributes(part);
            for (int i = 0; i < productAttrs.GetLength(0); i++)
            {
                if (productAttrs[i, 0] == "Form_Voltage")
                {
                    formation[0] = productAttrs[i, 1];
                }
                if (productAttrs[i, 0] == "Form_CurrentLimit_Wafer")
                {
                    formation[1] = productAttrs[i, 1];
                }
                if (productAttrs[i, 0] == "Form_Recipe")
                {
                    formation[10] = productAttrs[i, 1];
                }
            }
            string[] plans = (string[])fwCon.Assy_GetProcessPlans(part);
            for (int i = 0; i < 4; i++)
            {
                if (plans[i] != null)
                {
                    if (plans[i].Substring(0, 1) == "P")
                    {
                        if (plans[i].Substring(0, 2) == "Pr")
                        {
                            plan = plans[i];
                        }
                    }
                }
            }
            String[,] stepAttrs = (String[,])fwCon.Assy_GetStepAttributes(plan, stepHandle);
            for (int i = 0; i < stepAttrs.GetLength(0); i++)
            {
                if (stepAttrs[i, 0] == "Form_SoakTime")
                {
                    formation[2] = stepAttrs[i, 1];
                }
                if (stepAttrs[i, 0] == "Form_Electrolyte")
                {
                    formation[3] = stepAttrs[i, 1];
                }
                if (stepAttrs[i, 0] == "GlycolConcentration")
                {
                    formation[4] = stepAttrs[i, 1];
                }
                if (stepAttrs[i, 0] == "GlycolConcentrationTol")
                {
                    formation[5] = stepAttrs[i, 1];
                }
                if (stepAttrs[i, 0] == "Conductivity")
                {
                    formation[6] = stepAttrs[i, 1];
                }
                if (stepAttrs[i, 0] == "ConductivityTolerance")
                {
                    formation[7] = stepAttrs[i, 1];
                }
                if (stepAttrs[i, 0] == "Temperature")
                {
                    formation[8] = stepAttrs[i, 1];
                }
                if (stepAttrs[i, 0] == "TemperatureTolerance")
                {
                    formation[9] = stepAttrs[i, 1];
                }
            }
            if(stepHandle == "Form_1")
            {
                fwCon.Assy_ModifyLotAttribute(txtFrameNumber.Text, lblOperator.Text, "Form_Voltage", formation[0]);
                fwCon.Assy_ModifyLotAttribute(txtFrameNumber.Text, lblOperator.Text, "Form_CurrentLimit_Wafer", formation[1]);
                fwCon.Assy_ModifyLotAttribute(txtFrameNumber.Text, lblOperator.Text, "Form_Recipe", formation[10]);
            }
            return formation;
        }
        private string[] getHealReformParameters(string stepHandle)
        {
            string[] healReform = new string[7];
            string frame = txtFrameNumber.Text;
            string part = lblPartNumber.Text;
            string plan = "";
            String[,] productAttrs = (String[,])fwCon.Assy_GetProductAttributes(part);
            for (int i = 0; i < productAttrs.GetLength(0); i++)
            {
                if (productAttrs[i, 0] == "Heal_Voltage")
                {
                    healReform[0] = productAttrs[i, 1];
                }
            }
            //if doing the Preview...will need to get the will need to use a part # not the part # of the frame
            string[] plans = (string[])fwCon.Assy_GetProcessPlans(part);
            for (int i = 0; i < 4; i++)
            {
                if (plans[i] != null)
                {
                    if (plans[i].Substring(0, 1) == "P")
                    {
                        if (plans[i].Substring(0, 2) == "Po")
                        {
                            plan = plans[i];
                        }
                    }
                }
            }
            String[,] stepAttrs = (String[,])fwCon.Assy_GetStepAttributes(plan, stepHandle);
            for (int i = 0; i < stepAttrs.GetLength(0); i++)
            {
                if (stepAttrs[i, 0] == "Heal_Conductivity")
                {
                    healReform[1] = stepAttrs[i, 1];
                }
                if (stepAttrs[i, 0] == "Heal_ConductivityTol")
                {
                    healReform[2] = stepAttrs[i, 1];
                }
                if (stepAttrs[i, 0] == "Heal_SoakTime")
                {
                    healReform[3] = stepAttrs[i, 1];
                }
                if (stepAttrs[i, 0] == "Heal_Electrolyte")
                {
                    healReform[4] = stepAttrs[i, 1];
                }
                if (stepAttrs[i, 0] == "Heal_Ramp")
                {
                    healReform[5] = stepAttrs[i, 1];
                }
            }
            //Need this so I can use one box for both with and without glycol
            healReform[6] = "NONE";            
            return healReform;
        }
        private string[] getHealParameters(string stepHandle)
        {
            string[] heal = new string[10];
            string frame = txtFrameNumber.Text;
            string part = lblPartNumber.Text;
            string plan = "";
            String[,] productAttrs = (String[,])fwCon.Assy_GetProductAttributes(part);
            for (int i = 0; i < productAttrs.GetLength(0); i++)
            {
                if (productAttrs[i, 0] == "Heal_Voltage")
                {
                    heal[0] = productAttrs[i, 1];
                }
                if (productAttrs[i, 0] == "Heal_Recipe")
                {
                    heal[9] = productAttrs[i, 1];
                }
            }
            //if doing the Preview...will need to get the will need to use a part # not the part # of the frame
            string[] plans = (string[])fwCon.Assy_GetProcessPlans(part);
            for (int i = 0; i < 4; i++)
            {
                if (plans[i] != null)
                {
                    if (plans[i].Substring(0, 1) == "C")
                    {
                        plan = plans[i];
                    }
                }
            }
            String[,] stepAttrs = (String[,])fwCon.Assy_GetStepAttributes(plan, stepHandle);
            for (int i = 0; i < stepAttrs.GetLength(0); i++)
            {
                if (stepAttrs[i, 0] == "Heal_Conductivity")
                {
                    heal[1] = stepAttrs[i, 1];
                }
                if (stepAttrs[i, 0] == "Heal_ConductivityTol")
                {
                    heal[2] = stepAttrs[i, 1];
                }
                if (stepAttrs[i, 0] == "Heal_SoakTime")
                {
                    heal[3] = stepAttrs[i, 1];
                }
                if (stepAttrs[i, 0] == "Heal_Electrolyte")
                {
                    heal[4] = stepAttrs[i, 1];
                }
                if (stepAttrs[i, 0] == "Heal_Ramp")
                {
                    heal[5] = stepAttrs[i, 1];
                }
                if (stepAttrs[i, 0] == "GlycolConcentration")
                {
                    heal[6] = stepAttrs[i, 1];
                }
                if (stepAttrs[i, 0] == "Temperature")
                {
                    heal[7] = stepAttrs[i, 1];
                }
                if (stepAttrs[i, 0] == "TemperatureTolerance")
                {
                    heal[8] = stepAttrs[i, 1];
                }
            }
            if (stepHandle.Substring(stepHandle.Length - 3, 3) == "HPG")
            {
                string verify = heal[6];
                if (verify == "")
                {
                    heal[6] = "NONE";
                }
            }
            if (stepHandle == "Heal_C1")
            {
                fwCon.Assy_ModifyLotAttribute(txtFrameNumber.Text, lblOperator.Text, "Heal_Voltage", heal[0]);
                fwCon.Assy_ModifyLotAttribute(txtFrameNumber.Text, lblOperator.Text, "Heal_Recipe", heal[9]);
            }
            return heal;
        }
        private string[] getForm2CParameters(string stepHandle)
        {
            string[] form2C = new string[8];
            string frame = txtFrameNumber.Text;
            string part = lblPartNumber.Text;
            string plan = "";
            String[,] productAttrs = (String[,])fwCon.Assy_GetProductAttributes(part);
            for (int i = 0; i < productAttrs.GetLength(0); i++)
            {
                if (productAttrs[i, 0] == "Form_2Cut_Voltage")
                {
                    form2C[0] = productAttrs[i, 1];
                }
                if (productAttrs[i, 0] == "Form_2Cut_Ramp")
                {
                    form2C[1] = productAttrs[i, 1];
                }
                if (productAttrs[i, 0] == "Form_2Cut_Soak")
                {
                    form2C[2] = productAttrs[i, 1];
                }
                if (productAttrs[i, 0] == "Form_2Cut_Recipe")
                {
                    form2C[7] = productAttrs[i, 1];
                }
            }
            //if doing the Preview...will need to get the will need to use a part # not the part # of the frame
            string[] plans = (string[])fwCon.Assy_GetProcessPlans(part)
;
            for (int i = 0; i < 4; i++)
            {
                if (plans[i] != null)
                {
                    if (plans[i].Substring(0, 1) == "P")
                    {
                        if (plans[i].Substring(0, 2) == "Po")
                        {
                            plan = plans[i];
                        }
                    }
                }
            }
            String[,] stepAttrs = (String[,])fwCon.Assy_GetStepAttributes(plan, stepHandle);
            for (int i = 0; i < stepAttrs.GetLength(0); i++)
            {
                if (stepAttrs[i, 0] == "Conductivity")
                {
                    form2C[3] = stepAttrs[i, 1];
                }
                if (stepAttrs[i, 0] == "ConductivityTolerance")
                {
                    form2C[4] = stepAttrs[i, 1];
                }
                if (stepAttrs[i, 0] == "Form_2Cut_Electrolyte")
                {
                    form2C[5] = stepAttrs[i, 1];
                }
                if (stepAttrs[i, 0] == "Form_2Cut_CurrentLimit")
                {
                    form2C[6] = stepAttrs[i, 1];
                }
            }
            if (stepHandle == "Formation_2C_1")
            {
                fwCon.Assy_ModifyLotAttribute(txtFrameNumber.Text, lblOperator.Text, "Form_2Cut_Voltage", form2C[0]);
                fwCon.Assy_ModifyLotAttribute(txtFrameNumber.Text, lblOperator.Text, "Form_2Cut_Recipe", form2C[7]);
            }
            return form2C;
        }
        private string[] getStreetCleanParameters(string stepHandle)
        {
            string[] streetClean = new string[3];
            string frame = txtFrameNumber.Text;
            string part = lblPartNumber.Text;
            string plan = "";
            //if doing the Preview...will need to get the will need to use a part # not the part # of the frame
            string[] plans = (string[])fwCon.Assy_GetProcessPlans(part)
;
            for (int i = 0; i < 4; i++)
            {
                if (plans[i] != null)
                {
                    if (plans[i].Substring(0, 1) == "P")
                    {
                        if (plans[i].Substring(0, 2) == "Po")
                        {
                            plan = plans[i];
                        }
                    }
                }
            }
            String[,] stepAttrs = (String[,])fwCon.Assy_GetStepAttributes(plan, stepHandle);
            for (int i = 0; i < stepAttrs.GetLength(0); i++)
            {
                if (stepAttrs[i, 0] == "TimeMaximum")
                {
                    streetClean[0] = stepAttrs[i, 1];
                }
                if (stepAttrs[i, 0] == "TimeMinimum")
                {
                    streetClean[1] = stepAttrs[i, 1];
                }
                if (stepAttrs[i, 0] == "Solution")
                {
                    streetClean[2] = stepAttrs[i, 1];
                }
            }
            return streetClean;
        }

        private string[] getWetCapParameters(string stepHandle)
        {
            string[] wetTest = new string[3];
            string frame = txtFrameNumber.Text;
            string part = lblPartNumber.Text;
            string plan = "";
            String[,] productAttrs = (String[,])fwCon.Assy_GetProductAttributes(part);
            for (int i = 0; i < productAttrs.GetLength(0); i++)
            {
                if (productAttrs[i, 0] == "UnitsPerWafer")
                {
                    wetTest[0] = productAttrs[i, 1];
                }
            }
            //if doing the Preview...will need to get the will need to use a part # not the part # of the frame
            string[] plans = (string[])fwCon.Assy_GetProcessPlans(part);
            for (int i = 0; i < 4; i++)
            {
                if (plans[i] != null)
                {
                    if (plans[i].Substring(0, 1) == "P")
                    {
                        if (plans[i].Substring(0, 2) == "Pr")
                        {
                            plan = plans[i];
                        }
                    }
                }
            }
            String[,] stepAttrs = (String[,])fwCon.Assy_GetStepAttributes(plan, stepHandle);
            for (int i = 0; i < stepAttrs.GetLength(0); i++)
            {
                if (stepAttrs[i, 0] == "WetTestConductivity")
                {
                    wetTest[1] = stepAttrs[i, 1];
                }
                if (stepAttrs[i, 0] == "WetTestConductivityTol")
                {
                    wetTest[2] = stepAttrs[i, 1];
                }
            }
            fwCon.Assy_ModifyLotAttribute(txtFrameNumber.Text, lblOperator.Text, "UnitsPerWafer", wetTest[0]);
            return wetTest;
        }
        private string[] getMidFormAnnealParameters(string stepHandle)
        {
            string[] midFormAnneal = new string[4];
            string frame = txtFrameNumber.Text;
            string part = lblPartNumber.Text;
            string plan = "";
            //if doing the Preview... will need to use a part # not the part # of the frame
            string[] plans = (string[])fwCon.Assy_GetProcessPlans(part);
            for (int i = 0; i < 4; i++)
            {
                if (plans[i] != null)
                {
                    if (plans[i].Substring(0, 1) == "P")
                    {
                        if (plans[i].Substring(0, 2) == "Pr")
                        {
                            plan = plans[i];
                        }
                    }
                }
            }
            String[,] stepAttrs = (String[,])fwCon.Assy_GetStepAttributes(plan, stepHandle);
            for (int i = 0; i < stepAttrs.GetLength(0); i++)
            {
                if (stepAttrs[i, 0] == "Temperature")
                {
                    midFormAnneal[0] = stepAttrs[i, 1];
                }
                if (stepAttrs[i, 0] == "TemperatureTolerance")
                {
                    midFormAnneal[1] = stepAttrs[i, 1];
                }
                if (stepAttrs[i, 0] == "TimeTolerance")
                {
                    midFormAnneal[2] = stepAttrs[i, 1];
                }
                if (stepAttrs[i, 0] == "Time")
                {
                    midFormAnneal[3] = stepAttrs[i, 1];
                }
            }
            return midFormAnneal;
        }
        private string[] getPelletWashParameters(string stepHandle)
        {
            string[] pelletWash = new string[3];
            string frame = txtFrameNumber.Text;
            string part = lblPartNumber.Text;
            string plan = "";
            //if doing the Preview...will need to get the will need to use a part # not the part # of the frame
            string[] plans = (string[])fwCon.Assy_GetProcessPlans(part);
            for (int i = 0; i < 4; i++)
            {
                if (plans[i] != null)
                {
                    if (plans[i].Substring(0, 1) == "P")
                    {
                        if (plans[i].Substring(0, 2) == "Pr")
                        {
                            plan = plans[i];
                        }
                    }
                }
            }
            String[,] stepAttrs = (String[,])fwCon.Assy_GetStepAttributes(plan, stepHandle);
            for (int i = 0; i < stepAttrs.GetLength(0); i++)
            {
                if (stepAttrs[i, 0] == "Solution")
                {
                    pelletWash[0] = stepAttrs[i, 1];
                }
                if (stepAttrs[i, 0] == "BakerSteam")
                {
                    pelletWash[1] = stepAttrs[i, 1];
                }
                if (stepAttrs[i, 0] == "TimeMinimum")
                {
                    pelletWash[2] = stepAttrs[i, 1];
                }
            }
            return pelletWash;
        }

        private string[] getCoatingSchedule()
        {
            string[] schedule = new string[1];
            string frame = txtFrameNumber.Text;
            string part = lblPartNumber.Text;
            //if doing the Preview...will need to get the will need to use a part # not the part # of the frame
            string[] plans = (string[])fwCon.Assy_GetProcessPlans(part);
            for (int i = 0; i < 4; i++)
            {
                if (plans[i] != null)
                {
                    if (plans[i].Substring(0, 1) == "C")
                    {
                        schedule[0] = plans[i];
                    }
                }
            }
            return schedule;
        }
        private string[] getProcessSteps()
        {
            string[] proSteps = new string[100];        //changed from [45] to [100]; use proSteps[99] to pass PrimarySolutions count; 6/7/2021-jp
            string[] dips = new string[10];             //increased from [5] to [10]; 6/7/2021-jp
            string frame = txtFrameNumber.Text;
            string part = lblPartNumber.Text;
            string plan = "";
            //if doing the Preview...will need to get the will need to use a part # not the part # of the frame
            string[] plans = (string[])fwCon.Assy_GetProcessPlans(part);
            for (int i = 0; i < 4; i++)
            {
                if (plans[i] != null)
                {
                    if (plans[i].Substring(0, 1) == "C")
                    {
                        plan = plans[i];
                    }
                }
            }
            String[,] processSteps = (String[,])fwCon.Assy_GetProcessAttributes(plan);
            for (int i = 0; i < processSteps.GetLength(0); i++)
            {
                if (processSteps[i, 0] == "BakerZone1_Temp")
                {
                    proSteps[0] = processSteps[i, 1];
                }
                if (processSteps[i, 0] == "BakerZone1_TempTol")
                {
                    proSteps[1] = processSteps[i, 1];
                }
                if (processSteps[i, 0] == "BakerZone2_Temp")
                {
                    proSteps[2] = processSteps[i, 1];
                }
                if (processSteps[i, 0] == "BakerZone2_TempTol")
                {
                    proSteps[3] = processSteps[i, 1];
                }
                if (processSteps[i, 0] == "BakerPyrolysis_Temp")
                {
                    proSteps[4] = processSteps[i, 1];
                }
                if (processSteps[i, 0] == "BakerPyrolysis_TempTol")
                {
                    proSteps[5] = processSteps[i, 1];
                }
                if (processSteps[i, 0] == "BakerBeltSpeed")
                {
                    proSteps[6] = processSteps[i, 1];
                }
                if (processSteps[i, 0] == "BakerBeltSpeed_Tol")
                {
                    proSteps[7] = processSteps[i, 1];
                }
                if (processSteps[i, 0] == "BakerSuperHeater_Temp")
                {
                    proSteps[8] = processSteps[i, 1];
                }
                if (processSteps[i, 0] == "BakerSuperHeater_TempTol")
                {
                    proSteps[9] = processSteps[i, 1];
                }
                if (processSteps[i, 0] == "BakerCnvSpeed")  //added 8/2/2023-jp
                {
                    proSteps[52] = processSteps[i, 1];
                }
                if (processSteps[i, 0] == "BakerCnvSpeed_Tol")  //added 8/2/2023-jp
                {
                    proSteps[53] = processSteps[i, 1];
                }
                if (processSteps[i, 0] == "DipSteps")
                {
                    dips[0] = processSteps[i, 1];
                }
                if (processSteps[i, 0] == "DipSteps_Secondary")
                {
                    dips[1] = processSteps[i, 1];
                }
            }
            dips[0] = dips[0].Replace("{", "");
            dips[0] = dips[0].Replace("}", "");
            dips[1] = dips[1].Replace("{", "");
            dips[1] = dips[1].Replace("}", "");
            char[] delimeter = { ',' };
            string[] holder = dips[0].Split(delimeter);
            string[] secondaries = dips[1].Split(delimeter);

            PrimarySolutions = holder.Length;
            proSteps[99] = Convert.ToString(PrimarySolutions);
            for (int i = 0; i < PrimarySolutions ; i++)      
            {
                dips[i] = holder[i];
            }
            for (int i = 0; i < 2; i++)
            {
                dips[i + PrimarySolutions] = secondaries[i];
            }
            int count = 11;
            for (int j = 0; j < (PrimarySolutions+2) ; j++)
            {
                string step = fwCon.Assy_GetProcessStep(plan, dips[j]);
                if (step != "Wet Dust")     //changed to match step description 7/7/2020 jp
                {
                    String[,] stepAttrs = (String[,])fwCon.Assy_GetStepAttributes(plan, dips[j]);
                    for (int i = 0; i < stepAttrs.GetLength(0); i++)
                    {
                        if (stepAttrs[i, 0] == "SpecificGravity")
                        {
                            proSteps[count] = stepAttrs[i, 1];
                            count++;
                        }
                        if (stepAttrs[i, 0] == "SpecificGravityTol")
                        {
                            proSteps[count] = stepAttrs[i, 1];
                            count++;
                        }
                        if (stepAttrs[i, 0] == "Temperature")
                        {
                            proSteps[count] = stepAttrs[i, 1];
                            count++;
                        }
                        if (stepAttrs[i, 0] == "TemperatureTolerance")
                        {
                            proSteps[count] = stepAttrs[i, 1];
                            count++;
                        }
                        if (stepAttrs[i, 0] == "pHmin")
                        {
                            proSteps[count] = stepAttrs[i, 1];
                            count++;
                        }
                        if (stepAttrs[i, 0] == "pHmax")
                        {
                            proSteps[count] = stepAttrs[i, 1];
                            count++;
                        }
                    }
                }
                else
                {
                    String[,] stepAttrs = (String[,])fwCon.Assy_GetStepAttributes(plan, dips[j]);
                    for (int i = 0; i < stepAttrs.GetLength(0); i++)
                    {
                        if (stepAttrs[i, 0] == "SpecificGravity")
                        {
                            proSteps[count] = stepAttrs[i, 1];
                            count++;
                        }
                        if (stepAttrs[i, 0] == "SpecificGravityTol")
                        {
                            proSteps[count] = stepAttrs[i, 1];
                            count = count + 2;
                        }
                        if (stepAttrs[i, 0] == "Temperature")
                        {
                            proSteps[count] = stepAttrs[i, 1];
                            count++;
                        }
                        if (stepAttrs[i, 0] == "TemperatureTolerance")
                        {
                            proSteps[count] = stepAttrs[i, 1];
                            count = count + 2;
                        }
                    }
                }
                count++;
            }
            
            string desc = fwCon.Assy_GetProcessStep(plan, dips[0]);
            //desc = desc.Substring(desc.Length - 8);   removed 7/7/2020 jp
            proSteps[10] = desc;
            desc = fwCon.Assy_GetProcessStep(plan, dips[1]);
            //desc = desc.Substring(desc.Length - 8);   removed 7/7/2020 jp
            proSteps[17] = desc;
            desc = fwCon.Assy_GetProcessStep(plan, dips[2]);
            //desc = desc.Substring(desc.Length - 8);   removed 7/7/2020 jp
            proSteps[24] = desc;
            desc = fwCon.Assy_GetProcessStep(plan, dips[3]);
            //desc = desc.Substring(desc.Length - 8);   removed 7/7/2020 jp
            proSteps[31] = desc;
            desc = fwCon.Assy_GetProcessStep(plan, dips[4]);
            //desc = desc.Substring(desc.Length - 8);   removed 7/7/2020 jp
            proSteps[38] = desc;
            if ((PrimarySolutions +2) == 6)          //add conditional to pickup Tank Solution for 6 solution schedule
            {
                desc = fwCon.Assy_GetProcessStep(plan, dips[5]);
                proSteps[45] = desc;
            }
            return proSteps;
        }
        private string[] getCoatingPrepParameters(string stepHandle)
        {
            string[] prep = new string[2];
            string frame = txtFrameNumber.Text;
            string part = lblPartNumber.Text;
            string plan = "";
            //if doing the Preview...will need to use a part # not the part # of the frame
            string[] plans = (string[])fwCon.Assy_GetProcessPlans(part);
            for (int i = 0; i < 4; i++)
            {
                if (plans[i] != null)
                {
                    if (plans[i].Substring(0, 1) == "C")
                    {
                        plan = plans[i];
                    }
                }
            }
            String[,] stepAttrs = (String[,])fwCon.Assy_GetStepAttributes(plan, stepHandle);
            for (int i = 0; i < stepAttrs.GetLength(0); i++)
            {
                if (stepAttrs[i, 0] == "SoakTime")
                {
                    prep[0] = stepAttrs[i, 1];
                }
                if (stepAttrs[i, 0] == "Solution")
                {
                    prep[1] = stepAttrs[i, 1];
                }
            } 
            return prep;
        }
        private string[] getDepoW3Parameters(List<string> steps)
        {
            string[] depoW3 = new string[4];
            string frame = txtFrameNumber.Text;
            string part = lblPartNumber.Text;
            string plan = "";
            //if doing the Preview...will need to get the will need to use a part # not the part # of the frame
            string[] plans = (string[])fwCon.Assy_GetProcessPlans(part);
            for (int i = 0; i < 4; i++)
            {
                if (plans[i] != null)
                {
                    if (plans[i].Substring(0, 1) == "C")
                    {
                        plan = plans[i];
                    }
                }
            }
            for (int i = 0; i < 3; i++)
            {
                depoW3[0] = steps[i].Substring(steps[i].Length - 3, 1);
                depoW3[0] = "Deposition " + depoW3[0];
                string bakerSteam = "";
                string desc = fwCon.Assy_GetProcessStep(plan, steps[i]);
                //desc = desc.Substring(desc.Length - 8); removed 7/7/2020 jp
                String[,] stepAttrs = (String[,])fwCon.Assy_GetStepAttributes(plan, steps[i]);
                for (int j = 0; j < stepAttrs.GetLength(0); j++)
                {
                    if (stepAttrs[j, 0] == "BakerSteam")
                    {
                        bakerSteam = stepAttrs[j, 1];
                    }
                }
                string line = desc + "              " + bakerSteam + " %" + "                " + steps[i];
                depoW3[i + 1] = line;
            }
            return depoW3;
        }
        private string[] getDepoW4Parameters(List<string> steps)
        {
            string[] depoW4 = new string[5];
            string frame = txtFrameNumber.Text;
            string part = lblPartNumber.Text;
            string plan = "";
            //if doing the Preview...will need to get the will need to use a part # not the part # of the frame
            string[] plans = (string[])fwCon.Assy_GetProcessPlans(part);
            for (int i = 0; i < 4; i++)
            {
                if (plans[i] != null)
                {
                    if (plans[i].Substring(0, 1) == "C")
                    {
                        plan = plans[i];
                    }
                }
            }
            for (int i = 0; i < 4; i++)
            {
                depoW4[0] = steps[i].Substring(steps[i].Length - 3, 1);
                depoW4[0] = "Deposition " + depoW4[0];
                string bakerSteam = "";
                string desc = fwCon.Assy_GetProcessStep(plan, steps[i]);
                //desc = desc.Substring(desc.Length - 8);     removed 7/7/2020 jp
                String[,] stepAttrs = (String[,])fwCon.Assy_GetStepAttributes(plan, steps[i]);
                for (int j = 0; j < stepAttrs.GetLength(0); j++)
                {
                    if (stepAttrs[j, 0] == "BakerSteam")
                    {
                        bakerSteam = stepAttrs[j, 1];
                    }
                }
                string line = desc + "              " + bakerSteam + " %" + "                " + steps[i];
                depoW4[i + 1] = line;
            }
            return depoW4;
        }
        private string[] getDepoW5Parameters(List<string> steps)
        {
            string[] depoW5 = new string[6];
            string frame = txtFrameNumber.Text;
            string part = lblPartNumber.Text;
            string plan = "";
            //if doing the Preview...will need to get the will need to use a part # not the part # of the frame
            string[] plans = (string[])fwCon.Assy_GetProcessPlans(part);
            for (int i = 0; i < 4; i++)
            {
                if (plans[i] != null)
                {
                    if (plans[i].Substring(0, 1) == "C")
                    {
                        plan = plans[i];
                    }
                }
            }
            for (int i = 0; i < 5; i++)
            {
                depoW5[0] = steps[i].Substring(steps[i].Length - 3, 1);
                depoW5[0] = "Deposition " + depoW5[0];
                string bakerSteam = "";
                string desc = fwCon.Assy_GetProcessStep(plan, steps[i]);
                //desc = desc.Substring(desc.Length - 8);   removed 7/7/2020 jp
                String[,] stepAttrs = (String[,])fwCon.Assy_GetStepAttributes(plan, steps[i]);
                for (int j = 0; j < stepAttrs.GetLength(0); j++)
                {
                    if (stepAttrs[j, 0] == "BakerSteam")
                    {
                        bakerSteam = stepAttrs[j, 1];
                    }
                }
                string line = desc + "              " + bakerSteam + " %" + "                " + steps[i];
                depoW5[i + 1] = line;
            }
            return depoW5;
        }
        private string[] getDepoW6Parameters(List<string> steps)
        {
            string[] depoW6 = new string[7];
            string frame = txtFrameNumber.Text;
            string part = lblPartNumber.Text;
            string plan = "";
            //if doing the Preview...will need to get the will need to use a part # not the part # of the frame
            string[] plans = (string[])fwCon.Assy_GetProcessPlans(part);
            for (int i = 0; i < 4; i++)
            {
                if (plans[i] != null)
                {
                    if (plans[i].Substring(0, 1) == "C")
                    {
                        plan = plans[i];
                    }
                }
            }
            for (int i = 0; i < 6; i++)
            {
                depoW6[0] = steps[i].Substring(steps[i].Length - 3, 1);
                depoW6[0] = "Deposition " + depoW6[0];
                string bakerSteam = "";
                string desc = fwCon.Assy_GetProcessStep(plan, steps[i]);
                //desc = desc.Substring(desc.Length - 8);   removed 7/7/2020 jp
                String[,] stepAttrs = (String[,])fwCon.Assy_GetStepAttributes(plan, steps[i]);
                for (int j = 0; j < stepAttrs.GetLength(0); j++)
                {
                    if (stepAttrs[j, 0] == "BakerSteam")
                    {
                        bakerSteam = stepAttrs[j, 1];
                    }
                }
                string line = desc + "              " + bakerSteam + " %" + "                " + steps[i];
                depoW6[i + 1] = line;
            }
            return depoW6;
        }
        private string[] getCoatingDelay()
        {
            string[] delay = new string[1];
            string frame = txtFrameNumber.Text;
            string part = lblPartNumber.Text;
            String[,] productAttrs = (String[,])fwCon.Assy_GetProductAttributes(part);
            for (int i = 0; i < productAttrs.GetLength(0); i++)
            {
                if (productAttrs[i, 0] == "PostCoatingDelay")
                {
                    delay[0] = productAttrs[i, 1];
                }
            }
            return delay;
        }
        private string[] getCoatingBakeOutParameters(string stepHandle)
        {
            string[] bake = new string[5];
            string frame = txtFrameNumber.Text;
            string part = lblPartNumber.Text;
            String[,] productAttrs = (String[,])fwCon.Assy_GetProductAttributes(part);
            for (int i = 0; i < productAttrs.GetLength(0); i++)
            {
                if (productAttrs[i, 0] == "CompressionCure")
                {
                    bake[0] = productAttrs[i, 1];
                }
                if (productAttrs[i, 0] == "BakeOut_Temperature")
                {
                    bake[1] = productAttrs[i, 1];
                }
                if (productAttrs[i, 0] == "BakeOut_TemperatureTolerance")
                {
                    bake[2] = productAttrs[i, 1];
                }
                if (productAttrs[i, 0] == "BakeOut_Time")
                {
                    bake[3] = productAttrs[i, 1];
                }
                if (productAttrs[i, 0] == "BakeOut_TimeTolerance")
                {
                    bake[4] = productAttrs[i, 1];
                }
            }
            return bake;
        }

        private string[] getCarbonDipParameters(string stepHandle)
        {
            string[] carbonDip = new string[7];
            string frame = txtFrameNumber.Text;
            string part = lblPartNumber.Text;
            string plan = "";
            String[,] productAttrs = (String[,])fwCon.Assy_GetProductAttributes(part);
            for (int i = 0; i < productAttrs.GetLength(0); i++)
            {
                if (productAttrs[i, 0] == "CarbonPlate_Thickness")
                {
                    carbonDip[0] = productAttrs[i, 1];
                }
                if (productAttrs[i, 0] == "Carbon_Centrifuge")
                {
                    carbonDip[1] = productAttrs[i, 1];
                }
            }
            //if doing the Preview...will need to get the will need to use a part # not the part # of the frame
            string[] plans = (string[])fwCon.Assy_GetProcessPlans(part);
            for (int i = 0; i < 4; i++)
            {
                if (plans[i] != null)
                {
                    if (plans[i].Substring(0, 1) == "P")
                    {
                        if (plans[i].Substring(0, 2) == "Po")
                        {
                            plan = plans[i];
                        }
                    }
                }
            }
            String[,] stepAttrs = (String[,])fwCon.Assy_GetStepAttributes(plan, stepHandle);
            for (int i = 0; i < stepAttrs.GetLength(0); i++)
            {
                if (stepAttrs[i, 0] == "Carbon_DipDepth")
                {
                    carbonDip[2] = stepAttrs[i, 1];
                }
                if (stepAttrs[i, 0] == "CarbonSpinTime")
                {
                    carbonDip[3] = stepAttrs[i, 1];
                }
                if (stepAttrs[i, 0] == "CarbonSpinTimeTol")
                {
                    carbonDip[4] = stepAttrs[i, 1];
                }
                if (stepAttrs[i, 0] == "CarbonSpinSetpoint")
                {
                    carbonDip[5] = stepAttrs[i, 1];
                }
                if (stepAttrs[i, 0] == "CarbonSpinSPtol")
                {
                    carbonDip[6] = stepAttrs[i, 1];
                }
            }
            return carbonDip;
        }
        private string[] getCarbonCureParameters(string stepHandle)
        {
            string[] carbonCure = new string[7];
            string frame = txtFrameNumber.Text;
            string part = lblPartNumber.Text;
            string plan = "";
            String[,] productAttrs = (String[,])fwCon.Assy_GetProductAttributes(part);
            for (int i = 0; i < productAttrs.GetLength(0); i++)
            {
                if (productAttrs[i, 0] == "CompressionCure")
                {
                    carbonCure[0] = productAttrs[i, 1];
                }
            }
            //if doing the Preview...will need to get the will need to use a part # not the part # of the frame
            string[] plans = (string[])fwCon.Assy_GetProcessPlans(part);
            for (int i = 0; i < 4; i++)
            {
                if (plans[i] != null)
                {
                    if (plans[i].Substring(0, 1) == "P")
                    {
                        if (plans[i].Substring(0, 2) == "Po")
                        {
                            plan = plans[i];
                        }
                    }
                }
            }
            string timeTols = "", tempTols = "";
            String[,] stepAttrs = (String[,])fwCon.Assy_GetStepAttributes(plan, stepHandle);
            for (int i = 0; i < stepAttrs.GetLength(0); i++)
            {
                if (stepAttrs[i, 0] == "CarbonCure_Recipe")
                {
                    carbonCure[1] = stepAttrs[i, 1];
                }
                if (stepAttrs[i, 0] == "CarbonCureAirDry_Time")
                {
                    carbonCure[2] = stepAttrs[i, 1];
                }
                if (stepAttrs[i, 0] == "CarbonCureProfile")
                {
                    carbonCure[3] = stepAttrs[i, 1];
                }
                if (stepAttrs[i, 0] == "CarbonCureTimeTols")
                {
                    timeTols = stepAttrs[i, 1];
                }
                if (stepAttrs[i, 0] == "CarbonCureTempTols")
                {
                    tempTols = stepAttrs[i, 1];
                }
            }
            //carbonCure[4] = step1
            //carbonCure[5] = step2
            //carbonCure[6] = step3
            string[] holder = carbonCure[3].Split('_');
            string[] pieces = holder[0].Split(' ');
            string[] times = timeTols.Split(',');
            string[] temps = tempTols.Split(',');
            carbonCure[4] = pieces[0] + "±" + times[0] + "min " + pieces[1] + " " + pieces[2] + "±" + temps[0] + "C";
            pieces = holder[1].Split(' ');
            carbonCure[5] = pieces[0] + "±" + times[1] + "min " + pieces[1] + " " + pieces[2] + "±" + temps[1] + "C";
            pieces = holder[2].Split(' ');
            carbonCure[6] = pieces[0] + "±" + times[2] + "min " + pieces[1] + " " + pieces[2] + "±" + temps[2] + "C";

            return carbonCure;
        }
        private string[] getSilverDipParameters(string stepHandle)
        {
            string[] silverDip = new string[4];
            string frame = txtFrameNumber.Text;
            string part = lblPartNumber.Text;
            string plan = "";
            String[,] productAttrs = (String[,])fwCon.Assy_GetProductAttributes(part);
            if (stepHandle == "Silver_Dip_1")
            {
                for (int i = 0; i < productAttrs.GetLength(0); i++)
                {
                    if (productAttrs[i, 0] == "Silver_1stPlate")
                    {
                        silverDip[0] = productAttrs[i, 1];
                    }
                }
            }
            if (stepHandle == "Silver_Dip_2")
            {
                for (int i = 0; i < productAttrs.GetLength(0); i++)
                {
                    if (productAttrs[i, 0] == "Silver_2ndPlate")
                    {
                        silverDip[0] = productAttrs[i, 1];
                    }
                }
            }
            //if doing the Preview...will need to get the will need to use a part # not the part # of the frame
            string[] plans = (string[])fwCon.Assy_GetProcessPlans(part);
            for (int i = 0; i < 4; i++)
            {
                if (plans[i] != null)
                {
                    if (plans[i].Substring(0, 1) == "P")
                    {
                        if (plans[i].Substring(0, 2) == "Po")
                        {
                            plan = plans[i];
                        }
                    }
                }
            }
            String[,] stepAttrs = (String[,])fwCon.Assy_GetStepAttributes(plan, stepHandle);
            for (int i = 0; i < stepAttrs.GetLength(0); i++)
            {
                if (stepAttrs[i, 0] == "Silver_DipDepth")
                {
                    silverDip[1] = stepAttrs[i, 1];
                }
                if (stepAttrs[i, 0] == "Silver_Viscosity")
                {
                    silverDip[2] = stepAttrs[i, 1];
                }
                if (stepAttrs[i, 0] == "Silver_ViscosityTol")
                {
                    silverDip[3] = stepAttrs[i, 1];
                }
            }
            return silverDip;
        }
        private string[] getSilverCureParameters(string stepHandle)
        {
            string[] silverCure = new string[5];
            string frame = txtFrameNumber.Text;
            string part = lblPartNumber.Text;
            string plan = "";
            //if doing the Preview...will need to get the will need to use a part # not the part # of the frame
            string[] plans = (string[])fwCon.Assy_GetProcessPlans(part);
            for (int i = 0; i < 4; i++)
            {
                if (plans[i] != null)
                {
                    if (plans[i].Substring(0, 1) == "P")
                    {
                        if (plans[i].Substring(0, 2) == "Po")
                        {
                            plan = plans[i];
                        }
                    }
                }
            }
            string timeTols = "", tempTols = "";
            String[,] stepAttrs = (String[,])fwCon.Assy_GetStepAttributes(plan, stepHandle);
            for (int i = 0; i < stepAttrs.GetLength(0); i++)
            {
                if (stepHandle == "Silver_Cure_1")
                {
                    if (stepAttrs[i, 0] == "Silver1CureProfile")
                    {
                        silverCure[0] = stepAttrs[i, 1];
                    }
                    if (stepAttrs[i, 0] == "Silver1CureTimeTols")
                    {
                        timeTols = stepAttrs[i, 1];
                    }
                    if (stepAttrs[i, 0] == "Silver1CureTempTols")
                    {
                        tempTols = stepAttrs[i, 1];
                    }
                    if (stepAttrs[i, 0] == "SilverCure_Recipe")
                    {
                        silverCure[4] = stepAttrs[i, 1];
                    }
                }
                if (stepHandle == "Silver_Cure_2")
                {
                    if (stepAttrs[i, 0] == "Silver2CureProfile")
                    {
                        silverCure[0] = stepAttrs[i, 1];
                    }
                    if (stepAttrs[i, 0] == "Silver2CureTimeTols")
                    {
                        timeTols = stepAttrs[i, 1];
                    }
                    if (stepAttrs[i, 0] == "Silver2CureTempTols")
                    {
                        tempTols = stepAttrs[i, 1];
                    }
                    if (stepAttrs[i, 0] == "SilverCure_Recipe")
                    {
                        silverCure[4] = stepAttrs[i, 1];
                    }
                }
            }
            //silverCure[1] = step1
            //silverCure[2] = step2
            //silverCure[3] = step3
            string[] holder = silverCure[0].Split('_');
            string[] pieces = holder[0].Split(' ');
            string[] times = timeTols.Split(',');
            string[] temps = tempTols.Split(',');
            silverCure[1] = pieces[0] + "±" + times[0] + "min " + pieces[1] + " " + pieces[2] + "±" + temps[0] + "C";
            pieces = holder[1].Split(' ');
            silverCure[2] = pieces[0] + "±" + times[1] + "min " + pieces[1] + " " + pieces[2] + "±" + temps[1] + "C";
            if (holder.Count() > 2)
            {
                pieces = holder[2].Split(' ');
                silverCure[3] = pieces[0] + "±" + times[2] + "min " + pieces[1] + " " + pieces[2] + "±" + temps[2] + "C";
            }
            return silverCure;
        }

        private string[] getQC1Parameters(string stepHandle)
        {
            string[] qc1 = new string[2];
            string frame = txtFrameNumber.Text;
            string part = lblPartNumber.Text;

            String[,] productAttrs = (String[,])fwCon.Assy_GetProductAttributes(part);
            for (int i = 0; i < productAttrs.GetLength(0); i++)
            {
                if (productAttrs[i, 0] == "QC1_AnodeHeightLimits")
                {
                    qc1[0] = productAttrs[i, 1];
                }
                if (productAttrs[i, 0] == "QC1_ElectricalTestDelay")
                {
                    qc1[1] = productAttrs[i, 1];
                }
            }
            return qc1;
        }
        private string[] getSputteringParameters(string stepHandle)
        {
            string[] sputtering = new string[1];
            string frame = txtFrameNumber.Text;
            string part = lblPartNumber.Text;

            String[,] productAttrs = (String[,])fwCon.Assy_GetProductAttributes(part);
            for (int i = 0; i < productAttrs.GetLength(0); i++)
            {
                if (productAttrs[i, 0] == "Sputter_Etches")
                {
                    sputtering[0] = productAttrs[i, 1];
                }
            }
            return sputtering;
        }
        private string getCaseSizeParameter(string part)
        {
            string CaseSize = "";
            String[,] productAttrs = (String[,])fwCon.Assy_GetProductAttributes(part);
            for (int i = 0; i < productAttrs.GetLength(0); i++)
            {
                if (productAttrs[i, 0] == "Case_Size")
                {
                    CaseSize = productAttrs[i, 1];
                }
            }
            return CaseSize;
        }
        private string getInitialProcessPlan(string part)
        {
            string InitialProcessPlan = "none";
            String[,] productAttrs = (String[,])fwCon.Assy_GetProductAttributes(part);
            for (int i = 0; i < productAttrs.GetLength(0); i++)
            {
                if (productAttrs[i, 0] == "InitialProcessPlan")
                {
                    InitialProcessPlan = productAttrs[i, 1];
                }
            }
            return InitialProcessPlan;
        }
        #endregion
        #endregion

        #region"Login"
        private void txtBadgeNumber_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                if (IsNumeric(txtBadgeNumber.Text))
                {
                    string badge = txtBadgeNumber.Text;     //removed "10" prefix from badge barcode; EmployeeID in MESOperators\Operators.dbo
                    //if (badge.Length == 4)
                    //{
                        //badge = "10" + badge;
                    //}

                    String fName = "";
                    String lName = "";

                    string connectionString = "Server=BSQL08;Database=MESOperators;Trusted_Connection=True;";
                    string queryString = "SELECT LastName, FirstName FROM dbo.Operators WHERE EmployeeID = @badge;";

                    using (SqlConnection connection = new SqlConnection(connectionString))
                    {
                        SqlCommand command = new SqlCommand(queryString, connection);
                        command.Parameters.AddWithValue("@badge", badge);
                        connection.Open();
                        SqlDataReader reader = command.ExecuteReader();
                        try
                        {
                            while (reader.Read())
                            {
                                lName = Convert.ToString(reader[0]);
                                fName = Convert.ToString(reader[1]);
                            }
                        }
                        finally
                        {
                            reader.Close();
                        }
                        if (lName != "")
                        {
                            lblOperator.Text = fName + " " + lName;
                            txtBadgeNumber.Clear();
                            txtBadgeNumber.Enabled = false;
                            pnlWorkSpace.Show();
                            txtFrameNumber.Select();
                        }
                        else
                        {
                            lblOperator.Text = "Scan Badge";
                            pnlWorkSpace.Hide();
                            txtBadgeNumber.Clear();
                        }
                    }
                }
            }
        }
        private void btnClearOperator_Click(object sender, EventArgs e)
        {
            lblOperator.Text = "Scan Badge";
            txtBadgeNumber.Clear();
            txtBadgeNumber.Enabled = true;
            txtBadgeNumber.Select();
            pnlWorkSpace.Hide();
        }
        public bool IsNumeric(string text)
        {
            return text.All(Char.IsDigit);
        }
        #endregion

        private void printDocument1_PrintPage(object sender, System.Drawing.Printing.PrintPageEventArgs e)
        {
            //Convert this to check to see what the last page# was from the previous print           
            counter = 0;
            Image i = Image.FromFile("//ms-foundation/Apps/MES/AssemblyTickets/KAVX-20C.BMP");
            e.Graphics.DrawImage(i, 10, 2, i.Width, i.Height);
            Point x = new Point(580, 10);    
            if ((steps.Count() == 0)&&(addendum.Count() > 0))
            {
                e.Graphics.DrawString("Addendum", PrinterFont, Brushes.Black, 725, 2);
            }
            else if ((steps.Count() == 0) && (waferList.Count() > 0)) 
            {
                e.Graphics.DrawString("Engraving Addendum", PrinterFont, Brushes.Black, 670, 2);
            }
            else
            {
                pageNum++;
                e.Graphics.DrawString("Page " + pageNum, PrinterFont, Brushes.Black, 750, 2);
                e.Graphics.DrawString(qrForm, PrinterFont, Brushes.Black, x);
            }

            if (onKebab)
            {
                steps.Insert(0, "KebabHeader");
            }

            counter = i.Height;
            rectBase = i.Height;

            var boxOne = new List<PrintObject>();
            List<string> dips = new List<string>();
            int dipCount = 1;

            if ((steps.Count > 0) && (steps[0] == "Engraving"))
            {
                boxOne = SeedPageHeader(txtFrameNumber.Text, lblPartNumber.Text, lblRouting.Text, lblDueDate.Text, txtSpecNumber.Text, txtOrderQty.Text, txtShopOrderNumber.Text);
            }
            else
            {
                boxOne = PageHeader(txtFrameNumber.Text, lblPartNumber.Text, lblRouting.Text, lblDueDate.Text, lblComponentNumber.Text, txtSpecNumber.Text, txtOrderQty.Text, txtShopOrderNumber.Text, lblComponentPartNumber.Text);
            }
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
                        boxOne = SeedFooter(txtFrameNumber.Text, txtShopOrderNumber.Text);
                        break;
                    case "Footer":
                       // counting up from the bottom
                        rectBase = 1050 - 60;
                       boxOne = Footer(txtFrameNumber.Text, txtShopOrderNumber.Text);
                        break;
                    case "Pressing":
                        waferPages = true;
                        boxOne = Pressing(getPressingParameters(step));
                        break;
                    case "LinearSinter":
                        boxOne = LinearSinter(getLinearSinterParameters(step));
                        break;
                    case "SinterVacuum":
                        boxOne = SinterVacuum(getVacuumSinterParameters(step));
                        break;
                    case "MRFSinter":
                        boxOne = HydrogenSinter(getHydrogenSinterParameters(step));
                        break;
                    case "HardnessTest":
                        boxOne = Hardness();
                        break;
                    case "PreSinterReliefCut":
                        boxOne = PreSinterReliefCut(getPreSinterReliefCutParameters(step));
                        break;
                    case "PreSinterDry":
                        boxOne = PreSinterDry(getPreSinterDryParameters(step));
                        break;
                    case "1stCut":
                        boxOne = FirstCut(getFirstCutParameters(step));
                        break;
                    case "Load_PreFormation":
                        boxOne = LoadKebab();
                        onKebab = true;
                        break;
                    case "Load_Reform":
                        boxOne = LoadKebab();
                        onKebab = true;
                        break;
                    case "PreFormationDry":
                        boxOne = Dry(getFormationDryParameters(step), step);
                        break;
                    case "Rinse_F1":
                        boxOne = Rinse(getFormationRinseParameters(step), step);
                        break;
                    case "Form_1":
                        boxOne = Form(getFormationParameters(step), step);
                        break;
                    case "Dry_F1":
                        boxOne = Dry(getFormationDryParameters(step), step);
                        break;
                    case "Midform_Anneal":
                        boxOne = MidFormAnneal(getMidFormAnnealParameters(step));
                        break;
                    case "Midform_Anneal_2":
                        boxOne = MidFormAnneal(getMidFormAnnealParameters(step));
                        break;
                    case "Midform_Anneal_3":
                        boxOne = MidFormAnneal(getMidFormAnnealParameters(step));
                        break;
                    case "Midform_Anneal_4":
                        boxOne = MidFormAnneal(getMidFormAnnealParameters(step));
                        break;
                    case "Form_MFA2":
                        boxOne = Form(getFormationParameters(step), step);
                        break;
                    case "Rinse_MFA2":
                        boxOne = Rinse(getFormationRinseParameters(step), step);
                        break;
                    case "Dry_MFA2":
                        boxOne = Dry(getFormationDryParameters(step), step);
                        break;
                    case "Form_MFA3":
                        boxOne = Form(getFormationParameters(step), step);
                        break;
                    case "Rinse_MFA3":
                        boxOne = Rinse(getFormationRinseParameters(step), step);
                        break;
                    case "Dry_MFA3":
                        boxOne = Dry(getFormationDryParameters(step), step);
                        break;
                    case "Form_MFA4":
                        boxOne = Form(getFormationParameters(step), step);
                        break;
                    case "Rinse_MFA4":
                        boxOne = Rinse(getFormationRinseParameters(step), step);
                        break;
                    case "Dry_MFA4":
                        boxOne = Dry(getFormationDryParameters(step), step);
                        break;
                    case "Form_2":
                        boxOne = Form(getFormationParameters(step), step);
                        break;
                    case "Rinse_F2":
                        boxOne = Rinse(getFormationRinseParameters(step), step);
                        break;
                    case "Dry_F2":
                        boxOne = Dry(getFormationDryParameters(step), step);
                        break;
                    case "WetCap_Test":
                        boxOne = WetCapTest(getWetCapParameters(step));
                        break;
                    case "WetCap_Rinse":
                        boxOne = WetCapRinse(getFormationRinseParameters(step));
                        break;
                    case "Dry_WT":
                        boxOne = Dry(getFormationDryParameters(step), step);
                        break;
                    case "Form_CC":
                        boxOne = Form(getFormationParameters(step), step);
                        break;
                    case "Rinse_CC":
                        boxOne = Rinse(getFormationRinseParameters(step), step);
                        break;
                    case "Dry_CC":
                        boxOne = Dry(getFormationDryParameters(step), step);
                        break;
                    case "PelletWash":
                        boxOne = PelletWash(getPelletWashParameters(step));
                        break;
                    case "Form_3":
                        boxOne = Form(getFormationParameters(step), step);
                        break;
                    case "Rinse_F3":
                        boxOne = Rinse(getFormationRinseParameters(step), step);
                        break;
                    case "Dry_F3":
                        boxOne = Dry(getFormationDryParameters(step), step);
                        break;
                    case "Unload_Kebab":
                        boxOne = UnloadKebab();
                        onKebab = false;
                        break;
                    case "UnloadKebab":
                        boxOne = UnloadKebab();
                        onKebab = false;
                        break;
                    case "UnloadKebabNoCopics":
                        boxOne = UnloadKebabNoCopics();
                        onKebab = false;
                        break;
                    case "HVP_Deposition":
                        boxOne = HVP(getHVPParameters(step));
                        break;
                    case "HVP_PostCure":
                        boxOne = HVPCure(getHVPCureParameters(step));
                        break;
                    case "Load_Kebab":
                        boxOne = LoadKebab();
                        onKebab = true;
                        break;
                    case "Rinse_HVP":
                        boxOne = Rinse(getFormationRinseParameters(step), step);
                        break;
                    case "Dry_HVP":
                        boxOne = Dry(getFormationDryParameters(step), step);
                        break;
                    case "Form_4":
                        boxOne = Form(getFormationParameters(step), step);
                        break;
                    case "Rinse_F4":
                        boxOne = Rinse(getFormationRinseParameters(step), step);
                        break;
                    case "Dry_F4":
                        boxOne = Dry(getFormationDryParameters(step), step);
                        break;
                    case "Affix_Tape":
                        boxOne = AffixTapes();
                        break;
                    case "KebabCS":
                        boxOne = KebabCS(getCoatingSchedule());
                        break;
                    case "ConditionsHeader":
                        boxOne = ConditionsHeader(getProcessSteps());
                        break;
                    case "Coating_Prep":         
                        boxOne = CoatingPrep(getCoatingPrepParameters(step));
                        break;
                    case "DepoW3":
                        dips.Clear();
                        dipCount = 1;   //change substring to (0,2) and shortened stepHandle 7/7/2020 jp
                        while ((steps[dipCount].Substring(0, 2) == "Ed") || (steps[dipCount].Substring(0, 2) == "AK") || (steps[dipCount].Substring(0, 2) == "Ce"))
                        {
                            dips.Add(steps[dipCount]);
                            dipCount++;
                        }
                        boxOne = DepoWith3(getDepoW3Parameters(dips));
                        break;
                    case "DepoW4":
                        dips.Clear();
                        dipCount = 1;   //change substring to (0,2) and shortened stepHandle 7/7/2020 jp
                        while ((steps[dipCount].Substring(0, 2) == "Ed") || (steps[dipCount].Substring(0, 2) == "AK") || (steps[dipCount].Substring(0, 2) == "Ce"))
                        {
                            dips.Add(steps[dipCount]);
                            dipCount++;
                        }
                        boxOne = DepoWith4(getDepoW4Parameters(dips));
                        break;
                    case "DepoW5":
                        dips.Clear();
                        dipCount = 1;   //change substring to (0,2) and shortened stepHandle 7/7/2020 jp
                        while ((steps[dipCount].Substring(0, 2) == "Ed") || (steps[dipCount].Substring(0, 2) == "AK") || (steps[dipCount].Substring(0, 2) == "Ce"))
                        {
                            dips.Add(steps[dipCount]);
                            dipCount++;
                        }
                        boxOne = DepoWith5(getDepoW5Parameters(dips));
                        break;
                    case "DepoW6":
                        dips.Clear();
                        dipCount = 1;   //change substring to (0,2) and shortened stepHandle 7/7/2020 jp
                        string trimmed = steps[dipCount].Substring(0, 2);
                        while ((trimmed == "Ed") || (trimmed == "AK") || (trimmed == "Ce"))
                        {
                            dips.Add(steps[dipCount]);
                            dipCount++;
                            trimmed = steps[dipCount].Substring(0, 2);  //changed from .Substring(0, 4) to .Substring(0, 2)  7/21/2020 jp
                        }
                        boxOne = DepoWith6(getDepoW6Parameters(dips));
                        break;
                    case "Heal_C1":
                        boxOne = Heal(getHealParameters(step), step);
                        break;
                    case "Rinse_C1":
                        boxOne = Rinse(getCoatingRinseParameters(step), step);
                        break;
                    case "Dry_C1":
                        boxOne = Dry(getCoatingDryParameters(step), step);
                        break;
                    case "Heal_C2":
                        boxOne = Heal(getHealParameters(step), step);
                        break;
                    case "Rinse_C2":
                        boxOne = Rinse(getCoatingRinseParameters(step), step);
                        break;
                    case "Dry_C2":
                        boxOne = Dry(getCoatingDryParameters(step), step);
                        break;
                    case "Heal_C3":
                        boxOne = Heal(getHealParameters(step), step);
                        break;
                    case "Rinse_C3":
                        boxOne = Rinse(getCoatingRinseParameters(step), step);
                        break;
                    case "Dry_C3":
                        boxOne = Dry(getCoatingDryParameters(step), step);
                        break;
                    case "Heal_C4":
                        boxOne = Heal(getHealParameters(step), step);
                        break;
                    case "Rinse_C4":
                        boxOne = Rinse(getCoatingRinseParameters(step), step);
                        break;
                    case "Dry_C4":
                        boxOne = Dry(getCoatingDryParameters(step), step);
                        break;
                    case "Heal_C5":
                        boxOne = Heal(getHealParameters(step), step);
                        break;
                    case "Rinse_C5":
                        boxOne = Rinse(getCoatingRinseParameters(step), step);
                        break;
                    case "Dry_C5":
                        boxOne = Dry(getCoatingDryParameters(step), step);
                        break;
                    case "Remove_Tape":
                        boxOne = RemoveTapes(getCoatingDelay());
                        break;
                    case "RemoveTape":
                        boxOne = RemoveTapes(getCoatingDelay());
                        break;
                    case "Postcoating_Bake":
                        boxOne = BakeOut(getCoatingBakeOutParameters(step));
                        break;
                    case "Heal_C6":
                        boxOne = Heal(getHealParameters(step), step);
                        break;
                    case "Rinse_C6":
                        boxOne = Rinse(getCoatingRinseParameters(step), step);
                        break;
                    case "Dry_C6":
                        boxOne = Dry(getCoatingDryParameters(step), step);
                        break;
                    case "Heal_C7":
                        boxOne = Heal(getHealParameters(step), step);
                        break;
                    case "Rinse_C7":
                        boxOne = Rinse(getCoatingRinseParameters(step), step);
                        break;
                    case "Dry_C7":
                        boxOne = Dry(getCoatingDryParameters(step), step);
                        break;
                    case "Heal_C8":
                        boxOne = Heal(getHealParameters(step), step);
                        break;
                    case "Rinse_C8":
                        boxOne = Rinse(getCoatingRinseParameters(step), step);
                        break;
                    case "Dry_C8":
                        boxOne = Dry(getCoatingDryParameters(step), step);
                        break;
                    case "Heal_C9":
                        boxOne = Heal(getHealParameters(step), step);
                        break;
                    case "Rinse_C9":
                        boxOne = Rinse(getCoatingRinseParameters(step), step);
                        break;
                    case "Dry_C9":
                        boxOne = Dry(getCoatingDryParameters(step), step);
                        break;
                    case "Unload_Coating":
                        boxOne = UnloadKebab();
                        onKebab = false;
                        break;
                    case "UnloadCoating":
                        boxOne = UnloadKebab();
                        onKebab = false;
                        break;
                    case "2ndCut":
                        boxOne = SecondCut(getSecondCutParameters(step));
                        break;
                    case "125Dry_2C":
                        boxOne = Dry(getPostCoatDryParameters(step), step);
                        break;
                    case "Formation_2C_1":
                        boxOne = Form2C(getForm2CParameters(step), step);
                        break;
                    case "Rinse_2C_1":
                        boxOne = Rinse(getPostCoatRinseParameters(step), step);
                        break;
                    case "Dry_2C_1":
                        boxOne = Dry(getPostCoatDryParameters(step), step);
                        break;
                    case "Street_Clean_1":
                        boxOne = StreetClean(getStreetCleanParameters(step), step);
                        break;
                    case "Rinse_2C_2":
                        boxOne = Rinse(getPostCoatRinseParameters(step), step);
                        break;
                    case "Dry_2C_2":
                        boxOne = Dry(getPostCoatDryParameters(step), step);
                        break;
                    case "Formation_2C_2":
                        boxOne = Form2C(getForm2CParameters(step), step);
                        break;
                    case "Rinse_2C_3":
                        boxOne = Rinse(getPostCoatRinseParameters(step), step);
                        break;
                    case "Dry_2C_3":
                        boxOne = Dry(getPostCoatDryParameters(step), step);
                        break;
                    case "Street_Clean_2":
                        boxOne = StreetClean(getStreetCleanParameters(step), step);
                        break;
                    case "Rinse_2C_4":
                        boxOne = Rinse(getPostCoatRinseParameters(step), step);
                        break;
                    case "Dry_2C_4":
                        boxOne = Dry(getPostCoatDryParameters(step), step);
                        break;
                    case "KebabHeader":
                        boxOne = Kebab();
                        break;
                    case "Heal_Reform":
                        boxOne = Heal(getHealReformParameters(step), step);
                        break;
                    case "Dry_Reform":
                        boxOne = Dry(getPostCoatDryParameters(step), step);
                        break;
                    case "Unload_Reform":
                        boxOne = UnloadKebab();
                        onKebab = false;
                        break;
                    case "Dry_Cut":
                        boxOne = Dry(getPostCoatDryParameters(step), step);
                        break;
                    case "Carbon_Dip":
                        boxOne = CarbonDip(getCarbonDipParameters(step));
                        break;
                    case "Carbon_Cure":
                        boxOne = CarbonCure(getCarbonCureParameters(step));
                        break;
                    case "Silver_Dip_1":
                        boxOne = SilverDip(getSilverDipParameters(step), step);
                        break;
                    case "Silver_Cure_1":
                        boxOne = SilverCure1(getSilverCureParameters(step), step);
                        break;
                    case "Silver_Dip_2":
                        boxOne = SilverDip(getSilverDipParameters(step), step);
                        break;
                    case "Silver_Cure_2":
                        boxOne = SilverCure2(getSilverCureParameters(step), step);
                        break;
                    case "Silver_Inspection":
                        boxOne = Inspection();   
                        break;
                    case "QC1":
                        boxOne = QC1(getQC1Parameters(step));  
                        break;
                    case "Sputter":
                        boxOne = Sputtering(getSputteringParameters(step));  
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
                previousStep = step;
                steps.Remove(step);
                if (previousStep == "DepoW3")
                {
                    foreach (string dip in dips)
                    {
                        steps.Remove(dip);
                    }
                }
                else if (previousStep == "DepoW4")
                {
                    foreach (string dip in dips)
                    {
                        steps.Remove(dip);
                    }
                }
                else if (previousStep == "DepoW5")
                {
                    foreach (string dip in dips)
                    {
                        steps.Remove(dip);
                    }
                }
                else if (previousStep == "DepoW6")
                {
                    foreach (string dip in dips)
                    {
                        steps.Remove(dip);
                    }
                }
                if ((steps.Count == 0 && addendum.Count > 0) || (steps.Count == 0 && waferList.Count > 0))
                {
                    e.HasMorePages = true;
                    return;
                }
                else
                {
                    e.HasMorePages = false;
                }
            }
            while (steps.Count == 0 && addendum.Count > 0)
            {
                var boxTwo = new List<PrintObject>();

                while (addendum.Count() > 0)
                {

                    var cut = addendum[0];
                    switch (cut)
                    {
                        case "ReliefCutAdd":
                            boxTwo = ReliefCutAdd(getPreSinterReliefCutParameters("PreSinterReliefCut"));
                            break;
                        case "FirstCutAdd":
                            boxTwo = FirstCutAdd(getFirstCutParameters("1stCut"));
                            break;
                        case "SecondCutAdd":
                            boxTwo = SecondCutAdd(getSecondCutParameters("2ndCut"));
                            break;
                        default:
                            break;
                    }
                    renderSection(boxTwo, e);
                    boxTwo.Clear();
                    addendum.Remove(cut);
                }
                if (waferPages)
                {
                    e.HasMorePages = true;
                    return;
                }
                else { e.HasMorePages = false; }
            }
            if((steps.Count == 0) && (waferPages))
            {
                var boxThree = new List<PrintObject>();
                int count = 0;
                //Print wafers sheets
                while(waferList.Count > 0)
                {                    
                    Wafer a = waferList[0];
                        
                    if (count < 10)
                    {
                        if (a.IsScrapped)
                        {
                            //print scrapped box...no BarCode
                            boxThree = LscrappedWaferBox(a.Id);
                        }
                        else
                        {
                            //print normal box
                            boxThree = LwaferBox(a.Id);
                        }
                    }
                    else if (count < 20)
                    {
                        if (a.IsScrapped)
                        {
                            //print scrapped box...no BarCode
                            boxThree = RscrappedWaferBox(a.Id);
                        }
                        else
                        {
                            //print normal box
                            boxThree = RwaferBox(a.Id);
                        }
                    }
                    count++;
                    if ((count == 11) || (count == 21)) { counter = 138; rectBase = 138; }
                    renderSection(boxThree, e);
                    boxThree.Clear();
                    waferList.Remove(a);
                    
                    if ((count == 20)&&(waferList.Count > 0))
                    {
                        e.HasMorePages = true;
                        return;
                    }
                }                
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
            parameters.Add(new PrintObject(seeding[2], 158, 1, false, "PF1"));  //was 170; jp-5/3/2024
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
        #endregion

        #region"Pressing"
        private static List<PrintObject> PageHeader(string frame, string part,string routing,string duedate,string component,string specId,string orderQty,string SON,string compName)
        {
            var parameters = new List<PrintObject>();

            parameters.Add(new PrintObject(10, 10, 800, 88, false));
            parameters.Add(new PrintObject("Routing: ", 11, 11, false, "PF2"));
            parameters.Add(new PrintObject(routing, 100, 11, false, "PF1"));
            parameters.Add(new PrintObject("Shop Order #: ", 325, 11, false, "PF2"));
            parameters.Add(new PrintObject(SON, 425, 11, false, "PF1"));
            parameters.Add(new PrintObject("Lot #: ", 600, 11, false, "PF2"));
            parameters.Add(new PrintObject(frame, 650, 11, false, "PF1"));
            parameters.Add(new PrintObject("Due Date: ", 11, 11, true, "PF2"));
            parameters.Add(new PrintObject(duedate, 100, 11, false, "PF1"));
            parameters.Add(new PrintObject("Order Qty: ", 175, 11, false, "PF2"));
            parameters.Add(new PrintObject(orderQty, 250, 11, false, "PF1"));
            parameters.Add(new PrintObject("*" + SON + "*", 325, 11, false, "PF3"));
            parameters.Add(new PrintObject("*" + frame + "*", 600, 11, false, "PF3"));
            parameters.Add(new PrintObject("Component: ", 11, 11, true, "PF2"));
            parameters.Add(new PrintObject(component, 100, 11, false, "PF1"));
            parameters.Add(new PrintObject("Part Number: ", 325, 14, false, "PF2"));
            parameters.Add(new PrintObject(part, 425, 14, false, "PF1"));
            parameters.Add(new PrintObject("Component Part Name", 600, 14, false, "PF2"));
            parameters.Add(new PrintObject("Spec ID #: ", 11, 11, true, "PF2"));
            parameters.Add(new PrintObject(specId, 100, 11, false, "PF1"));
            parameters.Add(new PrintObject(compName, 600, 14, false, "PF1"));
            parameters.Add(new PrintObject("*" + part + "*", 325, 12, false, "PF3"));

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
        private static List<PrintObject> Footer(string frame, string SON)
        {
            var parameters = new List<PrintObject>();

            parameters.Add(new PrintObject("Shop Order #: ", 325, 1, false, "PF2"));
            parameters.Add(new PrintObject(SON, 425, 1, false, "PF1"));
            parameters.Add(new PrintObject("Lot #: ", 600, 1, false, "PF2"));
            parameters.Add(new PrintObject(frame, 650, 1, false, "PF1"));
            parameters.Add(new PrintObject("*" + frame + "*", 600, 11, true, "PF3"));

            return parameters;
        }

        private static List<PrintObject> Pressing(string[] pressing)
        {
            var parameters = new List<PrintObject>();
            //pressing[0] = AnodePowder_Type
            //pressing[1] = AnodeMass_Target
            //pressing[2] = AnodeMass_Tolerance
            //pressing[3] = AnodeHeight_Target
            //pressing[4] = AnodeHeight_Tolerance

            parameters.Add(new PrintObject(10, 1, 800, 90, false));
            parameters.Add(new PrintObject("Pressing", 11, 1, false, "PF4"));
            parameters.Add(new PrintObject("Powder: ", 75, 1, false, "PF1"));
            parameters.Add(new PrintObject(pressing[0], 125, 1, false, "PF1"));
            parameters.Add(new PrintObject("LSL: ", 250, 1, false, "PF1"));
            var lowMass = (double.Parse(pressing[1]) - double.Parse(pressing[2]));
            var sLowMass = lowMass.ToString();
            parameters.Add(new PrintObject(sLowMass, 300, 1, false, "PF1"));
            parameters.Add(new PrintObject("LSL: ", 450, 1, false, "PF1"));
            var lowHeight = (double.Parse(pressing[3]) - double.Parse(pressing[4]));
            var sLowHeight = lowHeight.ToString();
            parameters.Add(new PrintObject(sLowHeight, 500, 1, false, "PF1"));
            parameters.Add(new PrintObject(615, 5, 50, 25, false));
            parameters.Add(new PrintObject(668, 5, 50, 25, false));
            parameters.Add(new PrintObject(721, 5, 30, 25, false));
            parameters.Add(new PrintObject(765, 5, 30, 25, false));
            parameters.Add(new PrintObject("Weight", 200, 1, true, "PF1"));
            parameters.Add(new PrintObject("Target: ", 250, 1, false, "PF1"));
            parameters.Add(new PrintObject(pressing[1], 300, 1, false, "PF1"));
            parameters.Add(new PrintObject("Height", 400, 1, false, "PF1"));
            parameters.Add(new PrintObject("Target: ", 450, 1, false, "PF1"));
            parameters.Add(new PrintObject(pressing[3], 500, 1, false, "PF1"));
            parameters.Add(new PrintObject("USL: ", 250, 1, true, "PF1"));
            var highMass = (double.Parse(pressing[1]) + double.Parse(pressing[2]));
            var shighMass = highMass.ToString();
            parameters.Add(new PrintObject(shighMass, 300, 1, false, "PF1"));
            parameters.Add(new PrintObject("USL: ", 450, 1, false, "PF1"));
            var highHeight = (double.Parse(pressing[3]) + double.Parse(pressing[4]));
            var shighHeight = highHeight.ToString();
            parameters.Add(new PrintObject(shighHeight, 500, 1, false, "PF1"));
            parameters.Add(new PrintObject("Powder IMIR: ", 11, 5, true, "PF1"));
            parameters.Add(new PrintObject(100, -2, 100, 25, false));
            parameters.Add(new PrintObject("Copics Move", 735, 5, false, "PF5"));

            return parameters;
        }
        private static List<PrintObject> LinearSinter(string[] linearSinter)
        {
            var parameters = new List<PrintObject>();
            //linearSinter[0] = LinearSinter_Temperature
            //linearSinter[1] = LinearSinter_TemperatureTolerance
            //linearSinter[2] = Sinter_BeltSpeedSetting
            //linearSinter[3] = Sinter_BeltSpeed
            //linearSinter[4] = Sinter_BeltSpeedTolerance
                        
            parameters.Add(new PrintObject(10, 1, 800, 90, false));
            parameters.Add(new PrintObject("Linear Sinter", 11, 1, false, "PF4"));
            parameters.Add(new PrintObject("Temperature(C): ", 100, 1, false, "PF1"));
            parameters.Add(new PrintObject(linearSinter[0] + " (±) " + linearSinter[1], 205, 1, false, "PF1"));
            parameters.Add(new PrintObject("Temperature Setpoint: ", 300, 15, false, "PF1"));
            parameters.Add(new PrintObject(450, 10, 100, 25, false));
            parameters.Add(new PrintObject(615, 5, 50, 25, false));
            parameters.Add(new PrintObject(668, 5, 50, 25, false));
            parameters.Add(new PrintObject(721, 5, 30, 25, false));
            parameters.Add(new PrintObject(765, 5, 30, 25, false));
            parameters.Add(new PrintObject("Belt Speed Setting: ", 100, 1, true, "PF1"));
            parameters.Add(new PrintObject(linearSinter[2], 220, 1, false, "PF1"));
            parameters.Add(new PrintObject("Belt Speed(ipm): ", 100, 1, true, "PF1"));
            parameters.Add(new PrintObject(linearSinter[3] + " (±) " + linearSinter[4], 205, 1, false, "PF1"));
            parameters.Add(new PrintObject("GFP Temperature: ", 300, 15, false, "PF1"));
            parameters.Add(new PrintObject(450, 10, 100, 25, false));
            parameters.Add(new PrintObject("Copics Move", 735, 15, false, "PF5"));

            return parameters;
        }
        private static List<PrintObject> SinterVacuum(string[] vacuumSinter)
        {
            var parameters = new List<PrintObject>();
            //vacuumSinter[0] = 1stSinter_Recipe

            parameters.Add(new PrintObject(10, 1, 800, 155, false));
            parameters.Add(new PrintObject("Vacuum Sinter", 11, 1, false, "PF4"));
            parameters.Add(new PrintObject("Recipe: ", 110, 1, false, "PF1"));
            parameters.Add(new PrintObject(vacuumSinter[0], 175, 1, false, "PF1"));
            parameters.Add(new PrintObject("GFP Temperature: ", 350, 10, false, "PF1"));
            parameters.Add(new PrintObject(475, 5, 100, 25, false));
            parameters.Add(new PrintObject(615, 5, 50, 25, false));
            parameters.Add(new PrintObject(668, 5, 50, 25, false));
            parameters.Add(new PrintObject(721, 5, 30, 25, false));
            parameters.Add(new PrintObject(765, 5, 30, 25, false));
            parameters.Add(new PrintObject("*" + vacuumSinter[0] + "*", 75, 11, true, "PF3"));
            parameters.Add(new PrintObject("GFP1: ", 425, 20, false, "PF1"));
            parameters.Add(new PrintObject(475, 15, 100, 25, false));
            parameters.Add(new PrintObject("Furnace Run: ", 110, 25, true, "PF1"));
            parameters.Add(new PrintObject(200, 21, 100, 25, false));
            parameters.Add(new PrintObject("GFP2: ", 425, 30, false, "PF1"));
            parameters.Add(new PrintObject(475, 25, 100, 25, false));
            parameters.Add(new PrintObject("GFP3: ", 425, 40, true, "PF1"));
            parameters.Add(new PrintObject(475, 35, 100, 25, false));            
            parameters.Add(new PrintObject("Comments: ", 21, 50, true, "PF2"));
            parameters.Add(new PrintObject(100, 45, 600, 25, false));
            parameters.Add(new PrintObject("Copics Move", 735, 50, false, "PF5"));
            return parameters;

        }
        private static List<PrintObject> HydrogenSinter(string[] hydrogenSinter)
        {
            var parameters = new List<PrintObject>();
            //hydrogenSinter[0] = 2ndSinter_Recipe

            parameters.Add(new PrintObject(10, 1, 800, 157, false));
            parameters.Add(new PrintObject("2nd Sinter Hydrogen", 11, 1, false, "PF4"));
            parameters.Add(new PrintObject("GFP Temperature: ", 250, 10, false, "PF1"));
            parameters.Add(new PrintObject(375, 5, 100, 25, false));
            parameters.Add(new PrintObject(615, 5, 50, 25, false));
            parameters.Add(new PrintObject(668, 5, 50, 25, false));
            parameters.Add(new PrintObject(721, 5, 30, 25, false));
            parameters.Add(new PrintObject(765, 5, 30, 25, false));
            parameters.Add(new PrintObject("Recipe: ", 11, 1, true, "PF1"));
            parameters.Add(new PrintObject(hydrogenSinter[0], 65, 1, false, "PF1"));
            parameters.Add(new PrintObject("GFP1: ", 325, 15, false, "PF1"));
            parameters.Add(new PrintObject(375, 15, 100, 25, false));
            parameters.Add(new PrintObject("*" + hydrogenSinter[0] + "*", 65, 1, true, "PF3"));
            parameters.Add(new PrintObject("GFP2: ", 325, 30, false, "PF1"));
            parameters.Add(new PrintObject(375, 25, 100, 25, false));
            parameters.Add(new PrintObject("Apply Getters: ", 480, 30, false, "PF1"));
            parameters.Add(new PrintObject(575, 25, 50, 25, false));
            parameters.Add(new PrintObject(630, 25, 50, 25, false));
            parameters.Add(new PrintObject("Furnace Run: ", 65, 25, true, "PF1"));
            parameters.Add(new PrintObject(150, 21, 100, 25, false));
            parameters.Add(new PrintObject("GFP3: ", 325, 40, false, "PF1"));
            parameters.Add(new PrintObject(375, 35, 100, 25, false));
            parameters.Add(new PrintObject("Verification: ", 480, 40, false, "PF1"));
            parameters.Add(new PrintObject(575, 35, 50, 25, false));
            parameters.Add(new PrintObject(630, 35, 50, 25, false));
            parameters.Add(new PrintObject("Copics Move", 735, 15, false, "PF5"));
            parameters.Add(new PrintObject("Comments: ", 21, 50, true, "PF2"));
            parameters.Add(new PrintObject(100, 45, 600, 25, false));
            return parameters;

        }
        private static List<PrintObject> Hardness()
        {
            var parameters = new List<PrintObject>();

            parameters.Add(new PrintObject(10, 1, 800, 35, false));
            parameters.Add(new PrintObject("HRF Hardness", 11, 1, false, "PF4"));
            parameters.Add(new PrintObject("Hardness Average: ", 110, 10, false, "PF1"));
            parameters.Add(new PrintObject(235, 5, 100, 25, false));
            parameters.Add(new PrintObject("Hardness Range: ", 350, 10, false, "PF1"));
            parameters.Add(new PrintObject(475, 5, 100, 25, false));
            parameters.Add(new PrintObject(615, 5, 50, 25, false));
            parameters.Add(new PrintObject(668, 5, 50, 25, false));
            parameters.Add(new PrintObject(721, 5, 30, 25, false));
            parameters.Add(new PrintObject(765, 5, 30, 25, false));

            return parameters;
        }
        private static List<PrintObject> PreSinterDry(string[] preSinterDry)
        {
            var parameters = new List<PrintObject>();
            //preSinterDry[0] = PreSinterDry_MinTime
            //preSinterDry[1] = PreSinterDry_Temperature
            //preSinterDry[2] = PreSinterDry_Tolerance

            parameters.Add(new PrintObject(10, 1, 800, 35, false));
            parameters.Add(new PrintObject("Pre Sinter Dry", 11, 1, false, "PF4"));
            parameters.Add(new PrintObject("Temperature(C): ", 110, 1, false, "PF1"));
            parameters.Add(new PrintObject(preSinterDry[1] + " (±) " + preSinterDry[2], 215, 1, false, "PF1"));
            parameters.Add(new PrintObject("Minimum Time(hrs): ", 275, 1, false, "PF1"));
            parameters.Add(new PrintObject(preSinterDry[0], 400, 1, false, "PF1"));
            parameters.Add(new PrintObject("% Moisture: ", 425, 10, false, "PF1"));
            parameters.Add(new PrintObject(500, 5, 100, 25, false));
            parameters.Add(new PrintObject(615, 5, 50, 25, false));
            parameters.Add(new PrintObject(668, 5, 50, 25, false));
            parameters.Add(new PrintObject(721, 5, 30, 25, false));
            parameters.Add(new PrintObject(765, 5, 30, 25, false));

            return parameters;
        }
        #endregion

        #region"WaferSheets"
        private List<PrintObject> LwaferBox(string waferId)
        {
            var parameters = new List<PrintObject>();

            parameters.Add(new PrintObject(10, 1, 400, 90, false));
            parameters.Add(new PrintObject(waferId, 40,20, true, "PF7"));
            parameters.Add(new PrintObject("*" + waferId + "*", 200, 20, false, "PF8"));

            return parameters;
        }
        private List<PrintObject> LscrappedWaferBox(string waferId)
        {
            var parameters = new List<PrintObject>();

            parameters.Add(new PrintObject(10, 1, 400, 90, false));
            parameters.Add(new PrintObject(waferId, 40, 20, true, "PF7"));

            return parameters;
        }
        private List<PrintObject> RwaferBox(string waferId)
        {
            var parameters = new List<PrintObject>();

            parameters.Add(new PrintObject(410, 1, 400, 90, false));
            parameters.Add(new PrintObject(waferId, 440, 20, true, "PF7"));
            parameters.Add(new PrintObject("*" + waferId + "*", 600, 20, false, "PF8"));

            return parameters;
        }
        private List<PrintObject> RscrappedWaferBox(string waferId)
        {
            var parameters = new List<PrintObject>();

            parameters.Add(new PrintObject(410, 1, 400, 90, false));
            parameters.Add(new PrintObject(waferId, 440, 20, true, "PF7"));

            return parameters;
        }
        #endregion

        #region"Saws"
        private static List<PrintObject> PreSinterReliefCut(string[] preSinterReliefCut)
        {
            var parameters = new List<PrintObject>();
            //preSinterReliefCut[0] = PreSinter_WafersPerCut
            //preSinterReliefCut[1] = ReliefCut_BladeNumber
            //preSinterReliefCut[2] = ReliefCut_BladeWidth
            //preSinterReliefCut[3] = ReliefCut_Recipe

            parameters.Add(new PrintObject(10, 1, 800, 137, false));
            parameters.Add(new PrintObject("Pre Sinter Relief Cut", 11, 1, false, "PF4"));
            parameters.Add(new PrintObject("Blade Number: ", 150, 1, false, "PF1"));
            parameters.Add(new PrintObject(preSinterReliefCut[1], 250, 1, false, "PF1"));
            parameters.Add(new PrintObject("Wafers Per Cut: ", 400, 1, false, "PF1"));
            parameters.Add(new PrintObject(preSinterReliefCut[0], 500, 1, false, "PF1"));
            parameters.Add(new PrintObject(615, 5, 50, 25, false));
            parameters.Add(new PrintObject(668, 5, 50, 25, false));
            parameters.Add(new PrintObject(721, 5, 30, 25, false));
            parameters.Add(new PrintObject(765, 5, 30, 25, false));
            parameters.Add(new PrintObject("*" + preSinterReliefCut[1] + "*", 150, -1, true, "PF3"));
            parameters.Add(new PrintObject("Saw#: ", 425, 10, false, "PF1"));
            parameters.Add(new PrintObject(475, 5, 50, 25, false));
            parameters.Add(new PrintObject("Blade Width: ", 150, 1, true, "PF1"));
            parameters.Add(new PrintObject(preSinterReliefCut[2], 250, 1, false, "PF1"));
            parameters.Add(new PrintObject("Cut Program Name: ", 150, 1, true, "PF1"));
            parameters.Add(new PrintObject(preSinterReliefCut[3], 275, 1, false, "PF1"));
            parameters.Add(new PrintObject("Taping Operator: ", 550, 0, false, "PF1"));
            parameters.Add(new PrintObject(675, -5, 50, 25, false));
            parameters.Add(new PrintObject(730, -5, 50, 25, false));
            parameters.Add(new PrintObject("*" + preSinterReliefCut[3] + "*", 250, 1, true, "PF3"));
            parameters.Add(new PrintObject("Comments: ", 21, 10, true, "PF1"));
            parameters.Add(new PrintObject(100, 5, 600, 27, false));
            parameters.Add(new PrintObject("Copics Move", 735, 15, false, "PF5"));

            return parameters;
        }
        private static List<PrintObject> FirstCut(string[] firstCut)
        {
            var parameters = new List<PrintObject>();
            //firstCut[0] = 1stCut_AnodeSizeX
            //firstCut[1] = 1stCut_AnodeSizeY
            //firstCut[2] = 1stCut_BladeGrit
            //firstCut[3] = 1stCut_BladeNumber
            //firstCut[4] = 1stCut_BladeWidth
            //firstCut[5] = 1stCut_Depth
            //firstCut[6] = 1stCut_DepthTolerance
            //firstCut[7] = 1stCut_KerfMax
            //firstCut[8] = 1stCut_KerfSize
            //firstCut[9] = 1stCut_PitchX
            //firstCut[10] = 1stCut_PitchY
            //firstCut[11] = 1stCut_Recipe
            //firstCut[12] = 1stCut_WafersPerCut
            //firstCut[13] = WaferTapeType

            parameters.Add(new PrintObject(10, 1, 800, 195, false));
            parameters.Add(new PrintObject("1st Cut", 11, 1, false, "PF4"));
            parameters.Add(new PrintObject(615, 5, 50, 25, false));
            parameters.Add(new PrintObject(668, 5, 50, 25, false));
            parameters.Add(new PrintObject(721, 5, 30, 25, false));
            parameters.Add(new PrintObject(765, 5, 30, 25, false));
            parameters.Add(new PrintObject("Blade Width(in): ", 11, 1, true, "PF1"));
            parameters.Add(new PrintObject(firstCut[4], 120, 1, false, "PF1"));
            parameters.Add(new PrintObject("Blade Kerf: ", 200, 1, false, "PF1"));
            parameters.Add(new PrintObject(firstCut[8], 275, 1, false, "PF1"));
            parameters.Add(new PrintObject("Kerf Max: ", 375, 1, false, "PF1"));
            parameters.Add(new PrintObject(firstCut[7], 440, 1, false, "PF1"));
            parameters.Add(new PrintObject("Blade Grit Size(um): ", 11, 1, true, "PF1"));
            parameters.Add(new PrintObject(firstCut[2], 140, 1, false, "PF1"));
            parameters.Add(new PrintObject("Cut Program Name: ", 200, 1, false, "PF1"));
            parameters.Add(new PrintObject(firstCut[11], 350, 1, false, "PF1"));
            parameters.Add(new PrintObject("Saw #: ", 688, 1, false, "PF1"));
            parameters.Add(new PrintObject(730, 1, 50, 25, false));
            parameters.Add(new PrintObject("Pitch X Direction(mm): ", 11, 1, true, "PF1"));
            parameters.Add(new PrintObject(firstCut[9], 155, 1, false, "PF1"));
            parameters.Add(new PrintObject(" *" + firstCut[11] + "* ", 250, 1, false, "PF3"));    
            parameters.Add(new PrintObject("Anode Size X Direction(in): ", 11, 1, true, "PF1"));
            parameters.Add(new PrintObject(firstCut[0], 175, 1, false, "PF1"));
            parameters.Add(new PrintObject("Pitch Y Direction(mm): ", 11, 1, true, "PF1"));
            parameters.Add(new PrintObject(firstCut[10], 155, 1, false, "PF1"));
            parameters.Add(new PrintObject("Blade #: ", 250, 1, false, "PF1")); //was 290
            parameters.Add(new PrintObject(firstCut[3], 310, 1, false, "PF1")); //was 350
            parameters.Add(new PrintObject("Taping Operator: ", 500, 0, false, "PF1"));
            parameters.Add(new PrintObject(615, -5, 50, 25, false));
            parameters.Add(new PrintObject(668, -5, 50, 25, false));
            parameters.Add(new PrintObject("Anode Size Y Direction(in): ", 11, 1, true, "PF1"));
            parameters.Add(new PrintObject(firstCut[1], 175, 1, false, "PF1"));
            parameters.Add(new PrintObject("*" + firstCut[3] + "*", 250, 1, false, "PF3")); //was 290
            //added wafer tape type as product attribute to 1st cut; jp 3/5/2021
            parameters.Add(new PrintObject("Wafer Tape Type: ", 500, 1, false, "PF1"));
            parameters.Add(new PrintObject(firstCut[13], 615, 1, false, "PF1"));
            //
            parameters.Add(new PrintObject("Copics Move", 735, 1, false, "PF5"));
            parameters.Add(new PrintObject("Depth(in): ", 11, 1, true, "PF1"));
            parameters.Add(new PrintObject(firstCut[5] + " (±) " + firstCut[6], 100, 1, false, "PF1"));
            parameters.Add(new PrintObject("Wafers Per Cut: ", 500, 1, false, "PF1"));
            parameters.Add(new PrintObject(firstCut[12], 615, 1, false, "PF1"));
            parameters.Add(new PrintObject("Comments: ", 21, 10, true, "PF1"));
            parameters.Add(new PrintObject(100, 5, 600, 25, false));

            return parameters;
        }
        private static List<PrintObject> SecondCut(string[] secondCut)
        {
            var parameters = new List<PrintObject>();
            //secondCut[0] = 2ndCut_BladeGrit
            //secondCut[1] = 2ndCut_BladeNumber
            //secondCut[2] = 2ndCut_BladeWidth
            //secondCut[3] = 2ndCut_Depth
            //secondCut[4] = 2ndCut_DepthTolerance
            //secondCut[5] = 2ndCut_KerfMax
            //secondCut[6] = 2ndCut_KerfSize
            //secondCut[7] = 2ndCut_PitchX
            //secondCut[8] = 2ndCut_PitchY
            //secondCut[9] = 2ndCut_Recipe
            //secondCut[10] = WaferTapeType2nd

            parameters.Add(new PrintObject(10, 1, 800, 155, false));
            parameters.Add(new PrintObject("2nd Cut", 11, 1, false, "PF4"));
            parameters.Add(new PrintObject(615, 5, 50, 25, false));
            parameters.Add(new PrintObject(668, 5, 50, 25, false));
            parameters.Add(new PrintObject(721, 5, 30, 25, false));
            parameters.Add(new PrintObject(765, 5, 30, 25, false));
            parameters.Add(new PrintObject("Blade Width(in): ", 11, 1, true, "PF1"));
            parameters.Add(new PrintObject(secondCut[2], 115, 1, false, "PF1"));
            parameters.Add(new PrintObject("Blade Kerf: ", 210, 1, false, "PF1"));
            parameters.Add(new PrintObject(secondCut[6], 280, 1, false, "PF1"));
            parameters.Add(new PrintObject("Kerf Max: ", 380, 1, false, "PF1"));
            parameters.Add(new PrintObject(secondCut[5], 450, 1, false, "PF1"));
            parameters.Add(new PrintObject("Blade Grit Size(um): ", 11, 1, true, "PF1"));
            parameters.Add(new PrintObject(secondCut[0], 135, 1, false, "PF1"));
            parameters.Add(new PrintObject("Cut Program Name: ", 210, 1, false, "PF1"));
            parameters.Add(new PrintObject(secondCut[9], 340, 1, false, "PF1"));
            parameters.Add(new PrintObject("Saw #: ", 650, 1, false, "PF1"));
            parameters.Add(new PrintObject(700, 1, 50, 25, false));
            parameters.Add(new PrintObject("Pitch X Direction(mm): ", 11, 1, true, "PF1"));
            parameters.Add(new PrintObject(secondCut[7], 150, 1, false, "PF1"));
            parameters.Add(new PrintObject("*" + secondCut[9] + "*", 250, 1, false, "PF3"));
            parameters.Add(new PrintObject("Pitch Y Direction(mm): ", 11, 1, true, "PF1"));
            parameters.Add(new PrintObject(secondCut[8], 150, 1, false, "PF1"));
            parameters.Add(new PrintObject("Blade #: ", 290, 5, false, "PF1"));
            parameters.Add(new PrintObject(secondCut[1], 350, 5, false, "PF1"));
            parameters.Add(new PrintObject("Taping Operator: ", 550, 5, false, "PF1"));
            parameters.Add(new PrintObject(675, -5, 50, 25, false));
            parameters.Add(new PrintObject(730, -5, 50, 25, false));
            parameters.Add(new PrintObject("Cut Depth: ", 11, 1, true, "PF1"));
            parameters.Add(new PrintObject(secondCut[3] + " (±) " + secondCut[4], 85, 1, false, "PF1"));
            parameters.Add(new PrintObject("*" + secondCut[1] + "*", 290, 1, false, "PF3"));
            //Added WaferTapeType2 as product attribute to 2nd cut; jp 3/5/2021
            parameters.Add(new PrintObject("Wafer Tape Type: ", 550, 1, false, "PF1"));
            parameters.Add(new PrintObject(secondCut[10], 675, 1, false, "PF1"));
            //
            parameters.Add(new PrintObject("Comments: ", 21, 10, true, "PF1"));
            parameters.Add(new PrintObject(100, 5, 430, 25, false));
            //Added operator signoff for unit removal; jp 3/5/2021
            //Changed signoff to Wafer Prep; jp 10/24/2022
            parameters.Add(new PrintObject("Wafer Prep:", 550, 10, false, "PF1"));
            parameters.Add(new PrintObject(650, 5, 50, 25, false));
            //
            parameters.Add(new PrintObject("Copics Move", 735, 1, false, "PF5"));

            return parameters;
        }

        private static List<PrintObject> ReliefCutAdd(string[] preSinterReliefCut)
        {
            var parameters = new List<PrintObject>();
            //preSinterReliefCut[0] = PreSinter_WafersPerCut
            //preSinterReliefCut[1] = ReliefCut_BladeNumber
            //preSinterReliefCut[2] = ReliefCut_BladeWidth
            //preSinterReliefCut[3] = ReliefCut_Recipe

            parameters.Add(new PrintObject(10, 1, 800, 110, false));
            parameters.Add(new PrintObject("Pre Sinter Relief Cut", 11, 1, false, "PF4"));
            parameters.Add(new PrintObject("Blade Number: ", 150, 1, false, "PF1"));
            parameters.Add(new PrintObject(preSinterReliefCut[1], 250, 1, false, "PF1"));
            parameters.Add(new PrintObject("Wafers Per Cut: ", 400, 1, false, "PF1"));
            parameters.Add(new PrintObject(preSinterReliefCut[0], 500, 1, false, "PF1"));
            parameters.Add(new PrintObject("*" + preSinterReliefCut[1] + "*", 150, -1, true, "PF3"));
            parameters.Add(new PrintObject("Saw#: ", 425, 10, false, "PF1"));
            parameters.Add(new PrintObject(475, 5, 50, 25, false));
            parameters.Add(new PrintObject("Blade Width: ", 150, 1, true, "PF1"));
            parameters.Add(new PrintObject(preSinterReliefCut[2], 250, 1, false, "PF1"));
            parameters.Add(new PrintObject("Cut Program Name: ", 150, 1, true, "PF1"));
            parameters.Add(new PrintObject(preSinterReliefCut[3], 275, 1, false, "PF1"));
            parameters.Add(new PrintObject("*" + preSinterReliefCut[3] + "*", 250, 1, true, "PF3"));

            return parameters;
        }
        private static List<PrintObject> FirstCutAdd(string[] firstCut)
        {
            var parameters = new List<PrintObject>();
            //firstCut[0] = 1stCut_AnodeSizeX
            //firstCut[1] = 1stCut_AnodeSizeY
            //firstCut[2] = 1stCut_BladeGrit
            //firstCut[3] = 1stCut_BladeNumber
            //firstCut[4] = 1stCut_BladeWidth
            //firstCut[5] = 1stCut_Depth
            //firstCut[6] = 1stCut_DepthTolerance
            //firstCut[7] = 1stCut_KerfMax
            //firstCut[8] = 1stCut_KerfSize
            //firstCut[9] = 1stCut_PitchX
            //firstCut[10] = 1stCut_PitchY
            //firstCut[11] = 1stCut_Recipe
            //firstCut[12] = 1stCut_WafersPerCut

            parameters.Add(new PrintObject(10, 1, 800, 156, false));
            parameters.Add(new PrintObject("1st Cut", 11, 1, false, "PF4"));
            parameters.Add(new PrintObject("Blade Width(in): ", 11, 1, true, "PF1"));
            parameters.Add(new PrintObject(firstCut[4], 120, 1, false, "PF1"));
            parameters.Add(new PrintObject("Blade Kerf: ", 200, 1, false, "PF1"));
            parameters.Add(new PrintObject(firstCut[8], 280, 1, false, "PF1"));
            parameters.Add(new PrintObject("Kerf Max: ", 375, 1, false, "PF1"));
            parameters.Add(new PrintObject(firstCut[7], 440, 1, false, "PF1"));
            parameters.Add(new PrintObject("Blade Grit Size(um): ", 11, 1, true, "PF1"));
            parameters.Add(new PrintObject(firstCut[2], 140, 1, false, "PF1"));
            parameters.Add(new PrintObject("Cut Program Name: ", 200, 1, false, "PF1"));
            parameters.Add(new PrintObject(firstCut[11], 330, 1, false, "PF1"));
            parameters.Add(new PrintObject("Saw #: ", 688, 1, false, "PF1"));
            parameters.Add(new PrintObject(730, 1, 50, 25, false));
            parameters.Add(new PrintObject("Pitch X Direction(mm): ", 11, 1, true, "PF1"));
            parameters.Add(new PrintObject(firstCut[9], 155, 1, false, "PF1"));
            parameters.Add(new PrintObject("*" + firstCut[11] + "*", 250, 1, false, "PF3"));
            parameters.Add(new PrintObject("Anode Size X Direction(in): ", 11, 1, true, "PF1"));
            parameters.Add(new PrintObject(firstCut[0], 175, 1, false, "PF1"));
            parameters.Add(new PrintObject("Pitch Y Direction(mm): ", 11, 1, true, "PF1"));
            parameters.Add(new PrintObject(firstCut[10], 155, 1, false, "PF1"));
            parameters.Add(new PrintObject("Blade #: ", 290, 1, false, "PF1"));
            parameters.Add(new PrintObject(firstCut[3], 350, 1, false, "PF1"));
            parameters.Add(new PrintObject("Anode Size Y Direction(in): ", 11, 1, true, "PF1"));
            parameters.Add(new PrintObject(firstCut[1], 175, 1, false, "PF1"));
            parameters.Add(new PrintObject("*" + firstCut[3] + "*", 290, 1, false, "PF3"));
            parameters.Add(new PrintObject("Depth(in): ", 11, 1, true, "PF1"));
            parameters.Add(new PrintObject(firstCut[5] + " (±) " + firstCut[6], 100, 1, false, "PF1"));
            parameters.Add(new PrintObject("Wafers Per Cut: ", 495, 1, false, "PF1"));
            parameters.Add(new PrintObject(firstCut[12], 615, 1, false, "PF1"));

            return parameters;
        }
        private static List<PrintObject> SecondCutAdd(string[] secondCut)
        {
            var parameters = new List<PrintObject>();
            //secondCut[0] = 2ndCut_BladeGrit
            //secondCut[1] = 2ndCut_BladeNumber
            //secondCut[2] = 2ndCut_BladeWidth
            //secondCut[3] = 2ndCut_Depth
            //secondCut[4] = 2ndCut_DepthTolerance
            //secondCut[5] = 2ndCut_KerfMax
            //secondCut[6] = 2ndCut_KerfSize
            //secondCut[7] = 2ndCut_PitchX
            //secondCut[8] = 2ndCut_PitchY
            //secondCut[9] = 2ndCut_Recipe

            parameters.Add(new PrintObject(10, 1, 800, 130, false));
            parameters.Add(new PrintObject("2nd Cut", 11, 1, false, "PF4"));
            parameters.Add(new PrintObject("Blade Width(in): ", 11, 1, true, "PF1"));
            parameters.Add(new PrintObject(secondCut[2], 115, 1, false, "PF1"));
            parameters.Add(new PrintObject("Blade Kerf: ", 200, 1, false, "PF1"));
            parameters.Add(new PrintObject(secondCut[6], 275, 1, false, "PF1"));
            parameters.Add(new PrintObject("Kerf Max: ", 375, 1, false, "PF1"));
            parameters.Add(new PrintObject(secondCut[5], 440, 1, false, "PF1"));
            parameters.Add(new PrintObject("Blade Grit Size(um): ", 11, 1, true, "PF1"));
            parameters.Add(new PrintObject(secondCut[0], 140, 1, false, "PF1"));
            parameters.Add(new PrintObject("Cut Program Name: ", 210, 1, false, "PF1"));
            parameters.Add(new PrintObject(secondCut[9], 340, 1, false, "PF1"));
            parameters.Add(new PrintObject("Saw #: ", 650, 1, false, "PF1"));
            parameters.Add(new PrintObject(700, 1, 50, 25, false));
            parameters.Add(new PrintObject("Pitch X Direction(mm): ", 11, 1, true, "PF1"));
            parameters.Add(new PrintObject(secondCut[7], 150, 1, false, "PF1"));
            parameters.Add(new PrintObject("*" + secondCut[9] + "*", 250, 1, false, "PF3"));
            parameters.Add(new PrintObject("Pitch Y Direction(mm): ", 11, 1, true, "PF1"));
            parameters.Add(new PrintObject(secondCut[8], 150, 1, false, "PF1"));
            parameters.Add(new PrintObject("Blade #: ", 290, 5, false, "PF1"));
            parameters.Add(new PrintObject(secondCut[1], 350, 5, false, "PF1"));
            parameters.Add(new PrintObject("Cut Depth: ", 11, 1, true, "PF1"));
            parameters.Add(new PrintObject(secondCut[3] + " (±) " + secondCut[4], 85, 1, false, "PF1"));
            parameters.Add(new PrintObject("*" + secondCut[1] + "*", 290, 1, false, "PF3"));

            return parameters;
        }
        #endregion

        #region"No Parameters"
        private static List<PrintObject> LoadKebab()
        {
            var parameters = new List<PrintObject>();

            parameters.Add(new PrintObject(10, 1, 800, 35, false));
            parameters.Add(new PrintObject("Load Kebab", 11, 1, false, "PF4"));
            parameters.Add(new PrintObject(100, 5, 500, 25, false));
            parameters.Add(new PrintObject(615, 5, 50, 25, false));
            parameters.Add(new PrintObject(668, 5, 50, 25, false));
            parameters.Add(new PrintObject(721, 5, 30, 25, false));
            parameters.Add(new PrintObject(765, 5, 30, 25, false));

            return parameters;
        }
        private static List<PrintObject> Kebab()
        {
            var parameters = new List<PrintObject>();

            parameters.Add(new PrintObject(10, 1, 800, 35, false));
            parameters.Add(new PrintObject("Kebab#", 11, 1, false, "PF4"));
            parameters.Add(new PrintObject(100, 5, 500, 25, false));

            return parameters;
        }
        private static List<PrintObject> UnloadKebab()
        {
            var parameters = new List<PrintObject>();

            parameters.Add(new PrintObject(10, 1, 800, 45, false));
            parameters.Add(new PrintObject("Unload Kebab", 11, 1, false, "PF4"));
            parameters.Add(new PrintObject(615, 5, 50, 25, false));
            parameters.Add(new PrintObject(668, 5, 50, 25, false));
            parameters.Add(new PrintObject(721, 5, 30, 25, false));
            parameters.Add(new PrintObject(765, 5, 30, 25, false));
            parameters.Add(new PrintObject("Copics Move", 735, 10, true, "PF5"));

            return parameters;
        }
        private static List<PrintObject> UnloadKebabNoCopics()
        {
            var parameters = new List<PrintObject>();

            parameters.Add(new PrintObject(10, 1, 800, 35, false));
            parameters.Add(new PrintObject("Unload Kebab", 11, 1, false, "PF4"));
            parameters.Add(new PrintObject(615, 5, 50, 25, false));
            parameters.Add(new PrintObject(668, 5, 50, 25, false));
            parameters.Add(new PrintObject(721, 5, 30, 25, false));
            parameters.Add(new PrintObject(765, 5, 30, 25, false));

            return parameters;
        }
        #endregion

        #region"SemiFinished"
        private static List<PrintObject> MidFormAnneal(string[] midFormAnneal)
        {
            var parameters = new List<PrintObject>();
            //midFormAnneal[0] = Temperature
            //midFormAnneal[1] = TemperatureTolerance
            //midFormAnneal[2] = TimeTolerance
            //midFormAnneal[3] = Time

            parameters.Add(new PrintObject(10, 1, 800, 35, false));
            parameters.Add(new PrintObject("Mid Form Bake", 11, 1, false, "PF4"));
            parameters.Add(new PrintObject("Temperature(°C): ", 110, 1, false, "PF1"));
            parameters.Add(new PrintObject(midFormAnneal[0] + " (±) " + midFormAnneal[1], 217, 1, false, "PF1"));
            parameters.Add(new PrintObject("Time Out: ", 300, 10, false, "PF1"));
            parameters.Add(new PrintObject(375, 5, 75, 25, false));
            parameters.Add(new PrintObject(615, 5, 50, 25, false));
            parameters.Add(new PrintObject(668, 5, 50, 25, false));
            parameters.Add(new PrintObject(721, 5, 30, 25, false));
            parameters.Add(new PrintObject(765, 5, 30, 25, false));
            parameters.Add(new PrintObject("Time(min): ", 110, 1, true, "PF1"));
            parameters.Add(new PrintObject(midFormAnneal[3] + " (±) " + midFormAnneal[2], 180, 1, false, "PF1"));

            return parameters;
        }
        private static List<PrintObject> WetCapTest(string[] wetTest)
        {
            var parameters = new List<PrintObject>();
            //wetTest[0] = UnitsPerWafer
            //wetTest[1] = WetTestConductivity
            //wetTest[2] = WetTestConductivityTol

            parameters.Add(new PrintObject(10, 1, 800, 300, false));
            parameters.Add(new PrintObject("Wet Cap Test", 11, 1, false, "PF4"));
            parameters.Add(new PrintObject("Multiplier: ", 100, 1, false, "PF1"));
            parameters.Add(new PrintObject(wetTest[0], 175, 1, false, "PF1"));
            parameters.Add(new PrintObject("Conductivity(mS): ", 250, 1, false, "PF1"));
            parameters.Add(new PrintObject(wetTest[1] + " (±) " + wetTest[2], 375, 1, false, "PF1"));
            parameters.Add(new PrintObject(615, 5, 50, 25, false));
            parameters.Add(new PrintObject(668, 5, 50, 25, false));
            parameters.Add(new PrintObject(721, 5, 40, 25, false));
            parameters.Add(new PrintObject(765, 5, 40, 25, false));
            parameters.Add(new PrintObject("Wet Cap Tester Sticker", 150, 100, true, "PF2"));
            parameters.Add(new PrintObject("Wet Cap Tester Sticker", 500, 100, false, "PF2"));
            parameters.Add(new PrintObject("Comments: ", 21, 230, true, "PF1"));
            parameters.Add(new PrintObject(100, 230, 500, 25, false));

            return parameters;
        }
        private static List<PrintObject> WetCapRinse(string[] rinse)
        {
            var parameters = new List<PrintObject>();
            //rinse[0] = ConductivityMax
            //rinse[1] = TimeMinimum
            //rinse[2] = Temperature
            //rinse[3] = TemperatureTolerance

            parameters.Add(new PrintObject(10, 1, 800, 35, false));
            parameters.Add(new PrintObject("Wet CapRinse", 11, 1, false, "PF4"));
            parameters.Add(new PrintObject("Temperature(°C): ", 110, 1, false, "PF1"));
            parameters.Add(new PrintObject(rinse[2] + " (±) " + rinse[3], 217, 1, false, "PF1"));
            parameters.Add(new PrintObject("Time(sec): ", 290, 1, false, "PF1"));
            parameters.Add(new PrintObject(rinse[1] + " minimum", 360, 1, false, "PF1"));
            parameters.Add(new PrintObject(615, 5, 50, 25, false));
            parameters.Add(new PrintObject(668, 5, 50, 25, false));
            parameters.Add(new PrintObject(721, 5, 30, 25, false));
            parameters.Add(new PrintObject(765, 5, 30, 25, false));

            return parameters;
        }
        private static List<PrintObject> PelletWash(string[] pelletWash)
        {
            var parameters = new List<PrintObject>();
            //pelletWash[0] = Solution
            //pelletWash[1] = BakerSteam
            //pelletWash[2] = TimeMinimum

            parameters.Add(new PrintObject(10, 1, 800, 36, false));
            parameters.Add(new PrintObject("Pellet Wash", 11, 1, false, "PF4"));
            parameters.Add(new PrintObject("Solution: ", 110, 1, false, "PF1"));
            parameters.Add(new PrintObject(pelletWash[0], 175, 1, false, "PF1"));
            parameters.Add(new PrintObject("% Baker Steam: ", 325, 1, false, "PF1"));
            parameters.Add(new PrintObject(pelletWash[1], 425, 1, false, "PF1"));
            parameters.Add(new PrintObject(615, 5, 50, 25, false));
            parameters.Add(new PrintObject(668, 5, 50, 25, false));
            parameters.Add(new PrintObject(721, 5, 30, 25, false));
            parameters.Add(new PrintObject(765, 5, 30, 25, false));
            parameters.Add(new PrintObject("Time(min): ", 110, 1, true, "PF1"));
            parameters.Add(new PrintObject(pelletWash[2] + " minimum", 185, 1, false, "PF1"));

            return parameters;
        }
        private static List<PrintObject> HVP(string[] hvp)
        {
            var parameters = new List<PrintObject>();
            //hvp[0] = HVP_Mass1
            //hvp[1] = HVP_Mass2
            //hvp[2] = HVP_MassTol
            //hvp[3] = HVP_Thickness
            //hvp[4] = HVP_ThicknessTol
            //hvp[5] = HVPpreDry_Temp
            //hvp[6] = HVPpreDry_TempTol
            //hvp[7] = HVPpreDry_minTime 

            parameters.Add(new PrintObject(10, 1, 800, 90, false));
            parameters.Add(new PrintObject("Insulator Layer", 11, 1, false, "PF4"));
            parameters.Add(new PrintObject("PreDry Temperature(°C):", 120, 1, false, "PF1"));
            parameters.Add(new PrintObject(hvp[5] + " (±) " + hvp[6], 270, 1, false, "PF1"));
            parameters.Add(new PrintObject("Mass(g): ", 350, 1, false, "PF1"));
            parameters.Add(new PrintObject("Layer 1: ", 410, 1, false, "PF1"));
            parameters.Add(new PrintObject(hvp[0] + " (±) " + hvp[2], 470, 1, false, "PF1"));
            parameters.Add(new PrintObject(615, 5, 50, 25, false));
            parameters.Add(new PrintObject(668, 5, 50, 25, false));
            parameters.Add(new PrintObject(721, 5, 30, 25, false));
            parameters.Add(new PrintObject(765, 5, 30, 25, false));
            parameters.Add(new PrintObject("Time(min): ", 120, 1, true, "PF1"));
            parameters.Add(new PrintObject(hvp[7], 185, 1, false, "PF1"));
            parameters.Add(new PrintObject("Layer 2: ", 410, 1, false, "PF1"));
            parameters.Add(new PrintObject(hvp[1] + " (±) " + hvp[2], 470, 1, false, "PF1"));
            parameters.Add(new PrintObject("Comments: ", 21, 20, true, "PF2"));
            parameters.Add(new PrintObject(100, 20, 400, 25, false));
            parameters.Add(new PrintObject("Thickness(in): ", 350, 1, false, "PF1"));
            parameters.Add(new PrintObject(hvp[3] + " (±) " + hvp[4], 440, 1, false, "PF1"));

            return parameters;

        }
        private static List<PrintObject> HVPCure(string[] hvpCure)
        {
            var parameters = new List<PrintObject>();
            //hvpCure[0] = Temperature
            //hvpCure[1] = TemperatureTolerance
            //hvpCure[2] = Time
            //hvpCure[3] = TimeIncMin
            //hvpCure[4] = TimeIncMax

            parameters.Add(new PrintObject(10, 1, 800, 35, false));
            parameters.Add(new PrintObject("Insulator Layer Cure", 11, 1, false, "PF4"));
            parameters.Add(new PrintObject("Temperature(°C): ", 150, 1, false, "PF1"));
            parameters.Add(new PrintObject(hvpCure[0] + " (±) " + hvpCure[1], 262, 1, false, "PF1"));
            parameters.Add(new PrintObject("Time(min): ", 350, 1, false, "PF1"));
            parameters.Add(new PrintObject(hvpCure[2] + " (+) " + hvpCure[4] + " (-) " + hvpCure[3], 420, 1, false, "PF1"));
            parameters.Add(new PrintObject(615, 5, 50, 25, false));
            parameters.Add(new PrintObject(668, 5, 50, 25, false));
            parameters.Add(new PrintObject(721, 5, 30, 25, false));
            parameters.Add(new PrintObject(765, 5, 30, 25, false));

            return parameters;
        }
        private static List<PrintObject> AffixTapes()
        {
            var parameters = new List<PrintObject>();

            parameters.Add(new PrintObject(10, 1, 800, 45, false));
            parameters.Add(new PrintObject("Affix Tapes", 11, 1, false, "PF4"));
            parameters.Add(new PrintObject(615, 5, 50, 25, false));
            parameters.Add(new PrintObject(668, 5, 50, 25, false));
            parameters.Add(new PrintObject(721, 5, 30, 25, false));
            parameters.Add(new PrintObject(765, 5, 30, 25, false));
            parameters.Add(new PrintObject("Copics Move", 735, 10, true, "PF5"));

            return parameters;
        }

        private static List<PrintObject> KebabCS(string[] schedule)
        {
            var parameters = new List<PrintObject>();
            //schedule[0] = CoatingSchedule

            parameters.Add(new PrintObject(10, 1, 800, 35, false));
            parameters.Add(new PrintObject("Kebab#", 11, 1, false, "PF4"));
            parameters.Add(new PrintObject(90, 5, 500, 25, false));
            parameters.Add(new PrintObject("Coating Schedule:", 600, 1, false, "PF2"));
            parameters.Add(new PrintObject(schedule[0], 725, 1, false, "PF1"));

            return parameters;
        }
        private static List<PrintObject> ConditionsHeader(string[] proSteps)
        {
            var parameters = new List<PrintObject>();
            int SolutionsCount = Convert.ToInt32(proSteps[99]) + 2;
            //box for ConditionsHeader; 6/7/2021-jp
            //add Baker5 (CnvSpeed conditions header; 7/10/2023-jp
            if (SolutionsCount == 6)
            {
                parameters.Add(new PrintObject(10, 1, 800, 145, false));
            }
            else
            {
                parameters.Add(new PrintObject(10, 1, 800, 130, false));
            }

            parameters.Add(new PrintObject("Pyrolysis Oven", 125, 1, false, "PF4"));
            parameters.Add(new PrintObject("Tank Solution", 313, 1, false, "PF4"));
            parameters.Add(new PrintObject("SpecificGravity", 460, 1, false, "PF4"));
            parameters.Add(new PrintObject("Temperature(°C)", 602, 1, false, "PF4"));
            parameters.Add(new PrintObject("pH range", 740, 1, false, "PF4"));
            parameters.Add(new PrintObject("CnvSpeed: ", 20, 1, true, "PF2"));
            parameters.Add(new PrintObject(proSteps[52] + " ± " + proSteps[53], 90, 1, false, "PF1"));
            parameters.Add(new PrintObject("Belt Speed: ", 145, 1, false, "PF2"));
            parameters.Add(new PrintObject(proSteps[6] + " ± " + proSteps[7], 218, 1, false, "PF1"));
            parameters.Add(new PrintObject(proSteps[10], 338, 1, false, "PF2"));
            parameters.Add(new PrintObject(proSteps[13] + " ± " + proSteps[11], 476, 1, false, "PF1"));
            parameters.Add(new PrintObject(proSteps[14] + " ± " + proSteps[15], 632, 1, false, "PF1"));
            parameters.Add(new PrintObject(proSteps[16] + " - " + proSteps[12], 740, 1, false, "PF1"));
            parameters.Add(new PrintObject("Zone1 Temperature(°C): ", 67, 1, true, "PF2"));
            parameters.Add(new PrintObject(proSteps[0] + " ± " + proSteps[1], 218, 1, false, "PF1"));
            parameters.Add(new PrintObject(proSteps[17], 338, 1, false, "PF2"));
            parameters.Add(new PrintObject(proSteps[20] + " ± " + proSteps[18], 476, 1, false, "PF1"));
            parameters.Add(new PrintObject(proSteps[21] + " ± " + proSteps[22], 632, 1, false, "PF1"));
            parameters.Add(new PrintObject(proSteps[23] + " - " + proSteps[19], 740, 1, false, "PF1"));
            parameters.Add(new PrintObject("Zone2 Temperature(°C): ", 67, 1, true, "PF2"));
            parameters.Add(new PrintObject(proSteps[2] + " ± " + proSteps[3], 218, 1, false, "PF1"));
            parameters.Add(new PrintObject(proSteps[24], 338, 1, false, "PF2"));
            parameters.Add(new PrintObject(proSteps[27] + " ± " + proSteps[25], 476, 1, false, "PF1"));
            parameters.Add(new PrintObject(proSteps[28] + " ± " + proSteps[29], 632, 1, false, "PF1"));
            parameters.Add(new PrintObject(proSteps[30] + " - " + proSteps[26], 740, 1, false, "PF1"));
            parameters.Add(new PrintObject("Pyrolysis Temperature(°C): ", 49, 1, true, "PF2"));
            parameters.Add(new PrintObject(proSteps[4] + " ± " + proSteps[5], 218, 1, false, "PF1"));
            parameters.Add(new PrintObject(proSteps[31], 338, 1, false, "PF2"));
            parameters.Add(new PrintObject(proSteps[34] + " ± " + proSteps[32], 476, 1, false, "PF1"));
            parameters.Add(new PrintObject(proSteps[35] + " ± " + proSteps[36], 632, 1, false, "PF1"));
            parameters.Add(new PrintObject(proSteps[37] + " - " + proSteps[33], 740, 1, false, "PF1"));
            parameters.Add(new PrintObject("Superheater Temperature(°C): ", 30, 1, true, "PF2"));
            parameters.Add(new PrintObject(proSteps[8] + " ± " + proSteps[9], 218, 1, false, "PF1"));
            parameters.Add(new PrintObject(proSteps[38], 338, 1, false, "PF2"));
            parameters.Add(new PrintObject(proSteps[41] + " ± " + proSteps[39], 476, 1, false, "PF1"));
            parameters.Add(new PrintObject(proSteps[42] + " ± " + proSteps[43], 632, 1, false, "PF1"));
            parameters.Add(new PrintObject(proSteps[44] + " - " + proSteps[40], 740, 1, false, "PF1"));
            //added optinal extension for 6 solution coating schedule; 6/7/2021-jp
            if (SolutionsCount == 6)
            {
                parameters.Add(new PrintObject(proSteps[45], 338, 1, true, "PF2"));
                parameters.Add(new PrintObject(proSteps[48] + " ± " + proSteps[46], 476, 1, false, "PF1"));
                parameters.Add(new PrintObject(proSteps[49] + " ± " + proSteps[50], 632, 1, false, "PF1"));
                parameters.Add(new PrintObject(proSteps[51] + " - " + proSteps[47], 743, 1, false, "PF1"));
            }
            return parameters;

        }
        private static List<PrintObject> CoatingPrep(string[] prep)
        {
            var parameters = new List<PrintObject>();
            //prep[0] = Soaktime
            //prep[1] = Solution

            parameters.Add(new PrintObject(10, 1, 800, 35, false));
            parameters.Add(new PrintObject("Coating Prep", 11, 1, false, "PF4"));
            parameters.Add(new PrintObject("Solution: ", 130, 1, false, "PF1"));
            parameters.Add(new PrintObject(prep[1], 195, 1, false, "PF1"));
            parameters.Add(new PrintObject("Soak Time(min): ", 350, 1, false, "PF1"));
            parameters.Add(new PrintObject(prep[0] + " minimum", 460, 1, false, "PF1"));
            parameters.Add(new PrintObject(615, 5, 50, 25, false));
            parameters.Add(new PrintObject(668, 5, 50, 25, false));
            parameters.Add(new PrintObject(721, 5, 30, 25, false));
            parameters.Add(new PrintObject(765, 5, 30, 25, false));

            return parameters;
        }
        private static List<PrintObject> DepoWith3(string[] depoW3)
        {
            var parameters = new List<PrintObject>();
            //depoW3[0] = Depo Name
            //depoW3[0] = line 1
            //depoW3[0] = line 2
            //depoW3[0] = line 3


            parameters.Add(new PrintObject(10, 1, 800, 90, false));
            parameters.Add(new PrintObject(depoW3[0], 11, 1, false, "PF4"));
            parameters.Add(new PrintObject(depoW3[1], 150, 5, false, "PF6"));
            parameters.Add(new PrintObject(615, 3, 50, 25, false));
            parameters.Add(new PrintObject(668, 3, 50, 25, false));
            parameters.Add(new PrintObject(721, 3, 30, 25, false));
            parameters.Add(new PrintObject(depoW3[2], 150, 15, true, "PF6"));
            parameters.Add(new PrintObject(615, 11, 50, 25, false));
            parameters.Add(new PrintObject(668, 11, 50, 25, false));
            parameters.Add(new PrintObject(depoW3[3], 150, 25, true, "PF6"));
            parameters.Add(new PrintObject(615, 19, 50, 25, false));
            parameters.Add(new PrintObject(668, 19, 50, 25, false));
            parameters.Add(new PrintObject(765, 19, 30, 25, false));

            return parameters;
        }
        private static List<PrintObject> DepoWith4(string[] depoW4)
        {
            var parameters = new List<PrintObject>();
            //depoW4[0] = Depo Name
            //depoW4[1] = line 1
            //depoW4[2] = line 2
            //depoW4[3] = line 3
            //depoW4[4] = line 4

            parameters.Add(new PrintObject(10, 1, 800, 115, false));
            parameters.Add(new PrintObject(depoW4[0], 11, 1, false, "PF4"));
            parameters.Add(new PrintObject(depoW4[1], 150, 5, false, "PF6"));
            parameters.Add(new PrintObject(615, 3, 50, 25, false));
            parameters.Add(new PrintObject(668, 3, 50, 25, false));
            parameters.Add(new PrintObject(721, 3, 30, 25, false));
            parameters.Add(new PrintObject(depoW4[2], 150, 15, true, "PF6"));
            parameters.Add(new PrintObject(615, 11, 50, 25, false));
            parameters.Add(new PrintObject(668, 11, 50, 25, false));
            parameters.Add(new PrintObject(depoW4[3], 150, 25, true, "PF6"));
            parameters.Add(new PrintObject(615, 19, 50, 25, false));
            parameters.Add(new PrintObject(668, 19, 50, 25, false));
            parameters.Add(new PrintObject(depoW4[4], 150, 35, true, "PF6"));
            parameters.Add(new PrintObject(615, 27, 50, 25, false));
            parameters.Add(new PrintObject(668, 27, 50, 25, false));
            parameters.Add(new PrintObject(765, 27, 30, 25, false));

            return parameters;
        }
        private static List<PrintObject> DepoWith5(string[] depoW5)
        {
            var parameters = new List<PrintObject>();
            //depoW5[0] = Depo Name
            //depoW5[1] = line 1
            //depoW5[2] = line 2
            //depoW5[3] = line 3
            //depoW5[4] = line 4
            //depoW5[5] = line 5

            parameters.Add(new PrintObject(10, 1, 800, 145, false));
            parameters.Add(new PrintObject(depoW5[0], 11, 1, false, "PF4"));
            parameters.Add(new PrintObject(depoW5[1], 150, 5, false, "PF6"));
            parameters.Add(new PrintObject(615, 3, 50, 25, false));
            parameters.Add(new PrintObject(668, 3, 50, 25, false));
            parameters.Add(new PrintObject(721, 3, 30, 25, false));
            parameters.Add(new PrintObject(depoW5[2], 150, 15, true, "PF6"));
            parameters.Add(new PrintObject(615, 11, 50, 25, false));
            parameters.Add(new PrintObject(668, 11, 50, 25, false));
            parameters.Add(new PrintObject(depoW5[3], 150, 25, true, "PF6"));
            parameters.Add(new PrintObject(615, 19, 50, 25, false));
            parameters.Add(new PrintObject(668, 19, 50, 25, false));
            parameters.Add(new PrintObject(depoW5[4], 150, 35, true, "PF6"));
            parameters.Add(new PrintObject(615, 27, 50, 25, false));
            parameters.Add(new PrintObject(668, 27, 50, 25, false));
            parameters.Add(new PrintObject(depoW5[5], 150, 45, true, "PF6"));
            parameters.Add(new PrintObject(615, 35, 50, 25, false));
            parameters.Add(new PrintObject(668, 35, 50, 25, false));
            parameters.Add(new PrintObject(765, 35, 30, 25, false));

            return parameters;
        }
        private static List<PrintObject> DepoWith6(string[] depoW6)
        {
            var parameters = new List<PrintObject>();
            //depoW6[0] = Depo Name
            //depoW6[1] = line 1
            //depoW6[2] = line 2
            //depoW6[3] = line 3
            //depoW6[4] = line 4
            //depoW6[5] = line 5
            //depoW6[6] = line 6

            parameters.Add(new PrintObject(10, 1, 800, 173, false));
            parameters.Add(new PrintObject(depoW6[0], 11, 1, false, "PF4"));
            parameters.Add(new PrintObject(depoW6[1], 150, 5, false, "PF6"));
            parameters.Add(new PrintObject(615, 3, 50, 25, false));
            parameters.Add(new PrintObject(668, 3, 50, 25, false));
            parameters.Add(new PrintObject(721, 3, 30, 25, false));
            parameters.Add(new PrintObject(depoW6[2], 150, 15, true, "PF6"));
            parameters.Add(new PrintObject(615, 11, 50, 25, false));
            parameters.Add(new PrintObject(668, 11, 50, 25, false));
            parameters.Add(new PrintObject(depoW6[3], 150, 25, true, "PF6"));
            parameters.Add(new PrintObject(615, 19, 50, 25, false));
            parameters.Add(new PrintObject(668, 19, 50, 25, false));
            parameters.Add(new PrintObject(depoW6[4], 150, 35, true, "PF6"));
            parameters.Add(new PrintObject(615, 27, 50, 25, false));
            parameters.Add(new PrintObject(668, 27, 50, 25, false));
            parameters.Add(new PrintObject(depoW6[5], 150, 45, true, "PF6"));
            parameters.Add(new PrintObject(615, 35, 50, 25, false));
            parameters.Add(new PrintObject(668, 35, 50, 25, false));
            parameters.Add(new PrintObject(depoW6[6], 150, 55, true, "PF6"));
            parameters.Add(new PrintObject(615, 43, 50, 25, false));
            parameters.Add(new PrintObject(668, 43, 50, 25, false));
            parameters.Add(new PrintObject(765, 43, 30, 25, false));

            return parameters;
        }
        private static List<PrintObject> RemoveTapes(string[] delay)
        {
            var parameters = new List<PrintObject>();
            //delay[0] = "PostCoatingDelay"

            parameters.Add(new PrintObject(10, 1, 800, 35, false));
            parameters.Add(new PrintObject("Remove Tapes", 11, 1, false, "PF4"));
            parameters.Add(new PrintObject(delay[0], 125, 1, false, "PF1"));
            if (delay[0] == "2hr post-coat delay required")
            {
                parameters.Add(new PrintObject("Ready Time: ", 310, 10, false, "PF1"));
                parameters.Add(new PrintObject(405, 5, 50, 25, false));
                parameters.Add(new PrintObject(465, 5, 50, 25, false));
                parameters.Add(new PrintObject(520, 5, 50, 25, false));

            }
            parameters.Add(new PrintObject(615, 5, 50, 25, false));
            parameters.Add(new PrintObject(668, 5, 50, 25, false));
            parameters.Add(new PrintObject(721, 5, 30, 25, false));
            parameters.Add(new PrintObject(765, 5, 30, 25, false));

            return parameters;
        }
        private static List<PrintObject> BakeOut(string[] bake)     //include conditional OR for variance in BakeOut, CarbonCure compression; jp-4/8/2021
        {
            var parameters = new List<PrintObject>();
            //bake[0] = CompressionCure
            //bake[1] = Temperature
            //bake[2] = TemperatureTolerance
            //bake[3] = TimeTolerance
            //bake[4] = Time

            if ((bake[0] == "Compression not required") || (bake[0] == "Carbon compression required") || (bake[0] == "Carbon inverted compression"))
            {
                parameters.Add(new PrintObject(10, 1, 800, 36, false));
                parameters.Add(new PrintObject("Bake Out", 11, 1, false, "PF4"));
                parameters.Add(new PrintObject("Temperature(°C): ", 125, 1, false, "PF1"));
                parameters.Add(new PrintObject(bake[1] + " (±) " + bake[2], 230, 1, false, "PF1"));
                parameters.Add(new PrintObject("Time Out: ", 320, 10, false, "PF1"));
                parameters.Add(new PrintObject(390, 5, 50, 25, false));
                parameters.Add(new PrintObject("Compression not required", 450, 10, false, "PF1"));     
                parameters.Add(new PrintObject(615, 5, 50, 25, false));
                parameters.Add(new PrintObject(668, 5, 50, 25, false));
                parameters.Add(new PrintObject(721, 5, 30, 25, false));
                parameters.Add(new PrintObject(765, 5, 30, 25, false));
                parameters.Add(new PrintObject("Time(min): ", 125, 1, true, "PF1"));
                parameters.Add(new PrintObject(bake[3] + " (±) " + bake[4], 230, 1, false, "PF1"));
            }
            else if (bake[0] == "Inverted compression required")        //special case because of formatting on ticket
            {
                parameters.Add(new PrintObject(10, 1, 800, 65, false));
                parameters.Add(new PrintObject("Bake Out", 11, 1, false, "PF4"));
                parameters.Add(new PrintObject("Temperature(°C): ", 125, 1, false, "PF1"));
                parameters.Add(new PrintObject(bake[1] + " (±) " + bake[2], 230, 1, false, "PF1"));
                parameters.Add(new PrintObject("Time Out: ", 320, 10, false, "PF1"));
                parameters.Add(new PrintObject(390, 5, 50, 25, false));
                parameters.Add(new PrintObject("Inverted compression", 470, 10, false, "PF1"));
                parameters.Add(new PrintObject("required", 470, 25, false, "PF1"));
                parameters.Add(new PrintObject(615, 5, 50, 25, false));
                parameters.Add(new PrintObject(668, 5, 50, 25, false));
                parameters.Add(new PrintObject(721, 5, 30, 25, false));
                parameters.Add(new PrintObject(765, 5, 30, 25, false));
                parameters.Add(new PrintObject("Time(min): ", 125, 1, true, "PF1"));
                parameters.Add(new PrintObject(bake[3] + " (±) " + bake[4], 230, 1, false, "PF1"));
                parameters.Add(new PrintObject("Fixture#: ", 320, 20, false, "PF1"));
                parameters.Add(new PrintObject(390, 15, 60, 25, false));

            }
            else
            {
                parameters.Add(new PrintObject(10, 1, 800, 65, false));
                parameters.Add(new PrintObject("Bake Out", 11, 1, false, "PF4"));
                parameters.Add(new PrintObject("Temperature(°C): ", 125, 1, false, "PF1"));
                parameters.Add(new PrintObject(bake[1] + " (±) " + bake[2], 230, 1, false, "PF1"));
                parameters.Add(new PrintObject("Time Out: ", 320, 10, false, "PF1"));
                parameters.Add(new PrintObject(390, 5, 50, 25, false));
                parameters.Add(new PrintObject(bake[0], 450, 1, false, "PF1"));
                parameters.Add(new PrintObject(615, 5, 50, 25, false));
                parameters.Add(new PrintObject(668, 5, 50, 25, false));
                parameters.Add(new PrintObject(721, 5, 30, 25, false));
                parameters.Add(new PrintObject(765, 5, 30, 25, false));
                parameters.Add(new PrintObject("Time(min): ", 125, 1, true, "PF1"));
                parameters.Add(new PrintObject(bake[3] + " (±) " + bake[4], 230, 1, false, "PF1"));
                parameters.Add(new PrintObject("Fixture#: ", 320, 20, false, "PF1"));
                parameters.Add(new PrintObject(390, 15, 60, 25, false));

            }

            return parameters;
        }

        private static List<PrintObject> Heal(string[] heal, string stepHandle)
        {
            var parameters = new List<PrintObject>();
            //heal[0] = Heal_Voltage
            //heal[1] = Heal_Conductivity
            //heal[2] = Heal_ConductivityTol
            //heal[3] = Heal_SoakTime
            //heal[4] = Heal_Electrolyte
            //heal[5] = Heal_Ramp
            //heal[6] = "NONE" unless HPG then = GlycolConcentration
            //heal[7] = Temperature for HPG only
            //heal[8] = TemperatureTolerance for HPG only

            if ((heal[6] == "NONE") || (heal[6] == null))
            {
                parameters.Add(new PrintObject(10, 1, 800, 70, false));
                parameters.Add(new PrintObject(stepHandle, 11, 1, false, "PF4"));
                parameters.Add(new PrintObject("Voltage(V): ", 150, 1, false, "PF1"));
                parameters.Add(new PrintObject(heal[0], 220, 1, false, "PF1"));
                parameters.Add(new PrintObject("Time(min): ", 278, 1, false, "PF1"));
                parameters.Add(new PrintObject(heal[3], 350, 1, false, "PF1"));
                parameters.Add(new PrintObject("Bath#: ", 430, 5, false, "PF1"));
                parameters.Add(new PrintObject(475, 5, 50, 25, false));
                parameters.Add(new PrintObject(615, 5, 50, 25, false));
                parameters.Add(new PrintObject(668, 5, 50, 25, false));
                parameters.Add(new PrintObject(721, 5, 30, 25, false));
                parameters.Add(new PrintObject(765, 5, 30, 25, false));
                parameters.Add(new PrintObject(heal[4], 11, 1, true, "PF1"));
                parameters.Add(new PrintObject("Conductivity(µS): ", 150, 1, false, "PF1"));
                parameters.Add(new PrintObject(heal[1] + " (±) " + heal[2], 255, 1, false, "PF1"));
                parameters.Add(new PrintObject("Final Current: ", 385, 15, false, "PF1"));
                parameters.Add(new PrintObject(475, 15, 50, 25, false));
                parameters.Add(new PrintObject("#Wafers: ", 540, 15, false, "PF1"));
                parameters.Add(new PrintObject(600, 15, 50, 25, false));
                parameters.Add(new PrintObject("Ramp: ", 150, 1, true, "PF1"));
                parameters.Add(new PrintObject(heal[5], 190, 1, false, "PF1"));
            }
            else
            {
                parameters.Add(new PrintObject(10, 1, 800, 80, false));
                parameters.Add(new PrintObject(stepHandle, 11, 1, false, "PF4"));
                parameters.Add(new PrintObject("Voltage(V): ", 150, 1, false, "PF1"));
                parameters.Add(new PrintObject(heal[0], 220, 1, false, "PF1"));
                parameters.Add(new PrintObject("Time(min): ", 278, 1, false, "PF1"));
                parameters.Add(new PrintObject(heal[3], 350, 1, false, "PF1"));
                parameters.Add(new PrintObject("Bath#: ", 430, 5, false, "PF1"));
                parameters.Add(new PrintObject(475, 5, 50, 25, false));
                parameters.Add(new PrintObject(615, 5, 50, 25, false));
                parameters.Add(new PrintObject(668, 5, 50, 25, false));
                parameters.Add(new PrintObject(721, 5, 30, 25, false));
                parameters.Add(new PrintObject(765, 5, 30, 25, false));
                parameters.Add(new PrintObject(heal[4], 11, 1, true, "PF1"));
                parameters.Add(new PrintObject("Conductivity(µS): ", 150, 1, false, "PF1"));
                parameters.Add(new PrintObject(heal[1] + " (±) " + heal[2], 255, 1, false, "PF1"));
                parameters.Add(new PrintObject("Final Current: ", 385, 15, false, "PF1"));
                parameters.Add(new PrintObject(475, 15, 50, 25, false));
                parameters.Add(new PrintObject("#Wafers: ", 540, 15, false, "PF1"));
                parameters.Add(new PrintObject(600, 15, 50, 25, false));
                parameters.Add(new PrintObject("Ramp: ", 150, 1, true, "PF1"));
                parameters.Add(new PrintObject(heal[5], 190, 1, false, "PF1"));
                parameters.Add(new PrintObject("Temperature(°C): ", 150, 1, true, "PF1"));
                parameters.Add(new PrintObject(heal[7] + " (±) " + heal[8], 260, 1, false, "PF1"));
                parameters.Add(new PrintObject("%Glycol: ", 350, 1, false, "PF1"));
                parameters.Add(new PrintObject(heal[6], 410, 1, false, "PF1"));
            }

            return parameters;

        }
        private static List<PrintObject> StreetClean(string[] streetClean, string stepHandle)
        {
            var parameters = new List<PrintObject>();
            //streetClean[0] = TimeMaximum
            //streetClean[1] = TimeMinimum
            //streetClean[2] = Solution

            parameters.Add(new PrintObject(10, 1, 800, 35, false));
            parameters.Add(new PrintObject("Street Clean", 11, 1, false, "PF4"));
            parameters.Add(new PrintObject("Solution: ", 90, 1, false, "PF1"));
            parameters.Add(new PrintObject(streetClean[2], 150, 1, false, "PF1"));
            parameters.Add(new PrintObject("Time(min): ", 285, 1, false, "PF1"));
            parameters.Add(new PrintObject(streetClean[1] + " minimum", 355, 1, false, "PF1"));
            parameters.Add(new PrintObject("Time(min): ", 450, 1, false, "PF1"));
            parameters.Add(new PrintObject(streetClean[0] + " maximum", 520, 1, false, "PF1"));
            parameters.Add(new PrintObject(615, 5, 50, 25, false));
            parameters.Add(new PrintObject(668, 5, 50, 25, false));
            parameters.Add(new PrintObject(721, 5, 30, 25, false));
            parameters.Add(new PrintObject(765, 5, 30, 25, false));

            return parameters;
        }
        private static List<PrintObject> Dry(string[] dry, string stepHandle)
        {
            var parameters = new List<PrintObject>();
            //dry[0] = Temperature
            //dry[1] = TemperatureTolerance
            //dry[2] = TimeTolerance
            //dry[3] = Time
            if (stepHandle == "Dry_Cut") { stepHandle = "PreCarbonDry"; }
            parameters.Add(new PrintObject(10, 1, 800, 34, false));
            parameters.Add(new PrintObject(stepHandle, 11, 1, false, "PF4"));
            parameters.Add(new PrintObject("Temperature(°C): ", 150, 1, false, "PF1"));
            parameters.Add(new PrintObject(dry[0] + " (±) " + dry[1], 262, 1, false, "PF1"));
            parameters.Add(new PrintObject("Time(min): ", 350, 1, false, "PF1"));
            parameters.Add(new PrintObject(dry[3] + " (±) " + dry[2], 420, 1, false, "PF1"));
            parameters.Add(new PrintObject(615, 5, 50, 25, false));
            parameters.Add(new PrintObject(668, 5, 50, 25, false));
            parameters.Add(new PrintObject(721, 5, 30, 25, false));
            parameters.Add(new PrintObject(765, 5, 30, 25, false));

            return parameters;
        }
        private static List<PrintObject> Rinse(string[] rinse, string stepHandle)
        {
            var parameters = new List<PrintObject>();
            //rinse[0] = ConductivityMax
            //rinse[1] = TimeMinimum
            //rinse[2] = Temperature
            //rinse[3] = TemperatureTolerance

            parameters.Add(new PrintObject(10, 1, 800, 35, false));
            parameters.Add(new PrintObject("Rinse", 11, 1, false, "PF4"));
            parameters.Add(new PrintObject("Temperature(°C): ", 75, 1, false, "PF1"));
            parameters.Add(new PrintObject(rinse[2] + " (±) " + rinse[3], 185, 1, false, "PF1"));
            parameters.Add(new PrintObject("Time(min): ", 250, 1, false, "PF1"));
            parameters.Add(new PrintObject(rinse[1] + " minimum", 325, 1, false, "PF1"));
            if (rinse[0] != null)
            {
                parameters.Add(new PrintObject("Conductivity(µS): ", 410, 1, false, "PF1"));
                parameters.Add(new PrintObject(rinse[0] + " maximum", 520, 1, false, "PF1"));
            }
            parameters.Add(new PrintObject(615, 5, 50, 25, false));
            parameters.Add(new PrintObject(668, 5, 50, 25, false));
            parameters.Add(new PrintObject(721, 5, 30, 25, false));
            parameters.Add(new PrintObject(765, 5, 30, 25, false));

            return parameters;
        }
        private static List<PrintObject> Form(string[] formation, string stepHandle)
        {
            var parameters = new List<PrintObject>();
            //formation[0] = Form_Voltage
            //formation[1] = Form_CurrentLimit_Wafer
            //formation[2] = Form_SoakTime
            //formation[3] = Form_Electrolyte
            //formation[4] = GlycolConcentration
            //formation[5] = GlycolConcentrationTol
            //formation[6] = Conductivity
            //formation[7] = ConductivityTol
            //formation[8] = Temperature
            //formation[9] = TemperatureTol
            bool preWC = false;
            if (stepHandle.Length == 6) { 
                string holder = stepHandle.Substring(stepHandle.Length - 1, 1);
                int test = Convert.ToInt32(holder);
                if (test < 3) { preWC = true; }
            }
            parameters.Add(new PrintObject(10, 1, 800, 100, false));
            parameters.Add(new PrintObject(stepHandle, 11, 1, false, "PF4"));
            parameters.Add(new PrintObject("Voltage(V): ", 100, 1, false, "PF1"));
            if (preWC)
            {
                parameters.Add(new PrintObject(formation[0], 167, 1, false, "PF1"));
            }
            parameters.Add(new PrintObject("Electrolyte: ", 230, 1, false, "PF1"));
            parameters.Add(new PrintObject(formation[3], 305, 1, false, "PF1"));
            parameters.Add(new PrintObject("Soak Time(min): ", 450, 1, false, "PF1"));
            parameters.Add(new PrintObject(formation[2], 550, 1, false, "PF1"));           
            parameters.Add(new PrintObject(615, 5, 50, 25, false));
            parameters.Add(new PrintObject(668, 5, 50, 25, false));
            parameters.Add(new PrintObject(721, 5, 30, 25, false));
            parameters.Add(new PrintObject(765, 5, 30, 25, false));
            parameters.Add(new PrintObject("%Glycol: ", 65, 1, true, "PF1"));
            parameters.Add(new PrintObject(formation[4] + " (±) " + formation[5], 125, 1, false, "PF1"));
            parameters.Add(new PrintObject("Conductivity(µS): ", 230, 1, false, "PF1"));
            parameters.Add(new PrintObject(formation[6] + " (±) " + formation[7], 342, 1, false, "PF1"));
            parameters.Add(new PrintObject("Amps/Wafer: ", 450, 1, false, "PF1"));
            parameters.Add(new PrintObject(formation[1], 535, 1, false, "PF1"));
            parameters.Add(new PrintObject("Temperature(°C): ", 60, 1, true, "PF1"));
            parameters.Add(new PrintObject(formation[8] + " (±) " + formation[9], 170, 1, false, "PF1"));
            parameters.Add(new PrintObject("Final Volts: ", 225, 5, false, "PF1"));
            parameters.Add(new PrintObject(300, 1, 50, 25, false));
            parameters.Add(new PrintObject("Final Current: ", 355, 5, false, "PF1"));
            parameters.Add(new PrintObject(445, 1, 50, 25, false));
            parameters.Add(new PrintObject("Pan#: ", 500, 5, false, "PF1"));
            parameters.Add(new PrintObject(540, 1, 50, 25, false));
            parameters.Add(new PrintObject("#Wafers: ", 600, 5, false, "PF1"));
            parameters.Add(new PrintObject(657, 1, 50, 25, false));
            parameters.Add(new PrintObject("Comments: ", 21, 15, true, "PF1"));
            parameters.Add(new PrintObject(100, 10, 400, 25, false));
            parameters.Add(new PrintObject("Total Amps/Wafer: ", 575, 15, false, "PF1"));
            parameters.Add(new PrintObject(692, 10, 50, 25, false));

            return parameters;
        }

        private static List<PrintObject> Form2C(string[] form2C, string stepHandle)
        {
            var parameters = new List<PrintObject>();
            //form2C[0] = Form_2Cut_Voltage
            //form2C[1] = Form_2Cut_Ramp
            //form2C[2] = Form_2Cut_Soak
            //form2C[3] = Conductivity
            //form2C[4] = ConductivityTolerance
            //form2C[5] = Form_2Cut_Electrolyte
            //form2C[6] = Form_2Cut_CurrentLimit
            var title = "";

            if (stepHandle == "Formation_2C_1")
            {
                title = "2nd Cut Form";
            }
            else if (stepHandle == "Formation_2C_2")
            {
                title = "Repeat 2nd Cut Form";
            }
            parameters.Add(new PrintObject(10, 1, 800, 100, false));
            parameters.Add(new PrintObject(title, 11, 1, false, "PF4"));
            parameters.Add(new PrintObject(615, 5, 50, 25, false));
            parameters.Add(new PrintObject(668, 5, 50, 25, false));
            parameters.Add(new PrintObject(721, 5, 30, 25, false));
            parameters.Add(new PrintObject(765, 5, 30, 25, false));
            parameters.Add(new PrintObject("Voltage(V): ", 190, 1, false, "PF1"));
            parameters.Add(new PrintObject(form2C[0], 270, 1, false, "PF1"));
            parameters.Add(new PrintObject("Electrolyte: ", 310, 1, false, "PF1"));
            parameters.Add(new PrintObject(form2C[5], 385, 1, false, "PF1"));
            parameters.Add(new PrintObject("Conductivity(µS): ", 110, 1, true, "PF1"));
            parameters.Add(new PrintObject(form2C[3] + " (±) " + form2C[4], 220, 1, false, "PF1"));
            parameters.Add(new PrintObject("Soak Time(min): ", 320, 1, false, "PF1"));
            parameters.Add(new PrintObject(form2C[2], 425, 1, false, "PF1"));
            parameters.Add(new PrintObject("Amps/Wafer: ", 480, 1, false, "PF1"));
            parameters.Add(new PrintObject(form2C[6], 560, 1, false, "PF1"));
            parameters.Add(new PrintObject("Final Volts: ", 21, 5, true, "PF1"));
            parameters.Add(new PrintObject(95, 1, 50, 25, false));
            parameters.Add(new PrintObject("Final Current: ", 150, 5, false, "PF1"));
            parameters.Add(new PrintObject(240, 1, 50, 25, false));
            parameters.Add(new PrintObject("Ramp(V/min): ", 320, 5, false, "PF1"));     //added Form2C_ramp back 7/7/2020 jp
            parameters.Add(new PrintObject(form2C[1], 400, 5, false, "PF1"));           //added Form2C_ramp back 7/7/2020 jp
            parameters.Add(new PrintObject("Pan#: ", 500, 5, false, "PF1"));
            parameters.Add(new PrintObject(540, 1, 50, 25, false));
            parameters.Add(new PrintObject("#Wafers: ", 600, 5, false, "PF1"));
            parameters.Add(new PrintObject(655, 1, 50, 25, false));
            parameters.Add(new PrintObject("Comments: ", 21, 15, true, "PF1"));
            parameters.Add(new PrintObject(100, 10, 400, 25, false));

            return parameters;
        }

        private static List<PrintObject> CarbonDip(string[] carbonDip)
        {
            var parameters = new List<PrintObject>();
            //carbonDip[0] = CarbonPlate_Thickness
            //carbonDip[1] = Carbon_Centrifuge
            //carbonDip[2] = Carbon_DipDepth
            //carbonDip[3] = CarbonSpinTime
            //carbonDip[4] = CarbonSpinTimeTol
            //carbonDip[5] = CarbonSpinSetpoint
            //carbonDip[6] = CarbonSpinSPtol

            if (carbonDip[1] == "Centrifuge required")
            {
                parameters.Add(new PrintObject(10, 1, 800, 97, false));
                parameters.Add(new PrintObject("Carbon Dip", 11, 1, false, "PF4"));
                parameters.Add(new PrintObject("Carbon Paste IMIR#: ", 92, 5, false, "PF1"));
                parameters.Add(new PrintObject(220, 5, 50, 25, false));
                parameters.Add(new PrintObject("Plate Thickness(in): ", 275, 1, false, "PF1"));
                parameters.Add(new PrintObject(carbonDip[0], 395, 1, false, "PF1"));
                parameters.Add(new PrintObject("Machine#: ", 475, 5, false, "PF1"));
                parameters.Add(new PrintObject(550, 5, 30, 25, false));
                parameters.Add(new PrintObject(615, 5, 50, 25, false));
                parameters.Add(new PrintObject(668, 5, 50, 25, false));
                parameters.Add(new PrintObject(721, 5, 30, 25, false));
                parameters.Add(new PrintObject(765, 5, 30, 25, false));
                parameters.Add(new PrintObject("Catalyst IMIR#: ", 92, 15, true, "PF1"));
                parameters.Add(new PrintObject(220, 15, 50, 25, false));
                parameters.Add(new PrintObject("Dip Depth(% of anode height): ", 275, 1, false, "PF1"));
                parameters.Add(new PrintObject(carbonDip[2], 455, 1, false, "PF1"));
                parameters.Add(new PrintObject(carbonDip[1], 275, 1, true, "PF1"));
                parameters.Add(new PrintObject("Plate Used(in): ", 450, 5, false, "PF1"));
                parameters.Add(new PrintObject(550, 5, 50, 25, false));
                parameters.Add(new PrintObject("Tray#: ", 655, 5, false, "PF1"));
                parameters.Add(new PrintObject(721, 5, 50, 25, false));
                parameters.Add(new PrintObject("Spin Coat(rpm): ", 275, 1, true, "PF1"));
                parameters.Add(new PrintObject(carbonDip[5] + " (±) " + carbonDip[6], 395, 1, false, "PF1"));
                parameters.Add(new PrintObject("Spin Time(sec): ", 275, 1, true, "PF1"));
                parameters.Add(new PrintObject(carbonDip[3] + " (±) " + carbonDip[4], 395, 1, false, "PF1"));
            }
            else
            {
                parameters.Add(new PrintObject(10, 1, 800, 80, false));
                parameters.Add(new PrintObject("Carbon Dip", 11, 1, false, "PF4"));
                parameters.Add(new PrintObject("Carbon Paste IMIR#: ", 92, 5, false, "PF1"));
                parameters.Add(new PrintObject(220, 5, 50, 25, false));
                parameters.Add(new PrintObject("Plate Thickness(in): ", 275, 1, false, "PF1"));
                parameters.Add(new PrintObject(carbonDip[0], 395, 1, false, "PF1"));
                parameters.Add(new PrintObject("Machine#: ", 475, 5, false, "PF1"));
                parameters.Add(new PrintObject(550, 5, 30, 25, false));
                parameters.Add(new PrintObject(615, 5, 50, 25, false));
                parameters.Add(new PrintObject(668, 5, 50, 25, false));
                parameters.Add(new PrintObject(721, 5, 30, 25, false));
                parameters.Add(new PrintObject(765, 5, 30, 25, false));
                parameters.Add(new PrintObject("Catalyst IMIR#: ", 92, 15, true, "PF1"));
                parameters.Add(new PrintObject(220, 15, 50, 25, false));
                parameters.Add(new PrintObject("Dip Depth(% of anode height): ", 275, 1, false, "PF1"));
                parameters.Add(new PrintObject(carbonDip[2], 455, 1, false, "PF1"));
                parameters.Add(new PrintObject(carbonDip[1], 275, 1, true, "PF1"));
                parameters.Add(new PrintObject("Plate Used(in): ", 450, 5, false, "PF1"));
                parameters.Add(new PrintObject(550, 5, 50, 25, false));
                parameters.Add(new PrintObject("Tray#: ", 655, 5, false, "PF1"));
                parameters.Add(new PrintObject(721, 5, 50, 25, false));
            }
            return parameters;
        }
        private static List<PrintObject> CarbonCure(string[] carbonCure)        //include conditional OR for variance in BakeOut, CarbonCure compression; jp-4/8/2021
        {
            var parameters = new List<PrintObject>();
            //carbonCure[0] = CompressionCure
            //carbonCure[1] = CarbonCure_Recipe
            //carbonCure[2] = CarbonCureAirDry
            //carbonCure[3] = CarbonCureProfile
            //carbonCure[4] = Cure Step 1
            //carbonCure[5] = Cure Step 2
            //carbonCure[6] = Cure Step 3

            parameters.Add(new PrintObject(10, 1, 800, 120, false));
            parameters.Add(new PrintObject("Carbon Dip Cure", 11, 1, false, "PF4"));
            parameters.Add(new PrintObject("Air Dry: ", 125, 1, false, "PF1"));
            parameters.Add(new PrintObject(carbonCure[2], 175, 1, false, "PF1"));
            parameters.Add(new PrintObject("Oven#: ", 490, 5, false, "PF1"));
            parameters.Add(new PrintObject(550, 5, 30, 25, false));
            parameters.Add(new PrintObject(615, 5, 50, 25, false));
            parameters.Add(new PrintObject(668, 5, 50, 25, false));
            parameters.Add(new PrintObject(721, 5, 30, 25, false));
            parameters.Add(new PrintObject(765, 5, 30, 25, false));
            parameters.Add(new PrintObject("Cure Profile: ", 92, 1, true, "PF1"));
            parameters.Add(new PrintObject(carbonCure[1], 175, 1, false, "PF1"));
            parameters.Add(new PrintObject("Profile Steps: ", 50, 1, true, "PF1"));
            parameters.Add(new PrintObject(carbonCure[4], 135, 1, false, "PF1"));
            if ((carbonCure[0] == "Compression required") || (carbonCure[0] == "Carbon compression required") || (carbonCure[0] == "Inverted compression required") || (carbonCure[0] == "Carbon inverted compression"))
            {
                parameters.Add(new PrintObject("Fixture#: ", 490, 5, false, "PF1"));
                parameters.Add(new PrintObject(550, 5, 60, 25, false));
            }
            parameters.Add(new PrintObject(carbonCure[5], 135, 1, true, "PF1"));
            parameters.Add(new PrintObject(carbonCure[6], 135, 1, true, "PF1"));
            parameters.Add(new PrintObject(carbonCure[0], 200, 1, true, "PF1"));

            return parameters;
        }
        private static List<PrintObject> SilverDip(string[] silverDip, string stepHandle)
        {
            var parameters = new List<PrintObject>();
            //silverDip[0] = Silver_1stPlate/Silver_2ndPlate
            //silverDip[1] = Silver_DipDepth
            //silverDip[2] = Silver_Viscosity
            //silverDip[3] = Silver_ViscosityTol

            parameters.Add(new PrintObject(10, 1, 800, 75, false));
            parameters.Add(new PrintObject(stepHandle, 11, 1, false, "PF4"));
            parameters.Add(new PrintObject("Silver IMIR#: ", 92, 5, false, "PF1"));
            parameters.Add(new PrintObject(220, 5, 50, 25, false));
            parameters.Add(new PrintObject("Plate Thickness(in): ", 275, 1, false, "PF1"));
            parameters.Add(new PrintObject(silverDip[0], 400, 1, false, "PF1"));
            parameters.Add(new PrintObject("Machine#: ", 475, 5, false, "PF1"));
            parameters.Add(new PrintObject(550, 5, 30, 25, false));
            parameters.Add(new PrintObject(615, 5, 50, 25, false));
            parameters.Add(new PrintObject(668, 5, 50, 25, false));
            parameters.Add(new PrintObject(721, 5, 30, 25, false));
            parameters.Add(new PrintObject(765, 5, 30, 25, false));
            parameters.Add(new PrintObject("Viscosity ", 92, 15, true, "PF1"));
            //Change label above from Catalyst IMIR# to Viscosity  JP 6/22/2020
            parameters.Add(new PrintObject(220, 15, 50, 25, false));
            parameters.Add(new PrintObject("Dip Depth(% of anode height): ", 275, 1, false, "PF1"));
            parameters.Add(new PrintObject(silverDip[1], 460, 1, false, "PF1"));
            parameters.Add(new PrintObject("Viscosity(cp): ", 275, 1, true, "PF1"));
            parameters.Add(new PrintObject(silverDip[2] + " (±) " + silverDip[3], 370, 1, false, "PF1"));
            parameters.Add(new PrintObject("Plate Used(in): ", 450, 5, false, "PF1"));
            parameters.Add(new PrintObject(550, 5, 50, 25, false));

            return parameters;
        }
        private static List<PrintObject> SilverCure1(string[] silverCure, string stepHandle)
        {
            var parameters = new List<PrintObject>();
            //silverCure[0] = SilverCureProfile
            //silverCure[1] = Cure Step 1
            //silverCure[2] = Cure Step 2
            //silverCure[3] = Cure Step 3
            //silverCure[4] = SilverCure_Recipe

            parameters.Add(new PrintObject(10, 1, 800, 100, false));
            parameters.Add(new PrintObject(stepHandle, 11, 1, false, "PF4"));
            parameters.Add(new PrintObject("Oven#: ", 490, 5, false, "PF1"));
            parameters.Add(new PrintObject(550, 5, 30, 25, false));
            parameters.Add(new PrintObject(615, 5, 50, 25, false));
            parameters.Add(new PrintObject(668, 5, 50, 25, false));
            parameters.Add(new PrintObject(721, 5, 30, 25, false));
            parameters.Add(new PrintObject(765, 5, 30, 25, false));
            parameters.Add(new PrintObject("Cure Profile: ", 92, 1, true, "PF1"));
            parameters.Add(new PrintObject(silverCure[4], 175, 1, false, "PF1"));
            parameters.Add(new PrintObject("Profile Steps: ", 50, 1, true, "PF1"));
            parameters.Add(new PrintObject(silverCure[1], 135, 1, false, "PF1"));
            parameters.Add(new PrintObject(silverCure[2], 135, 1, true, "PF1"));
            parameters.Add(new PrintObject(silverCure[3], 135, 1, true, "PF1"));

            return parameters;
        }
        private static List<PrintObject> SilverCure2(string[] silverCure, string stepHandle)
        {
            var parameters = new List<PrintObject>();
            //silverCure[0] = SilverCureProfile
            //silverCure[1] = Cure Step 1
            //silverCure[2] = Cure Step 2
            //silverCure[3] = Cure Step 3
            //silverCure[4] = SilverCure_Recipe

            parameters.Add(new PrintObject(10, 1, 800, 100, false));
            parameters.Add(new PrintObject(stepHandle, 11, 1, false, "PF4"));
            parameters.Add(new PrintObject("Oven#: ", 490, 5, false, "PF1"));
            parameters.Add(new PrintObject(550, 5, 30, 25, false));
            parameters.Add(new PrintObject(615, 5, 50, 25, false));
            parameters.Add(new PrintObject(668, 5, 50, 25, false));
            parameters.Add(new PrintObject(721, 5, 30, 25, false));
            parameters.Add(new PrintObject(765, 5, 30, 25, false));
            parameters.Add(new PrintObject("Cure Profile: ", 92, 1, true, "PF1"));
            parameters.Add(new PrintObject(silverCure[4], 175, 1, false, "PF1"));
            parameters.Add(new PrintObject("Profile Steps: ", 50, 1, true, "PF1"));
            parameters.Add(new PrintObject("Time Out: ", 480, 5, false, "PF1"));    //adding Time Out signoff; 6/7/2021-jp
            parameters.Add(new PrintObject(550, 5, 50, 25, false));
            parameters.Add(new PrintObject(615, 5, 50, 25, false));
            parameters.Add(new PrintObject(668, 5, 50, 25, false));
            parameters.Add(new PrintObject(silverCure[1], 135, 1, false, "PF1"));
            parameters.Add(new PrintObject(silverCure[2], 135, 1, true, "PF1"));
            parameters.Add(new PrintObject(silverCure[3], 135, 1, true, "PF1"));

            return parameters;
        }
        private static List<PrintObject> Inspection()
        {
            var parameters = new List<PrintObject>();

            parameters.Add(new PrintObject(10, 1, 800, 75, false));
            parameters.Add(new PrintObject("Inspection", 11, 1, false, "PF4"));
            parameters.Add(new PrintObject("#Failed Wafers: ", 350, 5, false, "PF1"));
            parameters.Add(new PrintObject(525, 5, 50, 25, false));
            parameters.Add(new PrintObject(615, 5, 50, 25, false));
            parameters.Add(new PrintObject(668, 5, 50, 25, false));
            parameters.Add(new PrintObject(721, 5, 30, 25, false));
            parameters.Add(new PrintObject(765, 5, 30, 25, false));
            parameters.Add(new PrintObject("#of Units: ", 92, 20, true, "PF1"));
            parameters.Add(new PrintObject(220, 15, 50, 25, false));
            parameters.Add(new PrintObject("#Rejectable Units Removed: ", 350, 20, false, "PF1"));
            parameters.Add(new PrintObject(525, 15, 50, 25, false));
            parameters.Add(new PrintObject(615, 15, 50, 25, false));
            parameters.Add(new PrintObject(668, 15, 50, 25, false));
            parameters.Add(new PrintObject(721, 15, 30, 25, false));
            parameters.Add(new PrintObject(765, 15, 30, 25, false));
            parameters.Add(new PrintObject("Copics Move", 735, 20, true, "PF5"));


            return parameters;
        }
        private static List<PrintObject> QC1(string[] qc1)
        {
            var parameters = new List<PrintObject>();
            //qc1[0] = QC1_AnodeHeightLimits

            parameters.Add(new PrintObject(10, 1, 800, 65, false));
            parameters.Add(new PrintObject("QC1", 11, 1, false, "PF4"));
            parameters.Add(new PrintObject("Anode Height(in): ", 92, 5, false, "PF1"));
            parameters.Add(new PrintObject(qc1[0], 200, 5, false, "PF1"));
            parameters.Add(new PrintObject("%Yield: ", 375, 5, false, "PF1"));
            parameters.Add(new PrintObject(450, 5, 50, 25, false));
            parameters.Add(new PrintObject(615, 5, 50, 25, false));
            parameters.Add(new PrintObject(668, 5, 50, 25, false));
            parameters.Add(new PrintObject(721, 5, 30, 25, false));
            parameters.Add(new PrintObject(765, 5, 30, 25, false));
            parameters.Add(new PrintObject(qc1[1], 92, 15, true, "PF1"));   //added Time Delay note; 6/7/2021-jp
            parameters.Add(new PrintObject("#of Units: ", 375, 15, false, "PF1"));
            parameters.Add(new PrintObject(450, 15, 50, 25, false));
            parameters.Add(new PrintObject("Copics Move", 735, 15, false, "PF5"));

            return parameters;
        }
        private static List<PrintObject> Sputtering(string[] sputtering)
        {
            var parameters = new List<PrintObject>();
            //sputtering[0] = Sputter_Etches   **Removed from ticket 5/26/20

            parameters.Add(new PrintObject(10, 1, 800, 75, false));
            parameters.Add(new PrintObject("Sputtering", 11, 1, false, "PF4"));
            parameters.Add(new PrintObject("Load: ", 550, 5, false, "PF1"));
            parameters.Add(new PrintObject(615, 5, 50, 25, false));
            parameters.Add(new PrintObject(668, 5, 50, 25, false));
            parameters.Add(new PrintObject(721, 5, 30, 25, false));
            parameters.Add(new PrintObject(765, 5, 30, 25, false));
            parameters.Add(new PrintObject("Comments: ", 21, 25, true, "PF2"));
            parameters.Add(new PrintObject(100, 20, 400, 25, false));
            parameters.Add(new PrintObject("Unload: ", 550, 15, false, "PF1"));
            parameters.Add(new PrintObject(615, 15, 50, 25, false));
            parameters.Add(new PrintObject(668, 15, 50, 25, false));
            parameters.Add(new PrintObject(721, 15, 30, 25, false));
            parameters.Add(new PrintObject(765, 15, 30, 25, false));
            parameters.Add(new PrintObject("Copics Move", 735, 20, true, "PF5"));

            return parameters;
        }
        #endregion

        private void txtFrameNumber_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Tab)
            {
                frameLookup();
                txtShopOrderNumber.Select();
            }
        }
        private void btnClearFrame_Click(object sender, EventArgs e)
        {

            reprint = false;
            txtShopOrderNumber.Clear();
            txtSpecNumber.Clear();
            txtFrameNumber.Clear();
            txtOrderQty.Clear();
            txtWaferQty.Clear();
            lblMESfinishedPN.ResetText();
            lblPartNumber.ResetText();
            lblComponentNumber.ResetText();
            lblComponentPartNumber.ResetText();
            lblDueDate.ResetText();
            lblRouting.ResetText();
            txtFrameNumber.Enabled = true;
            txtFrameNumber.Select();
            waferPages = false;
            qrForm = "";
        }

        private void frameLookup()
        {
            string frame = txtFrameNumber.Text;
            string lotStatus;
            //Check to see what the frame is right now
            string currentPartType = fwCon.Assy_GetLotProduct(frame);
            if (frame.Length > 0)
            {
                //Is it already active in MES?               
                lotStatus = fwCon.Assy_GetLotStatus(frame);
                if (lotStatus == "Active")
                {
                    DialogResult result = MessageBox.Show("Frame is active in MES. Do you want to reprint this ticket?", "Reprint?", MessageBoxButtons.YesNo);
                    if (result == DialogResult.Yes)
                    {
                        reprintTicket();
                        reprint = true;
                    }
                    else
                    {
                        MessageBox.Show("Frame is still active in Factory Works. Close the frame and try again.");
                    }
                    return;
                }
                else if (lotStatus == "Finished")
                {
                    lblMESfinishedPN.Text = fwCon.Assy_GetLotProduct(frame);     //added finished ProductID for scheduling check; 1/25/2022-jp
                    int mesWafers = Convert.ToInt32(fwCon.Assy_GetWafer_Qty(frame));
                    int copicsWafers = getCopicsWaferQty();
                    if(mesWafers == copicsWafers)
                    {
                        txtWaferQty.Text = Convert.ToString(mesWafers);
                    }
                }
            }
        }
        private void updateOrderQty()
        {
            if (txtWaferQty.Text != "")
            {
                if (lblPartNumber.Text.Count() >= 11)
                {
                    int pieces = getPiecesPerWafer();
                    int qty = (Convert.ToInt32(txtWaferQty.Text)) * pieces;
                    txtOrderQty.Text = Convert.ToString(qty);
                }
                else
                {
                    txtOrderQty.Text = txtWaferQty.Text;
                }
            }
            else
            {
                MessageBox.Show("Wafer quantity in COPICs and MES do not match.");
                txtWaferQty.Select();
            }
        }
        private void shopOrderNumberLookup()
        {
            string son = txtShopOrderNumber.Text;
            if (son.Length != 10)
            {
                MessageBox.Show("Shop Order Number must be 10 characters long.");
                return;
            }
            else if (son.Length == 10)
            {
                string queryString = "SELECT Frame_No FROM TAC_FrameNumbers WHERE ShopOrdNum = @SON";
                string open = "";
                using (SqlConnection connection = new SqlConnection(TBCString))
                {
                    SqlCommand command = new SqlCommand(queryString, connection);
                    command.Parameters.AddWithValue("@SON", son);
                    connection.Open();
                    SqlDataReader reader = command.ExecuteReader();
                    while (reader.Read())
                    {
                        open = Convert.ToString(reader[0]);
                    }
                }
                if (open != "")
                {
                    MessageBox.Show("Shop Order Number is in use.");
                    txtShopOrderNumber.Clear();
                    txtShopOrderNumber.Select();
                    return;
                }
            }
            txtSpecNumber.Select();
        }
        private void specNumberLookup()
        {
            string spec = txtSpecNumber.Text;
            if (spec.Length > 0)
            {
                string queryString = "SELECT CATPN,Routing,Component,COMPPN FROM B379 WHERE AVXPARTNO = @spec";
                string part = "", routing = "";
                using (SqlConnection connection = new SqlConnection(PartsString))
                {
                    SqlCommand command = new SqlCommand(queryString, connection);
                    command.Parameters.AddWithValue("@spec", spec);
                    connection.Open();
                    SqlDataReader reader = command.ExecuteReader();
                    while (reader.Read())
                    {
                        part = Convert.ToString(reader[0]);
                        routing = Convert.ToString(reader[1]);
                        copicsCompNo = Convert.ToString(reader[2]);
                        copicsCompDesc = Convert.ToString(reader[3]);                        
                    }
                }
                if (part == "")
                {
                    MessageBox.Show("Spec Number not found in B379 table.");
                    txtSpecNumber.Clear();
                    txtSpecNumber.Select();
                    return;
                }
                else if (part.Length < 19)
                {
                    lblPartNumber.Text = part;
                    lblRouting.Text = routing;
                    updateOrderQty();       //added auto-populate order quantity based on wafers and part type; 6/7/2021-jp
                }
                String[,] productAttrs = (String[,])fwCon.Assy_GetProductAttributes(part);
                for (int i = 0; i < productAttrs.GetLength(0); i++)
                {
                    if (productAttrs[i, 0] == "Component")
                    {
                        lblComponentNumber.Text = productAttrs[i, 1];
                    }
                    if (productAttrs[i, 0] == "WaferType")
                    {
                        lblComponentPartNumber.Text = productAttrs[i, 1];
                    }
                    if (productAttrs[i, 0] == "PressedType")
                    {
                        lblComponentPartNumber.Text = productAttrs[i, 1];
                    }
                }
                getDueDate();
                //added finished ProductID for scheduling check; 1/25/2022-jp
                if (lblComponentPartNumber.Text != lblMESfinishedPN.Text)
                {
                    MessageBox.Show("The component part type does not match the finished frame part number.");
                    btnClearFrame.PerformClick();
                }
            }
        }
        private int getCopicsWaferQty()
        {
            int copicsWafers = 0;

            string queryString = "SELECT GoodPieces FROM TAC_COPICSMovesHistory WHERE BiddLot = @frame Order by Rec Desc";
            using (SqlConnection connection = new SqlConnection(TBCString))
            {
                SqlCommand command = new SqlCommand(queryString, connection);
                command.Parameters.AddWithValue("@frame", txtFrameNumber.Text);
                connection.Open();
                SqlDataReader reader = command.ExecuteReader();
                while (reader.Read())
                {
                    copicsWafers = Convert.ToInt32(reader[0]);
                }
            }

            return copicsWafers;
        }

        private bool pressPageNumberLookup()
        {
            bool pageNumberFound = false;

            string queryString = "SELECT SeedLastPageNumber FROM TBCTravelTicketPages WHERE FrameNumber = @frame";
            using (SqlConnection connection = new SqlConnection(TBCString))
            {
                SqlCommand command = new SqlCommand(queryString, connection);
                command.Parameters.AddWithValue("@frame", txtFrameNumber.Text);
                connection.Open();
                SqlDataReader reader = command.ExecuteReader();
                while (reader.Read())
                {
                    pageNum = Convert.ToInt32(reader[0]);
                    pageNumberFound = true;
                }
            }
            return pageNumberFound;
        }
        private bool frontEndPageNumberLookup()
        {
            bool pageNumberFound = false;

            string queryString = "SELECT PressLastPageNumber FROM TBCTravelTicketPages WHERE FrameNumber = @frame";
            using (SqlConnection connection = new SqlConnection(TBCString))
            {
                SqlCommand command = new SqlCommand(queryString, connection);
                command.Parameters.AddWithValue("@frame", txtFrameNumber.Text);
                connection.Open();
                SqlDataReader reader = command.ExecuteReader();
                while (reader.Read())
                {
                    pageNum = Convert.ToInt32(reader[0]);
                    pageNumberFound = true;
                }
            }
            return pageNumberFound;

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
        private void updatePressPageNumberTable(string frame, string part, int pages)
        {
            try
            {
                using (SqlConnection connection = new SqlConnection(TBCString))
                {
                    string queryString = "Insert Into TBCTravelTicketPages (FrameNumber,PressPartNumber,PressLastPageNumber) Values (@frame,@part,@pages)";
                    SqlCommand command = new SqlCommand(queryString, connection);
                    command.Parameters.AddWithValue("@frame", frame);
                    command.Parameters.AddWithValue("@part", part);
                    command.Parameters.AddWithValue("@pages", pages);
                    connection.Open();
                    command.ExecuteNonQuery();
                }            
            }
            catch
            {
                using (SqlConnection connection = new SqlConnection(TBCString))
                {
                    string queryString = "Update TBCTravelTicketPages Set PressPartNumber = @part, PressLastPageNumber = @page WHERE FrameNumber = @frame";
                    SqlCommand command = new SqlCommand(queryString, connection);
                    command.Parameters.AddWithValue("@part", part);
                    command.Parameters.AddWithValue("@page", pages);
                    command.Parameters.AddWithValue("@frame", frame);
                    connection.Open();
                    command.ExecuteNonQuery();
                }
            }
        }
        private void updateFrontEndPageNumberTable(string frame, string part, int pages)
        {
           try
           {
            using (SqlConnection connection = new SqlConnection(TBCString))
            {
                string queryString = "Insert Into TBCTravelTicketPages (FrameNumber,FrontEndPartNumber,FrontEndLastPageNumber) Values (@frame,@part,@pages)";
                SqlCommand command = new SqlCommand(queryString, connection);
                command.Parameters.AddWithValue("@frame", frame);
                command.Parameters.AddWithValue("@part", part);
                command.Parameters.AddWithValue("@pages", pages);
                connection.Open();
                command.ExecuteNonQuery();
            }
           }
           catch
           {
                using (SqlConnection connection = new SqlConnection(TBCString))
                {
                    string queryString = "Update TBCTravelTicketPages Set FrontEndPartNumber = @part, FrontEndLastPageNumber = @page WHERE FrameNumber = @frame";
                    SqlCommand command = new SqlCommand(queryString, connection);
                    command.Parameters.AddWithValue("@part", part);
                    command.Parameters.AddWithValue("@page", pages);
                    command.Parameters.AddWithValue("@frame", frame);
                    connection.Open();
                    command.ExecuteNonQuery();
                }
            }
        }

        private bool createFrameInMes()
        {
            //Before creating and starting the frame, Verify components match
            if (lblComponentPartNumber.Text != copicsCompDesc) { MessageBox.Show("Component part number in MES does not match the component part number in COPICS."); return false; }
            if (previousRating != lblComponentPartNumber.Text) { MessageBox.Show("Frame part type does not match required component for this part type."); return false; }
            if (lblComponentNumber.Text != copicsCompNo) { MessageBox.Show("Frame spec number does not match required component for this part type."); return false; }
   
            return true;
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
        private void getPreviousInfo()
        {
            string queryString = "SELECT Top 1 Rating,GoodPieces FROM TAC_COPICSMovesHistory WHERE BiddLot = @frame Order by Rec Desc";
            using (SqlConnection connection = new SqlConnection(TBCString))
            {
                SqlCommand command = new SqlCommand(queryString, connection);
                command.Parameters.AddWithValue("@frame", txtFrameNumber.Text);
                connection.Open();
                SqlDataReader reader = command.ExecuteReader();
                while (reader.Read())
                {
                    previousRating = Convert.ToString(reader[0]);
                    txtOrderQty.Text = Convert.ToString(reader[1]);
                }
            }
        }
        private void reprintTicket()
        {
            string queryString = "SELECT Top 1 ShopOrderNumber,Rating,GoodPieces,Component,Spec,Routing,DueDate FROM TAC_COPICSMovesHistory WHERE BiddLot = @frame And Comment = 'Issue' Order by Rec Desc";
            using (SqlConnection connection = new SqlConnection(TBCString))
            {
                SqlCommand command = new SqlCommand(queryString, connection);
                command.Parameters.AddWithValue("@frame", txtFrameNumber.Text);
                connection.Open();
                SqlDataReader reader = command.ExecuteReader();
                while (reader.Read())
                {
                    txtShopOrderNumber.Text = Convert.ToString(reader[0]);
                    lblPartNumber.Text = Convert.ToString(reader[1]);
                    txtOrderQty.Text = Convert.ToString(reader[2]);
                    lblComponentNumber.Text = Convert.ToString(reader[3]);
                    txtSpecNumber.Text = Convert.ToString(reader[4]);
                    lblRouting.Text = Convert.ToString(reader[5]);
                    DateTime holder = Convert.ToDateTime(reader[6]);
                    lblDueDate.Text = Convert.ToString(holder.ToShortDateString());
                }
                String[,] productAttrs = (String[,])fwCon.Assy_GetProductAttributes(lblPartNumber.Text);
                for (int i = 0; i < productAttrs.GetLength(0); i++)
                {
                    if (productAttrs[i, 0] == "WaferType")
                    {
                        lblComponentPartNumber.Text = productAttrs[i, 1];
                    }
                    if (productAttrs[i, 0] == "PressedType")
                    {
                        lblComponentPartNumber.Text = productAttrs[i, 1];
                    }
                }
                int mesWafers = Convert.ToInt32(fwCon.Assy_GetWafer_Qty(txtFrameNumber.Text));
                int copicsWafers = getCopicsWaferQty();

                if (mesWafers == copicsWafers)
                {
                    txtWaferQty.Text = Convert.ToString(mesWafers);
                }
            }
        }
        private void getDueDate()
        {
            DateTime due;
            using (SqlConnection connection = new SqlConnection(TBCString))
            {
                using (SqlCommand command = new SqlCommand("spTBCDueDate", connection))
                {
                    command.CommandType = CommandType.StoredProcedure;
                    command.Parameters.AddWithValue("@Spec", txtSpecNumber.Text);
                    SqlParameter outParam = new SqlParameter("@Due", SqlDbType.VarChar, 25);
                    outParam.Direction = ParameterDirection.Output;
                    command.Parameters.Add(outParam);

                    connection.Open();
                    command.ExecuteNonQuery();

                    due = Convert.ToDateTime(command.Parameters["@Due"].Value);
                    connection.Close();
                }
            }
            //DEFAULT TO SOME # OF DAYS
            if (due.Date < DateTime.Today)
            {
                MessageBox.Show("No lead time was found for this spec number. Defaulting to 4 days.");
                lblDueDate.Text = DateTime.Today.AddDays(4).ToShortDateString();
            }
            else
            {
                lblDueDate.Text = due.ToShortDateString();
            }
        }
        private int getPiecesPerWafer()
        {
            int pieces = 0;
            string part = lblPartNumber.Text;
            string caseSize = getCaseSizeParameter(part);
            string queryString = "SELECT PiecesPerWafer FROM TBCPartsPerWafer WHERE CaseSize = @caseSize"; //view from Parts.dboTBCPartsPerWafer
            using (SqlConnection connection = new SqlConnection(TBCDataString))
            {
                SqlCommand command = new SqlCommand(queryString, connection);
                command.Parameters.AddWithValue("@caseSize", caseSize);
                connection.Open();
                SqlDataReader reader = command.ExecuteReader();
                while (reader.Read())
                {
                    pieces = Convert.ToInt32(reader[0]);
                }
            }
            return pieces;
        }
        private bool validateFields()
        {
            bool allSet = true;

            if (txtFrameNumber.Text == "") { MessageBox.Show("Frame number is a required field."); allSet = false; }
            shopOrderNumberLookup();
            if (txtShopOrderNumber.Text == "") { MessageBox.Show("Shop order number is a required field."); allSet = false; }
            specNumberLookup();
            if (txtSpecNumber.Text == "") { MessageBox.Show("Spec number is a required field."); allSet = false; }
            if (txtOrderQty.Text == "") { MessageBox.Show("Order quantity is a required field."); allSet = false; }
            if (txtWaferQty.Text == "") { MessageBox.Show("Wafer quantity is a required field."); allSet = false; }
            if (lblPartNumber.Text == "") { MessageBox.Show("Part number is a required field."); allSet = false; }

            string mesSpecNum = "", mesCompNum = "", mesCompDesc = "";

            string mesSpec = "";
            String[,] productAttrs = (String[,])fwCon.Assy_GetProductAttributes(lblPartNumber.Text);
             for (int i = 0; i < productAttrs.GetLength(0); i++)
             {
                 if (productAttrs[i, 0] == "Spec_ID")
                 {
                     mesSpec = productAttrs[i, 1];
                 }
             }
             string mesPart = fwCon.Assy_GetLotProduct(txtFrameNumber.Text);
            if (mesPart.Substring(0, 2) == "ER")   //changed from mesPart.Substring(0, 3) == "ERR" to handle two-digit part names
            {
                DialogResult result = MessageBox.Show("Is this frame going to Seeding?", "Verification", MessageBoxButtons.YesNo);
                if (result == DialogResult.Yes)
                {
                    return true;
                }
            }
            String[,] productAttrs2 = (String[,])fwCon.Assy_GetProductAttributes(lblPartNumber.Text);
             for (int i = 0; i < productAttrs2.GetLength(0); i++)
             {
                 if (productAttrs2[i, 0] == "Spec_ID")
                 {
                     mesSpecNum = productAttrs2[i, 1];
                 }
                 if (productAttrs2[i, 0] == "Component")
                 {
                     mesCompNum = productAttrs2[i, 1];
                 }
                 if (productAttrs[i, 0] == "WaferType")
                 {
                     mesCompDesc = productAttrs[i, 1];
                 }
                 if (productAttrs[i, 0] == "PressedType")
                 {
                     mesCompDesc = productAttrs[i, 1];
                 }
             }
             if (txtSpecNumber.Text != mesSpec) { MessageBox.Show("The spec number entered does not match the spec number in MES for this part."); allSet = false; }
             if (lblComponentNumber.Text != mesCompNum) { MessageBox.Show("The component number for the frame does not match the required component number in MES."); allSet = false; }
             if (lblComponentPartNumber.Text != mesCompDesc) { MessageBox.Show("The component part type does not match the required component part type in MES."); allSet = false; }

            return allSet;
        }

        private void printLabels()
        {         
                DymoAddIn dymoAddin = new DymoAddIn();
                DymoLabels dymoLabel = new DymoLabels();
                dymoAddin.Open(@"\\Ms-foundation\apps\TBC\TBC Labels\TBCLabel-FrmNo.label");    //Changed to short label  11/3/2020-JP
                //dymoLabel.SetField("ShopOrderNumber", txtShopOrderNumber.Text);         
                dymoLabel.SetField("FrameNumber", txtFrameNumber.Text);
                //dymoLabel.SetField("SpecNumber", txtSpecNumber.Text);            
                dymoLabel.SetField("CatalogPartName", lblPartNumber.Text);
                dymoLabel.SetField("DueDate", lblDueDate.Text);                                 //added DueDate 9/27/2021-jp
                //dymoLabel.SetField("KPAC", "");
                dymoAddin.Print(1, false);           
        }
        private void closeFrameNumber()
        {
            using (SqlConnection con = new SqlConnection(TBCString))
            {
                using (SqlCommand cmd = new SqlCommand("spCloseFrameNumber", con))
                {
                    cmd.CommandType = CommandType.StoredProcedure;

                    cmd.Parameters.Add("@FrameNumber", SqlDbType.NVarChar).Value = txtFrameNumber.Text;

                    con.Open();
                    cmd.ExecuteNonQuery();
                }
            }

        }
        private void updateShopOrderTable()
        {
            int orderQty = Convert.ToInt16(txtOrderQty.Text);
            using (SqlConnection con = new SqlConnection(ProductionString))
            {
                using (SqlCommand cmd = new SqlCommand("spUpdateShopOrdAdd", con))
                {
                    cmd.CommandType = CommandType.StoredProcedure;

                    cmd.Parameters.Add("@Frame", SqlDbType.NVarChar).Value = Convert.ToString(txtFrameNumber.Text);
                    cmd.Parameters.Add("@SpecNum", SqlDbType.NVarChar).Value = Convert.ToString(txtSpecNumber.Text);
                    cmd.Parameters.Add("@ShopOrder", SqlDbType.NVarChar).Value = Convert.ToString(txtShopOrderNumber.Text);
                    cmd.Parameters.Add("@CatPN", SqlDbType.NVarChar).Value = Convert.ToString(lblPartNumber.Text);
                    cmd.Parameters.Add("@Routing", SqlDbType.NVarChar).Value = Convert.ToString(lblRouting.Text);
                    cmd.Parameters.Add("@OrdQty", SqlDbType.NVarChar).Value = orderQty;
                    cmd.Parameters.Add("@Component", SqlDbType.NVarChar).Value = Convert.ToString(lblComponentNumber.Text);
                    cmd.Parameters.Add("@MilNo", SqlDbType.NVarChar).Value = "";

                    con.Open();
                    cmd.ExecuteNonQuery();
                }
            }
        }
        private void updateDispatch(string workcenter)
        {
            int orderQty = Convert.ToInt16(txtOrderQty.Text);
            using (SqlConnection con = new SqlConnection(TBCString))
            {
                using (SqlCommand cmd = new SqlCommand("spUpdateTBCDispatch", con))
                {
                    cmd.CommandType = CommandType.StoredProcedure;

                    cmd.Parameters.Add("@Frame", SqlDbType.NVarChar).Value = Convert.ToString(txtFrameNumber.Text);
                    cmd.Parameters.Add("@SpecNum", SqlDbType.NVarChar).Value = Convert.ToString(txtSpecNumber.Text);
                    cmd.Parameters.Add("@SONO", SqlDbType.NVarChar).Value = Convert.ToString(txtShopOrderNumber.Text);
                    cmd.Parameters.Add("@CatPN", SqlDbType.NVarChar).Value = Convert.ToString(lblPartNumber.Text);
                    cmd.Parameters.Add("@Routing", SqlDbType.NVarChar).Value = Convert.ToString(lblRouting.Text);
                    cmd.Parameters.Add("@DueDate", SqlDbType.NVarChar).Value = Convert.ToString(lblDueDate.Text);
                    cmd.Parameters.Add("@OrderQty", SqlDbType.Int).Value = orderQty;
                    cmd.Parameters.Add("@WorkCenter", SqlDbType.NVarChar).Value = workcenter;
                    cmd.Parameters.Add("@Component", SqlDbType.NVarChar).Value = Convert.ToString(lblComponentNumber.Text);
                    cmd.Parameters.Add("@Comp_PN", SqlDbType.NVarChar).Value = Convert.ToString(lblComponentPartNumber.Text);
                    cmd.Parameters.Add("@SchedulerName", SqlDbType.NVarChar).Value = Convert.ToString(lblOperator.Text);

                    con.Open();
                    cmd.ExecuteNonQuery();
                    con.Close();
                }
            }
        }
        private void updateTBCTables(string workcenter)
        {
            int orderQty = Convert.ToInt16(txtOrderQty.Text);            
            using (SqlConnection con = new SqlConnection(TBCString))
            {
                using (SqlCommand cmd = new SqlCommand("spUpdateTBCTables", con))
                {
                    cmd.CommandType = CommandType.StoredProcedure;

                    cmd.Parameters.Add("@Frame", SqlDbType.NVarChar).Value = Convert.ToString(txtFrameNumber.Text);
                    cmd.Parameters.Add("@SpecNum", SqlDbType.NVarChar).Value = Convert.ToString(txtSpecNumber.Text);
                    cmd.Parameters.Add("@SONO", SqlDbType.NVarChar).Value = Convert.ToString(txtShopOrderNumber.Text);
                    cmd.Parameters.Add("@CatPN", SqlDbType.NVarChar).Value = Convert.ToString(lblPartNumber.Text);
                    cmd.Parameters.Add("@Routing", SqlDbType.NVarChar).Value = Convert.ToString(lblRouting.Text);
                    cmd.Parameters.Add("@DueDate", SqlDbType.NVarChar).Value = Convert.ToString(lblDueDate.Text);
                    cmd.Parameters.Add("@OrderQty", SqlDbType.Int).Value = orderQty;
                    cmd.Parameters.Add("@WorkCenter", SqlDbType.NVarChar).Value = workcenter;
                    cmd.Parameters.Add("@Component", SqlDbType.NVarChar).Value = Convert.ToString(lblComponentNumber.Text);
                    cmd.Parameters.Add("@Comp_PN", SqlDbType.NVarChar).Value = Convert.ToString(lblComponentPartNumber.Text);

                    con.Open();
                    cmd.ExecuteNonQuery();
                    con.Close();
                }
            }
        }
        private void sendErrorEmail(string frame, string part, string error)
        {
            string connectionString = "Server=BSQL08;Database=DailyProcessingSQL;Trusted_Connection=True;";
            using (SqlConnection con = new SqlConnection(connectionString))
            {
                using (SqlCommand cmd = new SqlCommand("spSendEmailNoData", con))
                {
                    cmd.CommandType = CommandType.StoredProcedure;

                    cmd.Parameters.Add("@ProfileName", SqlDbType.NVarChar).Value = "Morning Reports";
                    cmd.Parameters.Add("@Email", SqlDbType.NVarChar).Value = "jonathan.boisvert@avx.com";
                    cmd.Parameters.Add("@EmailBody", SqlDbType.NVarChar).Value = "Frame: " + frame + ", PartNumber: " + part + "   " + error;
                    cmd.Parameters.Add("@SendSubject", SqlDbType.NVarChar).Value = "Error: DynamicAssemblyTickets";

                    con.Open();
                    cmd.ExecuteNonQuery();
                    con.Close();
                }
            }
        }
        private void checkForOpenHolds(string frame)
        {
            string connectionString = "Server=BSQL08;Database=Nonconformance;Trusted_Connection=True;";
            string queryString = "SELECT HoldLocation,EmailAddress FROM vHoldListWithEngineerEmail WHERE FrameNumber = @frame";
            string email = "", holdLocation = "";
            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                SqlCommand command = new SqlCommand(queryString, connection);
                command.Parameters.AddWithValue("@frame", frame);
                connection.Open();
                SqlDataReader reader = command.ExecuteReader();
                while (reader.Read())
                {
                    holdLocation = Convert.ToString(reader[0]);
                    email = Convert.ToString(reader[1]);
                    if (email == "")
                    {
                        //No open hold, do nothing.
                    }
                    else
                    {
                        sendEmail(frame, email, holdLocation);
                    }
                }
            }
        }
        private void sendEmail(string frame, string email, string holdLocation)
        {
            string connectionString = "Server=BSQL08;Database=DailyProcessingSQL;Trusted_Connection=True;";
            using (SqlConnection con = new SqlConnection(connectionString))
            {
                using (SqlCommand cmd = new SqlCommand("spSendEmailNoData", con))
                {
                    cmd.CommandType = CommandType.StoredProcedure;

                    cmd.Parameters.Add("@ProfileName", SqlDbType.NVarChar).Value = "Morning Reports";
                    cmd.Parameters.Add("@Email", SqlDbType.NVarChar).Value = email;
                    cmd.Parameters.Add("@EmailBody", SqlDbType.NVarChar).Value = "Frame " + frame + " issued to Assembly with open HOLD at " + holdLocation + ".";
                    cmd.Parameters.Add("@SendSubject", SqlDbType.NVarChar).Value = frame + " has been issued.";

                    con.Open();
                    cmd.ExecuteNonQuery();
                    con.Close();
                }
            }
        }

        private void btnPrintLabelOnly_Click(object sender, EventArgs e)
        {
            printLabels();
        }

        private void btnBatchPrintSeeding_Click(object sender, EventArgs e)
        {
            BatchPrint f = new BatchPrint();
            f.lblOperator.Text = lblOperator.Text;
            f.Show(); 
        }

        private void txtShopOrderNumber_KeyDown(object sender, KeyEventArgs e)
        {
            if ((e.KeyCode == Keys.Enter) || (e.KeyCode == Keys.Tab))
            {
                shopOrderNumberLookup();
                txtSpecNumber.Select();
            }
        }
        private void txtSpecNumber_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Tab)
            {
                specNumberLookup();
            }
        }
        private void txtOrderQty_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Tab)
            {
                txtWaferQty.Select();
            }
        }
        private void txtWaferQty_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Tab)
            {
                if (txtWaferQty.Text != "")
                {
                    int check = Convert.ToInt32(txtWaferQty.Text);
                    if (check > 40) 
                    { 
                        MessageBox.Show("Wafer count should be 40 or less.");
                        txtWaferQty.Text = "40";
                        check = 40;
                    }
                    if (lblPartNumber.Text.Count() >= 11)
                    {
                        int pieces = getPiecesPerWafer();
                        int qty = check * pieces;
                        txtOrderQty.Text = Convert.ToString(qty);
                    }
                    else
                    {
                        txtOrderQty.Text = txtWaferQty.Text;
                    }
                }
            }
        }
    }
    public class Wafer
    {
        public string Id { get; set; }
        public bool IsScrapped { get; set; }

        public Wafer() { }
        public Wafer(string id, bool isScrapped)
        {
            Id = id;
            IsScrapped = isScrapped;
        }

        
    }
}
                                                                                            

