namespace SerwisNapraw
{
	partial class FormEdytujZlecenie
	{
		private System.ComponentModel.IContainer components = null;

		protected override void Dispose(bool disposing)
		{
			if (disposing && (components != null)) components.Dispose();
			base.Dispose(disposing);
		}

		#region Windows Form Designer generated code

		private void InitializeComponent()
		{
			this.lblKod = new System.Windows.Forms.Label();
			this.label2 = new System.Windows.Forms.Label();
			this.txtOpis = new System.Windows.Forms.TextBox();
			this.label3 = new System.Windows.Forms.Label();
			this.numRobocizna = new System.Windows.Forms.NumericUpDown();
			this.label4 = new System.Windows.Forms.Label();
			this.numCzesci = new System.Windows.Forms.NumericUpDown();
			this.label5 = new System.Windows.Forms.Label();
			this.txtUzyteCzesci = new System.Windows.Forms.TextBox();
			this.btnZapisz = new System.Windows.Forms.Button();
			this.btnAnuluj = new System.Windows.Forms.Button();
			((System.ComponentModel.ISupportInitialize)(this.numRobocizna)).BeginInit();
			((System.ComponentModel.ISupportInitialize)(this.numCzesci)).BeginInit();
			this.SuspendLayout();
			//
			// lblKod
			//
			this.lblKod.AutoSize = true;
			this.lblKod.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point);
			this.lblKod.Location = new System.Drawing.Point(12, 9);
			this.lblKod.Name = "lblKod";
			this.lblKod.Size = new System.Drawing.Size(150, 19);
			this.lblKod.TabIndex = 0;
			this.lblKod.Text = "Edycja zlecenia";
			//
			// label2
			//
			this.label2.AutoSize = true;
			this.label2.Location = new System.Drawing.Point(12, 45);
			this.label2.Name = "label2";
			this.label2.Size = new System.Drawing.Size(220, 15);
			this.label2.TabIndex = 1;
			this.label2.Text = "Opis usterki / wykonane czynności:";
			//
			// txtOpis
			//
			this.txtOpis.Location = new System.Drawing.Point(12, 63);
			this.txtOpis.Multiline = true;
			this.txtOpis.Name = "txtOpis";
			this.txtOpis.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
			this.txtOpis.Size = new System.Drawing.Size(460, 100);
			this.txtOpis.TabIndex = 2;
			//
			// label3
			//
			this.label3.AutoSize = true;
			this.label3.Location = new System.Drawing.Point(12, 178);
			this.label3.Name = "label3";
			this.label3.Size = new System.Drawing.Size(97, 15);
			this.label3.TabIndex = 3;
			this.label3.Text = "Koszt usługi (zł):";
			//
			// numRobocizna
			//
			this.numRobocizna.Location = new System.Drawing.Point(12, 196);
			this.numRobocizna.Maximum = new decimal(new int[] {
			100000,
			0,
			0,
			0});
			this.numRobocizna.Name = "numRobocizna";
			this.numRobocizna.Size = new System.Drawing.Size(120, 23);
			this.numRobocizna.TabIndex = 4;
			//
			// label4
			//
			this.label4.AutoSize = true;
			this.label4.Location = new System.Drawing.Point(150, 178);
			this.label4.Name = "label4";
			this.label4.Size = new System.Drawing.Size(96, 15);
			this.label4.TabIndex = 5;
			this.label4.Text = "Koszt części (zł):";
			//
			// numCzesci
			//
			this.numCzesci.Location = new System.Drawing.Point(150, 196);
			this.numCzesci.Maximum = new decimal(new int[] {
			100000,
			0,
			0,
			0});
			this.numCzesci.Name = "numCzesci";
			this.numCzesci.Size = new System.Drawing.Size(120, 23);
			this.numCzesci.TabIndex = 6;
			//
			// label5
			//
			this.label5.AutoSize = true;
			this.label5.Location = new System.Drawing.Point(12, 232);
			this.label5.Name = "label5";
			this.label5.Size = new System.Drawing.Size(76, 15);
			this.label5.TabIndex = 7;
			this.label5.Text = "Użyte części:";
			//
			// txtUzyteCzesci
			//
			this.txtUzyteCzesci.Location = new System.Drawing.Point(12, 250);
			this.txtUzyteCzesci.Name = "txtUzyteCzesci";
			this.txtUzyteCzesci.Size = new System.Drawing.Size(460, 23);
			this.txtUzyteCzesci.TabIndex = 8;
			//
			// btnZapisz
			//
			this.btnZapisz.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point);
			this.btnZapisz.Location = new System.Drawing.Point(12, 300);
			this.btnZapisz.Name = "btnZapisz";
			this.btnZapisz.Size = new System.Drawing.Size(226, 40);
			this.btnZapisz.TabIndex = 9;
			this.btnZapisz.Text = "Zapisz zmiany";
			this.btnZapisz.UseVisualStyleBackColor = true;
			//
			// btnAnuluj
			//
			this.btnAnuluj.Location = new System.Drawing.Point(246, 300);
			this.btnAnuluj.Name = "btnAnuluj";
			this.btnAnuluj.Size = new System.Drawing.Size(226, 40);
			this.btnAnuluj.TabIndex = 10;
			this.btnAnuluj.Text = "Anuluj";
			this.btnAnuluj.UseVisualStyleBackColor = true;
			//
			// FormEdytujZlecenie
			//
			this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
			this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
			this.ClientSize = new System.Drawing.Size(484, 352);
			this.Controls.Add(this.btnAnuluj);
			this.Controls.Add(this.btnZapisz);
			this.Controls.Add(this.txtUzyteCzesci);
			this.Controls.Add(this.label5);
			this.Controls.Add(this.numCzesci);
			this.Controls.Add(this.label4);
			this.Controls.Add(this.numRobocizna);
			this.Controls.Add(this.label3);
			this.Controls.Add(this.txtOpis);
			this.Controls.Add(this.label2);
			this.Controls.Add(this.lblKod);
			this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
			this.MaximizeBox = false;
			this.MinimizeBox = false;
			this.Name = "FormEdytujZlecenie";
			this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
			this.Text = "Edycja zlecenia";
			((System.ComponentModel.ISupportInitialize)(this.numRobocizna)).EndInit();
			((System.ComponentModel.ISupportInitialize)(this.numCzesci)).EndInit();
			this.ResumeLayout(false);
			this.PerformLayout();
		}

		#endregion

		private System.Windows.Forms.Label lblKod;
		private System.Windows.Forms.Label label2;
		private System.Windows.Forms.TextBox txtOpis;
		private System.Windows.Forms.Label label3;
		private System.Windows.Forms.NumericUpDown numRobocizna;
		private System.Windows.Forms.Label label4;
		private System.Windows.Forms.NumericUpDown numCzesci;
		private System.Windows.Forms.Label label5;
		private System.Windows.Forms.TextBox txtUzyteCzesci;
		private System.Windows.Forms.Button btnZapisz;
		private System.Windows.Forms.Button btnAnuluj;
	}
}
