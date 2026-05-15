using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using YouDrawIGuess.Interfaces;

namespace YouDrawIGuess.Utils
{
    public static class FileHelper
    {
        public static async Task ExportToCsvAsync(DataGridView dataGridView, string filePath)
        {
            await Task.Run(() =>
            {
                var sb = new StringBuilder();
                // 写入表头
                for (int i = 0; i < dataGridView.Columns.Count; i++)
                {
                    sb.Append(dataGridView.Columns[i].HeaderText);
                    if (i < dataGridView.Columns.Count - 1) sb.Append(",");
                }
                sb.AppendLine();

                // 写入数据
                foreach (DataGridViewRow row in dataGridView.Rows)
                {
                    for (int i = 0; i < dataGridView.Columns.Count; i++)
                    {
                        sb.Append(row.Cells[i].Value?.ToString());
                        if (i < dataGridView.Columns.Count - 1) sb.Append(",");
                    }
                    sb.AppendLine();
                }

                File.WriteAllText(filePath, sb.ToString(), Encoding.UTF8);
            });
        }

        // 异步导入词库，加入正则验证和进度反馈
        public static async Task ImportWordsAsync(string filePath, IWordService wordService, IProgress<int> progress = null)
        {
            await Task.Run(() =>
            {
                var lines = File.ReadAllLines(filePath, Encoding.UTF8);
                int total = lines.Length;
                int processed = 0;

                // 正则表达式：仅允许中文、英文字母和数字，禁止符号或空格
                Regex validWordRegex = new Regex(@"^[a-zA-Z0-9\u4e00-\u9fa5]+$");

                foreach (var line in lines)
                {
                    processed++;
                    if (string.IsNullOrWhiteSpace(line)) continue;

                    var parts = line.Split('|');
                    if (parts.Length == 2)
                    {
                        string category = parts[0].Trim();
                        string content = parts[1].Trim();

                        // 只有符合正则格式的词语才会被导入
                        if (validWordRegex.IsMatch(content))
                        {
                            wordService.AddWord(new Models.Word
                            {
                                Category = category,
                                Content = content
                            });
                        }
                    }

                    // 报告进度百分比
                    if (progress != null && total > 0)
                    {
                        progress.Report((processed * 100) / total);
                    }
                }
            });
        }
    }
}