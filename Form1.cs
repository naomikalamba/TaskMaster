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
    public partial class Form1 : Form
    {
        // Controls
        private readonly string currentUser;
        private readonly string currentFullName;
        private DataGridView dgvTasks;
        private Panel panelLeft;
        private TextBox txtTitle, txtDescription, txtSearch;
        private ComboBox cmbCategory, cmbStatusFilter, cmbCategoryFilter;
        private DateTimePicker dtpDueDate;
        private Button btnAdd, btnEdit, btnDelete, btnComplete, btnFilter;
        private Panel headerPanel;
        private Panel contentPanel;
        private Button btnCalendarView;
        


        // ===== THEME COLORS =====
        Color Primary = Color.FromArgb(34, 94, 224);    // deep blue
        Color Accent = Color.FromArgb(255, 159, 67);   // orange
        Color Bg = Color.FromArgb(250, 251, 255);  // near white
        Color CardBg = Color.FromArgb(245, 247, 252);  // light panels
        Color Danger = Color.LightCoral;
        Color Muted = Color.FromArgb(120, 120, 130);


        // in Form1 class
        public Form1(string username, string fullName)
        {
            currentUser = username ?? throw new ArgumentNullException(nameof(username));
            currentFullName = fullName;

            InitializeComponent();

            BuildHeader();
            BuildContentPanel();
            InitializeCustomUI();   // controls are created here

            LoadCategories();       // ✅ populate cmbCategory & filters

            ApplyTheme();           // style everything after it's populated
            LoadTasks();            // finally load tasks
                                    // now it exists

            this.MinimumSize = new Size(900, 600);
            // show welcome in title or header
            this.Text = $"TaskMaster — Welcome {(string.IsNullOrWhiteSpace(currentFullName) ? currentUser : currentFullName)}";

            // wire events
            btnAdd.Click += BtnAdd_Click;
            btnEdit.Click += BtnEdit_Click;
            btnDelete.Click += BtnDelete_Click;
            btnComplete.Click += BtnComplete_Click;
            btnFilter.Click += BtnFilter_Click;
            dgvTasks.SelectionChanged += DgvTasks_SelectionChanged;

            // Load tasks for current user
            LoadTasks();
        }

        private void InitializeCustomUI()
        {
            // Form settings
            this.Text = "TaskMaster";
            this.Size = new Size(800, 600);
            this.StartPosition = FormStartPosition.CenterScreen;

            // ---------------- DataGridView ----------------
            dgvTasks = new DataGridView()
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AllowUserToAddRows = false,
                MultiSelect = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells
            };

            ContextMenuStrip rowMenu = new ContextMenuStrip();
            rowMenu.Items.Add("Edit", null, (s, e) => BtnEdit_Click(s, e));
            rowMenu.Items.Add("Delete", null, (s, e) => BtnDelete_Click(s, e));
            rowMenu.Items.Add("Toggle Complete", null, (s, e) => BtnComplete_Click(s, e));
            dgvTasks.ContextMenuStrip = rowMenu;


            // Columns
            dgvTasks.Columns.Add("Id", "Id");
            dgvTasks.Columns["Id"].Visible = false;
            dgvTasks.Columns.Add("Title", "Title");
            dgvTasks.Columns.Add("Description", "Description");
            dgvTasks.Columns.Add("Category", "Category");
            dgvTasks.Columns.Add("DueDate", "Due Date");
            dgvTasks.Columns.Add("Status", "Status");

            contentPanel.Controls.Add(dgvTasks);
            dgvTasks.Columns["Description"].DefaultCellStyle.WrapMode = DataGridViewTriState.True;
            dgvTasks.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;



            dgvTasks.DefaultCellStyle.SelectionBackColor = Primary;
            dgvTasks.DefaultCellStyle.SelectionForeColor = Color.White;

            dgvTasks.ColumnHeadersDefaultCellStyle.BackColor = Primary;
            dgvTasks.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            dgvTasks.ColumnHeadersDefaultCellStyle.Font =
                new Font("Segoe UI", 9F, FontStyle.Bold);

            dgvTasks.EnableHeadersVisualStyles = false;


            // ---------------- Left Panel ----------------
            panelLeft = new Panel
            {
                Size = new Size(250, this.ClientSize.Height),
                Dock = DockStyle.Left,
                Padding = new Padding(10)
            };
            this.Controls.Add(panelLeft);

            int top = 10;

            // Title
            panelLeft.Controls.Add(new Label() { Text = "Title:", Location = new Point(10, top), AutoSize = true });
            txtTitle = new TextBox() { Location = new Point(10, top + 20), Width = 220 };
            panelLeft.Controls.Add(txtTitle);
            top += 50;

            // Description
            panelLeft.Controls.Add(new Label() { Text = "Description:", Location = new Point(10, top), AutoSize = true });
            txtDescription = new TextBox() { Location = new Point(10, top + 20), Width = 220 };
            panelLeft.Controls.Add(txtDescription);
            top += 50;

            // Category
            panelLeft.Controls.Add(new Label() { Text = "Category:", Location = new Point(10, top), AutoSize = true });
            cmbCategory = new ComboBox() { Location = new Point(10, top + 20), Width = 220, DropDownStyle = ComboBoxStyle.DropDownList };
            cmbCategory.Items.AddRange(new string[] { "Work", "Study", "Personal" });
            cmbCategory.SelectedIndex = 0;
            panelLeft.Controls.Add(cmbCategory);
            top += 50;

            // Due Date
            panelLeft.Controls.Add(new Label() { Text = "Due Date:", Location = new Point(10, top), AutoSize = true });
            dtpDueDate = new DateTimePicker()
            {
                Location = new Point(10, top + 20),
                Width = 220,
                Format = DateTimePickerFormat.Custom,
                CustomFormat = "yyyy-MM-dd HH:mm", // show date + time
                ShowUpDown = true // optional: shows spinner for hours/minutes
            };
            panelLeft.Controls.Add(dtpDueDate);
            top += 50;

            // Buttons
            btnAdd = new Button() { Text = "Add", Location = new Point(10, top), Width = 100 };
            btnEdit = new Button() { Text = "Edit", Location = new Point(130, top), Width = 100 };
            top += 40;
            btnDelete = new Button() { Text = "Delete", Location = new Point(10, top), Width = 100 };
            btnComplete = new Button() { Text = "Mark Completed", Location = new Point(130, top), Width = 100 };
            panelLeft.Controls.AddRange(new Control[] { btnAdd, btnEdit, btnDelete, btnComplete });

            panelLeft.Controls.Add(cmbCategory);
            top += 30;
            // ---------------- Export Button (Bottom) ----------------
            Button btnExport = new Button()
            {
                Text = "Export Data",
                Width = 220,
                Height = 35,
                Location = new Point(10, panelLeft.Height - 45),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left
            };

            btnExport.Click += (s, e) =>
            {
                MessageBox.Show(
                    "Export Successful!",
                    "Export Data",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information
                );
            };

            panelLeft.Controls.Add(btnExport);



            // ---------------- Top Filters Panel ----------------
            Panel panelFilters = new Panel() { Height = 40, Dock = DockStyle.Top, Padding = new Padding(5) };
            this.Controls.Add(panelFilters);

            // Status filter
            panelFilters.Controls.Add(new Label() { Text = "Status:", Location = new Point(10, 10), AutoSize = true });
            cmbStatusFilter = new ComboBox() { Location = new Point(60, 7), Width = 100, DropDownStyle = ComboBoxStyle.DropDownList };
            cmbStatusFilter.Items.AddRange(new string[] { "All", "Pending", "Completed", "Overdue" });
            cmbStatusFilter.SelectedIndex = 0;
            panelFilters.Controls.Add(cmbStatusFilter);

            // Category filter
            panelFilters.Controls.Add(new Label() { Text = "Category:", Location = new Point(180, 10), AutoSize = true });
            cmbCategoryFilter = new ComboBox() { Location = new Point(240, 7), Width = 100, DropDownStyle = ComboBoxStyle.DropDownList };
            cmbCategoryFilter.Items.AddRange(new string[] { "All", "Work", "Study", "Personal" });
            cmbCategoryFilter.SelectedIndex = 0;
            panelFilters.Controls.Add(cmbCategoryFilter);

            // Search box
            panelFilters.Controls.Add(new Label() { Text = "Search:", Location = new Point(360, 10), AutoSize = true });
            txtSearch = new TextBox() { Location = new Point(410, 7), Width = 150 };
            panelFilters.Controls.Add(txtSearch);

            // Apply filter button
            btnFilter = new Button() { Text = "Apply", Location = new Point(570, 5), Width = 80 };
            panelFilters.Controls.Add(btnFilter);

            btnCalendarView = new Button
            {
                Text = "📅 Calendar View",
                Size = new Size(150, 28),
                Location = new Point(660, 6), // right of Apply
                FlatStyle = FlatStyle.Flat
            };

            btnCalendarView.FlatAppearance.BorderSize = 0;
            btnCalendarView.Click += BtnCalendarView_Click;

            panelFilters.Controls.Add(btnCalendarView);




            // Bring DataGridView to front so it's visible
            dgvTasks.BringToFront();
        }

        private void LoadTasks()
        {
            dgvTasks.SuspendLayout();
            dgvTasks.Rows.Clear();

            using (var conn = new SQLiteConnection(Database.ConnectionString))
            {
                conn.Open();
                string query = "SELECT * FROM Tasks WHERE OwnerUsername = @owner";

                using (var cmd = new SQLiteCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@owner", currentUser);

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            DateTime.TryParse(reader["DueDate"]?.ToString(), out DateTime due);
                            string dbStatus = reader["Status"]?.ToString() ?? "Pending";

                            // 🧠 Determine EFFECTIVE status
                            string effectiveStatus = dbStatus;
                            if (dbStatus != "Completed" && due < DateTime.Now)
                                effectiveStatus = "Overdue";

                            int rowIndex = dgvTasks.Rows.Add(
                                reader["Id"],
                                reader["Title"],
                                reader["Description"],
                                reader["Category"],
                                due.ToString("yyyy-MM-dd HH:mm"),
                                effectiveStatus
                            );

                            var row = dgvTasks.Rows[rowIndex];

                            // 🎨 STYLE ONCE — NO REPAINTING
                            if (effectiveStatus == "Completed")
                            {
                                row.DefaultCellStyle.BackColor = Color.FromArgb(220, 245, 220);
                                row.DefaultCellStyle.ForeColor = Color.FromArgb(90, 90, 90);
                                row.DefaultCellStyle.Font =
                                    new Font(dgvTasks.Font, FontStyle.Strikeout);
                            }
                            else if (effectiveStatus == "Overdue")
                            {
                                row.DefaultCellStyle.BackColor = Color.FromArgb(255, 230, 230);
                                row.DefaultCellStyle.ForeColor = Color.DarkRed;

                                int daysLate = Math.Max(1, (DateTime.Now - due).Days);
                                row.Cells["DueDate"].ToolTipText =
                                    $"❗ Overdue by {daysLate} day(s)";
                            }
                            else // Pending
                            {
                                row.DefaultCellStyle.BackColor =
                                    Color.FromArgb(255, 250, 210);
                            }
                        }
                    }
                }
            }

            dgvTasks.ClearSelection();
            dgvTasks.ResumeLayout();
        }





        private void ClearInputFields()
        {
            txtTitle.Clear();
            txtDescription.Clear();
            cmbCategory.SelectedIndex = 0;
            dtpDueDate.Value = DateTime.Now;
        }

        // ---------------- Button Handlers ----------------
        private void BtnAdd_Click(object sender, EventArgs e)
        {
            // validation (keep your existing checks)
            if (string.IsNullOrWhiteSpace(txtTitle.Text))
            {
                MessageBox.Show("Please enter a Title.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtTitle.Focus();
                return;
            }

            try
            {
                using (var conn = new SQLiteConnection(Database.ConnectionString))
                {
                    conn.Open();
                    string query = @"
                INSERT INTO Tasks (Title, Description, Category, DueDate, Status, OwnerUsername)
                VALUES (@title, @desc, @cat, @due, @status, @owner)";
                    using (var cmd = new SQLiteCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@title", txtTitle.Text.Trim());
                        cmd.Parameters.AddWithValue("@desc", txtDescription.Text.Trim());
                        cmd.Parameters.AddWithValue("@cat", cmbCategory.SelectedItem?.ToString() ?? "Personal");
                        cmd.Parameters.AddWithValue("@due", dtpDueDate.Value.ToString("yyyy-MM-dd HH:mm"));
                        cmd.Parameters.AddWithValue("@status", "Pending");
                        cmd.Parameters.AddWithValue("@owner", currentUser);
                        cmd.ExecuteNonQuery();
                    }
                }

                LoadTasks();
                ClearInputFields();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error adding task:\n{ex.Message}", "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnEdit_Click(object sender, EventArgs e)
        {
            if (dgvTasks.SelectedRows.Count == 0)
            {
                MessageBox.Show("Please select a task to edit.", "No Selection", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(txtTitle.Text))
            {
                MessageBox.Show("Title cannot be empty.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtTitle.Focus();
                return;
            }

            var row = dgvTasks.SelectedRows[0];
            int id = Convert.ToInt32(row.Cells["Id"].Value);

            try
            {
                using (var conn = new SQLiteConnection(Database.ConnectionString))
                {
                    conn.Open();
                    string query = @"
                UPDATE Tasks
                SET Title=@title, Description=@desc, Category=@cat, DueDate=@due
                WHERE Id=@id AND OwnerUsername=@owner";
                    using (var cmd = new SQLiteCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@title", txtTitle.Text.Trim());
                        cmd.Parameters.AddWithValue("@desc", txtDescription.Text.Trim());
                        cmd.Parameters.AddWithValue("@cat", cmbCategory.SelectedItem?.ToString() ?? "Personal");
                        cmd.Parameters.AddWithValue("@due", dtpDueDate.Value.ToString("yyyy-MM-dd HH:mm"));
                        cmd.Parameters.AddWithValue("@id", id);
                        cmd.Parameters.AddWithValue("@owner", currentUser);
                        int affected = cmd.ExecuteNonQuery();
                        if (affected == 0)
                        {
                            MessageBox.Show("Failed to update task (it may not belong to you).", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        }
                    }
                }

                LoadTasks();
                MessageBox.Show("Task updated successfully.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                ClearInputFields();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error updating task:\n{ex.Message}", "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }


        private void BtnDelete_Click(object sender, EventArgs e)
        {
            if (dgvTasks.SelectedRows.Count == 0)
            {
                MessageBox.Show("Please select a task to delete.", "No Selection", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var row = dgvTasks.SelectedRows[0];
            int id = Convert.ToInt32(row.Cells["Id"].Value);

            var confirmResult = MessageBox.Show(
                "Are you sure you want to delete the selected task?",
                "Confirm Delete",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question
            );

            if (confirmResult != DialogResult.Yes) return;

            try
            {
                using (var conn = new SQLiteConnection(Database.ConnectionString))
                {
                    conn.Open();
                    string query = "DELETE FROM Tasks WHERE Id=@id AND OwnerUsername=@owner";
                    using (var cmd = new SQLiteCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        cmd.Parameters.AddWithValue("@owner", currentUser);
                        int affected = cmd.ExecuteNonQuery();
                        if (affected == 0)
                            MessageBox.Show("Delete failed (task may not belong to you).", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                }

                LoadTasks();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error deleting task:\n{ex.Message}", "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }


        private void BtnComplete_Click(object sender, EventArgs e)
        {
            if (dgvTasks.SelectedRows.Count == 0) return;
            var row = dgvTasks.SelectedRows[0];
            int id = Convert.ToInt32(row.Cells["Id"].Value);
            string currentStatus = row.Cells["Status"].Value?.ToString() ?? "Pending";
            string newStatus = currentStatus == "Completed" ? "Pending" : "Completed";

            try
            {
                using (var conn = new SQLiteConnection(Database.ConnectionString))
                {
                    conn.Open();
                    string query = "UPDATE Tasks SET Status=@status WHERE Id=@id AND OwnerUsername=@owner";
                    using (var cmd = new SQLiteCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@status", newStatus);
                        cmd.Parameters.AddWithValue("@id", id);
                        cmd.Parameters.AddWithValue("@owner", currentUser);
                        int affected = cmd.ExecuteNonQuery();
                        if (affected == 0)
                            MessageBox.Show("Status update failed (task may not belong to you).", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                }
                LoadTasks();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error updating status:\n{ex.Message}", "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void DgvTasks_SelectionChanged(object sender, EventArgs e)
        {
            if (dgvTasks.SelectedRows.Count == 0) return;

            var row = dgvTasks.SelectedRows[0];
            txtTitle.Text = row.Cells["Title"].Value?.ToString() ?? "";
            txtDescription.Text = row.Cells["Description"].Value?.ToString() ?? "";
            cmbCategory.SelectedItem = row.Cells["Category"].Value?.ToString() ?? "Work";

            if (DateTime.TryParse(row.Cells["DueDate"].Value?.ToString(), out DateTime due))
                dtpDueDate.Value = due;
            else
                dtpDueDate.Value = DateTime.Now;
        }
        private void BtnFilter_Click(object sender, EventArgs e)
        {
            dgvTasks.Rows.Clear();

            string status = cmbStatusFilter.SelectedItem?.ToString() ?? "All";
            string category = cmbCategoryFilter.SelectedItem?.ToString() ?? "All";
            string keyword = txtSearch.Text.ToLower();

            using (var conn = new SQLiteConnection(Database.ConnectionString))
            {
                conn.Open();
                string query = "SELECT * FROM Tasks WHERE OwnerUsername = @owner";
                if (status == "Pending")
                    query += " AND Status='Pending'";
                else if (status == "Completed")
                    query += " AND Status='Completed'";
                else if (status == "Overdue")
                    query += " AND Status!='Completed'";

                if (category != "All") query += " AND Category=@category";
                if (!string.IsNullOrEmpty(keyword)) query += " AND (LOWER(Title) LIKE @kw OR LOWER(Description) LIKE @kw)";

                using (var cmd = new SQLiteCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@owner", currentUser);
                    if (status != "All") cmd.Parameters.AddWithValue("@status", status);
                    if (category != "All") cmd.Parameters.AddWithValue("@category", category);
                    if (!string.IsNullOrEmpty(keyword)) cmd.Parameters.AddWithValue("@kw", "%" + keyword + "%");

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            DateTime.TryParse(reader["DueDate"]?.ToString(), out DateTime due);
                            string dbStatus = reader["Status"]?.ToString() ?? "Pending";

                            // 🧠 compute effective status
                            string effectiveStatus = dbStatus;
                            if (dbStatus != "Completed" && due < DateTime.Now)
                                effectiveStatus = "Overdue";

                            // 🎯 respect selected status filter
                            if (status != "All" && effectiveStatus != status)
                                continue;

                            dgvTasks.Rows.Add(
                                reader["Id"],
                                reader["Title"],
                                reader["Description"],
                                reader["Category"],
                                due == DateTime.MinValue
                                    ? ""
                                    : due.ToString("yyyy-MM-dd HH:mm"),
                                effectiveStatus
                            );
                        }

                    }
                }
            }

            dgvTasks.ClearSelection();
        }



        private void BuildHeader()
        {
            headerPanel = new Panel
            {
                Height = 85,
                Dock = DockStyle.Top,
                BackColor = Bg   // IMPORTANT: neutral background
            };

            headerPanel.Paint += HeaderPanel_Paint;

            this.Controls.Add(headerPanel);
            headerPanel.BringToFront();
        }

        private void BuildContentPanel()
        {
            contentPanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Bg,
                Padding = new Padding(10)
            };

            this.Controls.Add(contentPanel);
            contentPanel.BringToFront(); // below header, above form background
        }
        private void HeaderPanel_Paint(object sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

            string logo = "TASKMASTER";
            var bounds = headerPanel.ClientRectangle;

            // Shadow
            using (var brush = new SolidBrush(Color.FromArgb(60, 0, 0, 0)))
            using (var font = new Font("Segoe UI Black", 24, FontStyle.Bold | FontStyle.Italic))
            {
                var rect = new Rectangle(bounds.Left, bounds.Top + 4, bounds.Width, bounds.Height);
                var sf = new StringFormat
                {
                    Alignment = StringAlignment.Center,
                    LineAlignment = StringAlignment.Center
                };
                g.DrawString(logo, font, brush, rect, sf);
            }

            // Gradient logo
            using (var path = new System.Drawing.Drawing2D.GraphicsPath())
            {
                path.AddString(
                    logo,
                    new FontFamily("Segoe UI Black"),
                    (int)FontStyle.Bold,
                    24,
                    bounds,
                    new StringFormat
                    {
                        Alignment = StringAlignment.Center,
                        LineAlignment = StringAlignment.Center
                    });

                using (var grad = new System.Drawing.Drawing2D.LinearGradientBrush(
                    bounds,
                    Primary,
                    Color.FromArgb(120, Primary),
                    90f))
                {
                    g.FillPath(grad, path);
                }

                using (var pen = new Pen(Color.FromArgb(40, 0, 0, 0), 1))
                {
                    g.DrawPath(pen, path);
                }
            }

            // Tagline
            using (var f = new Font("Segoe UI", 9, FontStyle.Italic))
            using (var brush = new SolidBrush(Color.FromArgb(110, 0, 0, 0)))
            {
                g.DrawString(
                    "Simple · Private · Productive",
                    f,
                    brush,
                    new PointF(bounds.Width / 2f, bounds.Bottom - 16),
                    new StringFormat { Alignment = StringAlignment.Center });
            }
        }

        private void ApplyTheme()
        {
            this.BackColor = Bg;
            this.Font = new Font("Segoe UI", 9F);

            foreach (Control c in this.Controls)
            {
                if (c is Panel p)
                    p.BackColor = CardBg;
            }

            dgvTasks.BackgroundColor = Color.White;
            dgvTasks.GridColor = Color.FromArgb(230, 230, 235);
            dgvTasks.BorderStyle = BorderStyle.None;
        }
        private void LoadCategories()
        {
            cmbCategory.Items.Clear();
            cmbCategoryFilter.Items.Clear();

            cmbCategoryFilter.Items.Add("All");

            using (var conn = new SQLiteConnection(Database.ConnectionString))
            {
                conn.Open();
                var cmd = new SQLiteCommand("SELECT Name FROM Categories ORDER BY Name", conn);
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        string cat = r.GetString(0);
                        cmbCategory.Items.Add(cat);
                        cmbCategoryFilter.Items.Add(cat);
                    }
                }
            }

            if (cmbCategory.Items.Count > 0)
                cmbCategory.SelectedIndex = 0;

            cmbCategoryFilter.SelectedIndex = 0;
        }
        private void BtnCalendarView_Click(object sender, EventArgs e)
        {
            using (var cal = new CalendarViewForm(currentUser, LoadTasks))

            {
                cal.ShowDialog(this);
            }
        }


        private void FilterGridByDate(DateTime date)
        {
            dgvTasks.Rows.Clear();

            using (var conn = new SQLiteConnection(Database.ConnectionString))
            {
                conn.Open();

                string query = @"
            SELECT * FROM Tasks
            WHERE OwnerUsername = @owner
              AND DATE(DueDate) = DATE(@date)";

                using (var cmd = new SQLiteCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@owner", currentUser);
                    cmd.Parameters.AddWithValue("@date", date.ToString("yyyy-MM-dd"));

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            DateTime.TryParse(reader["DueDate"]?.ToString(), out DateTime due);
                            string dbStatus = reader["Status"]?.ToString() ?? "Pending";

                            // 🔥 effective status logic (same as LoadTasks)
                            string effectiveStatus = dbStatus;
                            if (dbStatus != "Completed" && due < DateTime.Now)
                                effectiveStatus = "Overdue";

                            int rowIndex = dgvTasks.Rows.Add(
                                reader["Id"],
                                reader["Title"],
                                reader["Description"],
                                reader["Category"],
                                due.ToString("yyyy-MM-dd HH:mm"),
                                effectiveStatus
                            );

                            var row = dgvTasks.Rows[rowIndex];

                            // 🎨 reuse your styling rules
                            if (effectiveStatus == "Completed")
                            {
                                row.DefaultCellStyle.BackColor = Color.FromArgb(220, 245, 220);
                                row.DefaultCellStyle.ForeColor = Color.FromArgb(90, 90, 90);
                                row.DefaultCellStyle.Font =
                                    new Font(dgvTasks.Font, FontStyle.Strikeout);
                            }
                            else if (effectiveStatus == "Overdue")
                            {
                                row.DefaultCellStyle.BackColor = Color.FromArgb(255, 230, 230);
                                row.DefaultCellStyle.ForeColor = Color.DarkRed;
                            }
                            else
                            {
                                row.DefaultCellStyle.BackColor = Color.FromArgb(255, 250, 210);
                            }
                        }
                    }
                }
            }

            dgvTasks.ClearSelection();
        }


        private void ShowCategoryManager()
        {
            Form dlg = new Form
            {
                Text = "Manage Categories",
                Size = new Size(320, 380),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                Padding = new Padding(10)
            };

            // ---------- List ----------
            ListBox lb = new ListBox
            {
                Dock = DockStyle.Fill
            };

            // ---------- Input ----------
            TextBox txt = new TextBox
            {
                Dock = DockStyle.Top,
                Margin = new Padding(0, 0, 0, 8),
                Text = "New category"
            };

            // ---------- Buttons ----------
            Button btnAdd = new Button
            {
                Text = "Add",
                Width = 80
            };

            Button btnDelete = new Button
            {
                Text = "Delete",
                Width = 80
            };

            Button btnCancel = new Button
            {
                Text = "Cancel",
                Width = 80
            };

            btnCancel.Click += (s, e) => dlg.Close();

            FlowLayoutPanel buttonBar = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 45,
                FlowDirection = FlowDirection.RightToLeft,
                Padding = new Padding(0, 5, 0, 0)
            };

            buttonBar.Controls.Add(btnCancel);
            buttonBar.Controls.Add(btnDelete);
            buttonBar.Controls.Add(btnAdd);

            // ---------- Main layout ----------
            Panel mainPanel = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(0, 5, 0, 5)
            };

            mainPanel.Controls.Add(lb);
            mainPanel.Controls.Add(txt);

            dlg.Controls.Add(mainPanel);
            dlg.Controls.Add(buttonBar);

            // ---------- Load ----------
            Action Reload = () =>
            {
                lb.Items.Clear();
                using (var conn = new SQLiteConnection(Database.ConnectionString))
                {
                    conn.Open();
                    using (var cmd = new SQLiteCommand("SELECT Name FROM Categories ORDER BY Name", conn))
                    using (var r = cmd.ExecuteReader())
                        while (r.Read())
                            lb.Items.Add(r.GetString(0));
                }
            };


            // ---------- Events ----------
            btnAdd.Click += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(txt.Text)) return;

                using (var conn = new SQLiteConnection(Database.ConnectionString))
                {
                    conn.Open();
                    using (var cmd = new SQLiteCommand(
                        "INSERT OR IGNORE INTO Categories(Name) VALUES(@n)", conn))
                    {
                        cmd.Parameters.AddWithValue("@n", txt.Text.Trim());
                        cmd.ExecuteNonQuery();
                    }
                }

                txt.Clear();
                Reload();
                LoadCategories();
            };

            btnDelete.Click += (s, e) =>
            {
                if (lb.SelectedItem == null) return;

                using (var conn = new SQLiteConnection(Database.ConnectionString))
                {
                    conn.Open();
                    using (var cmd = new SQLiteCommand(
                        "DELETE FROM Categories WHERE Name=@n", conn))
                    {
                        cmd.Parameters.AddWithValue("@n", lb.SelectedItem.ToString());
                        cmd.ExecuteNonQuery();
                    }
                }

                Reload();
                LoadCategories();
            };

            Reload();
            dlg.ShowDialog();
        }


    }


}



