using System;
using System.Drawing;
using System.Windows.Forms;
using YouDrawIGuess.Interfaces;
using YouDrawIGuess.Models;
using YouDrawIGuess.Utils; // 新增：引用 FileHelper 所在的命名空间

namespace YouDrawIGuess.Forms
{
    public partial class WordManageForm : Form
    {
        private readonly IWordService _wordService;
        private DataGridView dgvWords;
        private Button btnAdd;
        private Button btnEdit;
        private Button btnDelete;
        private Button btnImport;

        // 新增：声明进度条控件
        private ProgressBar pbImportProgress;

        public WordManageForm(IWordService wordService)
        {
            _wordService = wordService ?? throw new ArgumentNullException(nameof(wordService));
            InitializeComponent();
            LoadWords();
        }

        private void InitializeComponent()
        {
            Text = "词库管理";
            Size = new Size(720, 480);
            StartPosition = FormStartPosition.CenterParent;
            MinimumSize = new Size(500, 360);
            Font = new Font("微软雅黑", 9F);

            var bottomPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 52,
                Padding = new Padding(10, 10, 10, 6),
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                AutoSize = false
            };

            btnAdd = new Button
            {
                Text = "添加",
                Width = 88,
                Height = 32,
                BackColor = Color.LightGreen,
                FlatStyle = FlatStyle.Flat
            };
            btnAdd.Click += BtnAdd_Click;

            btnEdit = new Button
            {
                Text = "修改",
                Width = 88,
                Height = 32,
                BackColor = Color.LightBlue,
                FlatStyle = FlatStyle.Flat
            };
            btnEdit.Click += BtnEdit_Click;

            btnDelete = new Button
            {
                Text = "删除",
                Width = 88,
                Height = 32,
                BackColor = Color.MistyRose,
                FlatStyle = FlatStyle.Flat
            };
            btnDelete.Click += BtnDelete_Click;

            btnImport = new Button
            {
                Text = "从文件导入",
                Width = 110,
                Height = 32,
                BackColor = Color.LightGoldenrodYellow,
                FlatStyle = FlatStyle.Flat
            };
            btnImport.Click += BtnImport_Click;

            // 新增：初始化进度条
            pbImportProgress = new ProgressBar
            {
                Width = 120,
                Height = 32, // 与按钮高度保持一致
                Visible = false, // 默认隐藏，只有在导入时才显示
                Style = ProgressBarStyle.Continuous,
                Margin = new Padding(10, 0, 0, 0) // 左侧留出一些边距
            };

            bottomPanel.Controls.Add(btnAdd);
            bottomPanel.Controls.Add(btnEdit);
            bottomPanel.Controls.Add(btnDelete);
            bottomPanel.Controls.Add(btnImport);
            bottomPanel.Controls.Add(pbImportProgress); // 将进度条添加到面板中

            dgvWords = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                RowHeadersVisible = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = SystemColors.Window
            };

