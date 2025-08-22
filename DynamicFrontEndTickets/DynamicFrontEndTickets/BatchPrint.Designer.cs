namespace DynamicFrontEndTickets
{
    partial class BatchPrint
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(BatchPrint));
            this.btnExit = new System.Windows.Forms.Button();
            this.Status = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.btnPrint = new System.Windows.Forms.Button();
            this.cbPrintAllSeeding = new System.Windows.Forms.CheckBox();
            this.partType = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.shopOrderNumber = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.lblErrors = new System.Windows.Forms.Label();
            this.ListView1 = new System.Windows.Forms.ListView();
            this.frameNumber = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.txtPrintAllSpec = new System.Windows.Forms.TextBox();
            this.Label1 = new System.Windows.Forms.Label();
            this.lblOperator = new System.Windows.Forms.Label();
            this.printDialog1 = new System.Windows.Forms.PrintDialog();
            this.printDocument1 = new System.Drawing.Printing.PrintDocument();
            this.printPreviewDialog1 = new System.Windows.Forms.PrintPreviewDialog();
            this.lblCountFramesToPrint = new System.Windows.Forms.Label();
            this.btnClear = new System.Windows.Forms.Button();
            this.SuspendLayout();
            // 
            // btnExit
            // 
            this.btnExit.Font = new System.Drawing.Font("Microsoft Sans Serif", 14.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnExit.Location = new System.Drawing.Point(446, 574);
            this.btnExit.Margin = new System.Windows.Forms.Padding(4);
            this.btnExit.Name = "btnExit";
            this.btnExit.Size = new System.Drawing.Size(129, 64);
            this.btnExit.TabIndex = 12;
            this.btnExit.Text = "Exit";
            this.btnExit.UseVisualStyleBackColor = true;
            this.btnExit.Click += new System.EventHandler(this.btnExit_Click);
            // 
            // Status
            // 
            this.Status.Text = "Status";
            this.Status.Width = 95;
            // 
            // btnPrint
            // 
            this.btnPrint.Font = new System.Drawing.Font("Microsoft Sans Serif", 14.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnPrint.Location = new System.Drawing.Point(37, 574);
            this.btnPrint.Margin = new System.Windows.Forms.Padding(4);
            this.btnPrint.Name = "btnPrint";
            this.btnPrint.Size = new System.Drawing.Size(129, 64);
            this.btnPrint.TabIndex = 11;
            this.btnPrint.Text = "Print";
            this.btnPrint.UseVisualStyleBackColor = true;
            this.btnPrint.Visible = false;
            this.btnPrint.Click += new System.EventHandler(this.btnPrint_Click);
            // 
            // cbPrintAllSeeding
            // 
            this.cbPrintAllSeeding.AutoSize = true;
            this.cbPrintAllSeeding.Enabled = false;
            this.cbPrintAllSeeding.Font = new System.Drawing.Font("Microsoft Sans Serif", 14.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.cbPrintAllSeeding.Location = new System.Drawing.Point(60, 27);
            this.cbPrintAllSeeding.Margin = new System.Windows.Forms.Padding(4);
            this.cbPrintAllSeeding.Name = "cbPrintAllSeeding";
            this.cbPrintAllSeeding.Size = new System.Drawing.Size(168, 28);
            this.cbPrintAllSeeding.TabIndex = 7;
            this.cbPrintAllSeeding.Text = "Print All Seeding";
            this.cbPrintAllSeeding.UseVisualStyleBackColor = true;
            // 
            // partType
            // 
            this.partType.Text = "Part Number";
            this.partType.Width = 124;
            // 
            // shopOrderNumber
            // 
            this.shopOrderNumber.Text = "Shop Order Number";
            this.shopOrderNumber.Width = 171;
            // 
            // lblErrors
            // 
            this.lblErrors.AutoSize = true;
            this.lblErrors.Font = new System.Drawing.Font("Century Gothic", 14.25F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblErrors.Location = new System.Drawing.Point(32, 542);
            this.lblErrors.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.lblErrors.Name = "lblErrors";
            this.lblErrors.Size = new System.Drawing.Size(0, 23);
            this.lblErrors.TabIndex = 13;
            // 
            // ListView1
            // 
            this.ListView1.Columns.AddRange(new System.Windows.Forms.ColumnHeader[] {
            this.frameNumber,
            this.shopOrderNumber,
            this.partType,
            this.Status});
            this.ListView1.Font = new System.Drawing.Font("Segoe UI", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.ListView1.Location = new System.Drawing.Point(37, 174);
            this.ListView1.Margin = new System.Windows.Forms.Padding(4);
            this.ListView1.Name = "ListView1";
            this.ListView1.Size = new System.Drawing.Size(529, 349);
            this.ListView1.TabIndex = 10;
            this.ListView1.UseCompatibleStateImageBehavior = false;
            this.ListView1.View = System.Windows.Forms.View.Details;
            // 
            // frameNumber
            // 
            this.frameNumber.Text = "Frame Number";
            this.frameNumber.Width = 135;
            // 
            // txtPrintAllSpec
            // 
            this.txtPrintAllSpec.Font = new System.Drawing.Font("Microsoft Sans Serif", 14.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.txtPrintAllSpec.Location = new System.Drawing.Point(240, 99);
            this.txtPrintAllSpec.Margin = new System.Windows.Forms.Padding(4);
            this.txtPrintAllSpec.Name = "txtPrintAllSpec";
            this.txtPrintAllSpec.Size = new System.Drawing.Size(183, 29);
            this.txtPrintAllSpec.TabIndex = 9;
            // 
            // Label1
            // 
            this.Label1.AutoSize = true;
            this.Label1.Font = new System.Drawing.Font("Microsoft Sans Serif", 14.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.Label1.Location = new System.Drawing.Point(55, 99);
            this.Label1.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.Label1.Name = "Label1";
            this.Label1.Size = new System.Drawing.Size(133, 24);
            this.Label1.TabIndex = 8;
            this.Label1.Text = "Spec Number:";
            // 
            // lblOperator
            // 
            this.lblOperator.AutoSize = true;
            this.lblOperator.Location = new System.Drawing.Point(358, 9);
            this.lblOperator.Name = "lblOperator";
            this.lblOperator.Size = new System.Drawing.Size(52, 21);
            this.lblOperator.TabIndex = 14;
            this.lblOperator.Text = "label2";
            // 
            // printDialog1
            // 
            this.printDialog1.UseEXDialog = true;
            // 
            // printDocument1
            // 
            this.printDocument1.PrintPage += new System.Drawing.Printing.PrintPageEventHandler(this.printDocument1_PrintPage);
            // 
            // printPreviewDialog1
            // 
            this.printPreviewDialog1.AutoScrollMargin = new System.Drawing.Size(0, 0);
            this.printPreviewDialog1.AutoScrollMinSize = new System.Drawing.Size(0, 0);
            this.printPreviewDialog1.ClientSize = new System.Drawing.Size(400, 300);
            this.printPreviewDialog1.Enabled = true;
            this.printPreviewDialog1.Icon = ((System.Drawing.Icon)(resources.GetObject("printPreviewDialog1.Icon")));
            this.printPreviewDialog1.Name = "printPreviewDialog1";
            this.printPreviewDialog1.Visible = false;
            // 
            // lblCountFramesToPrint
            // 
            this.lblCountFramesToPrint.AutoSize = true;
            this.lblCountFramesToPrint.Location = new System.Drawing.Point(66, 149);
            this.lblCountFramesToPrint.Name = "lblCountFramesToPrint";
            this.lblCountFramesToPrint.Size = new System.Drawing.Size(0, 21);
            this.lblCountFramesToPrint.TabIndex = 15;
            // 
            // btnClear
            // 
            this.btnClear.Font = new System.Drawing.Font("Microsoft Sans Serif", 14.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnClear.Location = new System.Drawing.Point(191, 574);
            this.btnClear.Margin = new System.Windows.Forms.Padding(4);
            this.btnClear.Name = "btnClear";
            this.btnClear.Size = new System.Drawing.Size(129, 64);
            this.btnClear.TabIndex = 16;
            this.btnClear.Text = "Clear";
            this.btnClear.UseVisualStyleBackColor = true;
            this.btnClear.Click += new System.EventHandler(this.btnClear_Click);
            // 
            // BatchPrint
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(9F, 21F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.SystemColors.GradientInactiveCaption;
            this.ClientSize = new System.Drawing.Size(599, 665);
            this.Controls.Add(this.btnClear);
            this.Controls.Add(this.lblCountFramesToPrint);
            this.Controls.Add(this.lblOperator);
            this.Controls.Add(this.btnExit);
            this.Controls.Add(this.btnPrint);
            this.Controls.Add(this.cbPrintAllSeeding);
            this.Controls.Add(this.lblErrors);
            this.Controls.Add(this.ListView1);
            this.Controls.Add(this.txtPrintAllSpec);
            this.Controls.Add(this.Label1);
            this.Font = new System.Drawing.Font("Segoe UI", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.Margin = new System.Windows.Forms.Padding(4, 5, 4, 5);
            this.Name = "BatchPrint";
            this.Text = "BatchPrint";
            this.Load += new System.EventHandler(this.BatchPrint_Load);
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        internal System.Windows.Forms.Button btnExit;
        internal System.Windows.Forms.ColumnHeader Status;
        internal System.Windows.Forms.Button btnPrint;
        internal System.Windows.Forms.CheckBox cbPrintAllSeeding;
        internal System.Windows.Forms.ColumnHeader partType;
        internal System.Windows.Forms.ColumnHeader shopOrderNumber;
        internal System.Windows.Forms.Label lblErrors;
        internal System.Windows.Forms.ListView ListView1;
        internal System.Windows.Forms.ColumnHeader frameNumber;
        internal System.Windows.Forms.TextBox txtPrintAllSpec;
        internal System.Windows.Forms.Label Label1;
        public System.Windows.Forms.Label lblOperator;
        private System.Windows.Forms.PrintDialog printDialog1;
        private System.Drawing.Printing.PrintDocument printDocument1;
        private System.Windows.Forms.PrintPreviewDialog printPreviewDialog1;
        private System.Windows.Forms.Label lblCountFramesToPrint;
        internal System.Windows.Forms.Button btnClear;
    }
}