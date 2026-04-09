using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace TaskMaster
{
    public class LoginForm : Form
{
    // Controls
    private Panel headerPanel;
    private TabControl tabs;

    // Login
    private TextBox lnUsername;
    private TextBox lnPassword;
    private Button lnBtnLogin;
    private Label lnMsg;

    // Register
    private TextBox rgFullName;
    private TextBox rgUsername;
    private TextBox rgPassword;
    private TextBox rgConfirm;
    private Button rgBtnRegister;
    private Label rgMsg;

    // Style
    private readonly Color Primary = Color.FromArgb(34, 94, 224);
    private readonly Color Accent = Color.FromArgb(255, 159, 67);
    private readonly Font LogoFont = new Font("Segoe UI Black", 28, FontStyle.Bold | FontStyle.Italic);

    public string LoggedInUser { get; private set; }
    public string LoggedInFullName { get; private set; }

    public LoginForm()
    {
        InitializeComponent();

    }

    private void InitializeComponent()
    {
        // Form
        this.Text = "TaskMaster — Sign in";
        this.FormBorderStyle = FormBorderStyle.FixedDialog;
        this.StartPosition = FormStartPosition.CenterScreen;
        this.ClientSize = new Size(520, 420);
        this.Font = new Font("Segoe UI", 9);
        this.BackColor = Color.FromArgb(245, 247, 252);
        this.MaximizeBox = false;
        this.MinimizeBox = false;
        this.KeyPreview = true;
  // Tab control
        tabs = new TabControl() { Dock = DockStyle.Fill, Padding = new Point(12, 8) };
        this.Controls.Add(tabs);
        // Header panel (for painted logo)
        headerPanel = new Panel()
        {
            Dock = DockStyle.Top,
            Height = 72,
            BackColor = this.BackColor
        };
        headerPanel.Paint += HeaderPanel_Paint;
        this.Controls.Add(headerPanel);

      

        // Login tab
        var tabLogin = new TabPage("Login") { BackColor = this.BackColor, Padding = new Padding(18) };
        tabs.TabPages.Add(tabLogin);

        var lblLogin = new Label() { Text = "Welcome back", Font = new Font("Segoe UI Semibold", 14, FontStyle.Bold), Location = new Point(12, 6), AutoSize = true };
        tabLogin.Controls.Add(lblLogin);

        tabLogin.Controls.Add(new Label() { Text = "Username", Location = new Point(12, 42), AutoSize = true });
        lnUsername = new TextBox() { Location = new Point(12, 64), Width = 440 };
        tabLogin.Controls.Add(lnUsername);

        tabLogin.Controls.Add(new Label() { Text = "Password", Location = new Point(12, 100), AutoSize = true });
        lnPassword = new TextBox() { Location = new Point(12, 122), Width = 440, UseSystemPasswordChar = true };
        tabLogin.Controls.Add(lnPassword);

        lnBtnLogin = new Button() { Text = "Sign in", BackColor = Primary, ForeColor = Color.White, Location = new Point(12, 160), Width = 140, FlatStyle = FlatStyle.Flat };
        lnBtnLogin.FlatAppearance.BorderSize = 0;
        lnBtnLogin.Click += LnBtnLogin_Click;
        tabLogin.Controls.Add(lnBtnLogin);

        lnMsg = new Label() { ForeColor = Color.DarkRed, Location = new Point(12, 200), AutoSize = true };
        tabLogin.Controls.Add(lnMsg);

        // Register tab
        var tabRegister = new TabPage("Register") { BackColor = this.BackColor, Padding = new Padding(18) };
        tabs.TabPages.Add(tabRegister);

        tabRegister.Controls.Add(new Label() { Text = "Full name", Location = new Point(12, 12), AutoSize = true });
        rgFullName = new TextBox() { Location = new Point(12, 34), Width = 440 };
        tabRegister.Controls.Add(rgFullName);

        tabRegister.Controls.Add(new Label() { Text = "Username", Location = new Point(12, 70), AutoSize = true });
        rgUsername = new TextBox() { Location = new Point(12, 92), Width = 440 };
        tabRegister.Controls.Add(rgUsername);

        tabRegister.Controls.Add(new Label() { Text = "Password", Location = new Point(12, 128), AutoSize = true });
        rgPassword = new TextBox() { Location = new Point(12, 150), Width = 440, UseSystemPasswordChar = true };
        tabRegister.Controls.Add(rgPassword);

        tabRegister.Controls.Add(new Label() { Text = "Confirm password", Location = new Point(12, 186), AutoSize = true });
        rgConfirm = new TextBox() { Location = new Point(12, 208), Width = 440, UseSystemPasswordChar = true };
        tabRegister.Controls.Add(rgConfirm);

        rgBtnRegister = new Button() { Text = "Register", BackColor = Accent, ForeColor = Color.White, Location = new Point(12, 246), Width = 140, FlatStyle = FlatStyle.Flat };
        rgBtnRegister.FlatAppearance.BorderSize = 0;
        rgBtnRegister.Click += RgBtnRegister_Click;
        tabRegister.Controls.Add(rgBtnRegister);

        rgMsg = new Label() { ForeColor = Color.DarkRed, Location = new Point(12, 286), AutoSize = true };
        tabRegister.Controls.Add(rgMsg);

        // Focus and Accept button
        this.Shown += (s, e) => lnUsername.Focus();
        this.AcceptButton = lnBtnLogin;
    }

    private void HeaderPanel_Paint(object sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

        string logo = "TASKMASTER";
        var bounds = headerPanel.ClientRectangle;

        // shadow
        using (var brush = new SolidBrush(Color.FromArgb(60, 0, 0, 0)))
        {
            using (var font = new Font(LogoFont.FontFamily, 28, FontStyle.Bold | FontStyle.Italic))
            {
                var rect = new Rectangle(bounds.Left, bounds.Top + 4, bounds.Width, bounds.Height);
                var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                g.DrawString(logo, font, brush, rect, sf);
            }
        }

        // gradient fill
        using (var path = new System.Drawing.Drawing2D.GraphicsPath())
        {
            path.AddString(logo, LogoFont.FontFamily, (int)FontStyle.Bold, 28, bounds, new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center });
            using (var grad = new System.Drawing.Drawing2D.LinearGradientBrush(bounds, Primary, Color.FromArgb(120, Primary), 90f))
            {
                g.FillPath(grad, path);
            }
            using (var pen = new Pen(Color.FromArgb(40, 0, 0, 0), 1))
            {
                g.DrawPath(pen, path);
            }
        }

        // tagline
        using (var f = new Font("Segoe UI", 9, FontStyle.Italic))
        using (var brush = new SolidBrush(Color.FromArgb(110, 0, 0, 0)))
        {
            g.DrawString("Simple · Private · Productive", f, brush, new PointF(bounds.Width / 2f, bounds.Bottom - 20), new StringFormat { Alignment = StringAlignment.Center });
        }
    }

    private void LnBtnLogin_Click(object sender, EventArgs e)
    {
        lnMsg.Text = "";
        string user = lnUsername.Text.Trim();
        string pass = lnPassword.Text;

        if (string.IsNullOrEmpty(user) || string.IsNullOrEmpty(pass))
        {
            lnMsg.Text = "Please enter username and password.";
            return;
        }

        try
        {
            if (Database.VerifyUser(user, pass))
            {
                LoggedInUser = user;
                LoggedInFullName = Database.GetUserFullName(user) ?? user;
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            else
            {
                lnMsg.Text = "Invalid username or password.";
            }
        }
        catch (Exception ex)
        {
            lnMsg.Text = "Error: " + ex.Message;
        }
    }

    private void RgBtnRegister_Click(object sender, EventArgs e)
    {
        rgMsg.Text = "";
        string full = rgFullName.Text.Trim();
        string user = rgUsername.Text.Trim();
        string pass = rgPassword.Text;
        string conf = rgConfirm.Text;

        if (string.IsNullOrWhiteSpace(full))
        {
            rgMsg.Text = "Please enter your full name.";
            rgFullName.Focus();
            return;
        }

        if (string.IsNullOrWhiteSpace(user))
        {
            rgMsg.Text = "Please choose a username.";
            rgUsername.Focus();
            return;
        }

        if (string.IsNullOrEmpty(pass) || string.IsNullOrEmpty(conf))
        {
            rgMsg.Text = "Please enter and confirm your password.";
            return;
        }

        if (pass != conf)
        {
            rgMsg.Text = "Passwords do not match.";
            rgPassword.Focus();
            return;
        }

        if (pass.Length < 6)
        {
            rgMsg.Text = "Choose a password with at least 6 characters.";
            rgPassword.Focus();
            return;
        }

        try
        {
            if (Database.UserExists(user))
            {
                rgMsg.Text = "Username already exists. Pick another.";
                return;
            }

            bool created = Database.CreateUser(user, pass, full);
            if (created)
            {
                MessageBox.Show("Registration complete. You can now sign in.", "Registered", MessageBoxButtons.OK, MessageBoxIcon.Information);
                tabs.SelectedIndex = 0;
                lnUsername.Text = user;
                lnPassword.Focus();
            }
            else
            {
                rgMsg.Text = "Registration failed.";
            }
        }
        catch (Exception ex)
        {
            rgMsg.Text = "Error: " + ex.Message;
        }
    }
}
}