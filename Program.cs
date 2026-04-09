using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace TaskMaster
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // ensure DB/tables exist
            Database.Initialize();

            using (var login = new LoginForm())
            {
                var result = login.ShowDialog();
                if (result == DialogResult.OK)
                {
                    // pass username and fullname into Form1 (you must implement a matching constructor)
                    Application.Run(new Form1(login.LoggedInUser, login.LoggedInFullName));
                }
                else
                {
                    // user cancelled or login failed
                    return;
                }
            }
        }
    }
}