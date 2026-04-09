using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Data.SQLite;


namespace TaskMaster
{
    public partial class CalendarViewForm : Form
    {
        private DateTime currentMonth;
        private FlowLayoutPanel calendarGrid;
        private Label lblMonth;
        private readonly Action refreshCallback;
        private readonly string currentUser;


        public CalendarViewForm(string currentUser, Action refreshCallback)
        {
            InitializeComponent();
            this.currentUser = currentUser;
            this.refreshCallback = refreshCallback;
            currentMonth = DateTime.Today;

            BuildUI();
            RenderCalendar();
        }


        // ================= UI BUILD =================

        private void BuildUI()
        {
            Text = "Calendar View";
            Size = new Size(900, 650);
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Color.White;

            // ---------- Header ----------
            Button btnPrev = new Button { Text = "◀", Width = 40 };
            Button btnNext = new Button { Text = "▶", Width = 40 };

            lblMonth = new Label
            {
                AutoSize = true,
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                Padding = new Padding(10, 5, 10, 5)
            };

            btnPrev.Click += (s, e) =>
            {
                currentMonth = currentMonth.AddMonths(-1);
                RenderCalendar();
            };

            btnNext.Click += (s, e) =>
            {
                currentMonth = currentMonth.AddMonths(1);
                RenderCalendar();
            };

            FlowLayoutPanel header = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 60,
                Padding = new Padding(15),
                FlowDirection = FlowDirection.LeftToRight
            };

            header.Controls.Add(btnPrev);
            header.Controls.Add(btnNext);
            header.Controls.Add(lblMonth);
            Controls.Add(header);

            // ---------- Weekdays ----------
            TableLayoutPanel weekdays = new TableLayoutPanel
            {
                ColumnCount = 7,
                Dock = DockStyle.Top,
                Height = 30
            };

            string[] days = { "Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat" };
            foreach (var d in days)
            {
                weekdays.Controls.Add(new Label
                {
                    Text = d,
                    Dock = DockStyle.Fill,
                    TextAlign = ContentAlignment.MiddleCenter,
                    Font = new Font("Segoe UI", 9, FontStyle.Bold)
                });
            }

            Controls.Add(weekdays);

            // ---------- Calendar Grid ----------
            calendarGrid = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                WrapContents = true,
                Padding = new Padding(20),
                AutoScroll = true
            };

            Controls.Add(calendarGrid);

            // ---------- Legend ----------
            BuildLegend();
        }

        private void BuildLegend()
        {
            FlowLayoutPanel legend = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 40,
                Padding = new Padding(15),
                FlowDirection = FlowDirection.LeftToRight
            };

            legend.Controls.Add(CreateLegendItem(Color.LightGreen, "Completed"));
            legend.Controls.Add(CreateLegendItem(Color.Khaki, "Pending"));
            legend.Controls.Add(CreateLegendItem(Color.LightCoral, "Overdue"));

            Controls.Add(legend);
        }

        private Control CreateLegendItem(Color color, string text)
        {
            Panel box = new Panel
            {
                BackColor = color,
                Width = 16,
                Height = 16,
                Margin = new Padding(6, 8, 4, 8)
            };

            Label lbl = new Label
            {
                Text = text,
                AutoSize = true,
                Margin = new Padding(0, 6, 15, 6)
            };

            FlowLayoutPanel item = new FlowLayoutPanel();
            item.Controls.Add(box);
            item.Controls.Add(lbl);

            return item;
        }

        // ================= CALENDAR LOGIC =================

        private void RenderCalendar()
        {
            calendarGrid.Controls.Clear();
            lblMonth.Text = currentMonth.ToString("MMMM yyyy");

            DateTime firstDay = new DateTime(currentMonth.Year, currentMonth.Month, 1);
            int startOffset = (int)firstDay.DayOfWeek;
            int daysInMonth = DateTime.DaysInMonth(currentMonth.Year, currentMonth.Month);

            // Empty offset cells
            for (int i = 0; i < startOffset; i++)
            {
                calendarGrid.Controls.Add(new Panel
                {
                    Width = 120,
                    Height = 90,
                    Margin = new Padding(6)
                });
            }

            var tasksByDate = LoadTasksForMonth();

            for (int day = 1; day <= daysInMonth; day++)
            {
                DateTime date = new DateTime(currentMonth.Year, currentMonth.Month, day);
                tasksByDate.TryGetValue(date.Date, out var tasks);

                DayCell cell = new DayCell(date, tasks);
                cell.DayClicked += OpenTaskEditor;
                calendarGrid.Controls.Add(cell);


            }
        }

        private Dictionary<DateTime, List<TaskInfo>> LoadTasksForMonth()
        {
            var dict = new Dictionary<DateTime, List<TaskInfo>>();

            using (var conn = new SQLiteConnection(Database.ConnectionString))
            {

                conn.Open();
                string q = @"
                   SELECT Id, Title, DueDate, Status
FROM Tasks
WHERE OwnerUsername = @owner
  AND strftime('%Y-%m', DueDate) = @m
";



                using (var cmd = new SQLiteCommand(q, conn))
                {
                    cmd.Parameters.AddWithValue("@owner", currentUser);
                    cmd.Parameters.AddWithValue("@m", currentMonth.ToString("yyyy-MM"));


                    using (var r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            DateTime due = DateTime.Parse(r["DueDate"].ToString());
                            DateTime key = due.Date;

                            if (!dict.ContainsKey(key))
                                dict[key] = new List<TaskInfo>();

                            dict[key].Add(new TaskInfo
                            {
                                Id = Convert.ToInt32(r["Id"]),
                                Title = r["Title"].ToString(),
                                DueDate = due,
                                Status = r["Status"].ToString()
                            });
                        }
                    }
                }
            }

            return dict;
        }

        // ================= INTERACTION =================

        private void OpenTaskEditor(DateTime date)
        {
            using (TaskEditorForm editor = new TaskEditorForm(date, currentUser, refreshCallback))

            {
                if (editor.ShowDialog(this) == DialogResult.OK)
                {
                    RenderCalendar();       // refresh calendar
                    refreshCallback?.Invoke(); // refresh DataGridView
                }
            }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            base.OnFormClosed(e);
            refreshCallback?.Invoke();
        }
    }
}


