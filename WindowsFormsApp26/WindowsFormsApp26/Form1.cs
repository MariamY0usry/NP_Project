using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Reflection.Emit;
using System.Threading.Tasks;
using System.Windows.Forms;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;

namespace WindowsFormsApp26
{
    public partial class Form1 : Form
    {
        string selectedFilePath = "";
        const int PORT = 5000;

        public Form1()
        {
            InitializeComponent();

            // شكل مبدئي للواجهة
            label1.Text = "File Path :";
            label2.Text = "Server IP";

            textBox1.ReadOnly = true;

            textBox2.Multiline = true;
            textBox2.ReadOnly = true;
            textBox2.ScrollBars = ScrollBars.Vertical;

            if (string.IsNullOrWhiteSpace(textBox3.Text))
            {
                textBox3.Text = "127.0.0.1";
            }

            button1.Text = "Choose File";
            button2.Text = "Send File";

            // ربط الأزرار بالكود
            button1.Click -= button1_Click;
            button1.Click += button1_Click;

            button2.Click -= button2_Click;
            button2.Click += button2_Click;
        }

        private void button1_Click(object sender, EventArgs e)
        {
            OpenFileDialog dialog = new OpenFileDialog();

            if (dialog.ShowDialog() == DialogResult.OK)
            {
                selectedFilePath = dialog.FileName;
                textBox1.Text = selectedFilePath;

                Log("Selected file: " + selectedFilePath);
            }
        }

        private async void button2_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(selectedFilePath))
            {
                MessageBox.Show("Please choose a file first.");
                return;
            }

            string serverIp = textBox3.Text.Trim();

            if (string.IsNullOrWhiteSpace(serverIp))
            {
                MessageBox.Show("Please enter Server IP.");
                return;
            }

            try
            {
                button2.Enabled = false;

                Log("--------------------------------");
                Log("Reading file...");

                byte[] fileBytes = File.ReadAllBytes(selectedFilePath);

                Log("Original file size: " + fileBytes.Length + " bytes");
                Log("Connecting to server: " + serverIp);

                using (TcpClient client = new TcpClient())
                {
                    await client.ConnectAsync(serverIp, PORT);

                    Log("Connected to server.");

                    using (NetworkStream stream = client.GetStream())
                    {
                        // 1) Send file size first
                        await WriteInt64Async(stream, fileBytes.Length);

                        // 2) Send file data
                        await stream.WriteAsync(fileBytes, 0, fileBytes.Length);

                        Log("File sent successfully.");
                        Log("Waiting for compressed file...");

                        // 3) Receive compressed file size
                        long compressedSize = await ReadInt64Async(stream);

                        Log("Compressed file size: " + compressedSize + " bytes");

                        // 4) Receive compressed file data
                        byte[] compressedBytes = await ReadExactAsync(stream, compressedSize);

                        // 5) Save compressed file
                        string savePath = selectedFilePath + ".gz";

                        File.WriteAllBytes(savePath, compressedBytes);

                        Log("Compressed file saved at:");
                        Log(savePath);

                        MessageBox.Show("File compressed successfully!\nSaved at:\n" + savePath);
                    }
                }
            }
            catch (Exception ex)
            {
                Log("Error: " + ex.Message);
                MessageBox.Show("Error: " + ex.Message);
            }
            finally
            {
                button2.Enabled = true;
            }
        }

        private async Task<byte[]> ReadExactAsync(NetworkStream stream, long size)
        {
            using (MemoryStream ms = new MemoryStream())
            {
                byte[] buffer = new byte[8192];
                long remaining = size;

                while (remaining > 0)
                {
                    int toRead = (int)Math.Min(buffer.Length, remaining);

                    int read = await stream.ReadAsync(buffer, 0, toRead);

                    if (read == 0)
                    {
                        throw new EndOfStreamException("Connection closed before receiving all data.");
                    }

                    ms.Write(buffer, 0, read);
                    remaining -= read;
                }

                return ms.ToArray();
            }
        }

        private async Task<long> ReadInt64Async(NetworkStream stream)
        {
            byte[] buffer = await ReadExactAsync(stream, 8);

            long networkValue = BitConverter.ToInt64(buffer, 0);

            return IPAddress.NetworkToHostOrder(networkValue);
        }

        private async Task WriteInt64Async(NetworkStream stream, long value)
        {
            long networkValue = IPAddress.HostToNetworkOrder(value);

            byte[] buffer = BitConverter.GetBytes(networkValue);

            await stream.WriteAsync(buffer, 0, buffer.Length);
        }

        private void Log(string message)
        {
            textBox2.AppendText(message + Environment.NewLine);
        }
    }
}