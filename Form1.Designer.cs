namespace UdpDataReceiver
{
    partial class Form1
    {
        /// <summary>
        ///  Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        ///  Clean up any resources being used.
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
        ///  Required method for Designer support - do not modify
        ///  the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();
            lblLocalIp = new Label();
            txtLocalIp = new TextBox();
            lblLocalPort = new Label();
            txtLocalPort = new TextBox();
            lblSourceIp = new Label();
            txtSourceIp = new TextBox();
            btnStart = new Button();
            btnStop = new Button();
            btnClear = new Button();
            lblStatus = new Label();
            lblCounters = new Label();
            lblFrames = new Label();
            chartFrames = new PictureBox();
            lblElevation1 = new Label();
            lblElevation2 = new Label();
            lblMileage = new Label();
            ((System.ComponentModel.ISupportInitialize)chartFrames).BeginInit();
            SuspendLayout();
            // 
            // lblLocalIp
            // 
            lblLocalIp.AutoSize = true;
            lblLocalIp.Location = new Point(16, 16);
            lblLocalIp.Name = "lblLocalIp";
            lblLocalIp.Size = new Size(48, 20);
            lblLocalIp.TabIndex = 0;
            lblLocalIp.Text = "本机IP";
            // 
            // txtLocalIp
            // 
            txtLocalIp.Location = new Point(70, 13);
            txtLocalIp.Name = "txtLocalIp";
            txtLocalIp.Size = new Size(140, 27);
            txtLocalIp.TabIndex = 1;
            txtLocalIp.Text = "192.168.1.75";
            // 
            // lblLocalPort
            // 
            lblLocalPort.AutoSize = true;
            lblLocalPort.Location = new Point(220, 16);
            lblLocalPort.Name = "lblLocalPort";
            lblLocalPort.Size = new Size(69, 20);
            lblLocalPort.TabIndex = 2;
            lblLocalPort.Text = "本机端口";
            // 
            // txtLocalPort
            // 
            txtLocalPort.Location = new Point(295, 13);
            txtLocalPort.Name = "txtLocalPort";
            txtLocalPort.Size = new Size(100, 27);
            txtLocalPort.TabIndex = 3;
            txtLocalPort.Text = "5555";
            // 
            // lblSourceIp
            // 
            lblSourceIp.AutoSize = true;
            lblSourceIp.Location = new Point(410, 16);
            lblSourceIp.Name = "lblSourceIp";
            lblSourceIp.Size = new Size(84, 20);
            lblSourceIp.TabIndex = 4;
            lblSourceIp.Text = "数据源IP";
            // 
            // txtSourceIp
            // 
            txtSourceIp.Location = new Point(500, 13);
            txtSourceIp.Name = "txtSourceIp";
            txtSourceIp.Size = new Size(140, 27);
            txtSourceIp.TabIndex = 5;
            txtSourceIp.Text = "192.168.1.2";
            // 
            // btnStart
            // 
            btnStart.Location = new Point(655, 11);
            btnStart.Name = "btnStart";
            btnStart.Size = new Size(60, 30);
            btnStart.TabIndex = 6;
            btnStart.Text = "开始";
            btnStart.UseVisualStyleBackColor = true;
            btnStart.Click += btnStart_Click;
            // 
            // btnStop
            // 
            btnStop.Enabled = false;
            btnStop.Location = new Point(722, 11);
            btnStop.Name = "btnStop";
            btnStop.Size = new Size(60, 30);
            btnStop.TabIndex = 7;
            btnStop.Text = "停止";
            btnStop.UseVisualStyleBackColor = true;
            btnStop.Click += btnStop_Click;
            // 
            // btnClear
            // 
            btnClear.Location = new Point(722, 46);
            btnClear.Name = "btnClear";
            btnClear.Size = new Size(60, 30);
            btnClear.TabIndex = 8;
            btnClear.Text = "清空";
            btnClear.UseVisualStyleBackColor = true;
            btnClear.Click += btnClear_Click;
            // 
            // lblStatus
            // 
            lblStatus.AutoSize = true;
            lblStatus.Location = new Point(16, 52);
            lblStatus.Name = "lblStatus";
            lblStatus.Size = new Size(54, 20);
            lblStatus.TabIndex = 9;
            lblStatus.Text = "未启动";
            // 
            // lblCounters
            // 
            lblCounters.AutoSize = true;
            lblCounters.Location = new Point(16, 76);
            lblCounters.Name = "lblCounters";
            lblCounters.Size = new Size(225, 20);
            lblCounters.TabIndex = 10;
            lblCounters.Text = "已接收总帧数: 0 / 已保存总帧数: 0";
            // 
            // lblFrames
            // 
            lblFrames.AutoSize = true;
            lblFrames.Location = new Point(16, 102);
            lblFrames.Name = "lblFrames";
            lblFrames.Size = new Size(321, 20);
            lblFrames.TabIndex = 11;
            lblFrames.Text = "最新3000帧曲线（横轴: 里程，纵轴: 高程1/高程2）";
            // 
            // chartFrames
            // 
            chartFrames.BackColor = Color.White;
            chartFrames.BorderStyle = BorderStyle.FixedSingle;
            chartFrames.Location = new Point(16, 128);
            chartFrames.Name = "chartFrames";
            chartFrames.Size = new Size(1500, 600);
            chartFrames.TabStop = false;
            chartFrames.TabIndex = 12;
            // 
            // lblElevation1
            // 
            lblElevation1.AutoSize = true;
            lblElevation1.Location = new Point(16, 740);
            lblElevation1.Name = "lblElevation1";
            lblElevation1.Size = new Size(150, 20);
            lblElevation1.TabIndex = 13;
            lblElevation1.Text = "高程1: 未知";
            // 
            // lblElevation2
            // 
            lblElevation2.AutoSize = true;
            lblElevation2.Location = new Point(200, 740);
            lblElevation2.Name = "lblElevation2";
            lblElevation2.Size = new Size(150, 20);
            lblElevation2.TabIndex = 14;
            lblElevation2.Text = "高程2: 未知";
            // 
            // lblMileage
            // 
            lblMileage.AutoSize = true;
            lblMileage.Location = new Point(400, 740);
            lblMileage.Name = "lblMileage";
            lblMileage.Size = new Size(150, 20);
            lblMileage.TabIndex = 15;
            lblMileage.Text = "里程: 未知";
            // 
            // Form1
            // 
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(1536, 780);
            Controls.Add(lblMileage);
            Controls.Add(lblElevation1);
            Controls.Add(lblElevation2);
            Controls.Add(chartFrames);
            Controls.Add(lblFrames);
            Controls.Add(lblCounters);
            Controls.Add(lblStatus);
            Controls.Add(btnClear);
            Controls.Add(btnStop);
            Controls.Add(btnStart);
            Controls.Add(txtSourceIp);
            Controls.Add(lblSourceIp);
            Controls.Add(txtLocalPort);
            Controls.Add(lblLocalPort);
            Controls.Add(txtLocalIp);
            Controls.Add(lblLocalIp);
            Name = "Form1";
            Text = "UDP数据接收器";
            ((System.ComponentModel.ISupportInitialize)chartFrames).EndInit();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private Label lblLocalIp;
        private TextBox txtLocalIp;
        private Label lblLocalPort;
        private TextBox txtLocalPort;
        private Label lblSourceIp;
        private TextBox txtSourceIp;
        private Button btnStart;
        private Button btnStop;
        private Button btnClear;
        private Label lblStatus;
        private Label lblCounters;
        private Label lblFrames;
        private PictureBox chartFrames;
        private Label lblElevation1;
        private Label lblElevation2;
        private Label lblMileage;
    }
}
