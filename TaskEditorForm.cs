using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Data.SQLite;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace TaskMaster
{
    public partial class TaskEditorForm : Form
    {
        private readonly DateTime selectedDate;
        private readonly Action refreshCallback;
        private readonly int? taskId;
        private readonly string currentUser;
        private TextBox txtTitle;
        private TextBox txtDescription;
        private ComboBox cmbCategory;
        private DateTimePicker dtpDate;
        private DateTimePicker dtpTime;
        private Button btnSave;
        private Button btnCancel;

        public TaskEditorForm(
       DateTime date,
       string currentUser,
       Action refreshCallback,
       int? taskId = null)
        {
            InitializeComponent();

            this.selectedDate = date;
            this.currentUser = currentUser;
            this.refreshCallback = refreshCallback;
            this.taskId = taskId;

            BuildUI();

            if (taskId.HasValue)
                LoadTask(taskId.Value);
        }


        // ================= UI =================

        private void BuildUI()
        {
            Text = taskId == null ? "Add Task" : "Edit Task";
            Size = new Size(440, 440);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = Color.White;

            var panel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(20),
                ColumnCount = 2,
                RowCount = 7
            };

            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30));
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 70));

            for (int i = 0; i < 7; i++)
                panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            panel.RowStyles[5] = new RowStyle(SizeType.Percent, 100);

            panel.Controls.Add(new Label { Text = "Title", Anchor = AnchorStyles.Left }, 0, 0);
            txtTitle = new TextBox { Dock = DockStyle.Fill };
            panel.Controls.Add(txtTitle, 1, 0);

            panel.Controls.Add(new Label { Text = "Description", Anchor = AnchorStyles.Left }, 0, 1);
            txtDescription = new TextBox
            {
                Multiline = true,
                Height = 70,
                Dock = DockStyle.Fill
            };
            panel.Controls.Add(txtDescription, 1, 1);

            panel.Controls.Add(new Label { Text = "Category", Anchor = AnchorStyles.Left }, 0, 2);
            cmbCategory = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Dock = DockStyle.Fill
            };
            panel.Controls.Add(cmbCategory, 1, 2);

            panel.Controls.Add(new Label { Text = "Date", Anchor = AnchorStyles.Left }, 0, 3);
            dtpDate = new DateTimePicker
            {
                Dock = DockStyle.Fill,
                Format = DateTimePickerFormat.Short
            };
            panel.Controls.Add(dtpDate, 1, 3);

            panel.Controls.Add(new Label { Text = "Time", Anchor = AnchorStyles.Left }, 0, 4);
            dtpTime = new DateTimePicker
            {
                Dock = DockStyle.Fill,
                Format = DateTimePickerFormat.Time,
                ShowUpDown = true
            };
            panel.Controls.Add(dtpTime, 1, 4);

            btnSave = new Button
            {
                Text = "Save",
                Width = 90
            };
            btnSave.Click += BtnSave_Click;

            btnCancel = new Button
            {
                Text = "Cancel",
                Width = 90
            };
            btnCancel.Click += (s, e) => Close();

            var buttonPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft,
                Padding = new Padding(0, 10, 0, 0)
            };

            buttonPanel.Controls.Add(btnCancel);
            buttonPanel.Controls.Add(btnSave);

            panel.Controls.Add(buttonPanel, 1, 6);
            Controls.Add(panel);

            LoadCategories();
        }

        // ================= DATA =================

        private void InitializeNewTaskDefaults()
        {
            dtpDate.Value = selectedDate.Date;
            dtpTime.Value = DateTime.Now;
        }

        private void LoadCategories()
        {
            cmbCategory.Items.Clear();

            using (var conn = new SQLiteConnection(Database.ConnectionString))
            {
                conn.Open();
                using (var cmd = new SQLiteCommand("SELECT Name FROM Categories", conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                        cmbCategory.Items.Add(reader["Name"].ToString());
                }
            }

            if (cmbCategory.Items.Count > 0)
                cmbCategory.SelectedIndex = 0;
        }

        private void LoadTask(int id)
        {
            using (var conn = new SQLiteConnection(Database.ConnectionString))
            {
                conn.Open();
                using (var cmd = new SQLiteCommand("SELECT * FROM Tasks WHERE Id=@id", conn))
                {
                    cmd.Parameters.AddWithValue("@id", id);

                    using (var r = cmd.ExecuteReader())
                    {
                        if (!r.Read()) return;

                        txtTitle.Text = r["Title"].ToString();
                        txtDescription.Text = r["Description"].ToString();
                        cmbCategory.SelectedItem = r["Category"].ToString();

                        if (DateTime.TryParse(r["DueDate"].ToString(), out DateTime due))
                        {
                            if (due < dtpDate.MinDate)
                                due = DateTime.Today;

                            dtpDate.Value = due.Date;
                            dtpTime.Value = DateTime.Today.Date + due.TimeOfDay;
                        }
                    }
                }
            }
        }

        // ================= SAVE =================

        private void BtnSave_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtTitle.Text))
            {
                MessageBox.Show("Title is required.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DateTime finalDue = dtpDate.Value.Date + dtpTime.Value.TimeOfDay;

            using (var conn = new SQLiteConnection(Database.ConnectionString))
            {
                conn.Open();

                if (taskId == null)
                {
                    string q = @"
                        INSERT INTO Tasks (Title, Description, Category, DueDate, Status, OwnerUsername)
VALUES (@t, @d, @c, @due, 'Pending', @owner)
";
                    using (var cmd = new SQLiteCommand(q, conn))
                    {
                        cmd.Parameters.AddWithValue("@t", txtTitle.Text.Trim());
                        cmd.Parameters.AddWithValue("@d", txtDescription.Text.Trim());
                        cmd.Parameters.AddWithValue("@c", cmbCategory.SelectedItem?.ToString());
                        cmd.Parameters.AddWithValue("@due", finalDue.ToString("yyyy-MM-dd HH:mm"));
                        cmd.Parameters.AddWithValue("@owner", currentUser);

                        cmd.ExecuteNonQuery();
                    }
                }
                else
                {
                    string q = @"
                        UPDATE Tasks SET
                        Title=@t, Description=@d, Category=@c, DueDate=@due
                        WHERE Id=@id";
                    using (var cmd = new SQLiteCommand(q, conn))
                    {
                        cmd.Parameters.AddWithValue("@t", txtTitle.Text.Trim());
                        cmd.Parameters.AddWithValue("@d", txtDescription.Text.Trim());
                        cmd.Parameters.AddWithValue("@c", cmbCategory.SelectedItem?.ToString());
                        cmd.Parameters.AddWithValue("@due", finalDue.ToString("yyyy-MM-dd HH:mm"));
                        cmd.Parameters.AddWithValue("@id", taskId.Value);
                        cmd.ExecuteNonQuery();
                    }
                }
            }

            refreshCallback?.Invoke();
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
