using FishNet.Managing.Client;
using FishNet.Managing.Server;
using FishNet.Transporting;
using UnityEngine;

public static class FishNetExtensions
{
    public static Awaitable<bool> TryStartConnectionAsync(this ClientManager clientManager, string host, ushort port)
    {
        var completionSource = new AwaitableCompletionSource<bool>();
        clientManager.OnClientConnectionState += SetResult;
        clientManager.StartConnection(host, port);
        return completionSource.Awaitable;

        void SetResult(ClientConnectionStateArgs args)
        {
            switch (args.ConnectionState)
            {
                case LocalConnectionState.Starting:
                    return;
                case LocalConnectionState.Stopped:
                case LocalConnectionState.Stopping:
                    completionSource.SetResult(false);
                    break;
                case LocalConnectionState.Started:
                    completionSource.SetResult(true);
                    break;
            }

            clientManager.OnClientConnectionState -= SetResult;
        }
    }

    public static Awaitable<bool> TryStartConnectionAsync(this ServerManager serverManager)
    {
        var completionSource = new AwaitableCompletionSource<bool>();
        serverManager.OnServerConnectionState += SetResult;
        serverManager.StartConnection();
        return completionSource.Awaitable;

        void SetResult(ServerConnectionStateArgs args)
        {
            switch (args.ConnectionState)
            {
                case LocalConnectionState.Starting:
                    return;
                case LocalConnectionState.Stopped:
                case LocalConnectionState.Stopping:
                    completionSource.SetResult(false);
                    break;
                case LocalConnectionState.Started:
                    completionSource.SetResult(true);
                    break;
            }

            serverManager.OnServerConnectionState -= SetResult;
        }
    }
}
