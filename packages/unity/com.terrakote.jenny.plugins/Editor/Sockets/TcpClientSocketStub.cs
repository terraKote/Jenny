using System;
using System.Net.Sockets;

namespace Editor.Sockets
{
    public class TcpClientSocketStub : ISocketClient
    {
        public event Action<ISocketClient>? OnConnected;
        public event Action<ISocket, Socket, byte[]>? OnReceived;
        public event Action<ISocket>? OnDisconnected;
        public void Send(byte[] getBytes)
        {
        }

        public void Connect(string configHost, int configPort)
        {
        }
    }
}
