using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace GullyVerse.Multiplayer
{
    internal sealed class LanWire : IDisposable
    {
        private static readonly UTF8Encoding Utf8 = new(false,true);
        private readonly TcpClient socket;
        private readonly ConcurrentQueue<string> reliable = new();
        private readonly AutoResetEvent wake = new(false);
        private readonly ConcurrentQueue<string> incoming = new();
        private string snapshot;
        private string closeReason = "remote-closed";
        private int closed, queued, received, sentBytes, receivedBytes;
        public bool Closed => Volatile.Read(ref closed) != 0;
        public int SentBytes => Volatile.Read(ref sentBytes);
        public int ReceivedBytes => Volatile.Read(ref receivedBytes);
        public string CloseReason => Volatile.Read(ref closeReason);

        public LanWire(TcpClient accepted)
        {
            socket = accepted;
            socket.NoDelay = true;
            socket.SendTimeout = 2500;
            new Thread(Read) { IsBackground = true, Name = "GullyVerse receive" }.Start();
            new Thread(Write) { IsBackground = true, Name = "GullyVerse send" }.Start();
        }

        public bool Receive(out string json)
        {
            if (!incoming.TryDequeue(out json)) return false;
            Interlocked.Decrement(ref received);
            return true;
        }

        public void Send(string json, bool periodic = false)
        {
            if (Closed) return;
            if (periodic) Interlocked.Exchange(ref snapshot,json);
            else
            {
                if (Interlocked.Increment(ref queued) > 64) { Dispose(); return; }
                reliable.Enqueue(json);
            }
            wake.Set();
        }

        private void Read()
        {
            try
            {
                var stream = socket.GetStream();
                var header = new byte[2];
                var buffer = new byte[LanProtocol.MaxFrame];
                while (ReadExact(stream,header,2))
                {
                    int size = (header[0] << 8) | header[1];
                    if (size == 0 || size > buffer.Length) { closeReason = "invalid-frame-length"; break; }
                    if (!ReadExact(stream,buffer,size)) break;
                    if (Interlocked.Increment(ref received) > 96) { closeReason = "receive-queue-limit"; break; }
                    incoming.Enqueue(Utf8.GetString(buffer,0,size));
                    Interlocked.Add(ref receivedBytes,size+2);
                }
            }
            catch (DecoderFallbackException) { closeReason = "invalid-utf8"; }
            catch (Exception error) when (error is IOException or SocketException or ObjectDisposedException or InvalidOperationException) { }
            finally { Dispose(); }
        }

        private static bool ReadExact(Stream stream,byte[] bytes,int size)
        {
            for (int offset = 0; offset < size;)
            {
                int read = stream.Read(bytes,offset,size-offset);
                if (read == 0) return false;
                offset += read;
            }
            return true;
        }

        private void Write()
        {
            try
            {
                var stream = socket.GetStream();
                while (!Closed)
                {
                    if (reliable.TryDequeue(out string json)) Interlocked.Decrement(ref queued);
                    else json = Interlocked.Exchange(ref snapshot,null);
                    if (json == null) { wake.WaitOne(1000); continue; }
                    int size = Utf8.GetByteCount(json);
                    if (size == 0 || size > LanProtocol.MaxFrame) break;
                    var bytes = new byte[size+2];
                    bytes[0] = (byte)(size >> 8);
                    bytes[1] = (byte)size;
                    Utf8.GetBytes(json,0,json.Length,bytes,2);
                    stream.Write(bytes,0,bytes.Length);
                    Interlocked.Add(ref sentBytes,bytes.Length);
                }
            }
            catch (Exception error) when (error is IOException or SocketException or ObjectDisposedException or InvalidOperationException) { }
            finally { Dispose(); }
        }

        public void Dispose()
        {
            if (Interlocked.Exchange(ref closed,1) != 0) return;
            socket.Close();
            wake.Set();
        }
    }
}
