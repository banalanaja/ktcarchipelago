using System;
using System.IO;
using System.Collections.Generic;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Archipelago.MultiClient.Net;
using Archipelago.MultiClient.Net.Converters;
using Archipelago.MultiClient.Net.Helpers;
using Newtonsoft.Json;

namespace KTCArchipelagoClient
{
    public class UnityClientWebSocketHelper : IArchipelagoSocketHelper
    {
        private ClientWebSocket ws;
        private readonly ArchipelagoPacketConverter packetConverter = new ArchipelagoPacketConverter();
        private readonly System.Threading.SemaphoreSlim sendSemaphore = new System.Threading.SemaphoreSlim(1, 1);
        
        public Uri Uri { get; }
        public bool Connected => ws != null && ws.State == WebSocketState.Open;

        public event ArchipelagoSocketHelperDelagates.PacketReceivedHandler PacketReceived;
        public event ArchipelagoSocketHelperDelagates.PacketsSentHandler PacketsSent;
        public event ArchipelagoSocketHelperDelagates.ErrorReceivedHandler ErrorReceived;
        public event ArchipelagoSocketHelperDelagates.SocketClosedHandler SocketClosed;
        public event ArchipelagoSocketHelperDelagates.SocketOpenedHandler SocketOpened;

        public UnityClientWebSocketHelper(Uri uri)
        {
            Uri = uri;
        }

        public void Connect()
        {
            Task.Run(async () => await ConnectAsync()).GetAwaiter().GetResult();
        }

        public void Disconnect()
        {
            Task.Run(async () => await DisconnectAsync()).GetAwaiter().GetResult();
        }

        public async Task ConnectAsync()
        {
            try
            {
                Plugin.Log.LogInfo($"UnityClientWebSocketHelper initiating connection to {Uri}...");
                ws = new ClientWebSocket();
                
                // Unity IL2CPP optimization
                ws.Options.KeepAliveInterval = TimeSpan.FromSeconds(30);

                await ws.ConnectAsync(Uri, CancellationToken.None);
                
                Plugin.Log.LogInfo("UnityClientWebSocketHelper connected successfully!");
                
                try
                {
                    SocketOpened?.Invoke();
                }
                catch (Exception ex)
                {
                    Plugin.Log.LogError($"Error invoking SocketOpened: {ex}");
                }

                // Start background receive loop
                _ = Task.Run(ReceiveLoop);
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError($"UnityClientWebSocketHelper connection error inside ConnectAsync: {ex}");
                try
                {
                    ErrorReceived?.Invoke(ex, ex.Message);
                }
                catch (Exception ev)
                {
                    Plugin.Log.LogError($"Error invoking ErrorReceived: {ev}");
                }
                throw;
            }
        }

        public async Task DisconnectAsync()
        {
            if (ws == null) return;
            try
            {
                Plugin.Log.LogInfo("UnityClientWebSocketHelper disconnecting...");
                await ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "Disconnecting", CancellationToken.None);
                try
                {
                    SocketClosed?.Invoke("Normal Closure");
                }
                catch (Exception ex)
                {
                    Plugin.Log.LogError($"Error invoking SocketClosed: {ex}");
                }
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError($"UnityClientWebSocketHelper disconnection error: {ex}");
                try
                {
                    ErrorReceived?.Invoke(ex, ex.Message);
                }
                catch (Exception ev)
                {
                    Plugin.Log.LogError($"Error invoking ErrorReceived in disconnect: {ev}");
                }
                throw;
            }
        }

