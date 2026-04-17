using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Media;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace WindowsFormsApp2
{
    public partial class Form2 : Form
    {
        //для свертывания всех окон в ОС
        [DllImport("user32.dll", EntryPoint = "FindWindow", SetLastError = true)]
        static extern IntPtr FindWindow(string lpClassName, string lpWindowName);
        [DllImport("user32.dll", EntryPoint = "SendMessage", SetLastError = true)]
        static extern IntPtr SendMessage(IntPtr hWnd, Int32 Msg, IntPtr wParam, IntPtr lParam);

        const int WM_COMMAND = 0x111;
        const int MIN_ALL = 419;
        const int MIN_ALL_UNDO = 416;


        const string TOKEN = "m((=8o/6r{U]0Z:x17f23$+b6ORjHZ,9X5YiXb.?3!{|_IKA#3X+$n_I*yqHBe";
        const string PASSWORD = "1111";
        const string STOP_COMMAND_CODE = "1111";

        int timer = 60 * 60; //in seconds
        int seconds = 0;
        int countSecondsForIndentation = 10;

        bool myButtonWasClicked = false;

        Form parent;

        Thread myThreadOne;
        Thread myThreadTwo;
        Thread receiveGetStopThread;
        Thread receiveTurnOnThread;

        UdpClient receiverTurnOn;
        UdpClient receiverGetStop;

        public Form2(Form parent)
        {
            InitializeComponent();

            this.parent = parent;

            FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
            this.StartPosition = FormStartPosition.CenterScreen;
            //this.TopMost = true;
            this.textBox1.PasswordChar = '*';
            //this.BackColor = Color.FromArgb(110, 137, 155);

            receiveTurnOnThread = new Thread(new ThreadStart(ReceiveMessage));
            receiveTurnOnThread.Start();
        }

        private void inputButton_Click(object sender, EventArgs e)
        {
            string wagedPassword = this.textBox1.Text;
            if (wagedPassword.Length == 0)
            {
                MessageBox.Show("Пароль не введен!");
            }
            else if (wagedPassword == PASSWORD)
            {
                this.Close();
                this.parent.Enabled = true;
                this.parent.TopMost = true;
                this.parent.TopMost = false;

                this.receiveTurnOnThread.Abort();
                this.receiverTurnOn.Close();

                myThreadTwo = new Thread(new ThreadStart(SelfPoweredSecundomerStart));
                myThreadTwo.Start();

                receiveGetStopThread = new Thread(new ThreadStart(GetStopRequestThread));
                receiveGetStopThread.Start();
            }
            else
            {
                MessageBox.Show("Неверный пароль!");
            }
        }

        protected override void OnShown(EventArgs e)
        {
            this.textBox1.Focus();
            base.OnShown(e);
        }

        private void Form2_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            // Only allow closing if your button was clicked
            if (!myButtonWasClicked)
                e.Cancel = true;
        }

        private void ReceiveMessage()
        {
            while (true)
            {
                int localPort = 8001;
                receiverTurnOn = new UdpClient(localPort); // UdpClient для получения данных
                IPEndPoint remoteIp = null; // адрес входящего подключения
                try
                {
                    byte[] data = receiverTurnOn.Receive(ref remoteIp); // получаем данные
                    receiverTurnOn.Close();
                    string message = Encoding.UTF8.GetString(data);
                    Regex regex = new Regex(@"min:(.*)\stoken:(.*)");
                    MatchCollection matches = regex.Matches(message);
                    if (matches.Count > 0)
                    {
                        string receivedToken = matches[0].Groups[2].Value;
                        if (receivedToken == TOKEN)
                        {
                            this.Invoke(new Action(() => this.Close()));

                            this.parent.Invoke(new Action(() => this.parent.Enabled = true));
                            this.parent.Invoke(new Action(() => this.parent.TopMost = true));
                            this.parent.Invoke(new Action(() => this.parent.TopMost = false));

                            int minToSet = Int32.Parse(matches[0].Groups[1].Value);
                            this.timer = 60 * minToSet;
                            myThreadOne = new Thread(new ThreadStart(SecundomerStart));
                            myThreadOne.Start();

                            receiveGetStopThread = new Thread(new ThreadStart(GetStopRequestThread));
                            receiveGetStopThread.Start();
                            //TOD: добавить запрос информирующий об включении текущей машины на удаленный компьютер от которого была получена команда о включении текущей машины
                            //this.SendTurnOnResponse();
                            break;
                        }
                    }
                }
                catch (Exception ex)
                {

                }
                finally
                {
                    
                }
            }
        }

        public void GetStopRequestThread()
        {
            while (true)
            {   
                int localPort = 8001;
                receiverGetStop = new UdpClient(localPort); // UdpClient для получения данных
                IPEndPoint remoteIp = null; // адрес входящего подключения

                try
                {
                    byte[] data = receiverGetStop.Receive(ref remoteIp); // получаем данные
                    receiverGetStop.Close();
                    string message = Encoding.UTF8.GetString(data);
                    Regex regex = new Regex(@"command:(.*)\stoken:(.*)");
                    MatchCollection matches = regex.Matches(message);
                    if (matches.Count > 0)
                    {
                        string command = matches[0].Groups[1].Value;
                        string receivedToken = matches[0].Groups[2].Value;
                        if (receivedToken == TOKEN && command == "stop")
                        {
                            if (this.receiveTurnOnThread.IsAlive)
                            {
                                this.myThreadOne.Abort();
                                this.receiveTurnOnThread.Abort();
                            }
                            else if (!this.receiveTurnOnThread.IsAlive)
                            {
                                this.myThreadTwo.Abort();
                            }

                            Form2 passwordForm = new Form2(this.parent);
                            this.parent.Invoke(new Action(() => passwordForm.Show()));
                            this.parent.Invoke(new Action(() => this.parent.Enabled = false));

                            //очищаем фон всех иконок
                            foreach (var control in ControlMover.formMain.Controls)
                            {
                                var controlParent = control as Control;
                                foreach (var controlChild in controlParent.Controls)
                                {
                                    var ctrlObj = controlChild as Control;
                                    ctrlObj.BackColor = Color.FromArgb(0, 37, 255);
                                }
                            }

                            ((Form1)this.parent).label1.Invoke(new Action(() => ((Form1)this.parent).label1.Visible = false));
                            ((Form1)this.parent).label1.Invoke(new Action(() => ((Form1)this.parent).label2.Visible = false));
                            ((Form1)this.parent).label1.Invoke(new Action(() => ((Form1)this.parent).label3.Visible = false));

                            IntPtr lHwnd = FindWindow("Shell_TrayWnd", null);

                            SendMessage(lHwnd, WM_COMMAND, (IntPtr)MIN_ALL, IntPtr.Zero);

                            //this.SendStopResponse();

                            this.receiveGetStopThread.Abort();

                            break;
                        }
                    }
                }
                catch (Exception ex)
                {

                }
                finally
                {

                }
            }
        }

        /*protected override System.Boolean ProcessCmdKey(ref System.Windows.Forms.Message msg, System.Windows.Forms.Keys keyData)
        {
            if (keyData.ToString() != "Menu, Alt" && keyData.ToString() != "F4" && keyData.ToString() != "F4, Alt")
            {
                //this.textBox1.Text = keyData.ToString();
                return false;
            }

            return true;
        }*/

        public void SecundomerStart()
        {
            //this.label2.Invoke(new Action(() => this.label2.Text = this.seconds.ToString()));

            ///////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
                ((Form1)this.parent).label1.Invoke(new Action(() => ((Form1)this.parent).label1.Visible = true));
                ((Form1)this.parent).label1.Invoke(new Action(() => ((Form1)this.parent).label2.Visible = true));
                ((Form1)this.parent).label1.Invoke(new Action(() => ((Form1)this.parent).label3.Visible = true));

                ((Form1)this.parent).label1.Invoke(new Action(() => ((Form1)this.parent).label2.Text = this.seconds.ToString()));
            ///////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

            while (true)
            {
                Thread.Sleep(1000);
                this.seconds++;

                ///////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
                    if (this.seconds == countSecondsForIndentation)
                    {
                        ((Form1)this.parent).label1.Invoke(new Action(() => ((Form1)this.parent).label2.Left -= 5));
                        countSecondsForIndentation *= 10;
                    }

                    ((Form1)this.parent).label1.Invoke(new Action(() => ((Form1)this.parent).label2.Text = this.seconds.ToString()));

                    //((Form1)this.parent).label1.Invoke(new Action(() => ((Form1)this.parent).label2.Left -= 45));
                    //((Form1)this.parent).label1.Invoke(new Action(() => ((Form1)this.parent).label2.Text = "1000000000"));
                ///////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

                if (this.seconds == this.timer)
                {
                    this.SendStopResponse();

                    this.receiveGetStopThread.Abort();
                    this.receiverGetStop.Close();

                    Form2 passwordForm = new Form2(this.parent);
                    this.parent.Invoke(new Action(() => passwordForm.Show()));
                    this.parent.Invoke(new Action(() => this.parent.Enabled = false));

                    //очищаем фон всех иконок
                    foreach (var control in ControlMover.formMain.Controls)
                    {
                        var controlParent = control as Control;
                        foreach (var controlChild in controlParent.Controls)
                        {
                            var ctrlObj = controlChild as Control;
                            ctrlObj.BackColor = Color.FromArgb(0, 37, 255);
                        }
                    }

                    SoundPlayer soundPlayer = new SoundPlayer(@"C:\Users\UserX\source\repos\desktop\WindowsFormsApp2\timer.wav");
                    soundPlayer.Play();

                    ///////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
                        ((Form1)this.parent).label1.Invoke(new Action(() => ((Form1)this.parent).label1.Visible = false));
                        ((Form1)this.parent).label1.Invoke(new Action(() => ((Form1)this.parent).label2.Visible = false));
                        ((Form1)this.parent).label1.Invoke(new Action(() => ((Form1)this.parent).label3.Visible = false));
                    ///////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

                    IntPtr lHwnd = FindWindow("Shell_TrayWnd", null);
                    // свернуть
                    //SendMessage(lHwnd, WM_COMMAND, (IntPtr)MIN_ALL, IntPtr.Zero);
                    //System.Threading.Thread.Sleep(2000);
                    // развернуть
                    SendMessage(lHwnd, WM_COMMAND, (IntPtr)MIN_ALL_UNDO, IntPtr.Zero);

                    this.myThreadOne.Abort();
                }
            }
        }

        public void SelfPoweredSecundomerStart()
        {
            ((Form1)this.parent).label1.Invoke(new Action(() => ((Form1)this.parent).label1.Visible = true));
            ((Form1)this.parent).label1.Invoke(new Action(() => ((Form1)this.parent).label2.Visible = true));
            ((Form1)this.parent).label1.Invoke(new Action(() => ((Form1)this.parent).label3.Visible = true));

            ((Form1)this.parent).label1.Invoke(new Action(() => ((Form1)this.parent).label2.Text = this.seconds.ToString()));

            while (true)
            {
                Thread.Sleep(1000);
                this.seconds++;

                if (this.seconds == countSecondsForIndentation)
                {
                    ((Form1)this.parent).label1.Invoke(new Action(() => ((Form1)this.parent).label2.Left -= 5));
                    countSecondsForIndentation *= 10;
                }

                ((Form1)this.parent).label1.Invoke(new Action(() => ((Form1)this.parent).label2.Text = this.seconds.ToString()));
            }
        }

        public bool SendStopResponse()
        {
            UdpClient client = new UdpClient();
            client.Connect("127.0.0.1", 8002);
            string message = "token:" + TOKEN;
            byte[] data = Encoding.UTF8.GetBytes(message);
            int numberOfSentBytes = client.Send(data, data.Length);
            client.Close();
            if (numberOfSentBytes != 0)
            {
                return true;
            }
            else
            {
                return false;
            }
        }
    }
}
