using System;
using System.IO;
using System.Windows.Forms;
using YouDrawIGuess.Interfaces;

namespace YouDrawIGuess.Forms
{
    public partial class RankForm : Form
    {
        private readonly IGameRecordService _gameRecordService;
        private readonly DataGridView dgvRank;
        private readonly Button btnExport;

        public RankForm(IGameRecordService gameRecordService)
        {
            _gameRecordService = gameRecordService;
            dgvRank = new DataGridView();
            btnExport = new Button();
            InitializeComponent();
            LoadRank();
        }

        private void InitializeComponent()
        {
            Text = "🏆 玩家排行榜";
            Size = new System.Drawing.Size(700, 500);
            StartPosition = FormStartPosition.CenterParent;

            dgvRank.Dock = DockStyle.Fill;
            dgvRank.ReadOnly = true;
            dgvRank.AllowUserToAddRows = false;
            dgvRank.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvRank.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvRank.BackgroundColor = System.Drawing.Color.White;
            dgvRank.AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle { BackColor = System.Drawing.Color.AliceBlue };

            btnExport.Text = "📄 导出为CSV";
            btnExport.Dock = DockStyle.Bottom;
            btnExport.Height = 40;
            btnExport.BackColor = System.Drawing.Color.LightGoldenrodYellow;
            btnExport.Click += BtnExport_Click;

            Controls.Add(dgvRank);
            Controls.Add(btnExport);
        }

        private void LoadRank()
        {
            try
            {
                var rankings = _gameRecordService.GetPlayerRankings(100);
                if (rankings == null || rankings.Count == 0)
                {
                    MessageBox.Show("当前排行榜暂无数据，快去玩一局吧！", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                dgvRank.DataSource = rankings;
                dgvRank.Columns["Rank"].HeaderText = "🏅 排名";
                dgvRank.Columns["PlayerName"].HeaderText = "👤 玩家昵称";
                dgvRank.Columns["TotalScore"].HeaderText = "💎 累计总分";
                dgvRank.Columns["BestScore"].HeaderText = "🔥 单局最高分";
                dgvRank.Columns["TotalGames"].HeaderText = "🎮 总场次";
                dgvRank.Columns["LastPlayTime"].HeaderText = "🕒 最近游玩时间";
            }
            catch (Exception ex)
            {
                MessageBox.Show("读取排行榜失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async void BtnExport_Click(object sender, EventArgs e)
        {
            if (dgvRank.Rows.Count == 0)
                return;

            SaveFileDialog sfd = new SaveFileDialog { Filter = "CSV文件|*.csv", FileName = "游戏排行榜.csv" };
            if (sfd.ShowDialog() != DialogResult.OK)
                return;

            try
            {
                btnExport.Enabled = false;
                btnExport.Text = "正在导出...";
                await YouDrawIGuess.Utils.FileHelper.ExportToCsvAsync(dgvRank, sfd.FileName);
                MessageBox.Show("导出成功！", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (IOException)
            {
                MessageBox.Show("导出失败：文件正被占用！\n请关闭后再试。", "文件被占用", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show("导出发生错误：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                btnExport.Enabled = true;
                btnExport.Text = "📄 导出为CSV";
            }
        }
    }
}
