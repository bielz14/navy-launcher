using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Microsoft.Win32;

namespace WindowsFormsApp2
{
    public partial class Form1 : Form
    {
        //для отключения клавиши windows и сочетания клавиш alt + tab
        [StructLayout(LayoutKind.Sequential)]
        private struct KBDLLHOOKSTRUCT
        {
            public Keys key;
            public int scanCode;
            public int flags;
            public int time;
            public IntPtr extra;
        }
        private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);
        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr SetWindowsHookEx(int id, LowLevelKeyboardProc callback, IntPtr hMod, uint dwThreadId);
        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern bool UnhookWindowsHookEx(IntPtr hook);
        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr CallNextHookEx(IntPtr hook, int nCode, IntPtr wp, IntPtr lp);
        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr GetModuleHandle(string name);
        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern short GetAsyncKeyState(Keys key);
        private IntPtr ptrHook;
        private LowLevelKeyboardProc objKeyboardProcess;

        bool myButtonWasClicked = false;

        public Form1()
        {
            //для отключения клавиши windows
            ProcessModule objCurrentModule = Process.GetCurrentProcess().MainModule;
            objKeyboardProcess = new LowLevelKeyboardProc(captureKey);
            ptrHook = SetWindowsHookEx(13, objKeyboardProcess, GetModuleHandle(objCurrentModule.ModuleName), 0);

            InitializeComponent();

            FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
            SetBounds(0, 0, Screen.PrimaryScreen.Bounds.Width, Screen.PrimaryScreen.Bounds.Height);
            this.BackColor = Color.FromArgb(0, 37, 255);
            //this.ShowInTaskbar = false;

            //this.Paint += new System.Windows.Forms.PaintEventHandler(this.Form1_Load);

            string desktop = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
            //var pn = new FileLinkPanel(Path.Combine(desktop), this) { Parent = this, Dock = DockStyle.Fill };
            var pn = new FileLinkPanel(Path.Combine(desktop, "games"), this) { Parent = this, Dock = DockStyle.Fill };

            pn.Click += this.Form1_Click;

            Form2 passwordForm = new Form2(this);
            passwordForm.Owner = this;
            passwordForm.Show();
            this.Enabled = false;

            this.exitButton.Top = 0;
            this.exitButton.Left = this.exitButton.Parent.Width - this.exitButton.Width;
            this.exitButton.Visible = false;

            this.label1.Left = this.label1.Parent.Width - this.label1.Width - 120;
            this.label2.Left = this.label2.Parent.Width - this.label2.Width - 72;
            this.label3.Left = this.label3.Parent.Width - this.label3.Width - 30;
            this.label1.Visible = false;
            this.label2.Visible = false;
            this.label3.Visible = false;
            this.label2.ForeColor = Color.Red;

            //pn.Arrange();
        }

        private IntPtr captureKey(int nCode, IntPtr wp, IntPtr lp)
        {
            if (nCode >= 0)
            {
                KBDLLHOOKSTRUCT objKeyInfo = (KBDLLHOOKSTRUCT)Marshal.PtrToStructure(lp, typeof(KBDLLHOOKSTRUCT));
                if (!this.Enabled)
                {
                    if (objKeyInfo.key.ToString() == "LMenu" || objKeyInfo.key.ToString() == "RMenu" || objKeyInfo.key == Keys.Tab)
                        return (IntPtr)1;
                }

                if (objKeyInfo.key == Keys.RWin || objKeyInfo.key == Keys.LWin) //вот тут и блокируется WinKey {   
                    return (IntPtr)1;
            }
            return CallNextHookEx(ptrHook, nCode, wp, lp);
        }

        private void Form1_Click(object sender, System.EventArgs e)
        {
            foreach (var control in ControlMover.formMain.Controls)
            {
                var controlParent = control as Control;
                foreach (var controlChild in controlParent.Controls)
                {
                    var ctrlObj = controlChild as Control;
                    ctrlObj.BackColor = Color.FromArgb(0, 37, 255);
                }
            }
        }

        /*private void Form1_Load(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;    
            Pen pen1 = new Pen(Color.Red);
            g.DrawLine(pen1, 0, 0, 150, 150);
        }*/

