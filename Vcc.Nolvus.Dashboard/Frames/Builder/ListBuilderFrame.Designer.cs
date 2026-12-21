namespace Vcc.Nolvus.Dashboard.Frames.Builder
{
    partial class ListBuilderFrame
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

        #region Component Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this.LblStepText = new System.Windows.Forms.Label();
            this.TabMain = new System.Windows.Forms.TabControl();
            this.TabDetails = new System.Windows.Forms.TabPage();
            this.TabCompile = new System.Windows.Forms.TabPage();
            this.PnlDetails = new System.Windows.Forms.Panel();
            this.PnlTree = new System.Windows.Forms.Panel();
            this.LblInstance = new System.Windows.Forms.Label();
            this.TxtInstance = new System.Windows.Forms.TextBox();
            this.BtnBrowseInstance = new Vcc.Nolvus.Components.Controls.FlatButton();
            this.LblProfile = new System.Windows.Forms.Label();
            this.CmbProfile = new System.Windows.Forms.ComboBox();
            this.LblDomain = new System.Windows.Forms.Label();
            this.TxtDomain = new System.Windows.Forms.TextBox();
            this.LblImage = new System.Windows.Forms.Label();
            this.TxtWjImage = new System.Windows.Forms.TextBox();
            this.BtnBrowseImage = new Vcc.Nolvus.Components.Controls.FlatButton();
            this.PicCover = new System.Windows.Forms.PictureBox();
            this.LblWjAuthor = new System.Windows.Forms.Label();
            this.TxtWjAuthor = new System.Windows.Forms.TextBox();
            this.LblVersion = new System.Windows.Forms.Label();
            this.TxtVersion = new System.Windows.Forms.TextBox();
            this.LblWjName = new System.Windows.Forms.Label();
            this.TxtWjName = new System.Windows.Forms.TextBox();
            this.LblDescription = new System.Windows.Forms.Label();
            this.TxtWjDescription = new System.Windows.Forms.TextBox();
            this.LblDownloads = new System.Windows.Forms.Label();
            this.TxtDownloads = new System.Windows.Forms.TextBox();
            this.BtnBrowseDownloads = new Vcc.Nolvus.Components.Controls.FlatButton();
            this.LblOutput = new System.Windows.Forms.Label();
            this.TxtOutput = new System.Windows.Forms.TextBox();
            this.BtnBrowseOutput = new Vcc.Nolvus.Components.Controls.FlatButton();
            this.LblReadme = new System.Windows.Forms.Label();
            this.TxtWjReadme = new System.Windows.Forms.TextBox();
            this.LblWjWebsite = new System.Windows.Forms.Label();
            this.TxtWjWebsite = new System.Windows.Forms.TextBox();
            this.LblCommunity = new System.Windows.Forms.Label();
            this.TxtWjCommunity = new System.Windows.Forms.TextBox();
            this.LblMachineUrl = new System.Windows.Forms.Label();
            this.TxtWjMachineUrl = new System.Windows.Forms.TextBox();
            this.ChkNsfw = new System.Windows.Forms.CheckBox();
            this.ChkTextureRecompression = new System.Windows.Forms.CheckBox();
            this.ChkAutoReport = new System.Windows.Forms.CheckBox();
            this.ChkNymphPackage = new System.Windows.Forms.CheckBox();
            this.ChkWabbajack = new System.Windows.Forms.CheckBox();
            this.LblAdditionalProfiles = new System.Windows.Forms.Label();
            this.ClbAdditionalProfiles = new System.Windows.Forms.CheckedListBox();
            this.BtnWjMods = new Vcc.Nolvus.Components.Controls.FlatButton();
            this.LblWjMods = new System.Windows.Forms.Label();
            this.LblHint = new System.Windows.Forms.Label();
            this.LblTreeHint = new System.Windows.Forms.Label();
            this.TreeRoot = new System.Windows.Forms.TreeView();
            this.LblCompileStatus = new System.Windows.Forms.Label();
            this.PnlLog = new System.Windows.Forms.Panel();
            this.TxtLog = new System.Windows.Forms.TextBox();
            this.BtnBack = new Vcc.Nolvus.Components.Controls.FlatButton();
            this.BtnStop = new Vcc.Nolvus.Components.Controls.FlatButton();
            this.BtnOpenOutput = new Vcc.Nolvus.Components.Controls.FlatButton();
            this.BtnBuild = new Vcc.Nolvus.Components.Controls.FlatButton();
            this.BtnImportWj = new Vcc.Nolvus.Components.Controls.FlatButton();
            this.TabMain.SuspendLayout();
            this.TabDetails.SuspendLayout();
            this.TabCompile.SuspendLayout();
            this.PnlDetails.SuspendLayout();
            this.PnlTree.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.PicCover)).BeginInit();
            this.PnlLog.SuspendLayout();
            this.SuspendLayout();
            //
            // LblStepText
            //
            this.LblStepText.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.LblStepText.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(50)))), ((int)(((byte)(60)))), ((int)(((byte)(53)))));
            this.LblStepText.Font = new System.Drawing.Font("Segoe UI", 15F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.LblStepText.ForeColor = System.Drawing.Color.White;
            this.LblStepText.Location = new System.Drawing.Point(3, 1);
            this.LblStepText.Name = "LblStepText";
            this.LblStepText.Size = new System.Drawing.Size(1101, 37);
            this.LblStepText.TabIndex = 20;
            this.LblStepText.Text = "List Builder - Create a list";
            this.LblStepText.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            //
            // TabMain
            //
            this.TabMain.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom)
            | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.TabMain.Controls.Add(this.TabDetails);
            this.TabMain.Controls.Add(this.TabCompile);
            this.TabMain.DrawMode = System.Windows.Forms.TabDrawMode.OwnerDrawFixed;
            this.TabMain.Font = new System.Drawing.Font("Segoe UI Semibold", 9.5F);
            this.TabMain.ItemSize = new System.Drawing.Size(190, 34);
            this.TabMain.Location = new System.Drawing.Point(6, 44);
            this.TabMain.Name = "TabMain";
            this.TabMain.SelectedIndex = 0;
            this.TabMain.Size = new System.Drawing.Size(1095, 600);
            this.TabMain.SizeMode = System.Windows.Forms.TabSizeMode.Fixed;
            this.TabMain.TabIndex = 0;
            this.TabMain.DrawItem += new System.Windows.Forms.DrawItemEventHandler(this.TabMain_DrawItem);
            //
            // TabDetails
            //
            this.TabDetails.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(50)))), ((int)(((byte)(60)))), ((int)(((byte)(53)))));
            this.TabDetails.Controls.Add(this.PnlTree);
            this.TabDetails.Controls.Add(this.PnlDetails);
            this.TabDetails.Location = new System.Drawing.Point(4, 38);
            this.TabDetails.Name = "TabDetails";
            this.TabDetails.Size = new System.Drawing.Size(1087, 558);
            this.TabDetails.TabIndex = 0;
            this.TabDetails.Text = "Modlist Details";
            this.TabDetails.UseVisualStyleBackColor = false;
            //
            // TabCompile
            //
            this.TabCompile.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(50)))), ((int)(((byte)(60)))), ((int)(((byte)(53)))));
            this.TabCompile.Controls.Add(this.PnlLog);
            this.TabCompile.Controls.Add(this.LblCompileStatus);
            this.TabCompile.Location = new System.Drawing.Point(4, 38);
            this.TabCompile.Name = "TabCompile";
            this.TabCompile.Size = new System.Drawing.Size(1087, 558);
            this.TabCompile.TabIndex = 1;
            this.TabCompile.Text = "Compilation";
            this.TabCompile.UseVisualStyleBackColor = false;
            //
            // PnlDetails
            //
            this.PnlDetails.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom)
            | System.Windows.Forms.AnchorStyles.Left)));
            this.PnlDetails.AutoScroll = true;
            this.PnlDetails.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.PnlDetails.Controls.Add(this.LblInstance);
            this.PnlDetails.Controls.Add(this.TxtInstance);
            this.PnlDetails.Controls.Add(this.BtnBrowseInstance);
            this.PnlDetails.Controls.Add(this.LblProfile);
            this.PnlDetails.Controls.Add(this.CmbProfile);
            this.PnlDetails.Controls.Add(this.LblDomain);
            this.PnlDetails.Controls.Add(this.TxtDomain);
            this.PnlDetails.Controls.Add(this.LblImage);
            this.PnlDetails.Controls.Add(this.TxtWjImage);
            this.PnlDetails.Controls.Add(this.BtnBrowseImage);
            this.PnlDetails.Controls.Add(this.PicCover);
            this.PnlDetails.Controls.Add(this.LblWjAuthor);
            this.PnlDetails.Controls.Add(this.TxtWjAuthor);
            this.PnlDetails.Controls.Add(this.LblVersion);
            this.PnlDetails.Controls.Add(this.TxtVersion);
            this.PnlDetails.Controls.Add(this.LblWjName);
            this.PnlDetails.Controls.Add(this.TxtWjName);
            this.PnlDetails.Controls.Add(this.LblDescription);
            this.PnlDetails.Controls.Add(this.TxtWjDescription);
            this.PnlDetails.Controls.Add(this.LblDownloads);
            this.PnlDetails.Controls.Add(this.TxtDownloads);
            this.PnlDetails.Controls.Add(this.BtnBrowseDownloads);
            this.PnlDetails.Controls.Add(this.LblOutput);
            this.PnlDetails.Controls.Add(this.TxtOutput);
            this.PnlDetails.Controls.Add(this.BtnBrowseOutput);
            this.PnlDetails.Controls.Add(this.LblReadme);
            this.PnlDetails.Controls.Add(this.TxtWjReadme);
            this.PnlDetails.Controls.Add(this.LblWjWebsite);
            this.PnlDetails.Controls.Add(this.TxtWjWebsite);
            this.PnlDetails.Controls.Add(this.LblCommunity);
            this.PnlDetails.Controls.Add(this.TxtWjCommunity);
            this.PnlDetails.Controls.Add(this.LblMachineUrl);
            this.PnlDetails.Controls.Add(this.TxtWjMachineUrl);
            this.PnlDetails.Controls.Add(this.ChkNsfw);
            this.PnlDetails.Controls.Add(this.ChkTextureRecompression);
            this.PnlDetails.Controls.Add(this.ChkAutoReport);
            this.PnlDetails.Controls.Add(this.ChkNymphPackage);
            this.PnlDetails.Controls.Add(this.ChkWabbajack);
            this.PnlDetails.Controls.Add(this.LblAdditionalProfiles);
            this.PnlDetails.Controls.Add(this.ClbAdditionalProfiles);
            this.PnlDetails.Controls.Add(this.BtnWjMods);
            this.PnlDetails.Controls.Add(this.LblWjMods);
            this.PnlDetails.Controls.Add(this.LblHint);
            this.PnlDetails.Location = new System.Drawing.Point(6, 6);
            this.PnlDetails.Name = "PnlDetails";
            this.PnlDetails.Size = new System.Drawing.Size(560, 546);
            this.PnlDetails.TabIndex = 0;
            //
            // LblInstance
            //
            this.LblInstance.AutoSize = true;
            this.LblInstance.ForeColor = System.Drawing.Color.White;
            this.LblInstance.Location = new System.Drawing.Point(10, 12);
            this.LblInstance.Name = "LblInstance";
            this.LblInstance.TabIndex = 1;
            this.LblInstance.Text = "MO2 instance folder";
            //
            // TxtInstance
            //
            this.TxtInstance.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(50)))), ((int)(((byte)(60)))), ((int)(((byte)(53)))));
            this.TxtInstance.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.TxtInstance.ForeColor = System.Drawing.Color.White;
            this.TxtInstance.Location = new System.Drawing.Point(146, 9);
            this.TxtInstance.Name = "TxtInstance";
            this.TxtInstance.Size = new System.Drawing.Size(308, 20);
            this.TxtInstance.TabIndex = 2;
            this.TxtInstance.Leave += new System.EventHandler(this.TxtInstance_Leave);
            //
            // BtnBrowseInstance
            //
            this.BtnBrowseInstance.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(50)))), ((int)(((byte)(60)))), ((int)(((byte)(53)))));
            this.BtnBrowseInstance.BorderColor = System.Drawing.Color.Gray;
            this.BtnBrowseInstance.ForeColor = System.Drawing.Color.White;
            this.BtnBrowseInstance.Font = new System.Drawing.Font("Segoe UI Semibold", 9F);
            this.BtnBrowseInstance.Location = new System.Drawing.Point(460, 6);
            this.BtnBrowseInstance.Name = "BtnBrowseInstance";
            this.BtnBrowseInstance.OnHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(83)))), ((int)(((byte)(83)))), ((int)(((byte)(83)))));
            this.BtnBrowseInstance.Size = new System.Drawing.Size(68, 26);
            this.BtnBrowseInstance.TabIndex = 3;
            this.BtnBrowseInstance.Text = "Browse";
            this.BtnBrowseInstance.UseVisualStyleBackColor = false;
            this.BtnBrowseInstance.Click += new System.EventHandler(this.BtnBrowseInstance_Click);
            //
            // LblProfile
            //
            this.LblProfile.AutoSize = true;
            this.LblProfile.ForeColor = System.Drawing.Color.White;
            this.LblProfile.Location = new System.Drawing.Point(10, 40);
            this.LblProfile.Name = "LblProfile";
            this.LblProfile.TabIndex = 4;
            this.LblProfile.Text = "Profile";
            //
            // CmbProfile
            //
            this.CmbProfile.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(50)))), ((int)(((byte)(60)))), ((int)(((byte)(53)))));
            this.CmbProfile.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.CmbProfile.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.CmbProfile.ForeColor = System.Drawing.Color.White;
            this.CmbProfile.Location = new System.Drawing.Point(76, 37);
            this.CmbProfile.Name = "CmbProfile";
            this.CmbProfile.Size = new System.Drawing.Size(172, 21);
            this.CmbProfile.TabIndex = 5;
            //
            // LblDomain
            //
            this.LblDomain.AutoSize = true;
            this.LblDomain.ForeColor = System.Drawing.Color.White;
            this.LblDomain.Location = new System.Drawing.Point(260, 40);
            this.LblDomain.Name = "LblDomain";
            this.LblDomain.TabIndex = 6;
            this.LblDomain.Text = "Domain";
            //
            // TxtDomain
            //
            this.TxtDomain.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(50)))), ((int)(((byte)(60)))), ((int)(((byte)(53)))));
            this.TxtDomain.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.TxtDomain.ForeColor = System.Drawing.Color.White;
            this.TxtDomain.Location = new System.Drawing.Point(316, 37);
            this.TxtDomain.Name = "TxtDomain";
            this.TxtDomain.Size = new System.Drawing.Size(138, 20);
            this.TxtDomain.TabIndex = 7;
            this.TxtDomain.Text = "skyrimspecialedition";
            //
            // LblImage
            //
            this.LblImage.AutoSize = true;
            this.LblImage.ForeColor = System.Drawing.Color.White;
            this.LblImage.Location = new System.Drawing.Point(10, 68);
            this.LblImage.Name = "LblImage";
            this.LblImage.TabIndex = 8;
            this.LblImage.Text = "Image";
            //
            // TxtWjImage
            //
            this.TxtWjImage.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(50)))), ((int)(((byte)(60)))), ((int)(((byte)(53)))));
            this.TxtWjImage.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.TxtWjImage.ForeColor = System.Drawing.Color.White;
            this.TxtWjImage.Location = new System.Drawing.Point(76, 65);
            this.TxtWjImage.Name = "TxtWjImage";
            this.TxtWjImage.Size = new System.Drawing.Size(378, 20);
            this.TxtWjImage.TabIndex = 9;
            this.TxtWjImage.Leave += new System.EventHandler(this.TxtWjImage_Leave);
            //
            // BtnBrowseImage
            //
            this.BtnBrowseImage.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(50)))), ((int)(((byte)(60)))), ((int)(((byte)(53)))));
            this.BtnBrowseImage.BorderColor = System.Drawing.Color.Gray;
            this.BtnBrowseImage.ForeColor = System.Drawing.Color.White;
            this.BtnBrowseImage.Font = new System.Drawing.Font("Segoe UI Semibold", 9F);
            this.BtnBrowseImage.Location = new System.Drawing.Point(460, 62);
            this.BtnBrowseImage.Name = "BtnBrowseImage";
            this.BtnBrowseImage.OnHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(83)))), ((int)(((byte)(83)))), ((int)(((byte)(83)))));
            this.BtnBrowseImage.Size = new System.Drawing.Size(68, 26);
            this.BtnBrowseImage.TabIndex = 10;
            this.BtnBrowseImage.Text = "Browse";
            this.BtnBrowseImage.UseVisualStyleBackColor = false;
            this.BtnBrowseImage.Click += new System.EventHandler(this.BtnBrowseImage_Click);
            //
            // PicCover
            //
            this.PicCover.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(25)))), ((int)(((byte)(25)))), ((int)(((byte)(25)))));
            this.PicCover.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.PicCover.Location = new System.Drawing.Point(10, 94);
            this.PicCover.Name = "PicCover";
            this.PicCover.Size = new System.Drawing.Size(518, 180);
            this.PicCover.SizeMode = System.Windows.Forms.PictureBoxSizeMode.Zoom;
            this.PicCover.TabIndex = 11;
            this.PicCover.TabStop = false;
            //
            // LblWjAuthor
            //
            this.LblWjAuthor.AutoSize = true;
            this.LblWjAuthor.ForeColor = System.Drawing.Color.White;
            this.LblWjAuthor.Location = new System.Drawing.Point(10, 286);
            this.LblWjAuthor.Name = "LblWjAuthor";
            this.LblWjAuthor.TabIndex = 12;
            this.LblWjAuthor.Text = "Author";
            //
            // TxtWjAuthor
            //
            this.TxtWjAuthor.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(50)))), ((int)(((byte)(60)))), ((int)(((byte)(53)))));
            this.TxtWjAuthor.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.TxtWjAuthor.ForeColor = System.Drawing.Color.White;
            this.TxtWjAuthor.Location = new System.Drawing.Point(76, 283);
            this.TxtWjAuthor.Name = "TxtWjAuthor";
            this.TxtWjAuthor.Size = new System.Drawing.Size(196, 20);
            this.TxtWjAuthor.TabIndex = 13;
            //
            // LblVersion
            //
            this.LblVersion.AutoSize = true;
            this.LblVersion.ForeColor = System.Drawing.Color.White;
            this.LblVersion.Location = new System.Drawing.Point(286, 286);
            this.LblVersion.Name = "LblVersion";
            this.LblVersion.TabIndex = 14;
            this.LblVersion.Text = "Version";
            //
            // TxtVersion
            //
            this.TxtVersion.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(50)))), ((int)(((byte)(60)))), ((int)(((byte)(53)))));
            this.TxtVersion.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.TxtVersion.ForeColor = System.Drawing.Color.White;
            this.TxtVersion.Location = new System.Drawing.Point(336, 283);
            this.TxtVersion.Name = "TxtVersion";
            this.TxtVersion.Size = new System.Drawing.Size(100, 20);
            this.TxtVersion.TabIndex = 15;
            this.TxtVersion.Text = "1.0.0";
            //
            // LblWjName
            //
            this.LblWjName.AutoSize = true;
            this.LblWjName.ForeColor = System.Drawing.Color.White;
            this.LblWjName.Location = new System.Drawing.Point(10, 314);
            this.LblWjName.Name = "LblWjName";
            this.LblWjName.TabIndex = 16;
            this.LblWjName.Text = "Title";
            //
            // TxtWjName
            //
            this.TxtWjName.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(50)))), ((int)(((byte)(60)))), ((int)(((byte)(53)))));
            this.TxtWjName.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.TxtWjName.ForeColor = System.Drawing.Color.White;
            this.TxtWjName.Location = new System.Drawing.Point(76, 311);
            this.TxtWjName.Name = "TxtWjName";
            this.TxtWjName.Size = new System.Drawing.Size(378, 20);
            this.TxtWjName.TabIndex = 17;
            //
            // LblDescription
            //
            this.LblDescription.AutoSize = true;
            this.LblDescription.ForeColor = System.Drawing.Color.White;
            this.LblDescription.Location = new System.Drawing.Point(10, 342);
            this.LblDescription.Name = "LblDescription";
            this.LblDescription.TabIndex = 18;
            this.LblDescription.Text = "Description";
            //
            // TxtWjDescription
            //
            this.TxtWjDescription.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(50)))), ((int)(((byte)(60)))), ((int)(((byte)(53)))));
            this.TxtWjDescription.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.TxtWjDescription.ForeColor = System.Drawing.Color.White;
            this.TxtWjDescription.Location = new System.Drawing.Point(76, 339);
            this.TxtWjDescription.Multiline = true;
            this.TxtWjDescription.Name = "TxtWjDescription";
            this.TxtWjDescription.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.TxtWjDescription.Size = new System.Drawing.Size(378, 74);
            this.TxtWjDescription.TabIndex = 19;
            //
            // LblDownloads
            //
            this.LblDownloads.AutoSize = true;
            this.LblDownloads.ForeColor = System.Drawing.Color.White;
            this.LblDownloads.Location = new System.Drawing.Point(10, 424);
            this.LblDownloads.Name = "LblDownloads";
            this.LblDownloads.TabIndex = 20;
            this.LblDownloads.Text = "Downloads folder";
            //
            // TxtDownloads
            //
            this.TxtDownloads.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(50)))), ((int)(((byte)(60)))), ((int)(((byte)(53)))));
            this.TxtDownloads.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.TxtDownloads.ForeColor = System.Drawing.Color.White;
            this.TxtDownloads.Location = new System.Drawing.Point(128, 421);
            this.TxtDownloads.Name = "TxtDownloads";
            this.TxtDownloads.Size = new System.Drawing.Size(326, 20);
            this.TxtDownloads.TabIndex = 21;
            //
            // BtnBrowseDownloads
            //
            this.BtnBrowseDownloads.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(50)))), ((int)(((byte)(60)))), ((int)(((byte)(53)))));
            this.BtnBrowseDownloads.BorderColor = System.Drawing.Color.Gray;
            this.BtnBrowseDownloads.ForeColor = System.Drawing.Color.White;
            this.BtnBrowseDownloads.Font = new System.Drawing.Font("Segoe UI Semibold", 9F);
            this.BtnBrowseDownloads.Location = new System.Drawing.Point(460, 418);
            this.BtnBrowseDownloads.Name = "BtnBrowseDownloads";
            this.BtnBrowseDownloads.OnHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(83)))), ((int)(((byte)(83)))), ((int)(((byte)(83)))));
            this.BtnBrowseDownloads.Size = new System.Drawing.Size(68, 26);
            this.BtnBrowseDownloads.TabIndex = 22;
            this.BtnBrowseDownloads.Text = "Browse";
            this.BtnBrowseDownloads.UseVisualStyleBackColor = false;
            this.BtnBrowseDownloads.Click += new System.EventHandler(this.BtnBrowseDownloads_Click);
            //
            // LblOutput
            //
            this.LblOutput.AutoSize = true;
            this.LblOutput.ForeColor = System.Drawing.Color.White;
            this.LblOutput.Location = new System.Drawing.Point(10, 452);
            this.LblOutput.Name = "LblOutput";
            this.LblOutput.TabIndex = 23;
            this.LblOutput.Text = "Export destination";
            //
            // TxtOutput
            //
            this.TxtOutput.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(50)))), ((int)(((byte)(60)))), ((int)(((byte)(53)))));
            this.TxtOutput.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.TxtOutput.ForeColor = System.Drawing.Color.White;
            this.TxtOutput.Location = new System.Drawing.Point(128, 449);
            this.TxtOutput.Name = "TxtOutput";
            this.TxtOutput.Size = new System.Drawing.Size(326, 20);
            this.TxtOutput.TabIndex = 24;
            //
            // BtnBrowseOutput
            //
            this.BtnBrowseOutput.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(50)))), ((int)(((byte)(60)))), ((int)(((byte)(53)))));
            this.BtnBrowseOutput.BorderColor = System.Drawing.Color.Gray;
            this.BtnBrowseOutput.ForeColor = System.Drawing.Color.White;
            this.BtnBrowseOutput.Font = new System.Drawing.Font("Segoe UI Semibold", 9F);
            this.BtnBrowseOutput.Location = new System.Drawing.Point(460, 446);
            this.BtnBrowseOutput.Name = "BtnBrowseOutput";
            this.BtnBrowseOutput.OnHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(83)))), ((int)(((byte)(83)))), ((int)(((byte)(83)))));
            this.BtnBrowseOutput.Size = new System.Drawing.Size(68, 26);
            this.BtnBrowseOutput.TabIndex = 25;
            this.BtnBrowseOutput.Text = "Browse";
            this.BtnBrowseOutput.UseVisualStyleBackColor = false;
            this.BtnBrowseOutput.Click += new System.EventHandler(this.BtnBrowseOutput_Click);
            //
            // LblReadme
            //
            this.LblReadme.AutoSize = true;
            this.LblReadme.ForeColor = System.Drawing.Color.White;
            this.LblReadme.Location = new System.Drawing.Point(10, 480);
            this.LblReadme.Name = "LblReadme";
            this.LblReadme.TabIndex = 26;
            this.LblReadme.Text = "Documentation";
            //
            // TxtWjReadme
            //
            this.TxtWjReadme.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(50)))), ((int)(((byte)(60)))), ((int)(((byte)(53)))));
            this.TxtWjReadme.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.TxtWjReadme.ForeColor = System.Drawing.Color.White;
            this.TxtWjReadme.Location = new System.Drawing.Point(160, 477);
            this.TxtWjReadme.Name = "TxtWjReadme";
            this.TxtWjReadme.Size = new System.Drawing.Size(294, 20);
            this.TxtWjReadme.TabIndex = 27;
            //
            // LblWjWebsite
            //
            this.LblWjWebsite.AutoSize = true;
            this.LblWjWebsite.ForeColor = System.Drawing.Color.White;
            this.LblWjWebsite.Location = new System.Drawing.Point(10, 508);
            this.LblWjWebsite.Name = "LblWjWebsite";
            this.LblWjWebsite.TabIndex = 28;
            this.LblWjWebsite.Text = "Website";
            //
            // TxtWjWebsite
            //
            this.TxtWjWebsite.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(50)))), ((int)(((byte)(60)))), ((int)(((byte)(53)))));
            this.TxtWjWebsite.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.TxtWjWebsite.ForeColor = System.Drawing.Color.White;
            this.TxtWjWebsite.Location = new System.Drawing.Point(160, 505);
            this.TxtWjWebsite.Name = "TxtWjWebsite";
            this.TxtWjWebsite.Size = new System.Drawing.Size(294, 20);
            this.TxtWjWebsite.TabIndex = 29;
            //
            // LblCommunity
            //
            this.LblCommunity.AutoSize = true;
            this.LblCommunity.ForeColor = System.Drawing.Color.White;
            this.LblCommunity.Location = new System.Drawing.Point(10, 536);
            this.LblCommunity.Name = "LblCommunity";
            this.LblCommunity.TabIndex = 30;
            this.LblCommunity.Text = "Community";
            //
            // TxtWjCommunity
            //
            this.TxtWjCommunity.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(50)))), ((int)(((byte)(60)))), ((int)(((byte)(53)))));
            this.TxtWjCommunity.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.TxtWjCommunity.ForeColor = System.Drawing.Color.White;
            this.TxtWjCommunity.Location = new System.Drawing.Point(160, 533);
            this.TxtWjCommunity.Name = "TxtWjCommunity";
            this.TxtWjCommunity.Size = new System.Drawing.Size(294, 20);
            this.TxtWjCommunity.TabIndex = 31;
            //
            // LblMachineUrl
            //
            this.LblMachineUrl.AutoSize = true;
            this.LblMachineUrl.ForeColor = System.Drawing.Color.White;
            this.LblMachineUrl.Location = new System.Drawing.Point(10, 564);
            this.LblMachineUrl.Name = "LblMachineUrl";
            this.LblMachineUrl.TabIndex = 32;
            this.LblMachineUrl.Text = "Machine URL";
            //
            // TxtWjMachineUrl
            //
            this.TxtWjMachineUrl.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(50)))), ((int)(((byte)(60)))), ((int)(((byte)(53)))));
            this.TxtWjMachineUrl.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.TxtWjMachineUrl.ForeColor = System.Drawing.Color.White;
            this.TxtWjMachineUrl.Location = new System.Drawing.Point(160, 561);
            this.TxtWjMachineUrl.Name = "TxtWjMachineUrl";
            this.TxtWjMachineUrl.Size = new System.Drawing.Size(294, 20);
            this.TxtWjMachineUrl.TabIndex = 33;
            //
            // ChkNsfw
            //
            this.ChkNsfw.AutoSize = true;
            this.ChkNsfw.ForeColor = System.Drawing.Color.White;
            this.ChkNsfw.Location = new System.Drawing.Point(10, 590);
            this.ChkNsfw.Name = "ChkNsfw";
            this.ChkNsfw.TabIndex = 34;
            this.ChkNsfw.Text = "Not Safe For Work (NSFW)";
            this.ChkNsfw.UseVisualStyleBackColor = false;
            //
            // ChkTextureRecompression
            //
            this.ChkTextureRecompression.AutoSize = true;
            this.ChkTextureRecompression.ForeColor = System.Drawing.Color.White;
            this.ChkTextureRecompression.Location = new System.Drawing.Point(240, 590);
            this.ChkTextureRecompression.Name = "ChkTextureRecompression";
            this.ChkTextureRecompression.TabIndex = 35;
            this.ChkTextureRecompression.Text = "Enable Texture Recompression";
            this.ChkTextureRecompression.UseVisualStyleBackColor = false;
            //
            // ChkAutoReport
            //
            this.ChkAutoReport.AutoSize = true;
            this.ChkAutoReport.ForeColor = System.Drawing.Color.White;
            this.ChkAutoReport.Location = new System.Drawing.Point(10, 614);
            this.ChkAutoReport.Name = "ChkAutoReport";
            this.ChkAutoReport.TabIndex = 36;
            this.ChkAutoReport.Text = "Auto-generate Modlist HTML Report";
            this.ChkAutoReport.UseVisualStyleBackColor = false;
            //
            // ChkNymphPackage
            //
            this.ChkNymphPackage.AutoSize = true;
            this.ChkNymphPackage.Checked = true;
            this.ChkNymphPackage.CheckState = System.Windows.Forms.CheckState.Checked;
            this.ChkNymphPackage.ForeColor = System.Drawing.Color.White;
            this.ChkNymphPackage.Location = new System.Drawing.Point(240, 638);
            this.ChkNymphPackage.Name = "ChkNymphPackage";
            this.ChkNymphPackage.TabIndex = 37;
            this.ChkNymphPackage.Text = "Also build Nymph InstallPackage.zip";
            this.ChkNymphPackage.UseVisualStyleBackColor = false;
            //
            // ChkWabbajack
            //
            this.ChkWabbajack.AutoSize = true;
            this.ChkWabbajack.Checked = true;
            this.ChkWabbajack.CheckState = System.Windows.Forms.CheckState.Checked;
            this.ChkWabbajack.ForeColor = System.Drawing.Color.White;
            this.ChkWabbajack.Location = new System.Drawing.Point(10, 638);
            this.ChkWabbajack.Name = "ChkWabbajack";
            this.ChkWabbajack.TabIndex = 43;
            this.ChkWabbajack.Text = "Build a Wabbajack file (.wabbajack)";
            this.ChkWabbajack.UseVisualStyleBackColor = false;
            //
            // LblAdditionalProfiles
            //
            this.LblAdditionalProfiles.AutoSize = true;
            this.LblAdditionalProfiles.ForeColor = System.Drawing.Color.White;
            this.LblAdditionalProfiles.Location = new System.Drawing.Point(10, 674);
            this.LblAdditionalProfiles.Name = "LblAdditionalProfiles";
            this.LblAdditionalProfiles.TabIndex = 38;
            this.LblAdditionalProfiles.Text = "Additional profile(s)";
            //
            // ClbAdditionalProfiles
            //
            this.ClbAdditionalProfiles.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(50)))), ((int)(((byte)(60)))), ((int)(((byte)(53)))));
            this.ClbAdditionalProfiles.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.ClbAdditionalProfiles.CheckOnClick = true;
            this.ClbAdditionalProfiles.ForeColor = System.Drawing.Color.White;
            this.ClbAdditionalProfiles.FormattingEnabled = true;
            this.ClbAdditionalProfiles.Location = new System.Drawing.Point(160, 666);
            this.ClbAdditionalProfiles.Name = "ClbAdditionalProfiles";
            this.ClbAdditionalProfiles.Size = new System.Drawing.Size(294, 64);
            this.ClbAdditionalProfiles.TabIndex = 39;
            //
            // BtnWjMods
            //
            this.BtnWjMods.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(50)))), ((int)(((byte)(60)))), ((int)(((byte)(53)))));
            this.BtnWjMods.BorderColor = System.Drawing.Color.Gray;
            this.BtnWjMods.ForeColor = System.Drawing.Color.White;
            this.BtnWjMods.Font = new System.Drawing.Font("Segoe UI Semibold", 9F);
            this.BtnWjMods.Location = new System.Drawing.Point(10, 738);
            this.BtnWjMods.Name = "BtnWjMods";
            this.BtnWjMods.OnHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(83)))), ((int)(((byte)(83)))), ((int)(((byte)(83)))));
            this.BtnWjMods.Size = new System.Drawing.Size(180, 28);
            this.BtnWjMods.TabIndex = 40;
            this.BtnWjMods.Text = "Include / Skip mods...";
            this.BtnWjMods.UseVisualStyleBackColor = false;
            this.BtnWjMods.Click += new System.EventHandler(this.BtnWjMods_Click);
            //
            // LblWjMods
            //
            this.LblWjMods.AutoSize = true;
            this.LblWjMods.ForeColor = System.Drawing.Color.Silver;
            this.LblWjMods.Location = new System.Drawing.Point(200, 743);
            this.LblWjMods.Name = "LblWjMods";
            this.LblWjMods.TabIndex = 41;
            this.LblWjMods.Text = "No mod Include / Skip overrides";
            //
            // LblHint
            //
            this.LblHint.Font = new System.Drawing.Font("Segoe UI", 8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.LblHint.ForeColor = System.Drawing.Color.Silver;
            this.LblHint.Location = new System.Drawing.Point(10, 774);
            this.LblHint.Name = "LblHint";
            this.LblHint.Size = new System.Drawing.Size(518, 56);
            this.LblHint.TabIndex = 42;
            this.LblHint.Text = "Compile List builds the checked outputs into the export destination folder. Files go to InstallPackage.xml and InstallPackage.zip (Nymph site) and <Title>.wabbajack (Wabbajack). The cover preview works for WebP, PNG and JPG. The tree on the right sets Ignore / No Match Include / Include for the MO2 root folders; MO2 runtime folders default to No Match Include so the list installs complete, and root backup folders default to Ignore. Include / Skip mods applies to the Wabbajack build only. Import Wabbajack settings loads a .compiler_settings file into this form.";
            //
            // PnlTree
            //
            this.PnlTree.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom)
            | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.PnlTree.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.PnlTree.Controls.Add(this.TreeRoot);
            this.PnlTree.Controls.Add(this.LblTreeHint);
            this.PnlTree.Location = new System.Drawing.Point(572, 6);
            this.PnlTree.Name = "PnlTree";
            this.PnlTree.Size = new System.Drawing.Size(509, 546);
            this.PnlTree.TabIndex = 1;
            //
            // LblTreeHint
            //
            this.LblTreeHint.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.LblTreeHint.Font = new System.Drawing.Font("Segoe UI", 8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.LblTreeHint.ForeColor = System.Drawing.Color.Silver;
            this.LblTreeHint.Location = new System.Drawing.Point(4, 5);
            this.LblTreeHint.Name = "LblTreeHint";
            this.LblTreeHint.Size = new System.Drawing.Size(499, 18);
            this.LblTreeHint.TabIndex = 0;
            this.LblTreeHint.Text = "MO2 root tree. Click a mode at the right side of a row to change it.";
            //
            // TreeRoot
            //
            this.TreeRoot.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom)
            | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.TreeRoot.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(35)))), ((int)(((byte)(35)))), ((int)(((byte)(35)))));
            this.TreeRoot.BorderStyle = System.Windows.Forms.BorderStyle.None;
            this.TreeRoot.DrawMode = System.Windows.Forms.TreeViewDrawMode.OwnerDrawText;
            this.TreeRoot.ForeColor = System.Drawing.Color.White;
            this.TreeRoot.FullRowSelect = true;
            this.TreeRoot.HideSelection = false;
            this.TreeRoot.ItemHeight = 22;
            this.TreeRoot.Location = new System.Drawing.Point(4, 26);
            this.TreeRoot.Name = "TreeRoot";
            this.TreeRoot.ShowLines = false;
            this.TreeRoot.ShowPlusMinus = true;
            this.TreeRoot.ShowRootLines = false;
            this.TreeRoot.Size = new System.Drawing.Size(499, 512);
            this.TreeRoot.TabIndex = 1;
            this.TreeRoot.BeforeExpand += new System.Windows.Forms.TreeViewCancelEventHandler(this.TreeRoot_BeforeExpand);
            this.TreeRoot.DrawNode += new System.Windows.Forms.DrawTreeNodeEventHandler(this.TreeRoot_DrawNode);
            this.TreeRoot.NodeMouseClick += new System.Windows.Forms.TreeNodeMouseClickEventHandler(this.TreeRoot_NodeMouseClick);
            //
            // LblCompileStatus
            //
            this.LblCompileStatus.AutoSize = true;
            this.LblCompileStatus.ForeColor = System.Drawing.Color.Silver;
            this.LblCompileStatus.Location = new System.Drawing.Point(10, 8);
            this.LblCompileStatus.Name = "LblCompileStatus";
            this.LblCompileStatus.TabIndex = 0;
            this.LblCompileStatus.Text = "Ready. Set the details, then click Compile List.";
            //
            // PnlLog
            //
            this.PnlLog.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom)
            | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.PnlLog.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.PnlLog.Controls.Add(this.TxtLog);
            this.PnlLog.Location = new System.Drawing.Point(6, 32);
            this.PnlLog.Name = "PnlLog";
            this.PnlLog.Size = new System.Drawing.Size(1075, 520);
            this.PnlLog.TabIndex = 1;
            //
            // TxtLog
            //
            this.TxtLog.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(25)))), ((int)(((byte)(25)))), ((int)(((byte)(25)))));
            this.TxtLog.BorderStyle = System.Windows.Forms.BorderStyle.None;
            this.TxtLog.Dock = System.Windows.Forms.DockStyle.Fill;
            this.TxtLog.Font = new System.Drawing.Font("Consolas", 8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.TxtLog.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(220)))), ((int)(((byte)(220)))), ((int)(((byte)(220)))));
            this.TxtLog.Location = new System.Drawing.Point(0, 0);
            this.TxtLog.Multiline = true;
            this.TxtLog.Name = "TxtLog";
            this.TxtLog.ReadOnly = true;
            this.TxtLog.ScrollBars = System.Windows.Forms.ScrollBars.Both;
            this.TxtLog.Size = new System.Drawing.Size(1073, 518);
            this.TxtLog.TabIndex = 0;
            this.TxtLog.WordWrap = false;
            //
            // BtnBack
            //
            this.BtnBack.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
            this.BtnBack.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(50)))), ((int)(((byte)(60)))), ((int)(((byte)(53)))));
            this.BtnBack.BorderColor = System.Drawing.Color.Gray;
            this.BtnBack.ForeColor = System.Drawing.Color.White;
            this.BtnBack.Font = new System.Drawing.Font("Segoe UI Semibold", 9F);
            this.BtnBack.Location = new System.Drawing.Point(8, 650);
            this.BtnBack.Name = "BtnBack";
            this.BtnBack.OnHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(83)))), ((int)(((byte)(83)))), ((int)(((byte)(83)))));
            this.BtnBack.Size = new System.Drawing.Size(90, 42);
            this.BtnBack.TabIndex = 21;
            this.BtnBack.Text = "Back";
            this.BtnBack.UseVisualStyleBackColor = false;
            this.BtnBack.Click += new System.EventHandler(this.BtnBack_Click);
            //
            // BtnStop
            //
            this.BtnStop.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
            this.BtnStop.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(50)))), ((int)(((byte)(60)))), ((int)(((byte)(53)))));
            this.BtnStop.BorderColor = System.Drawing.Color.Gray;
            this.BtnStop.Enabled = false;
            this.BtnStop.ForeColor = System.Drawing.Color.White;
            this.BtnStop.Font = new System.Drawing.Font("Segoe UI Semibold", 9F);
            this.BtnStop.Location = new System.Drawing.Point(106, 650);
            this.BtnStop.Name = "BtnStop";
            this.BtnStop.OnHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(83)))), ((int)(((byte)(83)))), ((int)(((byte)(83)))));
            this.BtnStop.Size = new System.Drawing.Size(90, 42);
            this.BtnStop.TabIndex = 22;
            this.BtnStop.Text = "Stop";
            this.BtnStop.UseVisualStyleBackColor = false;
            this.BtnStop.Click += new System.EventHandler(this.BtnStop_Click);
            //
            // BtnOpenOutput
            //
            this.BtnOpenOutput.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
            this.BtnOpenOutput.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(50)))), ((int)(((byte)(60)))), ((int)(((byte)(53)))));
            this.BtnOpenOutput.BorderColor = System.Drawing.Color.Gray;
            this.BtnOpenOutput.ForeColor = System.Drawing.Color.White;
            this.BtnOpenOutput.Font = new System.Drawing.Font("Segoe UI Semibold", 9F);
            this.BtnOpenOutput.Location = new System.Drawing.Point(204, 650);
            this.BtnOpenOutput.Name = "BtnOpenOutput";
            this.BtnOpenOutput.OnHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(83)))), ((int)(((byte)(83)))), ((int)(((byte)(83)))));
            this.BtnOpenOutput.Size = new System.Drawing.Size(150, 42);
            this.BtnOpenOutput.TabIndex = 23;
            this.BtnOpenOutput.Text = "Open output folder";
            this.BtnOpenOutput.UseVisualStyleBackColor = false;
            this.BtnOpenOutput.Click += new System.EventHandler(this.BtnOpenOutput_Click);
            //
            // BtnImportWj
            //
            this.BtnImportWj.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
            this.BtnImportWj.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(50)))), ((int)(((byte)(60)))), ((int)(((byte)(53)))));
            this.BtnImportWj.BorderColor = System.Drawing.Color.Gray;
            this.BtnImportWj.ForeColor = System.Drawing.Color.White;
            this.BtnImportWj.Font = new System.Drawing.Font("Segoe UI Semibold", 9F);
            this.BtnImportWj.Location = new System.Drawing.Point(362, 650);
            this.BtnImportWj.Name = "BtnImportWj";
            this.BtnImportWj.OnHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(83)))), ((int)(((byte)(83)))), ((int)(((byte)(83)))));
            this.BtnImportWj.Size = new System.Drawing.Size(210, 42);
            this.BtnImportWj.TabIndex = 25;
            this.BtnImportWj.Text = "Import Wabbajack settings...";
            this.BtnImportWj.UseVisualStyleBackColor = false;
            this.BtnImportWj.Click += new System.EventHandler(this.BtnImportWj_Click);
            //
            // BtnBuild
            //
            this.BtnBuild.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right)));
            this.BtnBuild.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(150)))), ((int)(((byte)(74)))), ((int)(((byte)(30)))));
            this.BtnBuild.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(122)))), ((int)(((byte)(48)))));
            this.BtnBuild.ForeColor = System.Drawing.Color.White;
            this.BtnBuild.Font = new System.Drawing.Font("Segoe UI Semibold", 9.5F);
            this.BtnBuild.Location = new System.Drawing.Point(957, 650);
            this.BtnBuild.Name = "BtnBuild";
            this.BtnBuild.OnHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(184)))), ((int)(((byte)(92)))), ((int)(((byte)(38)))));
            this.BtnBuild.Size = new System.Drawing.Size(140, 42);
            this.BtnBuild.TabIndex = 24;
            this.BtnBuild.Text = "Compile List";
            this.BtnBuild.UseVisualStyleBackColor = false;
            this.BtnBuild.Click += new System.EventHandler(this.BtnBuild_Click);
            //
            // ListBuilderFrame
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(50)))), ((int)(((byte)(60)))), ((int)(((byte)(53)))));
            this.Controls.Add(this.TabMain);
            this.Controls.Add(this.LblStepText);
            this.Controls.Add(this.BtnBack);
            this.Controls.Add(this.BtnStop);
            this.Controls.Add(this.BtnOpenOutput);
            this.Controls.Add(this.BtnImportWj);
            this.Controls.Add(this.BtnBuild);
            this.Name = "ListBuilderFrame";
            this.Size = new System.Drawing.Size(1107, 720);
            this.TabMain.ResumeLayout(false);
            this.TabDetails.ResumeLayout(false);
            this.TabCompile.ResumeLayout(false);
            this.TabCompile.PerformLayout();
            this.PnlDetails.ResumeLayout(false);
            this.PnlDetails.PerformLayout();
            this.PnlTree.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.PicCover)).EndInit();
            this.PnlLog.ResumeLayout(false);
            this.PnlLog.PerformLayout();
            this.ResumeLayout(false);
        }

        #endregion

        private System.Windows.Forms.Label LblStepText;
        private System.Windows.Forms.TabControl TabMain;
        private System.Windows.Forms.TabPage TabDetails;
        private System.Windows.Forms.TabPage TabCompile;
        private System.Windows.Forms.Panel PnlDetails;
        private System.Windows.Forms.Panel PnlTree;
        private System.Windows.Forms.Label LblInstance;
        private System.Windows.Forms.TextBox TxtInstance;
        private Components.Controls.FlatButton BtnBrowseInstance;
        private System.Windows.Forms.Label LblProfile;
        private System.Windows.Forms.ComboBox CmbProfile;
        private System.Windows.Forms.Label LblDomain;
        private System.Windows.Forms.TextBox TxtDomain;
        private System.Windows.Forms.Label LblImage;
        private System.Windows.Forms.TextBox TxtWjImage;
        private Components.Controls.FlatButton BtnBrowseImage;
        private System.Windows.Forms.PictureBox PicCover;
        private System.Windows.Forms.Label LblWjAuthor;
        private System.Windows.Forms.TextBox TxtWjAuthor;
        private System.Windows.Forms.Label LblVersion;
        private System.Windows.Forms.TextBox TxtVersion;
        private System.Windows.Forms.Label LblWjName;
        private System.Windows.Forms.TextBox TxtWjName;
        private System.Windows.Forms.Label LblDescription;
        private System.Windows.Forms.TextBox TxtWjDescription;
        private System.Windows.Forms.Label LblDownloads;
        private System.Windows.Forms.TextBox TxtDownloads;
        private Components.Controls.FlatButton BtnBrowseDownloads;
        private System.Windows.Forms.Label LblOutput;
        private System.Windows.Forms.TextBox TxtOutput;
        private Components.Controls.FlatButton BtnBrowseOutput;
        private System.Windows.Forms.Label LblReadme;
        private System.Windows.Forms.TextBox TxtWjReadme;
        private System.Windows.Forms.Label LblWjWebsite;
        private System.Windows.Forms.TextBox TxtWjWebsite;
        private System.Windows.Forms.Label LblCommunity;
        private System.Windows.Forms.TextBox TxtWjCommunity;
        private System.Windows.Forms.Label LblMachineUrl;
        private System.Windows.Forms.TextBox TxtWjMachineUrl;
        private System.Windows.Forms.CheckBox ChkNsfw;
        private System.Windows.Forms.CheckBox ChkTextureRecompression;
        private System.Windows.Forms.CheckBox ChkAutoReport;
        private System.Windows.Forms.CheckBox ChkNymphPackage;
        private System.Windows.Forms.CheckBox ChkWabbajack;
        private System.Windows.Forms.Label LblAdditionalProfiles;
        private System.Windows.Forms.CheckedListBox ClbAdditionalProfiles;
        private Components.Controls.FlatButton BtnWjMods;
        private System.Windows.Forms.Label LblWjMods;
        private System.Windows.Forms.Label LblHint;
        private System.Windows.Forms.Label LblTreeHint;
        private System.Windows.Forms.TreeView TreeRoot;
        private System.Windows.Forms.Label LblCompileStatus;
        private System.Windows.Forms.Panel PnlLog;
        private System.Windows.Forms.TextBox TxtLog;
        private Components.Controls.FlatButton BtnBack;
        private Components.Controls.FlatButton BtnStop;
        private Components.Controls.FlatButton BtnOpenOutput;
        private Components.Controls.FlatButton BtnBuild;
        private Components.Controls.FlatButton BtnImportWj;
    }
}
