using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace administrator
{
    public partial class Form1 : Form
    {
        const string TOKEN = "m((=8o/6r{U]0Z:x17f23$+b6ORjHZ,9X5YiXb.?3!{|_IKA#3X+$n_I*yqHBe";
        const string IP = "127.0.0.1";
        //const string IP = "85.198.187.210";

        string ellipseColor = "red";

        Thread receiveThread;
        Thread myThread;

        Dictionary<string, int> machines = new Dictionary<string, int>();

        public Form1()
        {
            InitializeComponent();

            //this.Paint += new PaintEventHandler(Form2_Paint);

            if (this.label2.Text.Length > 9 && this.label2.Text.Length < 12)
            {
                int marginLeft = 60 - (this.label2.Text.Length - 5 + this.label2.Text.Length / 6);
                this.label2.Location = new System.Drawing.Point(marginLeft, 20);
            }
            else if (this.label2.Text.Length == 12)
            {
                int marginLeft = 60 - (this.label2.Text.Length - 5 + this.label2.Text.Length / 4);
                this.label2.Location = new System.Drawing.Point(marginLeft, 20);
            }
            else if (this.label2.Text.Length > 12)
            {
                int marginLeft = 60 - (this.label2.Text.Length - 5 + this.label2.Text.Length / 2);
                this.label2.Location = new System.Drawing.Point(marginLeft, 20);
            }

            this.inputButton.Tag = IP;
            this.label3.Tag = IP;
            this.stopButton1.Tag = IP;

            receiveThread = new Thread(new ThreadStart(ReceiveMessage));
            receiveThread.Start();

            myThread = new Thread(new ThreadStart(TimerStart));
            myThread.Start();
        }

        private void inputButton_Click(object sender, EventArgs e)
        {
            if (this.textBox1.Text.Length != 0 && !this.textBox1.Text.Contains(" "))
            {
                Button b = sender as Button;
                string ip = b.Tag.ToString();
                UdpClient client = new UdpClient();
                client.Connect(ip, 8001);
                string message = "min:" + this.textBox1.Text + " " + "token:" + TOKEN;
                byte[] data = Encoding.UTF8.GetBytes(message);
                int numberOfSentBytes = client.Send(data, data.Length);
                //TOD: переделать на то, что бы зеленым кружочек делало не при успешном запросе на удаленный компьютер, а по принятию запроса от удаленного компьютера информирующего о собственном включении
                if (numberOfSentBytes > 0)
                {
                    if (this.machines.ContainsKey(ip))
                    {
                        this.machines.Remove(ip);
                    }
                    this.machines.Add(ip, Int32.Parse(this.textBox1.Text) * 60);
                    this.label3.Text = this.textBox1.Text;
                    this.ellipseColor = "green";

                    Invalidate();
                }
                client.Close();

                this.textBox1.Text = null;
            }
            else
            {
                MessageBox.Show("Неверное значение!");
            }
        }

        private void stopButton1_Click(object sender, EventArgs e)
        {
            Button b = sender as Button;
            string ip = b.Tag.ToString();
            UdpClient client = new UdpClient();
            client.Connect(ip, 8001);
            string message = "command:stop token:" + TOKEN;
            byte[] data = Encoding.UTF8.GetBytes(message);
            int numberOfSentBytes = client.Send(data, data.Length);
            //TOD: переделать на то, что бы красный кружочек делало не при успешном запросе на удаленный компьютер, а по принятию запроса от удаленного компьютера информирующего о его включении
            if (numberOfSentBytes > 0)
            {
                if (this.machines.ContainsKey(ip))
                {
                    this.machines.Remove(ip);
                }
                this.label3.Text = "0";
                this.ellipseColor = "red";

                Invalidate();
            }
            client.Close();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (this.ellipseColor == "red")
            {
                e.Graphics.FillEllipse(Brushes.Red, 116, 50, 10, 10);
            }
            else if (this.ellipseColor == "green")
            {
                e.Graphics.FillEllipse(Brushes.Green, 116, 50, 10, 10);
            }
        }

        /*void Form2_Paint(object sender, PaintEventArgs e)
        {
            Pen pen = new Pen(Color.Aquamarine, 2);
            SolidBrush brush = new SolidBrush(Color.Aquamarine);

            e.Graphics.DrawEllipse(pen, 116, 50, 10, 10);
            e.Graphics.FillEllipse(brush, 116, 50, 10, 10);
        }*/

        private void ReceiveMessage()
        {
            while (true)
            {
                int localPort = 8002;
                UdpClient receiver = new UdpClient(localPort); // UdpClient для получения данных
                IPEndPoint remoteIp = null; // адрес входящего подключения
                try
                {
                    byte[] data = receiver.Receive(ref remoteIp); // получаем данные
                    string message = Encoding.UTF8.GetString(data);

                    Regex regex = new Regex(@"^token:(.*)");
                    MatchCollection matches = regex.Matches(message);
                    if (matches.Count > 0)
                    {
                        string receivedToken = matches[0].Groups[1].Value;
                        if (receivedToken == TOKEN)
                        {
                            this.ellipseColor = "red";
                            Invalidate();
                            break;
                        }
                    }
                }
                catch (Exception ex)
                {

                }
                finally
                {
                    receiver.Close();
                    Thread currentReceiveThread = receiveThread;
                    receiveThread = new Thread(new ThreadStart(ReceiveMessage));
                    receiveThread.Start();
                    currentReceiveThread.Abort();
                }
            }
        }

        //с помощью потока идет секундомер и каждую минуту оюновляются все labels для вывода оставшихся игровых минут на удаленной машине
        private void TimerStart()
        {
            Thread.Sleep(2000);
            while (true)
            {
                Thread.Sleep(1000);
                var cloneDictionary = this.machines.ToDictionary(entry => entry.Key, entry => entry.Value);
                foreach (KeyValuePair<string, int> item in cloneDictionary)
                {
                    if ((this.machines[item.Key] / 60) > 0)
                    {
                        this.Invoke(new Action(() => this.machines[item.Key]--));
                    }

                    if (this.machines[item.Key] % 60 == 0)
                    {
                        foreach (Label label in this.Controls.OfType<Label>())
                        {
                            if (label.Tag != null && label.Tag.ToString() == item.Key && (this.machines[item.Key] / 60) >= 0)
                            {
                                this.Invoke(new Action(() => label.Text = (this.machines[item.Key] / 60).ToString()));
                            }
                        }
                    }
                }
            }
        }
    }
}