        private async Task ReceiveLoop()
        {
            Plugin.Log.LogInfo("UnityClientWebSocketHelper: ReceiveLoop background thread started!");
            var buffer = new byte[8192];
            var segment = new ArraySegment<byte>(buffer);
            using var messageBytes = new MemoryStream();

            try
            {
                while (ws != null && ws.State == WebSocketState.Open)
                {
                    WebSocketReceiveResult result;
                    do
                    {
                        Plugin.Log.LogInfo("UnityClientWebSocketHelper: Waiting for data on ws.ReceiveAsync...");
                        result = await ws.ReceiveAsync(segment, CancellationToken.None);
                        Plugin.Log.LogInfo($"UnityClientWebSocketHelper: Received chunk of {result.Count} bytes. Type={result.MessageType}, EndOfMessage={result.EndOfMessage}");
                        
                        if (result.MessageType == WebSocketMessageType.Close)
                        {
                            Plugin.Log.LogWarning("WebSocket closed by remote host in message message type close.");
                            await ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "Closing", CancellationToken.None);
                            try
                            {
                                SocketClosed?.Invoke("Closed by remote host");
                            }
                            catch (Exception ex)
                            {
                                Plugin.Log.LogError($"Error invoking SocketClosed: {ex}");
                            }
                            return;
                        }
                        
                        messageBytes.Write(buffer, 0, result.Count);
                    }
                    while (!result.EndOfMessage);

                    var fullJson = Encoding.UTF8.GetString(messageBytes.ToArray());
                    messageBytes.SetLength(0);

                    Plugin.Log.LogInfo($"UnityClientWebSocketHelper: Reassembled full packet JSON: {fullJson}");

                    if (!string.IsNullOrEmpty(fullJson))
                    {
                        // Sanitize to prevent JsonSerializationException on newer server types
                        fullJson = System.Text.RegularExpressions.Regex.Replace(fullJson, @"""type""\s*:\s*""hint_status""", "\"type\":\"text\"");
                        fullJson = fullJson.Replace("\"hint_status\"", "\"text\"");
                        
                        List<ArchipelagoPacketBase> packets;
                        try
                        {
                            packets = JsonConvert.DeserializeObject<List<ArchipelagoPacketBase>>(fullJson, packetConverter);
                        }
                        catch (JsonException ex)
                        {
                            Plugin.Log.LogError($"Ignoring malformed Archipelago packet: {ex.Message}");
                            continue;
                        }
                        if (packets != null)
                        {
                            Plugin.Log.LogInfo($"UnityClientWebSocketHelper: Successfully deserialized {packets.Count} packet(s).");
                            foreach (var packet in packets)
                            {
                                try
                                {
                                    if (PacketReceived == null)
                                    {
                                        Plugin.Log.LogWarning("UnityClientWebSocketHelper: PacketReceived event is NULL!");
                                    }
                                    else
                                    {
                                        var listeners = PacketReceived.GetInvocationList();
                                        Plugin.Log.LogInfo($"UnityClientWebSocketHelper: PacketReceived has {listeners.Length} listeners. Starting sequential invocation...");
                                        foreach (var listener in listeners)
                                        {
                                            string listenerName = $"{listener.Method.DeclaringType?.FullName ?? "null"}.{listener.Method.Name}";
                                            Plugin.Log.LogInfo($"UnityClientWebSocketHelper: --> Invoking listener: {listenerName}...");
                                            
                                            if (listener.Target != null && listener.Target.GetType().FullName.Contains("DataPackageFileSystemCache"))
                                            {
                                                Plugin.Log.LogInfo($"UnityClientWebSocketHelper: Target is DataPackageFileSystemCache. Inspecting fields:");
                                                foreach (var f in listener.Target.GetType().GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public))
                                                {
                                                    try {
                                                        object val = f.GetValue(listener.Target);
                                                        Plugin.Log.LogInfo($"UnityClientWebSocketHelper:   Field: {f.Name} = {val}");
                                                        if (val != null && val.GetType().FullName.Contains("FileSystemDataPackageProvider"))
                                                        {
                                                            Plugin.Log.LogInfo($"UnityClientWebSocketHelper:   Deep inspecting FileSystemDataPackageProvider fields:");
                                                            foreach (var subF in val.GetType().GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public))
                                                            {
                                                                try {
                                                                    Plugin.Log.LogInfo($"UnityClientWebSocketHelper:     SubField: {subF.Name} = {subF.GetValue(val)}");
                                                                } catch (Exception ex) {
                                                                    Plugin.Log.LogInfo($"UnityClientWebSocketHelper:     SubField: {subF.Name} (Error: {ex.Message})");
                                                                }
                                                            }
                                                        }
                                                    } catch (Exception ex) {
                                                        Plugin.Log.LogInfo($"UnityClientWebSocketHelper:   Field: {f.Name} (Error reading: {ex.Message})");
                                                    }
                                                }
                                            }

                                            try
                                            {
                                                listener.DynamicInvoke(new object[] { packet });
                                                Plugin.Log.LogInfo($"UnityClientWebSocketHelper: <-- Finished listener: {listenerName} successfully.");
                                            }
                                            catch (Exception lex)
                                            {
                                                Plugin.Log.LogError($"UnityClientWebSocketHelper: Listener {listenerName} threw exception: {lex}");
                                            }
                                        }
                                        Plugin.Log.LogInfo("UnityClientWebSocketHelper: Finished invoking all PacketReceived listeners.");
                                    }
                                }
                                catch (Exception ex)
                                {
                                    Plugin.Log.LogError($"Error in packet dispatch flow: {ex}");
                                }
                            }
                        }
                        else
                        {
                            Plugin.Log.LogWarning("UnityClientWebSocketHelper: Deserialized packets list was null.");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError($"Exception in UnityClientWebSocketHelper ReceiveLoop: {ex}");
                try
                {
                    ErrorReceived?.Invoke(ex, ex.Message);
                }
                catch (Exception ev)
                {
                    Plugin.Log.LogError($"Error invoking ErrorReceived in receive loop exception: {ev}");
                }
                try
                {
                    SocketClosed?.Invoke(ex.Message);
                }
                catch (Exception ec)
                {
                    Plugin.Log.LogError($"Error invoking SocketClosed in receive loop exception: {ec}");
                }
            }
        }

