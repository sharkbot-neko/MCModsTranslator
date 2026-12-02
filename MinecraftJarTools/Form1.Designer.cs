using MinecraftJarTools.Controls;

namespace MinecraftJarTools
{
    partial class Form1
    {
        /// <summary>
        ///  Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = new System.ComponentModel.Container();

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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(Form1));
            lblJar = new Label();
            modPath = new TextBox();
            openMods = new Button();
            settingsGroup = new GroupBox();
            hintLabel = new Label();
            extraBox = new TextBox();
            lblExtra = new Label();
            showKeyCheck = new CheckBox();
            apiKeyBox = new TextBox();
            lblApiKey = new Label();
            retranslateAllCheck = new CheckBox();
            serviceCombo = new ComboBox();
            lblService = new Label();
            sourceLangLabel = new Label();
            lblSource = new Label();
            targetLangCombo = new ComboBox();
            lblTarget = new Label();
            langFileCombo = new ComboBox();
            lblLangFile = new Label();
            translateButton = new Button();
            cancelButton = new Button();
            exportButton = new Button();
            applyButton = new Button();
            progressBar = new ProgressBar();
            statusLabel = new Label();
            grid = new BufferedDataGridView();
            settingsGroup.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)grid).BeginInit();
            SuspendLayout();
            // 
            // lblJar
            // 
            lblJar.AutoSize = true;
            lblJar.Location = new Point(12, 15);
            lblJar.Name = "lblJar";
            lblJar.Size = new Size(63, 15);
            lblJar.TabIndex = 0;
            lblJar.Text = "JARファイル:";
            // 
            // modPath
            // 
            modPath.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            modPath.Location = new Point(90, 11);
            modPath.Name = "modPath";
            modPath.PlaceholderText = "JAR ファイルを選択するか、ここにドラッグ＆ドロップしてください";
            modPath.ReadOnly = true;
            modPath.Size = new Size(966, 23);
            modPath.TabIndex = 1;
            // 
            // openMods
            // 
            openMods.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            openMods.Location = new Point(1068, 10);
            openMods.Name = "openMods";
            openMods.Size = new Size(100, 27);
            openMods.TabIndex = 2;
            openMods.Text = "JARを開く...";
            openMods.UseVisualStyleBackColor = true;
            openMods.Click += openMods_Click;
            // 
            // settingsGroup
            // 
            settingsGroup.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            settingsGroup.Controls.Add(hintLabel);
            settingsGroup.Controls.Add(extraBox);
            settingsGroup.Controls.Add(lblExtra);
            settingsGroup.Controls.Add(showKeyCheck);
            settingsGroup.Controls.Add(apiKeyBox);
            settingsGroup.Controls.Add(lblApiKey);
            settingsGroup.Controls.Add(retranslateAllCheck);
            settingsGroup.Controls.Add(serviceCombo);
            settingsGroup.Controls.Add(lblService);
            settingsGroup.Controls.Add(sourceLangLabel);
            settingsGroup.Controls.Add(lblSource);
            settingsGroup.Controls.Add(targetLangCombo);
            settingsGroup.Controls.Add(lblTarget);
            settingsGroup.Controls.Add(langFileCombo);
            settingsGroup.Controls.Add(lblLangFile);
            settingsGroup.Location = new Point(12, 46);
            settingsGroup.Name = "settingsGroup";
            settingsGroup.Size = new Size(1156, 148);
            settingsGroup.TabIndex = 3;
            settingsGroup.TabStop = false;
            settingsGroup.Text = "読み込み・翻訳設定";
            // 
            // hintLabel
            // 
            hintLabel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            hintLabel.AutoEllipsis = true;
            hintLabel.ForeColor = SystemColors.GrayText;
            hintLabel.Location = new Point(12, 124);
            hintLabel.Name = "hintLabel";
            hintLabel.Size = new Size(1128, 18);
            hintLabel.TabIndex = 14;
            hintLabel.Text = "翻訳サービスを選択してください。";
            // 
            // extraBox
            // 
            extraBox.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            extraBox.Location = new Point(570, 96);
            extraBox.Name = "extraBox";
            extraBox.Size = new Size(574, 23);
            extraBox.TabIndex = 13;
            // 
            // lblExtra
            // 
            lblExtra.AutoSize = true;
            lblExtra.Location = new Point(505, 100);
            lblExtra.Name = "lblExtra";
            lblExtra.Size = new Size(58, 15);
            lblExtra.TabIndex = 12;
            lblExtra.Text = "追加設定:";
            // 
            // showKeyCheck
            // 
            showKeyCheck.AutoSize = true;
            showKeyCheck.Location = new Point(442, 98);
            showKeyCheck.Name = "showKeyCheck";
            showKeyCheck.Size = new Size(50, 19);
            showKeyCheck.TabIndex = 11;
            showKeyCheck.Text = "表示";
            showKeyCheck.UseVisualStyleBackColor = true;
            showKeyCheck.CheckedChanged += showKeyCheck_CheckedChanged;
            // 
            // apiKeyBox
            // 
            apiKeyBox.Location = new Point(135, 96);
            apiKeyBox.Name = "apiKeyBox";
            apiKeyBox.Size = new Size(295, 23);
            apiKeyBox.TabIndex = 10;
            apiKeyBox.UseSystemPasswordChar = true;
            // 
            // lblApiKey
            // 
            lblApiKey.AutoSize = true;
            lblApiKey.Location = new Point(12, 100);
            lblApiKey.Name = "lblApiKey";
            lblApiKey.Size = new Size(45, 15);
            lblApiKey.TabIndex = 9;
            lblApiKey.Text = "APIキー:";
            // 
            // retranslateAllCheck
            // 
            retranslateAllCheck.AutoSize = true;
            retranslateAllCheck.Location = new Point(735, 62);
            retranslateAllCheck.Name = "retranslateAllCheck";
            retranslateAllCheck.Size = new Size(110, 19);
            retranslateAllCheck.TabIndex = 8;
            retranslateAllCheck.Text = "すべて再翻訳する";
            retranslateAllCheck.UseVisualStyleBackColor = true;
            // 
            // serviceCombo
            // 
            serviceCombo.DropDownStyle = ComboBoxStyle.DropDownList;
            serviceCombo.FormattingEnabled = true;
            serviceCombo.Location = new Point(500, 60);
            serviceCombo.Name = "serviceCombo";
            serviceCombo.Size = new Size(220, 23);
            serviceCombo.TabIndex = 7;
            serviceCombo.SelectedIndexChanged += serviceCombo_SelectedIndexChanged;
            // 
            // lblService
            // 
            lblService.AutoSize = true;
            lblService.Location = new Point(430, 64);
            lblService.Name = "lblService";
            lblService.Size = new Size(45, 15);
            lblService.TabIndex = 6;
            lblService.Text = "サービス:";
            // 
            // sourceLangLabel
            // 
            sourceLangLabel.BorderStyle = BorderStyle.Fixed3D;
            sourceLangLabel.Location = new Point(335, 60);
            sourceLangLabel.Name = "sourceLangLabel";
            sourceLangLabel.Size = new Size(80, 23);
            sourceLangLabel.TabIndex = 5;
            sourceLangLabel.Text = "-";
            sourceLangLabel.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // lblSource
            // 
            lblSource.AutoSize = true;
            lblSource.Location = new Point(275, 64);
            lblSource.Name = "lblSource";
            lblSource.Size = new Size(46, 15);
            lblSource.TabIndex = 4;
            lblSource.Text = "翻訳元:";
            // 
            // targetLangCombo
            // 
            targetLangCombo.FormattingEnabled = true;
            targetLangCombo.Location = new Point(90, 60);
            targetLangCombo.Name = "targetLangCombo";
            targetLangCombo.Size = new Size(170, 23);
            targetLangCombo.TabIndex = 3;
            // 
            // lblTarget
            // 
            lblTarget.AutoSize = true;
            lblTarget.Location = new Point(12, 64);
            lblTarget.Name = "lblTarget";
            lblTarget.Size = new Size(46, 15);
            lblTarget.TabIndex = 2;
            lblTarget.Text = "翻訳先:";
            // 
            // langFileCombo
            // 
            langFileCombo.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            langFileCombo.DropDownStyle = ComboBoxStyle.DropDownList;
            langFileCombo.FormattingEnabled = true;
            langFileCombo.IntegralHeight = false;
            langFileCombo.Location = new Point(100, 24);
            langFileCombo.MaxDropDownItems = 20;
            langFileCombo.Name = "langFileCombo";
            langFileCombo.Size = new Size(1044, 23);
            langFileCombo.TabIndex = 1;
            langFileCombo.SelectedIndexChanged += langFileCombo_SelectedIndexChanged;
            // 
            // lblLangFile
            // 
            lblLangFile.AutoSize = true;
            lblLangFile.Location = new Point(12, 28);
            lblLangFile.Name = "lblLangFile";
            lblLangFile.Size = new Size(68, 15);
            lblLangFile.TabIndex = 0;
            lblLangFile.Text = "言語ファイル:";
            // 
            // translateButton
            // 
            translateButton.Location = new Point(12, 206);
            translateButton.Name = "translateButton";
            translateButton.Size = new Size(110, 34);
            translateButton.TabIndex = 4;
            translateButton.Text = "翻訳開始";
            translateButton.UseVisualStyleBackColor = true;
            translateButton.Click += translateButton_Click;
            // 
            // cancelButton
            // 
            cancelButton.Enabled = false;
            cancelButton.Location = new Point(130, 206);
            cancelButton.Name = "cancelButton";
            cancelButton.Size = new Size(105, 34);
            cancelButton.TabIndex = 5;
            cancelButton.Text = "キャンセル";
            cancelButton.UseVisualStyleBackColor = true;
            cancelButton.Click += cancelButton_Click;
            // 
            // exportButton
            // 
            exportButton.Enabled = false;
            exportButton.Location = new Point(243, 206);
            exportButton.Name = "exportButton";
            exportButton.Size = new Size(145, 34);
            exportButton.TabIndex = 6;
            exportButton.Text = "翻訳ファイルを保存...";
            exportButton.UseVisualStyleBackColor = true;
            exportButton.Click += exportButton_Click;
            // 
            // applyButton
            // 
            applyButton.Enabled = false;
            applyButton.Location = new Point(396, 206);
            applyButton.Name = "applyButton";
            applyButton.Size = new Size(180, 34);
            applyButton.TabIndex = 7;
            applyButton.Text = "適用してJARを保存...";
            applyButton.UseVisualStyleBackColor = true;
            applyButton.Click += applyButton_Click;
            // 
            // progressBar
            // 
            progressBar.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            progressBar.Location = new Point(590, 214);
            progressBar.Name = "progressBar";
            progressBar.Size = new Size(578, 20);
            progressBar.TabIndex = 8;
            // 
            // statusLabel
            // 
            statusLabel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            statusLabel.AutoEllipsis = true;
            statusLabel.Location = new Point(12, 247);
            statusLabel.Name = "statusLabel";
            statusLabel.Size = new Size(1156, 18);
            statusLabel.TabIndex = 9;
            statusLabel.Text = "JAR ファイルを開いてください。";
            // 
            // grid
            // 
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.AllowUserToResizeRows = false;
            grid.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.BackgroundColor = SystemColors.Window;
            grid.ClipboardCopyMode = DataGridViewClipboardCopyMode.EnableAlwaysIncludeHeaderText;
            grid.ColumnHeadersHeight = 28;
            grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            grid.Location = new Point(12, 272);
            grid.MultiSelect = false;
            grid.Name = "grid";
            grid.RowHeadersVisible = false;
            grid.RowTemplate.Height = 24;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.Size = new Size(1156, 476);
            grid.TabIndex = 10;
            grid.CellEndEdit += grid_CellEndEdit;
            grid.CellFormatting += grid_CellFormatting;
            grid.CellValueChanged += grid_CellValueChanged;
            grid.CurrentCellDirtyStateChanged += grid_CurrentCellDirtyStateChanged;
            grid.DataError += grid_DataError;
            // 
            // Form1
            // 
            AllowDrop = true;
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(1180, 760);
            Controls.Add(grid);
            Controls.Add(statusLabel);
            Controls.Add(progressBar);
            Controls.Add(applyButton);
            Controls.Add(exportButton);
            Controls.Add(cancelButton);
            Controls.Add(translateButton);
            Controls.Add(settingsGroup);
            Controls.Add(openMods);
            Controls.Add(modPath);
            Controls.Add(lblJar);
            Icon = (Icon)resources.GetObject("$this.Icon");
            MinimumSize = new Size(1024, 680);
            Name = "Form1";
            StartPosition = FormStartPosition.CenterScreen;
            Text = "Minecraft Mods 翻訳ツール";
            FormClosing += Form1_FormClosing;
            DragDrop += Form1_DragDrop;
            DragEnter += Form1_DragEnter;
            settingsGroup.ResumeLayout(false);
            settingsGroup.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)grid).EndInit();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private Label lblJar;
        private TextBox modPath;
        private Button openMods;
        private GroupBox settingsGroup;
        private Label lblLangFile;
        private ComboBox langFileCombo;
        private Label lblTarget;
        private ComboBox targetLangCombo;
        private Label lblSource;
        private Label sourceLangLabel;
        private Label lblService;
        private ComboBox serviceCombo;
        private CheckBox retranslateAllCheck;
        private Label lblApiKey;
        private TextBox apiKeyBox;
        private CheckBox showKeyCheck;
        private Label lblExtra;
        private TextBox extraBox;
        private Label hintLabel;
        private Button translateButton;
        private Button cancelButton;
        private Button exportButton;
        private Button applyButton;
        private ProgressBar progressBar;
        private Label statusLabel;
        private BufferedDataGridView grid;
        private DataGridViewCheckBoxColumn colInclude;
        private DataGridViewTextBoxColumn colKey;
        private DataGridViewTextBoxColumn colSource;
        private DataGridViewTextBoxColumn colTarget;
        private DataGridViewTextBoxColumn colStatus;
    }
}
