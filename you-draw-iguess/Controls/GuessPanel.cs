using System;
using System.Drawing;
using System.Windows.Forms;

namespace YouDrawIGuess.Controls
{
    public class GuessPanel : UserControl
    {
        private TextBox txtGuess;
        private Button btnSubmit;
        private Button btnHint; // 【新增】提示按钮
        private ListBox lstHistory;
        private Label lblHint;
        private TableLayoutPanel layoutRoot;

        public event EventHandler<string> GuessSubmitted;
        public event EventHandler HintRequested; // 【新增】请求提示事件

        public GuessPanel()
        {
            InitializeComponent();
            this.Size = new Size(300, 400);
        }

        private void InitializeComponent()
        {
            layoutRoot = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(6) };
            layoutRoot.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layoutRoot.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            layoutRoot.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layoutRoot.RowStyles.Add(new RowStyle(SizeType.Absolute, 52F));

            var inputRow = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, Margin = new Padding(0) };
            inputRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            inputRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 50F)); // 猜按钮宽度
            inputRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 50F)); // 提示按钮宽度

            txtGuess = new TextBox { Dock = DockStyle.Fill, Margin = new Padding(0, 4, 4, 4) };
            txtGuess.KeyDown += TxtGuess_KeyDown;

            btnSubmit = new Button { Text = "猜", Dock = DockStyle.Fill, Margin = new Padding(0, 2, 2, 2), BackColor = Color.LightGreen };
            btnSubmit.Click += BtnSubmit_Click;

            // 【新增】提示按钮
            btnHint = new Button { Text = "提示", Dock = DockStyle.Fill, Margin = new Padding(0, 2, 0, 2), BackColor = Color.LightYellow };
            btnHint.Click += (s, e) => HintRequested?.Invoke(this, EventArgs.Empty);

            inputRow.Controls.Add(txtGuess, 0, 0);
            inputRow.Controls.Add(btnSubmit, 1, 0);
            inputRow.Controls.Add(btnHint, 2, 0);

            lstHistory = new ListBox { Dock = DockStyle.Fill, Margin = new Padding(0, 4, 0, 4), IntegralHeight = false };

            lblHint = new Label
            {
                Dock = DockStyle.Fill,
                AutoSize = false,
                ForeColor = Color.DarkOrange,
                BackColor = Color.FromArgb(255, 248, 220),
                BorderStyle = BorderStyle.FixedSingle,
                Text = "准备好猜词了吗？",
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(8, 6, 8, 6)
            };

            layoutRoot.Controls.Add(inputRow, 0, 0);
            layoutRoot.Controls.Add(lstHistory, 0, 1);
            layoutRoot.Controls.Add(lblHint, 0, 2);

            this.Controls.Add(layoutRoot);
        }

        public void ClearHistory() => lstHistory.Items.Clear();

        public void ShowHint(string message)
        {
            if (InvokeRequired) { Invoke(new Action(() => ShowHint(message))); return; }
            lblHint.Text = string.IsNullOrEmpty(message) ? " " : message;
        }

        public void SetEnabled(bool enabled)
        {
            txtGuess.Enabled = enabled;
            btnSubmit.Enabled = enabled;
            btnHint.Enabled = enabled;
        }

        public void AddWrongGuess(string wrongWord)
        {
            if (!lstHistory.Items.Contains(wrongWord))
            {
                lstHistory.Items.Add(wrongWord);
                lstHistory.TopIndex = lstHistory.Items.Count - 1;
            }
        }

        public void FocusInput() { if (txtGuess.Enabled) txtGuess.Focus(); }

        private void BtnSubmit_Click(object sender, EventArgs e) => SubmitGuess();

        private void TxtGuess_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                SubmitGuess();
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
        }

        private void SubmitGuess()
        {
            string guess = txtGuess.Text.Trim();
            if (string.IsNullOrEmpty(guess)) return;

            // 【防止同一词语重复猜浪费回合】
            if (lstHistory.Items.Contains(guess))
            {
                ShowHint("你已经猜过这个词了，换一个吧！");
                txtGuess.Clear();
                FocusInput();
                return;
            }

            GuessSubmitted?.Invoke(this, guess);
            txtGuess.Clear(); // 及时清空输入框
            FocusInput();
        }
    }
}