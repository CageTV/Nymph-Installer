namespace Vcc.Nolvus.Dashboard.Frames.Settings
{
    partial class NolvusFrame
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
            this.TxtBxPassword = new System.Windows.Forms.TextBox();
            this.TxtBxUserName = new System.Windows.Forms.TextBox();
            this.label3 = new System.Windows.Forms.Label();
            this.label2 = new System.Windows.Forms.Label();
            this.LblCheck = new System.Windows.Forms.Label();
            this.BtnPrevious = new Vcc.Nolvus.Components.Controls.FlatButton();
            this.BtnContinue = new Vcc.Nolvus.Components.Controls.FlatButton();
            this.label1 = new System.Windows.Forms.Label();
            this.BtnSignIn = new Vcc.Nolvus.Components.Controls.FlatButton();
            this.LblSignStatus = new System.Windows.Forms.Label();
            this.label4 = new System.Windows.Forms.Label();
            this.TxtBxToken = new System.Windows.Forms.TextBox();
            this.SuspendLayout();
            // 
            // TxtBxPassword
            // 
            this.TxtBxPassword.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(54)))), ((int)(((byte)(54)))), ((int)(((byte)(54)))));
            this.TxtBxPassword.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.TxtBxPassword.ForeColor = System.Drawing.Color.White;
            this.TxtBxPassword.Location = new System.Drawing.Point(130, 90);
            this.TxtBxPassword.Name = "TxtBxPassword";
            this.TxtBxPassword.PasswordChar = '*';
            this.TxtBxPassword.Size = new System.Drawing.Size(320, 20);
            this.TxtBxPassword.TabIndex = 19;
            // 
            // TxtBxUserName
            // 
            this.TxtBxUserName.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(54)))), ((int)(((byte)(54)))), ((int)(((byte)(54)))));
            this.TxtBxUserName.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.TxtBxUserName.ForeColor = System.Drawing.Color.White;
            this.TxtBxUserName.Location = new System.Drawing.Point(130, 54);
            this.TxtBxUserName.Name = "TxtBxUserName";
            this.TxtBxUserName.Size = new System.Drawing.Size(320, 20);
            this.TxtBxUserName.TabIndex = 18;
            // 
            // label3
            // 
            this.label3.AutoSize = true;
            this.label3.ForeColor = System.Drawing.Color.White;
            this.label3.Location = new System.Drawing.Point(13, 92);
            this.label3.Name = "label3";
            this.label3.Size = new System.Drawing.Size(53, 13);
            this.label3.TabIndex = 17;
            this.label3.Text = "Password";
            // 
            // label2
            // 
            this.label2.AutoSize = true;
            this.label2.ForeColor = System.Drawing.Color.White;
            this.label2.Location = new System.Drawing.Point(13, 56);
            this.label2.Name = "label2";
            this.label2.Size = new System.Drawing.Size(92, 13);
            this.label2.TabIndex = 16;
            this.label2.Text = "Email or username";
            // 
            // LblCheck
            // 
            this.LblCheck.AutoSize = true;
            this.LblCheck.ForeColor = System.Drawing.Color.White;
            this.LblCheck.Location = new System.Drawing.Point(13, 205);
            this.LblCheck.Name = "LblCheck";
            this.LblCheck.Size = new System.Drawing.Size(195, 13);
            this.LblCheck.TabIndex = 15;
            this.LblCheck.Text = "You must select an installation directory!";
            // 
            // BtnPrevious
            // 
            this.BtnPrevious.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right)));
            this.BtnPrevious.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(54)))), ((int)(((byte)(54)))), ((int)(((byte)(54)))));
            this.BtnPrevious.BorderColor = System.Drawing.Color.Gray;
            this.BtnPrevious.ForeColor = System.Drawing.Color.White;
            this.BtnPrevious.Font = new System.Drawing.Font("Segoe UI Semibold", 9F);
            this.BtnPrevious.Location = new System.Drawing.Point(345, 170);
            this.BtnPrevious.Name = "BtnPrevious";
            this.BtnPrevious.OnHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(83)))), ((int)(((byte)(83)))), ((int)(((byte)(83)))));
            this.BtnPrevious.Size = new System.Drawing.Size(94, 42);
            this.BtnPrevious.TabIndex = 14;
            this.BtnPrevious.Text = "Previous";
            this.BtnPrevious.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.BtnPrevious.UseVisualStyleBackColor = false;
            this.BtnPrevious.Click += new System.EventHandler(this.BtnPrevious_Click);
            // 
            // BtnContinue
            // 
            this.BtnContinue.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right)));
            this.BtnContinue.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(54)))), ((int)(((byte)(54)))), ((int)(((byte)(54)))));
            this.BtnContinue.BorderColor = System.Drawing.Color.Gray;
            this.BtnContinue.ForeColor = System.Drawing.Color.White;
            this.BtnContinue.Font = new System.Drawing.Font("Segoe UI Semibold", 9F);
            this.BtnContinue.Location = new System.Drawing.Point(445, 170);
            this.BtnContinue.Name = "BtnContinue";
            this.BtnContinue.OnHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(83)))), ((int)(((byte)(83)))), ((int)(((byte)(83)))));
            this.BtnContinue.Size = new System.Drawing.Size(94, 42);
            this.BtnContinue.TabIndex = 13;
            this.BtnContinue.Text = "Next";
            this.BtnContinue.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.BtnContinue.UseVisualStyleBackColor = false;
            this.BtnContinue.Click += new System.EventHandler(this.BtnContinue_Click);
            // 
            // label1
            // 
            this.label1.AutoSize = true;
            this.label1.ForeColor = System.Drawing.Color.White;
            this.label1.Location = new System.Drawing.Point(13, 15);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(420, 13);
            this.label1.TabIndex = 12;
            this.label1.Text = "Sign in with your nymphnerds.com account to download mods. Manage your account at nymphnerds.com/account.";
            // 
            // BtnSignIn
            // 
            this.BtnSignIn.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(54)))), ((int)(((byte)(54)))), ((int)(((byte)(54)))));
            this.BtnSignIn.BorderColor = System.Drawing.Color.Gray;
            this.BtnSignIn.ForeColor = System.Drawing.Color.White;
            this.BtnSignIn.Font = new System.Drawing.Font("Segoe UI Semibold", 9F);
            this.BtnSignIn.Location = new System.Drawing.Point(465, 80);
            this.BtnSignIn.Name = "BtnSignIn";
            this.BtnSignIn.OnHoverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(83)))), ((int)(((byte)(83)))), ((int)(((byte)(83)))));
            this.BtnSignIn.Size = new System.Drawing.Size(94, 34);
            this.BtnSignIn.TabIndex = 20;
            this.BtnSignIn.Text = "Sign in";
            this.BtnSignIn.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.BtnSignIn.UseVisualStyleBackColor = false;
            this.BtnSignIn.Click += new System.EventHandler(this.BtnSignIn_Click);
            // 
            // LblSignStatus
            // 
            this.LblSignStatus.AutoSize = true;
            this.LblSignStatus.ForeColor = System.Drawing.Color.Gray;
            this.LblSignStatus.Location = new System.Drawing.Point(130, 122);
            this.LblSignStatus.Name = "LblSignStatus";
            this.LblSignStatus.Size = new System.Drawing.Size(71, 13);
            this.LblSignStatus.TabIndex = 21;
            this.LblSignStatus.Text = "Not signed in.";
            // 
            // label4
            // 
            this.label4.AutoSize = true;
            this.label4.ForeColor = System.Drawing.Color.White;
            this.label4.Location = new System.Drawing.Point(13, 165);
            this.label4.Name = "label4";
            this.label4.Size = new System.Drawing.Size(126, 13);
            this.label4.TabIndex = 22;
            this.label4.Text = "Installer token (optional)";
            // 
            // TxtBxToken
            // 
            this.TxtBxToken.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(54)))), ((int)(((byte)(54)))), ((int)(((byte)(54)))));
            this.TxtBxToken.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.TxtBxToken.ForeColor = System.Drawing.Color.White;
            this.TxtBxToken.Location = new System.Drawing.Point(160, 163);
            this.TxtBxToken.Name = "TxtBxToken";
            this.TxtBxToken.PasswordChar = '*';
            this.TxtBxToken.Size = new System.Drawing.Size(290, 20);
            this.TxtBxToken.TabIndex = 23;
            // 
            // NolvusFrame
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(54)))), ((int)(((byte)(54)))), ((int)(((byte)(54)))));
            this.Controls.Add(this.TxtBxToken);
            this.Controls.Add(this.label4);
            this.Controls.Add(this.LblSignStatus);
            this.Controls.Add(this.BtnSignIn);
            this.Controls.Add(this.TxtBxPassword);
            this.Controls.Add(this.TxtBxUserName);
            this.Controls.Add(this.label3);
            this.Controls.Add(this.label2);
            this.Controls.Add(this.LblCheck);
            this.Controls.Add(this.BtnPrevious);
            this.Controls.Add(this.BtnContinue);
            this.Controls.Add(this.label1);
            this.Name = "NolvusFrame";
            this.Size = new System.Drawing.Size(554, 231);
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.TextBox TxtBxPassword;
        private System.Windows.Forms.TextBox TxtBxUserName;
        private System.Windows.Forms.Label label3;
        private System.Windows.Forms.Label label2;
        private System.Windows.Forms.Label LblCheck;
        private Components.Controls.FlatButton BtnPrevious;
        private Components.Controls.FlatButton BtnContinue;
        private System.Windows.Forms.Label label1;
        private Components.Controls.FlatButton BtnSignIn;
        private System.Windows.Forms.Label LblSignStatus;
        private System.Windows.Forms.Label label4;
        private System.Windows.Forms.TextBox TxtBxToken;
    }
}