        private void Form1_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            // Only allow closing if your button was clicked
            if (!myButtonWasClicked)
                e.Cancel = true;
        }


        private void exitButton_Click(object sender, EventArgs e)
        {

        }
    }

    internal class FileLinkPanel : UserControl
    {
        public FileLinkPanel()
        {
            BorderStyle = BorderStyle.FixedSingle;
            AutoScroll = true;
        }

        public FileLinkPanel(string dirPath, Form1 form) : this()
        {
            foreach (var f in Directory.EnumerateFiles(dirPath))
            {
                var fl = new FileLink(f) { Parent = this };
                ControlMover.Add(fl);
                ControlMover.setForm(form);
            }
        }

        public void Arrange()
        {
            var x = 10;
            var y = 510;
            var maxY = 0;
            foreach (Control ctrl in this.Controls)
            {
                if (x > 10 && x + ctrl.Width > ClientSize.Width)
                {
                    x = 10;
                    y += maxY;
                    maxY = 0;
                }
                ctrl.Location = new Point(x, y);
                x += ctrl.Width;
                if (ctrl.Height > maxY) maxY = ctrl.Height;
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Arrange();
        }
    }

    class FileLink : Control
    {
        public string FilePath { get; private set; }
        public Icon Icon { get; private set; }

        public FileLink()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
            //BackColor = Color.Gray;
            Width = 65;
            Height = 50;
        }

        public FileLink(string filePath) : this()
        {
            FilePath = filePath;
            try
            {
                Icon = Icon.ExtractAssociatedIcon(filePath);
            }
            catch
            {
                Icon = null;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            var x = 0;
            if (Icon != null)
            {
                e.Graphics.DrawIcon(Icon, 14, 0);
                x += Icon.Height + 2;
            }

            var s = Path.GetFileName(FilePath);
            Regex regex = new Regex(@"(.*).lnk");
            MatchCollection matches = regex.Matches(s);
            if (matches.Count > 0)
            {
                s = matches[0].Groups[1].Value;
            }

            if (s.Length > 10)
            {
                s = s.Substring(0, 7) + "...";
            }

            using (var brush = new SolidBrush(ForeColor))
                e.Graphics.DrawString(s, Font, brush, 8, x);
        }

        protected override void OnDoubleClick(EventArgs e)
        {
            base.OnDoubleClick(e);
            Process.Start(FilePath);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);

            if (e.Alt && e.KeyCode == Keys.F4)
            {
                e.Handled = true;
            }

            //Process.Start("Taskmgr.exe");
        }

        /*void Form1_FormClosed(object sender, FormClosedEventArgs e)
        {
            Process.GetProcessesByName("taskmgr")[0].Kill();
        }*/
    }

    static class ControlMover
    {
        private static readonly Dictionary<Control, Point> startMouse = new Dictionary<Control, Point>();
        private static readonly Dictionary<Control, Point> startLocation = new Dictionary<Control, Point>();

        public static Form1 formMain;

        public static void setForm(Form1 form)
        {
            ControlMover.formMain = form;
        }

        public static void Add(Control ctrl)
        {
            ctrl.MouseDown += ctrl_MouseDown;
            //ctrl.MouseMove += ctrl_MouseMove;
        }

        public static void Remove(Control ctrl)
        {
            //ctrl.MouseDown -= ctrl_MouseDown;
            //ctrl.MouseMove -= ctrl_MouseMove;
        }

        /*static void ctrl_MouseMove(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left)
                return;
            var ctrl = sender as Control;
            var l = ctrl.PointToScreen(e.Location);
            var startPoint = startMouse[ctrl];
            var dx = l.X - startPoint.X;
            var dy = l.Y - startPoint.Y;
            Point newLoc;

            if (Math.Max(Math.Abs(dx), Math.Abs(dy)) > 5)
                newLoc = startLocation[ctrl] + new Size(dx, dy);
            else
                newLoc = startLocation[ctrl];

            if (newLoc.X < 0) newLoc = new Point(0, newLoc.Y);
            if (newLoc.Y < 0) newLoc = new Point(newLoc.X, 0);
            ctrl.Location = newLoc;
            ctrl.BringToFront();
    }*/

        static void ctrl_MouseDown(object sender, MouseEventArgs e)
        {
            foreach (var control in ControlMover.formMain.Controls)
            {
                var controlParent = control as Control;
                foreach (var controlChild in controlParent.Controls)
                {
                    var ctrlObj = controlChild as Control;
                    ctrlObj.BackColor = Color.FromArgb(0, 37, 255);
                }
            }

            if (e.Button != MouseButtons.Left)
                return;
            var ctrl = sender as Control;
            ctrl.BackColor = Color.FromArgb(60, 84, 194);
            startMouse[ctrl] = ctrl.PointToScreen(e.Location);
            startLocation[ctrl] = ctrl.Location;
        }
    }
}