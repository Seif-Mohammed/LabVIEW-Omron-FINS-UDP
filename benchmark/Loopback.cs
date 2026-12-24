using System;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using NewLife.Omron.Protocols;

// One W0.00 bit in memory. This endpoint listens only on localhost.
class Loopback
{
    const int Warmup = 100, Count = 5000;
    static void Serve(UdpClient server)
    {
        var peer = new IPEndPoint(IPAddress.Loopback, 0);
        byte bit = 0;
        try
        {
            while (true)
            {
                byte[] q = server.Receive(ref peer);
                if (q.Length < 18 || q[10] != 1 || q[12] != 0x31 ||
                    q[13] != 0 || q[14] != 0 || q[15] != 0 ||
                    q[16] != 0 || q[17] != 1) continue;
                bool read = q[11] == 1;
                if (!read && (q[11] != 2 || q.Length != 19)) continue;
                byte[] reply = new byte[read ? 15 : 14];
                reply[0] = 0xc0;
                reply[2] = q[2];
                Array.Copy(q, 6, reply, 3, 3);
                Array.Copy(q, 3, reply, 6, 3);
                Array.Copy(q, 9, reply, 9, 3);
                if (read) reply[14] = bit;
                else bit = q[18];
                server.Send(reply, reply.Length, peer);
            }
        }
        catch (ObjectDisposedException) { }
        catch (SocketException e) {
            if (e.SocketErrorCode != SocketError.Interrupted &&
                e.SocketErrorCode != SocketError.OperationAborted) throw;
        }
    }

    static void Report(string label, long[] ticks)
    {
        Array.Sort(ticks);
        double us = 1e6 / Stopwatch.Frequency;
        Console.WriteLine("{0} in us: median {1:F2}, p95 {2:F2}, p99 {3:F2}",
            label, ticks[Count/2-1]*us, ticks[Count*95/100-1]*us, ticks[Count*99/100-1]*us);
    }

    static void Main()
    {
        using (var server = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0)))
        {
            var worker = new Thread(() => Serve(server)) { IsBackground = true };
            worker.Start();
            int port = ((IPEndPoint)server.Client.LocalEndPoint).Port;
            var client = new FinsUdpClient("127.0.0.1", port) {
                SourceNodeAddress = 10, DestinationNodeAddress = 2, ReceiveTimeOut = 500
            };
            long[] writes = new long[Count], reads = new long[Count];
            client.Open();
            try
            {
                var elapsed = new Stopwatch();
                for (int i = -Warmup; i < Count; i++)
                {
                    bool expected = (i & 1) == 0;
                    if (i == 0) elapsed.Start();
                    long a = Stopwatch.GetTimestamp();
                    client.WriteBool("w0.00", expected);
                    long b = Stopwatch.GetTimestamp();
                    bool actual = client.ReadBool("w0.00");
                    long c = Stopwatch.GetTimestamp();
                    if (actual != expected) throw new Exception("Mismatch at pair " + i);
                    if (i < 0) continue;
                    writes[i] = b-a;
                    reads[i] = c-b;
                }
                elapsed.Stop();
                Console.WriteLine("{0} verified pairs in {1:F4} s, {2:F0} operations/s",
                    Count, elapsed.Elapsed.TotalSeconds, 2*Count/elapsed.Elapsed.TotalSeconds);
                Report("Write", writes);
                Report("Read", reads);
            }
            finally { client.Close(); }
        }
    }
}