        public void SendPacket(ArchipelagoPacketBase packet)
        {
            SendMultiplePackets(new[] { packet });
        }

        public void SendMultiplePackets(List<ArchipelagoPacketBase> packets)
        {
            SendMultiplePackets(packets.ToArray());
        }

        public void SendMultiplePackets(ArchipelagoPacketBase[] packets)
        {
            Task.Run(async () => await SendMultiplePacketsAsync(packets));
        }

        public Task SendPacketAsync(ArchipelagoPacketBase packet)
        {
            return SendMultiplePacketsAsync(new[] { packet });
        }

        public Task SendMultiplePacketsAsync(List<ArchipelagoPacketBase> packets)
        {
            return SendMultiplePacketsAsync(packets.ToArray());
        }

        public async Task SendMultiplePacketsAsync(ArchipelagoPacketBase[] packets)
        {
            if (ws == null || ws.State != WebSocketState.Open)
            {
                throw new InvalidOperationException("WebSocket is not connected.");
            }

            await sendSemaphore.WaitAsync();
            try
            {
                Plugin.Log.LogInfo($"UnityClientWebSocketHelper: Serializing {packets.Length} packet(s) to send...");
                var json = JsonConvert.SerializeObject(packets, packetConverter);
                Plugin.Log.LogInfo($"UnityClientWebSocketHelper: Serialized JSON: {json}");
                var bytes = Encoding.UTF8.GetBytes(json);
                Plugin.Log.LogInfo("UnityClientWebSocketHelper: Invoking ws.SendAsync...");
                await ws.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);
                Plugin.Log.LogInfo("UnityClientWebSocketHelper: ws.SendAsync completed successfully!");
                
                try
                {
                    PacketsSent?.Invoke(packets);
                }
                catch (Exception ex)
                {
                    Plugin.Log.LogError($"Error invoking PacketsSent: {ex}");
                }
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError($"Error in SendMultiplePacketsAsync: {ex}");
                try
                {
                    ErrorReceived?.Invoke(ex, "Failed to serialize/send packets async: " + ex.Message);
                }
                catch (Exception ev)
                {
                    Plugin.Log.LogError($"Error invoking ErrorReceived in send error: {ev}");
                }
                throw;
            }
            finally
            {
                sendSemaphore.Release();
            }
        }

        public void CleanUp()
        {
            try
            {
                ws?.Abort();
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError($"Error aborting websocket in CleanUp: {ex.Message}");
            }

            try
            {
                ws?.Dispose();
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError($"Error disposing websocket in CleanUp: {ex.Message}");
            }

            ws = null;
        }
    }
}
