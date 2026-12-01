using System;
using System.Net.Sockets;

namespace Editor.Sockets
{
    public interface ISocket
    {
        void Disconnect();
    }

    public interface ISocketClient
    {
        event Action<ISocketClient> OnConnected;
        event Action<ISocket, Socket, byte[] > OnReceived;
        event Action<ISocket> OnDisconnected;
        void Send(byte[] getBytes);
        void Connect(string configHost, int configPort);
    }
}
