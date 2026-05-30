using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Redis
{
    internal class Program
    {
        private static readonly KeyValueStore _keyValueStore = new();

        static async Task Main(string[] args)
        {
            int port = 8888;
            TcpListener tcpListener = new TcpListener(IPAddress.Any, port);
            tcpListener.Start();
            Console.WriteLine($"Single-Node KV Store running on port {port}...");

            while (true)
            {
                TcpClient tcpClient = await tcpListener.AcceptTcpClientAsync();

                // Not using await, as it will pause the execution
                _ = HandleRequest(tcpClient);
            }
        }

        private static async Task HandleRequest(TcpClient tcpClient)
        {
            using var stream = tcpClient.GetStream();
            using var reader = new StreamReader(stream, Encoding.UTF8);
            using var writer = new StreamWriter(stream, Encoding.UTF8)
            {
                AutoFlush = true
            };

            try
            {
                string? line;
                while((line = await reader.ReadLineAsync()) != null)
                {
                    var parts = line.Split(' ', 3);
                    string command = parts[0].ToUpper();

                    Console.WriteLine(command);

                    if(command.Contains("GET") && parts.Length>= 2)
                    {
                        var key = parts[1];
                        var value = _keyValueStore.Get(key);

                        await writer.WriteLineAsync(value?? "(nil)");
                    }
                    else if(command.Contains("SET") && parts.Length == 3)
                    {
                        var key = parts[1];
                        var value = parts[2];
                        _keyValueStore.Set(key, value);

                        await writer.WriteLineAsync("OK");
                    }
                    else
                    {
                        await writer.WriteLineAsync("ERR: command not found");
                    }
                }
            }
            catch (Exception ex)
            {

                Console.WriteLine("Something went wrong" + ex.Message);
            }
        }
    }
}
