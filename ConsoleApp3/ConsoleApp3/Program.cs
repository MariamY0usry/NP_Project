using System;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;

namespace CompressionServer
{
    class Program
    {
        const int PORT = 5000;

        static void Main(string[] args)
        {
            TcpListener listener = new TcpListener(IPAddress.Any, PORT);
            listener.Start();

            Console.WriteLine("Compression Server started on port " + PORT);
            Console.WriteLine("Waiting for clients...");

            while (true)
            {
                TcpClient client = listener.AcceptTcpClient();

                Console.WriteLine("Client connected: " + client.Client.RemoteEndPoint);

                // Multi-threaded handling
                Task.Run(() => HandleClient(client));
            }
        }

        static void HandleClient(TcpClient client)
        {
            try
            {
                using (client)
                using (NetworkStream stream = client.GetStream())
                {
                    // 1. Receive original file size
                    long originalFileSize = ReadInt64(stream);
                    Console.WriteLine("Receiving file size: " + originalFileSize + " bytes");

                    // 2. Receive original file bytes
                    byte[] originalFile = ReadExact(stream, originalFileSize);

                    Console.WriteLine("File received. Compressing...");

                    // 3. Compress file
                    byte[] compressedFile = CompressBytes(originalFile);

                    Console.WriteLine("Compressed size: " + compressedFile.Length + " bytes");

                    // 4. Send compressed file size first
                    WriteInt64(stream, compressedFile.Length);

                    // 5. Send compressed file bytes
                    stream.Write(compressedFile, 0, compressedFile.Length);

                    Console.WriteLine("Compressed file sent successfully.");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Client error: " + ex.Message);
            }
        }

        static byte[] CompressBytes(byte[] data)
        {
            using (MemoryStream output = new MemoryStream())
            {
                using (GZipStream gzip = new GZipStream(output, CompressionMode.Compress))
                {
                    gzip.Write(data, 0, data.Length);
                }

                return output.ToArray();
            }
        }

        static byte[] ReadExact(NetworkStream stream, long size)
        {
            using (MemoryStream ms = new MemoryStream())
            {
                byte[] buffer = new byte[8192];
                long remaining = size;

                while (remaining > 0)
                {
                    int toRead = (int)Math.Min(buffer.Length, remaining);
                    int read = stream.Read(buffer, 0, toRead);

                    if (read == 0)
                        throw new EndOfStreamException("Connection closed before receiving all data.");

                    ms.Write(buffer, 0, read);
                    remaining -= read;
                }

                return ms.ToArray();
            }
        }

        static long ReadInt64(NetworkStream stream)
        {
            byte[] buffer = ReadExact(stream, 8);
            long value = BitConverter.ToInt64(buffer, 0);
            return IPAddress.NetworkToHostOrder(value);
        }

        static void WriteInt64(NetworkStream stream, long value)
        {
            long networkValue = IPAddress.HostToNetworkOrder(value);
            byte[] buffer = BitConverter.GetBytes(networkValue);
            stream.Write(buffer, 0, buffer.Length);
        }
    }
}