            Controls.Add(dgvWords);
            Controls.Add(bottomPanel);
        }

        private void LoadWords()
        {
            try
            {
                var words = _wordService.GetAllWords();
                dgvWords.DataSource = null;
                dgvWords.AutoGenerateColumns = true;
                dgvWords.DataSource = words;
                ConfigureGridColumns();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"读取词库失败：{ex.Message}", "错误",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ConfigureGridColumns()
        {
            if (dgvWords.Columns.Count == 0)
                return;

            if (dgvWords.Columns["Id"] != null)
            {
                dgvWords.Columns["Id"].Visible = false;
                dgvWords.Columns["Id"].ReadOnly = true;
            }

            if (dgvWords.Columns["Category"] != null)
                dgvWords.Columns["Category"].HeaderText = "分类";

            if (dgvWords.Columns["Content"] != null)
                dgvWords.Columns["Content"].HeaderText = "词语";
        }

        private Word GetSelectedWord()
        {
            if (dgvWords.CurrentRow == null)
                return null;
            return dgvWords.CurrentRow.DataBoundItem as Word;
        }

        private void BtnAdd_Click(object sender, EventArgs e)
        {
            if (!TryEditWordDialog(null, out Word word))
                return;

            try
            {
                _wordService.AddWord(word);
                LoadWords();
                MessageBox.Show("已添加。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"添加失败：{ex.Message}", "错误",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnEdit_Click(object sender, EventArgs e)
        {
            var selected = GetSelectedWord();
            if (selected == null)
            {
                MessageBox.Show("请先选中一行要修改的词语。", "提示",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (!TryEditWordDialog(selected, out Word edited))
                return;

            try
            {
                edited.Id = selected.Id;
                _wordService.UpdateWord(edited);
                LoadWords();
                MessageBox.Show("已保存修改。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"保存失败：{ex.Message}", "错误",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnDelete_Click(object sender, EventArgs e)
        {
            var selected = GetSelectedWord();
            if (selected == null)
            {
                MessageBox.Show("请先选中一行要删除的词语。", "提示",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var r = MessageBox.Show(
                $"确定删除「{selected.Category}」下的词语「{selected.Content}」吗？",
                "确认删除",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question,
                MessageBoxDefaultButton.Button2);

            if (r != DialogResult.Yes)
                return;

            try
            {
                _wordService.DeleteWord(selected.Id);
                LoadWords();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"删除失败：{ex.Message}", "错误",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // 修改：改为 async 异步方法，并支持更新进度条
        private async void BtnImport_Click(object sender, EventArgs e)
        {
            using (var dlg = new OpenFileDialog())
            {
                dlg.Title = "选择词库文本文件（每行：分类|词语）";
                dlg.Filter = "文本文件 (*.txt)|*.txt|所有文件 (*.*)|*.*";
                dlg.RestoreDirectory = true;
                if (dlg.ShowDialog() != DialogResult.OK)
                    return;

                try
                {
                    // 1. 导入开始时，禁用按钮并重置、显示进度条
                    btnImport.Enabled = false;
                    pbImportProgress.Value = 0;
                    pbImportProgress.Visible = true;

                    // 2. 创建进度更新的回调
                    var progress = new Progress<int>(percent =>
                    {
                        pbImportProgress.Value = percent;
                    });

                    // 3. 调用支持进度报告的异步导入方法（不卡界面）
                    await FileHelper.ImportWordsAsync(dlg.FileName, _wordService, progress);

                    LoadWords();
                    MessageBox.Show("导入完成并已自动过滤非法字符。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"导入失败：{ex.Message}", "错误",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                finally
                {
                    // 4. 导入结束后，恢复按钮可用状态，隐藏进度条
                    btnImport.Enabled = true;
                    pbImportProgress.Visible = false;
                }
            }
        }

        /// <summary>弹出对话框编辑分类与词语；existing 为 null 表示添加。</summary>
        private static bool TryEditWordDialog(Word existing, out Word word)
        {
            word = null;

            using (var f = new Form())
            {
                f.Text = existing == null ? "添加词语" : "修改词语";
                f.Width = 360;
                f.Height = 200;
                f.FormBorderStyle = FormBorderStyle.FixedDialog;
                f.StartPosition = FormStartPosition.CenterParent;
                f.MaximizeBox = false;
                f.MinimizeBox = false;
                f.Font = new Font("微软雅黑", 9F);

                var lblCat = new Label { Text = "分类：", Left = 16, Top = 22, Width = 56, AutoSize = false };
                var txtCat = new TextBox { Left = 78, Top = 18, Width = 240, Text = existing?.Category ?? "" };
                var lblWord = new Label { Text = "词语：", Left = 16, Top = 62, Width = 56, AutoSize = false };
                var txtWord = new TextBox { Left = 78, Top = 58, Width = 240, Text = existing?.Content ?? "" };

                var btnOk = new Button
                {
                    Text = "确定",
                    Left = 150,
                    Top = 112,
                    Width = 80,
                    DialogResult = DialogResult.OK
                };
                var btnCancel = new Button
                {
                    Text = "取消",
                    Left = 238,
                    Top = 112,
                    Width = 80,
                    DialogResult = DialogResult.Cancel
                };

                f.Controls.AddRange(new Control[] { lblCat, txtCat, lblWord, txtWord, btnOk, btnCancel });
                f.AcceptButton = btnOk;
                f.CancelButton = btnCancel;

                if (f.ShowDialog() != DialogResult.OK)
                    return false;

                var cat = txtCat.Text.Trim();
                var content = txtWord.Text.Trim();
                if (string.IsNullOrEmpty(cat) || string.IsNullOrEmpty(content))
                {
                    MessageBox.Show("分类和词语均不能为空。", "提示",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return false;
                }

                word = new Word
                {
                    Id = existing?.Id ?? 0,
                    Category = cat,
                    Content = content
                };
                return true;
            }
        }
    }
}