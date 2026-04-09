using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace TaskMaster
{
    public partial class DayCell : UserControl
    {
        public event Action<DateTime> DayClicked;
        private readonly DateTime date;

        public DayCell(DateTime date, List<TaskInfo> tasks)
        {
            this.date = date;

            Width = 120;
            Height = 95;
            Margin = new Padding(6);
            BackColor = DetermineColor(tasks);
            Cursor = Cursors.Hand;

            BuildUI(tasks);
            WireClickEvents(this);
        }

        // ================= UI =================

        private void BuildUI(List<TaskInfo> tasks)
        {
            var container = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(6)
            };
            Controls.Add(container);

            var lblDay = new Label
            {
                Text = date.Day.ToString(),
                Dock = DockStyle.Top,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                ForeColor = Color.Black,
                Height = 18
            };
            container.Controls.Add(lblDay);

            if (tasks == null || tasks.Count == 0)
                return;

            int shown = 0;

            foreach (var task in tasks.OrderBy(t => t.DueDate))
            {
                if (shown == 2) break;

                var lblTask = new Label
                {
                    Text = "• " + task.Title,
                    Dock = DockStyle.Top,
                    Font = new Font("Segoe UI", 8),
                    AutoEllipsis = true,
                    Height = 16
                };

                container.Controls.Add(lblTask);
                container.Controls.SetChildIndex(lblTask, 1);
                shown++;
            }

            if (tasks.Count > 2)
            {
                var lblMore = new Label
                {
                    Text = $"+{tasks.Count - 2} more",
                    Dock = DockStyle.Bottom,
                    Font = new Font("Segoe UI", 7, FontStyle.Italic),
                    ForeColor = Color.DimGray,
                    Height = 14
                };
                container.Controls.Add(lblMore);
            }
        }

        // ================= INTERACTION =================
      

private void ExportTasksToExcel()
    {
        if (dataGridViewTasks.Rows.Count == 0)
        {
            MessageBox.Show("No tasks to export.", "Export",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using (SaveFileDialog sfd = new SaveFileDialog())
        {
            sfd.Filter = "Excel Workbook (*.xlsx)|*.xlsx";
            sfd.FileName = "TaskMaster_Export.xlsx";

            if (sfd.ShowDialog() != DialogResult.OK)
                return;

            using (XLWorkbook wb = new XLWorkbook())
            {
                var ws = wb.Worksheets.Add("Tasks");

                // ---------- Headers ----------
                for (int i = 0; i < dataGridViewTasks.Columns.Count; i++)
                {
                    ws.Cell(1, i + 1).Value = dataGridViewTasks.Columns[i].HeaderText;
                    ws.Cell(1, i + 1).Style.Font.Bold = true;
                }

                // ---------- Data ----------
                for (int r = 0; r < dataGridViewTasks.Rows.Count; r++)
                {
                    for (int c = 0; c < dataGridViewTasks.Columns.Count; c++)
                    {
                        ws.Cell(r + 2, c + 1).Value =
                            dataGridViewTasks.Rows[r].Cells[c].Value?.ToString();
                    }
                }

                ws.Columns().AdjustToContents();
                wb.SaveAs(sfd.FileName);
            }

            MessageBox.Show("Export successful!", "Excel Export",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    private void WireClickEvents(Control ctrl)
        {
            ctrl.Click += (s, e) => DayClicked?.Invoke(date);

            foreach (Control child in ctrl.Controls)
                WireClickEvents(child);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            BorderStyle = BorderStyle.FixedSingle;
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            BorderStyle = BorderStyle.None;
        }

        // ================= COLOR LOGIC =================

        private Color DetermineColor(List<TaskInfo> tasks)
        {
            if (tasks == null || tasks.Count == 0)
                return Color.White;

            bool hasOverdue = tasks.Any(t =>
                t.Status != "Completed" && t.DueDate < DateTime.Now);

            bool hasPending = tasks.Any(t =>
                t.Status == "Pending" && t.DueDate >= DateTime.Now);

            bool allCompleted = tasks.All(t => t.Status == "Completed");

            if (hasOverdue)
                return Color.FromArgb(255, 225, 225); // soft red

            if (hasPending)
                return Color.FromArgb(255, 245, 210); // soft yellow

            if (allCompleted)
                return Color.FromArgb(225, 245, 225); // soft green

            return Color.White;
        }
    }
}

