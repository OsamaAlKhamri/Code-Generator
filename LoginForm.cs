using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.CodeAnalysis.CSharp;

namespace CodeGenerator
{
    public partial class LoginForm : Form
    {
        public LoginForm()
        {
            InitializeComponent();
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            
            frm = new frmMain();
            frm.Dock = DockStyle.Fill;
            frm.TopLevel = false;
            frm.WindowState = FormWindowState.Maximized;
            frm.FormBorderStyle = FormBorderStyle.None;
            this.Controls.Add(frm);
            this.Refresh();

        }
        Form frm;
        private void btnLogin_Click(object sender, EventArgs e)
        {
            clsDatabaseConfiguration.SetConnectionString(txtBoxServer.Text, 
                txtBoxUser.Text, txtBoxPassword.Text);

            if (clsDatabaseInteraction.TryConnection())
            {
                frm.Show();
                //frm.ShowDialog();
            }
            else MessageBox.Show("Failed");
        }
    }
}
