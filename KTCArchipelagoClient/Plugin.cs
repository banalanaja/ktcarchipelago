using BepInEx;
using BepInEx.Unity.IL2CPP;
using BepInEx.Logging;
using BepInEx.Configuration;
using Archipelago.MultiClient.Net;
using Archipelago.MultiClient.Net.Enums;
using Archipelago.MultiClient.Net.Packets;
using System;
using System.Reflection;
using System.Linq;
using System.Collections.Concurrent;
using HarmonyLib;
using UnityEngine;
using Il2CppInterop.Runtime.Injection;
using Archipelago.MultiClient.Net.BounceFeatures.DeathLink;


namespace KTCArchipelagoClient
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    public class Plugin : BasePlugin
    {
        public const string PluginGuid = "com.antigravity.ktcarchipelago";
        public const string PluginName = "KTCArchipelagoClient";
        public const string PluginVersion = "1.0.0";

        internal static new ManualLogSource Log;
        
        // Archipelago Configuration
        public static ConfigEntry<string> ConfigServerUrl;
        public static ConfigEntry<int> ConfigServerPort;
        public static ConfigEntry<string> ConfigSlotName;
        public static ConfigEntry<string> ConfigPassword;
        public static ConfigEntry<string> ConfigClientVersion;

        // Cheats & Autoload Configs
        public static ConfigEntry<bool> ConfigAutoLoadSave;
        public static ConfigEntry<int> ConfigAutoLoadSlot;
        public static ConfigEntry<bool> ConfigInfiniteStamina;

        public static Player LocalPlayer;
        public static bool InfiniteStaminaEnabled = false;
        public static int BoatUsesSetting = 1; // 1 = standard behavior
        public static int RequiredPortals = 10;
        public static bool DeathLinkEnabled = false;
        public static bool ShuffleTechsEnabled = true;
        public static bool RandomizeMountsEnabled = true;
        public static bool RandomizeHermitsEnabled = true;
        private static int _destroyedPortalCount = 0;
        private static bool _goalSent = false;
        private static readonly System.Collections.Generic.HashSet<string> _destroyedPortalLocations = new System.Collections.Generic.HashSet<string>();
        private static readonly System.Collections.Generic.HashSet<string> _pendingPortalLocations = new System.Collections.Generic.HashSet<string>();
        
        public static ArchipelagoSession Session;
        public static ConcurrentQueue<Action> mainThreadQueue = new ConcurrentQueue<Action>();
        public static bool isApplyingReceivedTech = false;

        public static System.Collections.Generic.HashSet<string> debugReceivedItems = new System.Collections.Generic.HashSet<string>();
        public static System.Collections.Generic.HashSet<string> receivedItemsCache = new System.Collections.Generic.HashSet<string>();
        public static readonly object itemsLock = new object();
        public static ConcurrentQueue<string> incomingChat = new ConcurrentQueue<string>();
        public static Plugin Instance;
        private static int _connectionInProgress;
        
        public static DeathLinkService DeathLinkService;
        public static bool IsDyingFromDeathLink = false;

        private static string _currentBannerText = "";
        private static float _bannerTimeRemaining = 0f;
        private static bool _nativeBannerActive = false;

        public static void ShowItemBanner(string text)
        {
            _currentBannerText = text;
            Log.LogInfo($"[Banner] {text}");
            _nativeBannerActive = TryShowNativeNotification(text);
            _bannerTimeRemaining = _nativeBannerActive ? 0f : 5f;
            incomingChat.Enqueue($"<color=yellow>{text}</color>");
        }

        public static float BannerTimeRemaining => _bannerTimeRemaining;

        public static void AdvanceBanner(float deltaTime)
        {
            if (_bannerTimeRemaining <= 0f) return;
            _bannerTimeRemaining = Math.Max(0f, _bannerTimeRemaining - deltaTime);
        }

        public static void QueuePortalCheck(string locationName)
        {
            _pendingPortalLocations.Add(locationName);
            FlushPendingPortalChecks();
        }

        public static void FlushPendingPortalChecks()
        {
            if (!HasIronTech() || !HasBombBlueprint()) return;
            var ready = new System.Collections.Generic.List<string>(_pendingPortalLocations);
            foreach (var locationName in ready)
            {
                _pendingPortalLocations.Remove(locationName);
                RecordDestroyedPortal(locationName);
            }
        }

        private static bool TryShowNativeNotification(string text)
        {
            try
            {
                var game = Managers.Inst?.game;
                if (game == null) return false;
                var overlayProperty = game.GetType().GetProperty("interfaceOverlay");
                var overlay = overlayProperty?.GetValue(game, null);
                if (overlay == null) return false;
                var method = overlay.GetType().GetMethod("AddNotification", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
                if (method == null) return false;
                var parameters = method.GetParameters();
                if (parameters.Length == 4)
                {
                    method.Invoke(overlay, new object[] { text, string.Empty, null, true });
                    return true;
                }
                return false;
            }
            catch (Exception ex)
            {
                Log?.LogDebug($"Native notification unavailable: {ex.Message}");
                return false;
            }
        }

        public static void DrawBanner()
        {
            if (_nativeBannerActive) return;
            if (_bannerTimeRemaining > 0)
            {
                GUIStyle style = new GUIStyle(GUI.skin.label);
                style.fontSize = 28;
                style.normal.textColor = Color.yellow;
                
                Rect rect = new Rect(0, 50, Screen.width, 100);
                
                GUIStyle shadowStyle = new GUIStyle(style);
                shadowStyle.normal.textColor = Color.black;
                Rect shadowRect = new Rect(rect.x + 2, rect.y + 2, rect.width, rect.height);
                
                GUI.Label(shadowRect, _currentBannerText, shadowStyle);
                GUI.Label(rect, _currentBannerText, style);
            }
        }

        public override void Load()
        {
            Log = base.Log;
            Log.LogInfo($"Plugin {PluginGuid} is loaded!");
            
            // Bind Configuration
            ConfigServerUrl = Config.Bind("Archipelago", "ServerUrl", "localhost", "The address of the Archipelago server.");
            ConfigServerPort = Config.Bind("Archipelago", "ServerPort", 38281, "The port of the Archipelago server.");
            ConfigSlotName = Config.Bind("Archipelago", "SlotName", "Player1", "Your slot name in the multiworld.");
            ConfigPassword = Config.Bind("Archipelago", "Password", "", "The password for the server, if any.");
            ConfigClientVersion = Config.Bind("Archipelago", "ClientVersion", "0.5.0", "The client version reported to the Archipelago server.");

            ConfigAutoLoadSave = Config.Bind("Cheats", "AutoLoadSave", true, "Automatically load a save game slot when starting the game.");
            ConfigAutoLoadSlot = Config.Bind("Cheats", "AutoLoadSlot", 0, "The save slot to automatically load (usually 0).");
            ConfigInfiniteStamina = Config.Bind("Cheats", "InfiniteStamina", false, "Start with infinite stamina cheat enabled.");

            InfiniteStaminaEnabled = ConfigInfiniteStamina.Value;
            
            // Initialize Harmony
            try
            {
                var harmony = new Harmony(PluginGuid);
                harmony.PatchAll();
                Log.LogInfo("Harmony patches applied successfully!");
            }
            catch (Exception ex)
            {
                Log.LogError($"Error applying Harmony patches: {ex}");
            }

            Instance = this;

            // Register and create GUI component
            try
            {
                ClassInjector.RegisterTypeInIl2Cpp<ArchipelagoGUIComponent>();
                var go = new GameObject("ArchipelagoGUI");
                go.hideFlags = HideFlags.HideAndDontSave;
                UnityEngine.Object.DontDestroyOnLoad(go);
                go.AddComponent<ArchipelagoGUIComponent>();
                Log.LogInfo("ArchipelagoGUIComponent registered and created.");
            }
            catch (Exception ex)
            {
                Log.LogError($"Error registering ArchipelagoGUIComponent: {ex}");
            }

            // Dump game classes to find members for hooks
            // DumpGameClasses();

            // GUI is now a static renderer driven by Harmony patches — no IL2CPP MonoBehaviour needed.
            Log.LogInfo("ArchipelagoGUI static renderer ready. Press F11 in-game to toggle.");

            System.Threading.Tasks.Task.Run(async () =>
            {
                try
                {
                    await System.Threading.Tasks.Task.Delay(10000);
                    Connect();
                }
                catch (Exception e)
                {
                    Log.LogError($"Exception in Archipelago connection thread: {e}");
                }
            });
        }

        private void DumpGameClasses()
        {
            Log.LogInfo("=== START DUMP GAME CLASSES ===");
            try
            {
                var assemblies = AppDomain.CurrentDomain.GetAssemblies();
                var assembly = assemblies.FirstOrDefault(a => a.GetName().Name == "Assembly-CSharp");
                if (assembly == null)
                {
                    Log.LogWarning("Assembly-CSharp not found!");
                    return;
                }

                Type[] types;
                try
                {
                    types = assembly.GetTypes();
                }
                catch (System.Reflection.ReflectionTypeLoadException e)
                {
                    Log.LogWarning("Some types could not be loaded from Assembly-CSharp. Proceeding with available types.");
                    types = e.Types.Where(t => t != null).ToArray();
                }

                string[] searchPatterns = { "Payable", "Boat", "Merchant", "Ship", "Wreck", "Statue", "Hermit", "Steed", "Chest", "Portal", "Beggar", "Kingdom", "Game", "Managers", "SaveSystem" };

                foreach (var type in types)
                {
                    bool match = false;
                    foreach (var pattern in searchPatterns)
                    {
                        if (type.Name.Contains(pattern, StringComparison.OrdinalIgnoreCase))
                        {
                            match = true;
                            break;
                        }
                    }

                    if (match)
                    {
                        Log.LogInfo($"=== MEMBERS OF {type.FullName} ===");
                        if (type.IsEnum)
                        {
                            foreach (var name in Enum.GetNames(type))
                            {
                                Log.LogInfo($"  Enum: {name}");
                            }
                        }
                        foreach (var field in type.GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static))
                        {
                            Log.LogInfo($"  Field: {field.Name} ({field.FieldType.Name}) {(field.IsStatic ? "Static" : "")}");
                        }
                        foreach (var prop in type.GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static))
                        {
                            Log.LogInfo($"  Prop: {prop.Name} ({prop.PropertyType.Name}) {(prop.GetAccessors(true).Any(a => a.IsStatic) ? "Static" : "")}");
                        }
                        foreach (var method in type.GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static))
                        {
                            if (method.DeclaringType != type) continue;
                            Log.LogInfo($"  Method: {method.Name} {(method.IsStatic ? "Static" : "")}");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Log.LogError($"Error dumping classes: {ex}");
            }
            Log.LogInfo("=== END DUMP GAME CLASSES ===");
        }
        
        private void ConnectToArchipelago()
        {
            if (Session != null)
            {
                try
                {
                    if (Session.Socket is UnityClientWebSocketHelper helper)
                    {
                        Log.LogInfo("Cleaning up old websocket session in ConnectToArchipelago...");
                        helper.CleanUp();
                    }
                }
                catch (Exception ex)
                {
                    Log.LogError($"Error cleaning up old socket: {ex}");
                }
            }

            lock (itemsLock)
            {
                receivedItemsCache.Clear();
            }

            string url = ConfigServerUrl.Value;
            if (!url.StartsWith("ws://") && !url.StartsWith("wss://"))
            {
                url = "ws://" + url;
            }

            var oldContext = System.Threading.SynchronizationContext.Current;
            System.Threading.SynchronizationContext.SetSynchronizationContext(null);
            try
            {
                var uri = new Uri(url.Contains("://") ? url : $"{url}:{ConfigServerPort.Value}", UriKind.Absolute);
                if (uri.IsDefaultPort)
                {
                    var builder = new UriBuilder(uri) { Port = ConfigServerPort.Value };
                    uri = builder.Uri;
                }
                Log.LogInfo($"Attempting to connect to Archipelago at {uri} as '{ConfigSlotName.Value}'...");
                Session = ArchipelagoSessionFactory.CreateSession(uri.ToString());

                // Inject custom UnityClientWebSocketHelper to bypass broken ClientWebSocket/deadlocks in Unity IL2CPP
                var customSocket = new UnityClientWebSocketHelper(uri);
                
                var oldSocket = Session.Socket;
                if (oldSocket != null)
                {
                    CopySocketEvents(oldSocket, customSocket);
                    var visited = new System.Collections.Generic.HashSet<object>();
                    UpdateAllSocketReferences(Session, oldSocket, customSocket, visited);
                }

                var socketField = typeof(ArchipelagoSession).GetField("<Socket>k__BackingField", 
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                if (socketField != null)
                {
                    socketField.SetValue(Session, customSocket);
                }

                Version clientVersion;
                if (!Version.TryParse(ConfigClientVersion.Value, out clientVersion))
                {
                    clientVersion = new Version(0, 5, 0);
                }

                LoginResult result = Session.TryConnectAndLogin(
                    "Kingdom Two Crowns", 
                    ConfigSlotName.Value, 
                    ItemsHandlingFlags.AllItems, 
                    clientVersion, 
                    null, 
                    null, 
                    ConfigPassword.Value == "" ? null : ConfigPassword.Value);

                if (result.Successful)
                {
                    var success = (LoginSuccessful)result;
                    Log.LogMessage($"Successfully connected to Archipelago! Slot: {success.Slot}");
                    incomingChat.Enqueue($"<color=green>Connected to Archipelago as {ConfigSlotName.Value}!</color>");

                    // Lê boat_uses do slot_data
                    if (success.SlotData != null && success.SlotData.TryGetValue("boat_uses", out var boatUsesObj))
                    {
                        try
                        {
                            int val = Convert.ToInt32(boatUsesObj);
                            BoatUsesSetting = val;
                            Log.LogInfo($"[Archipelago] Received boat_uses setting from server: {val}");
                        }
                        catch (Exception ex)
                        {
                            Log.LogError($"Error parsing boat_uses from slot_data: {ex}");
                        }
                    }
                    else
                    {
                        BoatUsesSetting = 1; // padrão
                    }

                    RequiredPortals = ReadSlotInt(success.SlotData, "required_portals", 10);
                    DeathLinkEnabled = ReadSlotBool(success.SlotData, "death_link", false);
                    ShuffleTechsEnabled = ReadSlotBool(success.SlotData, "shuffle_techs", true);
                    RandomizeMountsEnabled = ReadSlotBool(success.SlotData, "randomize_mounts", true);
                    RandomizeHermitsEnabled = ReadSlotBool(success.SlotData, "randomize_hermits", true);
                    ResetPortalProgress();
                    RestorePortalProgressFromSession();

                    Session.Items.ItemReceived += (helper) =>
                    {
                        var itemName = helper.PeekItemName();
                        Log.LogInfo($"Item received from Archipelago server: {itemName}");

                        lock (itemsLock)
                        {
                            foreach (var item in helper.AllItemsReceived)
                            {
                                var name = helper.GetItemName(item.Item);
                                if (!string.IsNullOrEmpty(name))
                                {
                                    receivedItemsCache.Add(name);
                                }
                            }
                        }

                        mainThreadQueue.Enqueue(() =>
                        {
                            ShowItemBanner($"Received: {itemName}");
                            
                            if (itemName == "Winter Trap") TriggerWinterTrap();
                            else if (itemName == "Greed Attack Trap") TriggerGreedTrap();
                            else if (itemName == "Wild Boar Trap") TriggerBoarTrap();
                            else if (itemName == "Coin Pouch")
                            {
                                if (LocalPlayer != null)
                                {
                                    LocalPlayer.wallet?.AddCurrency(CurrencyType.Coins, 10);
                                }
                            }
                            else if (itemName == "Gem Bag")
                            {
                                if (LocalPlayer != null)
                                {
                                    LocalPlayer.wallet?.AddCurrency(CurrencyType.Gems, 3);
                                }
                            }
                            
                            UpdateFromArchipelago();
                            FlushPendingPortalChecks();
                        });

                        // ItemReceived fires once for each queued item. Dequeue it
                        // after scheduling the main-thread application so the next
                        // callback can advance instead of repeating this item.
                        helper.DequeueItem();
                    };

                    Session.MessageLog.OnMessageReceived += (message) =>
                    {
                        string text = message.ToString();
                        Log.LogInfo($"[AP Chat] {text}");
                        incomingChat.Enqueue(text);
                    };

                    if (DeathLinkEnabled)
                    {
                        DeathLinkService = Session.CreateDeathLinkService();
                        DeathLinkService.EnableDeathLink();
                        DeathLinkService.OnDeathLinkReceived += (deathLink) =>
                        {
                            Log.LogInfo($"Received DeathLink from {deathLink.Source}: {deathLink.Cause}");
                            mainThreadQueue.Enqueue(() =>
                            {
                                ReceiveDeathLink(deathLink.Source, deathLink.Cause);
                            });
                        };
                    }
                }
                else
                {
                    var failure = (LoginFailure)result;
                    Log.LogError($"Failed to connect to Archipelago:");
                    incomingChat.Enqueue("<color=red>Failed to connect to Archipelago:</color>");
                    foreach (var error in failure.Errors)
                    {
                        Log.LogError($" - {error}");
                        incomingChat.Enqueue($"<color=red> - {error}</color>");
                    }
                }
            }
            catch (Exception ex)
            {
                Log.LogError($"Error connecting to Archipelago: {ex.Message}");
            }
            finally
            {
                System.Threading.SynchronizationContext.SetSynchronizationContext(oldContext);
            }
        }

        private void UpdateAllSocketReferences(object root, object oldSocket, object newSocket, System.Collections.Generic.HashSet<object> visited)
        {
            if (root == null || visited.Contains(root)) return;
            visited.Add(root);

            var type = root.GetType();
            if (type.FullName != null && (type.FullName.StartsWith("System.") || type.FullName.StartsWith("Microsoft."))) return;

            foreach (var f in type.GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public))
            {
                try
                {
                    var val = f.GetValue(root);
                    if (val == oldSocket)
                    {
                        f.SetValue(root, newSocket);
                    }
                    else if (val != null)
                    {
                        UpdateAllSocketReferences(val, oldSocket, newSocket, visited);
                    }
                }
                catch (Exception) { }
            }
        }

        private void CopySocketEvents(object source, object target)
        {
            if (source == null || target == null) return;
            string[] eventNames = { "PacketReceived", "PacketsSent", "ErrorReceived", "SocketClosed", "SocketOpened" };
            var sourceType = source.GetType();
            var targetType = target.GetType();

            foreach (var eventName in eventNames)
            {
                System.Reflection.FieldInfo sourceField = null;
                var currentType = sourceType;
                while (currentType != null)
                {
                    sourceField = currentType.GetField(eventName, 
                        System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
                    if (sourceField != null) break;
                    currentType = currentType.BaseType;
                }

                if (sourceField == null) continue;

                var eventDelegate = sourceField.GetValue(source) as Delegate;
                if (eventDelegate == null) continue;

                System.Reflection.FieldInfo targetField = null;
                currentType = targetType;
                while (currentType != null)
                {
                    targetField = currentType.GetField(eventName, 
                        System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
                    if (targetField != null) break;
                    currentType = currentType.BaseType;
                }

                if (targetField != null)
                {
                    targetField.SetValue(target, eventDelegate);
                }
            }
        }

        // Helper functions
        private static int ReadSlotInt(System.Collections.Generic.Dictionary<string, object> slotData, string key, int fallback)
        {
            if (slotData == null || !slotData.TryGetValue(key, out var value)) return fallback;
            try { return Convert.ToInt32(value); }
            catch { return fallback; }
        }

        private static bool ReadSlotBool(System.Collections.Generic.Dictionary<string, object> slotData, string key, bool fallback)
        {
            if (slotData == null || !slotData.TryGetValue(key, out var value)) return fallback;
            try { return Convert.ToBoolean(value); }
            catch { return fallback; }
        }

        private static void ResetPortalProgress()
        {
            _destroyedPortalLocations.Clear();
            _pendingPortalLocations.Clear();
            _destroyedPortalCount = 0;
            _goalSent = false;
        }

        private static void RestorePortalProgressFromSession()
        {
            if (Session == null) return;
            foreach (var locationId in Session.Locations.AllLocationsChecked)
            {
                var locationName = Session.Locations.GetLocationNameFromId(locationId);
                if (locationName != null && locationName.Contains(" Portal"))
                {
                    _destroyedPortalLocations.Add(locationName);
                }
            }
            _destroyedPortalCount = _destroyedPortalLocations.Count;
            if (_destroyedPortalCount >= RequiredPortals && Session.Socket.Connected)
            {
                Session.Socket.SendPacket(new StatusUpdatePacket { Status = ArchipelagoClientState.ClientGoal });
                _goalSent = true;
            }
        }

        public static void RecordDestroyedPortal(string locationName)
        {
            if (!_destroyedPortalLocations.Add(locationName)) return;
            _destroyedPortalCount++;
            CheckLocation(locationName);
            if (!_goalSent && _destroyedPortalCount >= RequiredPortals && Session != null && Session.Socket.Connected)
            {
                var statusUpdate = new StatusUpdatePacket { Status = ArchipelagoClientState.ClientGoal };
                Session.Socket.SendPacket(statusUpdate);
                _goalSent = true;
                ShowItemBanner("Kingdom Two Crowns complete!");
            }
        }

        public static bool HasStoneTech()
        {
            if (!ShuffleTechsEnabled) return true;
            if (debugReceivedItems.Contains("Stone Technology")) return true;
            lock (itemsLock)
            {
                return receivedItemsCache.Contains("Stone Technology");
            }
        }

        public static bool HasIronTech()
        {
            if (!ShuffleTechsEnabled) return true;
            if (debugReceivedItems.Contains("Iron Technology")) return true;
            lock (itemsLock)
            {
                return receivedItemsCache.Contains("Iron Technology");
            }
        }

        public static bool HasBombBlueprint()
        {
            if (debugReceivedItems.Contains("Bomb Blueprint")) return true;
            lock (itemsLock)
            {
                return receivedItemsCache.Contains("Bomb Blueprint");
            }
        }

        public static bool HasSteed(SteedType steedType)
        {
            if (!RandomizeMountsEnabled) return true;
            string itemName = "";
            switch (steedType)
            {
                case SteedType.P1Default:
                case SteedType.P2Default:
                    return true;
                case SteedType.Bear:
                    itemName = "Bear";
                    break;
                case SteedType.P1Griffin:
                case SteedType.P2Griffin:
                    itemName = "Griffin";
                    break;
                case SteedType.Lizard:
                    itemName = "Lizard";
                    break;
                case SteedType.Reindeer:
                case SteedType.Reindeer_Norselands:
                case SteedType.P2Reindeer_Norselands:
                    itemName = "Reindeer";
                    break;
                case SteedType.Spookyhorse:
                    itemName = "Undead Horse";
                    break;
                case SteedType.Stag:
                case SteedType.P2Stag:
                    itemName = "Draft Horse";
                    break;
                case SteedType.P1Warhorse:
                case SteedType.P2Warhorse:
                    itemName = "Warhorse";
                    break;
                case SteedType.Unicorn:
                    itemName = "Unicorn";
                    break;
                case SteedType.HorseStamina:
                case SteedType.HorseBurst:
                case SteedType.HorseFast:
                    itemName = "Standard Horse";
                    break;
                case SteedType.Kelpie:
                case SteedType.P2Kelpie:
                case SteedType.Hippocampus:
                    itemName = "Sea Horse";
                    break;
                case SteedType.Gullinbursti:
                    itemName = "Wild Boar";
                    break;
                default:
                    return true;
            }

            if (debugReceivedItems.Contains(itemName)) return true;
            lock (itemsLock)
            {
                return receivedItemsCache.Contains(itemName);
            }
        }

        public static bool HasHermit(Hermit.HermitType hermitType)
        {
            if (!RandomizeHermitsEnabled) return true;
            string itemName = "";
            switch (hermitType)
            {
                case Hermit.HermitType.Horse:
                    itemName = "Stable Hermit";
                    break;
                case Hermit.HermitType.Horn:
                    itemName = "Horn Hermit";
                    break;
                case Hermit.HermitType.Ballista:
                    itemName = "Ballista Hermit";
                    break;
                case Hermit.HermitType.Baker:
                    itemName = "Baker Hermit";
                    break;
                case Hermit.HermitType.Knight:
                    itemName = "Berserker Hermit";
                    break;
                case Hermit.HermitType.Persephone:
                    itemName = "Brewery Hermit";
                    break;
                default:
                    return true;
            }

            if (debugReceivedItems.Contains(itemName)) return true;
            lock (itemsLock)
            {
                return receivedItemsCache.Contains(itemName);
            }
        }

        public static bool HasStatue(Statue.Deity deity)
        {
            string itemName = "";
            switch (deity)
            {
                case Statue.Deity.Archer:
                    itemName = "Statue of Archery";
                    break;
                case Statue.Deity.Worker:
                    itemName = "Statue of Building";
                    break;
                case Statue.Deity.Farmer:
                    itemName = "Statue of Scythe";
                    break;
                case Statue.Deity.Knight:
                    itemName = "Statue of Knights";
                    break;
                default:
                    return true;
            }

            if (debugReceivedItems.Contains(itemName)) return true;
            lock (itemsLock)
            {
                return receivedItemsCache.Contains(itemName);
            }
        }

        public static bool IsLocationChecked(string locationName)
        {
            if (Session == null) return false;
            long locId = Session.Locations.GetLocationIdFromName("Kingdom Two Crowns", locationName);
            if (locId == -1) return false;
            return Session.Locations.AllLocationsChecked.Contains(locId);
        }

        public static void CheckLocation(string locationName)
        {
            if (Session == null)
            {
                Log.LogWarning($"Cannot check location '{locationName}' - not connected to Archipelago.");
                return;
            }

            if (IsLocationChecked(locationName))
            {
                return;
            }

            long locId = Session.Locations.GetLocationIdFromName("Kingdom Two Crowns", locationName);
            if (locId == -1)
            {
                Log.LogError($"Unknown Archipelago location: {locationName}");
                return;
            }

            Log.LogInfo($"Completing Archipelago Location: {locationName} (ID: {locId})");
            Session.Locations.CompleteLocationChecks(locId);
            incomingChat.Enqueue($"<color=cyan>Checked Location: {locationName}</color>");
        }


        public static void Connect()
        {
            if (Session != null && Session.Socket.Connected) return;
            if (System.Threading.Interlocked.Exchange(ref _connectionInProgress, 1) == 1)
            {
                incomingChat.Enqueue("<color=yellow>Connection already in progress.</color>");
                return;
            }

            System.Threading.Tasks.Task.Run(() =>
            {
                try
                {
                    Instance?.ConnectToArchipelago();
                }
                catch (Exception e)
                {
                    Log.LogError($"Exception in Archipelago connection: {e}");
                }
                finally
                {
                    System.Threading.Volatile.Write(ref _connectionInProgress, 0);
                }
            });
        }

        public static void Disconnect()
        {
            lock (itemsLock)
            {
                receivedItemsCache.Clear();
            }

            if (Session != null)
            {
                try
                {
                    if (Session.Socket is UnityClientWebSocketHelper helper)
                    {
                        helper.CleanUp();
                    }
                    else
                    {
                        Session.Socket.DisconnectAsync();
                    }
                    Session = null;
                    Log.LogMessage("Disconnected from Archipelago.");
                    incomingChat.Enqueue("<color=red>Disconnected from Archipelago.</color>");
                }
                catch (Exception ex)
                {
                    Log.LogError($"Error disconnecting: {ex}");
                }
            }
        }

        public static void SendChatMessage(string msg)
        {
            if (Session == null || !Session.Socket.Connected)
            {
                incomingChat.Enqueue("<color=yellow>Cannot send message: Not connected to Archipelago.</color>");
                return;
            }

            try
            {
                Session.Socket.SendPacket(new SayPacket { Text = msg });
            }
            catch (Exception ex)
            {
                Log.LogError($"Error sending chat message: {ex}");
            }
        }

        public static void UpdateFromArchipelago()
        {
            if (Managers.Inst == null || Managers.Inst.kingdom == null) return;

            // Update Tech
            if (Session != null && Session.Socket.Connected)
            {
                TechnologyAge targetTech = TechnologyAge.Wood;
                if (HasIronTech())
                {
                    targetTech = TechnologyAge.Iron;
                }
                else if (HasStoneTech())
                {
                    targetTech = TechnologyAge.Stone;
                }

                isApplyingReceivedTech = true;
                try
                {
                    Managers.Inst.kingdom.SetMinimumTechAge(targetTech);
                }
                catch (Exception ex)
                {
                    Log.LogError($"Error in UpdateTech: {ex}");
                }
                finally
                {
                    isApplyingReceivedTech = false;
                }
            }

            // Update Statues
            try
            {
                if (HasStatue(Statue.Deity.Archer))
                    Managers.Inst.kingdom.ActivateStatueBuffForCollection(Statue.Deity.Archer);
                if (HasStatue(Statue.Deity.Worker))
                    Managers.Inst.kingdom.ActivateStatueBuffForCollection(Statue.Deity.Worker);
                if (HasStatue(Statue.Deity.Farmer))
                    Managers.Inst.kingdom.ActivateStatueBuffForCollection(Statue.Deity.Farmer);
                if (HasStatue(Statue.Deity.Knight))
                    Managers.Inst.kingdom.ActivateStatueBuffForCollection(Statue.Deity.Knight);
            }
            catch (Exception ex)
            {
                Log.LogError($"Error activating statue buffs: {ex}");
            }
        }

        public static void ReceiveDeathLink(string source, string cause)
        {
            if (Managers.Inst == null || Managers.Inst.game == null) return;
            
            Log.LogInfo("Processing DeathLink...");
            IsDyingFromDeathLink = true;
            ShowItemBanner($"DeathLink received from {source}!");
            try
            {
                Managers.Inst.game.Lose(false);
            }
            catch (Exception ex)
            {
                Log.LogError($"Error processing DeathLink: {ex}");
            }
            finally
            {
                IsDyingFromDeathLink = false;
            }
        }

        public static void SendDeathLink(string cause)
        {
            if (Session == null || DeathLinkService == null || IsDyingFromDeathLink) return;
            
            Log.LogInfo("Sending DeathLink...");
            try
            {
                DeathLinkService.SendDeathLink(new DeathLink(ConfigSlotName.Value, cause));
            }
            catch (Exception ex)
            {
                Log.LogError($"Error sending DeathLink: {ex}");
            }
        }
        public static void DummyMethod() { }

        public static void TriggerWinterTrap()
        {
            try
            {
                var director = UnityEngine.Object.FindObjectOfType<Director>();
                if (director != null)
                {
                    var type = typeof(Director);
                    var method = type.GetMethod("OnStartSeason", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    if (method != null)
                    {
                        var parameters = method.GetParameters();
                        if (parameters.Length == 1)
                        {
                            var seasonType = parameters[0].ParameterType;
                            object winterVal = null;
                            try { winterVal = Enum.Parse(seasonType, "Winter"); }
                            catch { winterVal = Enum.ToObject(seasonType, 3); }
                            method.Invoke(director, new object[] { winterVal });
                            Plugin.Log.LogInfo("Winter Trap Triggered!");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError($"Error in TriggerWinterTrap: {ex.Message}");
            }
        }

        public static void TriggerGreedTrap()
        {
            try
            {
                var spawners = UnityEngine.Object.FindObjectsOfType<EnemyWaveSpawner>();
                foreach (var spawner in spawners)
                {
                    if (spawner.isActiveAndEnabled)
                    {
                        spawner.SpawnDefenseWave();
                    }
                }
                Plugin.Log.LogInfo("Greed Trap Triggered!");
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError($"Error in TriggerGreedTrap: {ex.Message}");
            }
        }

        public static void TriggerBoarTrap()
        {
            try
            {
                if (Instance != null)
                {
                    var gui = UnityEngine.Object.FindObjectOfType<ArchipelagoGUIComponent>();
                    if (gui != null)
                    {
                        BepInEx.Unity.IL2CPP.Utils.MonoBehaviourExtensions.StartCoroutine(gui, BoarTrapCoroutine());
                    }
                }
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError($"Error in TriggerBoarTrap: {ex.Message}");
            }
        }

        private static System.Collections.IEnumerator BoarTrapCoroutine()
        {
            yield return new UnityEngine.WaitForSeconds(6f);
            try
            {
                var boarPrefab = UnityEngine.Resources.FindObjectsOfTypeAll<Boar>().FirstOrDefault();
                if (boarPrefab != null)
                {
                    var player = Plugin.LocalPlayer;
                    if (player != null)
                    {
                        var spawner = UnityEngine.Object.FindObjectOfType<BoarSpawnGroup>();
                        Vector3 spawnPos = player.transform.position + new Vector3(30f, 0, 0);
                        var newBoar = UnityEngine.Object.Instantiate(boarPrefab, spawnPos, Quaternion.identity);
                        try
                        {
                            newBoar.Init(spawner);
                            Plugin.Log.LogInfo("Boar Trap Triggered!");
                        }
                        catch (Exception initEx)
                        {
                            Plugin.Log.LogError($"Error calling Init on Boar: {initEx.Message}");
                            if (newBoar != null && newBoar.gameObject != null)
                            {
                                UnityEngine.Object.Destroy(newBoar.gameObject);
                            }
                            throw;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError($"Error in BoarTrapCoroutine: {ex.Message}");
            }
        }
    }

    // === HARMONY PATCHES ===

    [HarmonyPatch(typeof(Game), nameof(Game.Lose), new Type[] { typeof(bool) })]
    public static class Game_Lose_Patch
    {
        public static void Prefix()
        {
            if (Plugin.IsDyingFromDeathLink || !Plugin.DeathLinkEnabled) return;
            Plugin.SendDeathLink(Plugin.ConfigSlotName.Value + " lost their crown.");
        }
    }

    [HarmonyPatch(typeof(Player), nameof(Player.Update))]
    public static class Player_Update_Patch
    {
        private static float lastCheckTime = 0f;

        public static void Postfix(Player __instance)
        {
            Plugin.LocalPlayer = __instance;
            Player.DebugInfiniteStamina = Plugin.InfiniteStaminaEnabled;

            // Process main thread queue actions
            const int maxActionsPerFrame = 32;
            for (int actionCount = 0; actionCount < maxActionsPerFrame && Plugin.mainThreadQueue.TryDequeue(out var action); actionCount++)
            {
                try
                {
                    action();
                }
                catch (Exception ex)
                {
                    Plugin.Log.LogError($"Error executing main thread action: {ex}");
                }
            }

            // Only run proximity check periodically
            float currentTime = Time.time;
            if (currentTime - lastCheckTime < 1.5f)
                return;
            lastCheckTime = currentTime;

            if (Managers.Inst == null || Managers.Inst.game == null) return;
            int islandNum = Managers.Inst.game.currentLand + 1;
            var playerPos = __instance.transform.position;

            // Find beggar camps to check distance
            try
            {
                var camps = UnityEngine.Object.FindObjectsOfType<BeggarCamp>();
                if (camps != null && camps.Length > 0)
                {
                    var sortedCamps = new System.Collections.Generic.List<BeggarCamp>();
                    foreach (var camp in camps) sortedCamps.Add(camp);
                    sortedCamps.Sort((a, b) => a.transform.position.x.CompareTo(b.transform.position.x));

                    for (int i = 0; i < sortedCamps.Count; i++)
                    {
                        var camp = sortedCamps[i];
                        float dist = Vector3.Distance(playerPos, camp.transform.position);
                        if (dist < 20f)
                        {
                            int campIndex = i + 1;
                            if (campIndex <= 2)
                            {
                                string locName = $"Island {islandNum} - Vagrant Camp {campIndex}";
                                Plugin.CheckLocation(locName);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError($"Error in Player_Update beggar camp check: {ex}");
            }

            // Periodically sync from Archipelago on the main thread
            try
            {
                Plugin.UpdateFromArchipelago();
            }
            catch (Exception) { }
        }
    }

    // DebugInfiniteStamina is a static field in IL2CPP, set directly in Player_Update_Patch.



    [HarmonyPatch(typeof(Chest), nameof(Chest.ReceiveOpenCall))]
    public static class Chest_ReceiveOpenCall_Patch
    {
        public static void Prefix(Chest __instance)
        {
            if (__instance.currencyType == CurrencyType.Gems)
            {
                Plugin.Log.LogInfo("A gem chest was opened!");
                
                // Clear the vanilla gems reward (REMOVED to prevent gem softlock)
                // __instance.currencyAmount = 0;

                if (Managers.Inst == null || Managers.Inst.game == null) return;
                int islandNum = Managers.Inst.game.currentLand + 1;
                
                string locName = "";
                if (islandNum >= 2 && islandNum <= 5)
                {
                    string chest1 = $"Island {islandNum} - Gem Chest 1";
                    string chest2 = $"Island {islandNum} - Gem Chest 2";
                    
                    if (Plugin.IsLocationChecked(chest1))
                    {
                        locName = chest2;
                    }
                    else
                    {
                        locName = chest1;
                    }
                }

                if (!string.IsNullOrEmpty(locName))
                {
                    Plugin.CheckLocation(locName);
                }
            }
        }
    }

    [HarmonyPatch(typeof(Kingdom), nameof(Kingdom.SetMinimumTechAge))]
    public static class Kingdom_SetMinimumTechAge_Patch
    {
        public static bool Prefix(Kingdom __instance, TechnologyAge newAge)
        {
            if (Plugin.isApplyingReceivedTech)
                return true;

            Plugin.Log.LogInfo($"SetMinimumTechAge requested: {newAge}");

            if (newAge == TechnologyAge.Stone)
            {
                if (!Plugin.HasStoneTech())
                {
                    Plugin.Log.LogInfo("Blocking Stone Tech upgrade - missing Archipelago item.");
                    return false;
                }
                Plugin.CheckLocation("Island 2 - Stone Mine");
            }
            else if (newAge == TechnologyAge.Iron)
            {
                if (!Plugin.HasStoneTech() || !Plugin.HasIronTech())
                {
                    Plugin.Log.LogInfo("Blocking Iron Tech upgrade - missing Stone or Iron Archipelago item.");
                    return false;
                }
                Plugin.CheckLocation("Island 4 - Iron Mine");
            }

            return true;
        }
    }

    [HarmonyPatch(typeof(PayableUpgrade), nameof(PayableUpgrade.IsLocked))]
    public static class PayableUpgrade_IsLocked_Patch
    {
        public static void Postfix(PayableUpgrade __instance, Player player, ref LockIndicator.LockReason reason, ref bool __result)
        {
            if (__result) return;

            if (__instance.requiresStoneTech && !Plugin.HasStoneTech())
            {
                __result = true;
                reason = LockIndicator.LockReason.StoneTechRequired;
            }
            else if (__instance.requiresIronTech && !Plugin.HasIronTech())
            {
                __result = true;
                reason = LockIndicator.LockReason.IronTechRequired;
            }
            
            // Dynamic check for Bomb/Forge since we don't have the exact class name compiled
            string typeName = __instance.GetIl2CppType().Name.ToLowerInvariant();
            string objName = __instance.name?.ToLowerInvariant() ?? "";
            if ((typeName.Contains("bomb") || objName.Contains("bomb")) && !Plugin.HasBombBlueprint())
            {
                __result = true;
                // Re-using IronTechRequired as a placeholder lock reason since we can't add custom enum values
                reason = LockIndicator.LockReason.IronTechRequired; 
            }
        }
    }

    [HarmonyPatch(typeof(Player), nameof(Player.Ride))]
    public static class Player_Ride_Patch
    {
        public static bool Prefix(Player __instance, Steed steed, bool replace, bool applyToCampaign)
        {
            if (steed == null) return true;

            Plugin.Log.LogInfo($"Player tries to ride steed of type: {steed.steedType}");

            if (!Plugin.HasSteed(steed.steedType))
            {
                Plugin.Log.LogInfo($"Blocking ride for mount {steed.steedType} - missing Archipelago item.");
                return false;
            }

            return true;
        }
    }

    [HarmonyPatch(typeof(Player), nameof(Player.PickUpPassenger))]
    public static class Player_PickUpPassenger_Patch
    {
        public static bool Prefix(Player __instance, Hermit passenger, bool playSound)
        {
            if (passenger == null) return true;

            Plugin.Log.LogInfo($"Player tries to pickup hermit of type: {passenger.Type}");

            if (!Plugin.HasHermit(passenger.Type))
            {
                Plugin.Log.LogInfo($"Blocking passenger pick up for hermit {passenger.Type} - missing Archipelago item.");
                return false;
            }

            return true;
        }
    }

    [HarmonyPatch(typeof(Cabin), nameof(Cabin.Pay))]
    public static class Cabin_Pay_Patch
    {
        public static void Postfix(Cabin __instance)
        {
            if (Managers.Inst == null || Managers.Inst.game == null) return;
            int islandNum = Managers.Inst.game.currentLand + 1;
            Plugin.Log.LogInfo($"Cabin paid on island {islandNum} for hermit type: {__instance.hermitType}");
            
            if (islandNum >= 2 && islandNum <= 5)
            {
                string locName = $"Island {islandNum} - Hermit Shack";
                Plugin.CheckLocation(locName);
            }
        }
    }

    [HarmonyPatch(typeof(SteedSpawn), nameof(SteedSpawn.Pay))]
    public static class SteedSpawn_Pay_Patch
    {
        public static void Postfix(SteedSpawn __instance)
        {
            if (Managers.Inst == null || Managers.Inst.game == null) return;
            int islandNum = Managers.Inst.game.currentLand + 1;
            Plugin.Log.LogInfo($"SteedSpawn paid on island {islandNum}");

            string locName = "";
            if (islandNum == 1)
            {
                locName = "Island 1 - Griffin Spawn";
            }
            else if (islandNum >= 2 && islandNum <= 5)
            {
                locName = $"Island {islandNum} - Mount Spawn";
            }

            if (!string.IsNullOrEmpty(locName))
            {
                Plugin.CheckLocation(locName);
            }
        }
    }

    [HarmonyPatch(typeof(Statue), nameof(Statue.Pay))]
    public static class Statue_Pay_Patch
    {
        public static void Postfix(Statue __instance)
        {
            if (Managers.Inst == null || Managers.Inst.game == null) return;
            int islandNum = Managers.Inst.game.currentLand + 1;
            Plugin.Log.LogInfo($"Statue paid on island {islandNum} for deity: {__instance.deity}");

            string locName = "";
            switch (__instance.deity)
            {
                case Statue.Deity.Archer:
                    if (islandNum == 1) locName = "Island 1 - Statue of Archery";
                    break;
                case Statue.Deity.Worker:
                    if (islandNum == 2) locName = "Island 2 - Statue of Building";
                    break;
                case Statue.Deity.Farmer:
                    if (islandNum == 3) locName = "Island 3 - Statue of Scythe";
                    break;
                case Statue.Deity.Knight:
                    if (islandNum == 5) locName = "Island 5 - Statue of Knights";
                    break;
            }

            if (!string.IsNullOrEmpty(locName))
            {
                Plugin.CheckLocation(locName);
            }
        }
    }

    [HarmonyPatch(typeof(Statue), nameof(Statue.CanPay))]
    public static class Statue_CanPay_Patch
    {
        public static bool Prefix(Statue __instance, Player player, ref bool __result)
        {
            if (Managers.Inst == null || Managers.Inst.game == null) return true;
            int islandNum = Managers.Inst.game.currentLand + 1;
            string locName = "";
            switch (__instance.deity)
            {
                case Statue.Deity.Archer:
                    if (islandNum == 1) locName = "Island 1 - Statue of Archery";
                    break;
                case Statue.Deity.Worker:
                    if (islandNum == 2) locName = "Island 2 - Statue of Building";
                    break;
                case Statue.Deity.Farmer:
                    if (islandNum == 3) locName = "Island 3 - Statue of Scythe";
                    break;
                case Statue.Deity.Knight:
                    if (islandNum == 5) locName = "Island 5 - Statue of Knights";
                    break;
            }

            if (!string.IsNullOrEmpty(locName))
            {
                if (Plugin.IsLocationChecked(locName))
                {
                    if (!Plugin.HasStatue(__instance.deity))
                    {
                        __result = false;
                        return false;
                    }
                }
            }

            return true;
        }
    }

    [HarmonyPatch(typeof(Portal), nameof(Portal.state), MethodType.Setter)]
    public static class Portal_set_state_Patch
    {
        public static void Postfix(Portal __instance, Portal.State value)
        {
            Plugin.Log.LogInfo($"Portal state changed to {value} for type {__instance.type}");

            if (value == Portal.State.Destroyed || value == Portal.State.Crumbled)
            {
                if (Managers.Inst == null || Managers.Inst.game == null) return;
                int islandNum = Managers.Inst.game.currentLand + 1;

                if (__instance.type == Portal.Type.Dock)
                {
                    Plugin.RecordDestroyedPortal($"Island {islandNum} - Dock Portal");
                }
                else if (__instance.type == Portal.Type.Cliff)
                {
                    if (!Plugin.HasIronTech() || !Plugin.HasBombBlueprint())
                    {
                        Plugin.Log.LogInfo("Queueing cliff portal check until Iron Technology and Bomb Blueprint are received.");
                        Plugin.QueuePortalCheck($"Island {islandNum} - Cliff Portal");
                        return;
                    }
                    Plugin.RecordDestroyedPortal($"Island {islandNum} - Cliff Portal");
                }
            }
        }
    }

    [HarmonyPatch(typeof(Merchant), nameof(Merchant.Pay))]
    public static class Merchant_Pay_Patch
    {
        public static void Postfix(Merchant __instance)
        {
            Plugin.Log.LogInfo("Merchant paid!");
            if (Managers.Inst == null || Managers.Inst.game == null) return;
            int islandNum = Managers.Inst.game.currentLand + 1;
            if (islandNum == 1)
            {
                Plugin.CheckLocation("Island 1 - Merchant Spawn");
            }
        }
    }

    // === INPUT BLOCKING PATCHES ===

    [HarmonyPatch(typeof(UnityEngine.Input), nameof(UnityEngine.Input.GetKey), new Type[] { typeof(KeyCode) })]
    public static class Input_GetKey_Patch
    {
        public static bool Prefix(KeyCode key, ref bool __result)
        {
            if (ArchipelagoGUIRenderer.IsVisible)
            {
                if (key == KeyCode.F11) return true;
                __result = false;
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(UnityEngine.Input), nameof(UnityEngine.Input.GetKey), new Type[] { typeof(string) })]
    public static class Input_GetKey_String_Patch
    {
        public static bool Prefix(ref bool __result)
        {
            if (ArchipelagoGUIRenderer.IsVisible)
            {
                __result = false;
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(UnityEngine.Input), nameof(UnityEngine.Input.GetKeyDown), new Type[] { typeof(KeyCode) })]
    public static class Input_GetKeyDown_Patch
    {
        public static bool Prefix(KeyCode key, ref bool __result)
        {
            if (ArchipelagoGUIRenderer.IsVisible)
            {
                if (key == KeyCode.F11) return true;
                __result = false;
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(UnityEngine.Input), nameof(UnityEngine.Input.GetKeyDown), new Type[] { typeof(string) })]
    public static class Input_GetKeyDown_String_Patch
    {
        public static bool Prefix(ref bool __result)
        {
            if (ArchipelagoGUIRenderer.IsVisible)
            {
                __result = false;
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(UnityEngine.Input), nameof(UnityEngine.Input.GetKeyUp), new Type[] { typeof(KeyCode) })]
    public static class Input_GetKeyUp_Patch
    {
        public static bool Prefix(KeyCode key, ref bool __result)
        {
            if (ArchipelagoGUIRenderer.IsVisible)
            {
                if (key == KeyCode.F11) return true;
                __result = false;
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(UnityEngine.Input), nameof(UnityEngine.Input.GetKeyUp), new Type[] { typeof(string) })]
    public static class Input_GetKeyUp_String_Patch
    {
        public static bool Prefix(ref bool __result)
        {
            if (ArchipelagoGUIRenderer.IsVisible)
            {
                __result = false;
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(UnityEngine.Input), nameof(UnityEngine.Input.GetButton), new Type[] { typeof(string) })]
    public static class Input_GetButton_Patch
    {
        public static bool Prefix(ref bool __result)
        {
            if (ArchipelagoGUIRenderer.IsVisible)
            {
                __result = false;
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(UnityEngine.Input), nameof(UnityEngine.Input.GetButtonDown), new Type[] { typeof(string) })]
    public static class Input_GetButtonDown_Patch
    {
        public static bool Prefix(ref bool __result)
        {
            if (ArchipelagoGUIRenderer.IsVisible)
            {
                __result = false;
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(UnityEngine.Input), nameof(UnityEngine.Input.GetButtonUp), new Type[] { typeof(string) })]
    public static class Input_GetButtonUp_Patch
    {
        public static bool Prefix(ref bool __result)
        {
            if (ArchipelagoGUIRenderer.IsVisible)
            {
                __result = false;
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(UnityEngine.Input), nameof(UnityEngine.Input.GetAxis), new Type[] { typeof(string) })]
    public static class Input_GetAxis_Patch
    {
        public static bool Prefix(ref float __result)
        {
            if (ArchipelagoGUIRenderer.IsVisible)
            {
                __result = 0f;
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(UnityEngine.Input), nameof(UnityEngine.Input.GetAxisRaw), new Type[] { typeof(string) })]
    public static class Input_GetAxisRaw_Patch
    {
        public static bool Prefix(ref float __result)
        {
            if (ArchipelagoGUIRenderer.IsVisible)
            {
                __result = 0f;
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(UnityEngine.Input), nameof(UnityEngine.Input.GetMouseButton), new Type[] { typeof(int) })]
    public static class Input_GetMouseButton_Patch
    {
        public static bool Prefix(ref bool __result)
        {
            if (ArchipelagoGUIRenderer.IsVisible)
            {
                __result = false;
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(UnityEngine.Input), nameof(UnityEngine.Input.GetMouseButtonDown), new Type[] { typeof(int) })]
    public static class Input_GetMouseButtonDown_Patch
    {
        public static bool Prefix(ref bool __result)
        {
            if (ArchipelagoGUIRenderer.IsVisible)
            {
                __result = false;
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(UnityEngine.Input), nameof(UnityEngine.Input.GetMouseButtonUp), new Type[] { typeof(int) })]
    public static class Input_GetMouseButtonUp_Patch
    {
        public static bool Prefix(ref bool __result)
        {
            if (ArchipelagoGUIRenderer.IsVisible)
            {
                __result = false;
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(UnityEngine.Input), nameof(UnityEngine.Input.anyKey), MethodType.Getter)]
    public static class Input_anyKey_Patch
    {
        public static bool Prefix(ref bool __result)
        {
            if (ArchipelagoGUIRenderer.IsVisible)
            {
                __result = false;
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(UnityEngine.Input), nameof(UnityEngine.Input.anyKeyDown), MethodType.Getter)]
    public static class Input_anyKeyDown_Patch
    {
        public static bool Prefix(ref bool __result)
        {
            if (ArchipelagoGUIRenderer.IsVisible)
            {
                __result = false;
                return false;
            }
            return true;
        }
    }

    // === REWIRED PLAYER PATCHES ===

    [HarmonyPatch(typeof(Rewired.Player), nameof(Rewired.Player.GetButton), new Type[] { typeof(string) })]
    public static class Rewired_Player_GetButton_String_Patch
    {
        public static bool Prefix(ref bool __result)
        {
            if (ArchipelagoGUIRenderer.IsVisible)
            {
                __result = false;
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(Rewired.Player), nameof(Rewired.Player.GetButton), new Type[] { typeof(int) })]
    public static class Rewired_Player_GetButton_Int_Patch
    {
        public static bool Prefix(ref bool __result)
        {
            if (ArchipelagoGUIRenderer.IsVisible)
            {
                __result = false;
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(Rewired.Player), nameof(Rewired.Player.GetButtonDown), new Type[] { typeof(string) })]
    public static class Rewired_Player_GetButtonDown_String_Patch
    {
        public static bool Prefix(ref bool __result)
        {
            if (ArchipelagoGUIRenderer.IsVisible)
            {
                __result = false;
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(Rewired.Player), nameof(Rewired.Player.GetButtonDown), new Type[] { typeof(int) })]
    public static class Rewired_Player_GetButtonDown_Int_Patch
    {
        public static bool Prefix(ref bool __result)
        {
            if (ArchipelagoGUIRenderer.IsVisible)
            {
                __result = false;
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(Rewired.Player), nameof(Rewired.Player.GetButtonUp), new Type[] { typeof(string) })]
    public static class Rewired_Player_GetButtonUp_String_Patch
    {
        public static bool Prefix(ref bool __result)
        {
            if (ArchipelagoGUIRenderer.IsVisible)
            {
                __result = false;
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(Rewired.Player), nameof(Rewired.Player.GetButtonUp), new Type[] { typeof(int) })]
    public static class Rewired_Player_GetButtonUp_Int_Patch
    {
        public static bool Prefix(ref bool __result)
        {
            if (ArchipelagoGUIRenderer.IsVisible)
            {
                __result = false;
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(Rewired.Player), nameof(Rewired.Player.GetAxis), new Type[] { typeof(string) })]
    public static class Rewired_Player_GetAxis_String_Patch
    {
        public static bool Prefix(ref float __result)
        {
            if (ArchipelagoGUIRenderer.IsVisible)
            {
                __result = 0f;
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(Rewired.Player), nameof(Rewired.Player.GetAxis), new Type[] { typeof(int) })]
    public static class Rewired_Player_GetAxis_Int_Patch
    {
        public static bool Prefix(ref float __result)
        {
            if (ArchipelagoGUIRenderer.IsVisible)
            {
                __result = 0f;
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(Rewired.Player), nameof(Rewired.Player.GetAxisRaw), new Type[] { typeof(string) })]
    public static class Rewired_Player_GetAxisRaw_String_Patch
    {
        public static bool Prefix(ref float __result)
        {
            if (ArchipelagoGUIRenderer.IsVisible)
            {
                __result = 0f;
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(Rewired.Player), nameof(Rewired.Player.GetAxisRaw), new Type[] { typeof(int) })]
    public static class Rewired_Player_GetAxisRaw_Int_Patch
    {
        public static bool Prefix(ref float __result)
        {
            if (ArchipelagoGUIRenderer.IsVisible)
            {
                __result = 0f;
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(Rewired.Player), nameof(Rewired.Player.GetNegativeButton), new Type[] { typeof(string) })]
    public static class Rewired_Player_GetNegativeButton_String_Patch
    {
        public static bool Prefix(ref bool __result)
        {
            if (ArchipelagoGUIRenderer.IsVisible)
            {
                __result = false;
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(Rewired.Player), nameof(Rewired.Player.GetNegativeButton), new Type[] { typeof(int) })]
    public static class Rewired_Player_GetNegativeButton_Int_Patch
    {
        public static bool Prefix(ref bool __result)
        {
            if (ArchipelagoGUIRenderer.IsVisible)
            {
                __result = false;
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(Rewired.Player), nameof(Rewired.Player.GetNegativeButtonDown), new Type[] { typeof(string) })]
    public static class Rewired_Player_GetNegativeButtonDown_String_Patch
    {
        public static bool Prefix(ref bool __result)
        {
            if (ArchipelagoGUIRenderer.IsVisible)
            {
                __result = false;
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(Rewired.Player), nameof(Rewired.Player.GetNegativeButtonDown), new Type[] { typeof(int) })]
    public static class Rewired_Player_GetNegativeButtonDown_Int_Patch
    {
        public static bool Prefix(ref bool __result)
        {
            if (ArchipelagoGUIRenderer.IsVisible)
            {
                __result = false;
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(Rewired.Player), nameof(Rewired.Player.GetNegativeButtonUp), new Type[] { typeof(string) })]
    public static class Rewired_Player_GetNegativeButtonUp_String_Patch
    {
        public static bool Prefix(ref bool __result)
        {
            if (ArchipelagoGUIRenderer.IsVisible)
            {
                __result = false;
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(Rewired.Player), nameof(Rewired.Player.GetNegativeButtonUp), new Type[] { typeof(int) })]
    public static class Rewired_Player_GetNegativeButtonUp_Int_Patch
    {
        public static bool Prefix(ref bool __result)
        {
            if (ArchipelagoGUIRenderer.IsVisible)
            {
                __result = false;
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(Rewired.Player), nameof(Rewired.Player.GetButtonRepeating), new Type[] { typeof(string) })]
    public static class Rewired_Player_GetButtonRepeating_String_Patch
    {
        public static bool Prefix(ref bool __result)
        {
            if (ArchipelagoGUIRenderer.IsVisible)
            {
                __result = false;
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(Rewired.Player), nameof(Rewired.Player.GetButtonRepeating), new Type[] { typeof(int) })]
    public static class Rewired_Player_GetButtonRepeating_Int_Patch
    {
        public static bool Prefix(ref bool __result)
        {
            if (ArchipelagoGUIRenderer.IsVisible)
            {
                __result = false;
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(Rewired.Player), nameof(Rewired.Player.GetAnyButton))]
    public static class Rewired_Player_GetAnyButton_Patch
    {
        public static bool Prefix(ref bool __result)
        {
            if (ArchipelagoGUIRenderer.IsVisible)
            {
                __result = false;
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(Rewired.Player), nameof(Rewired.Player.GetAnyButtonDown))]
    public static class Rewired_Player_GetAnyButtonDown_Patch
    {
        public static bool Prefix(ref bool __result)
        {
            if (ArchipelagoGUIRenderer.IsVisible)
            {
                __result = false;
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(Rewired.Player), nameof(Rewired.Player.GetAnyButtonUp))]
    public static class Rewired_Player_GetAnyButtonUp_Patch
    {
        public static bool Prefix(ref bool __result)
        {
            if (ArchipelagoGUIRenderer.IsVisible)
            {
                __result = false;
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(Player), nameof(Player.IControllable_ReceiveInput))]
    public static class Player_IControllable_ReceiveInput_Patch
    {
        public static bool Prefix()
        {
            if (ArchipelagoGUIRenderer.IsVisible) return false;
            return true;
        }
    }

    [HarmonyPatch(typeof(Player), nameof(Player.SendInputViaTunnel))]
    public static class Player_SendInputViaTunnel_Patch
    {
        public static bool Prefix()
        {
            if (ArchipelagoGUIRenderer.IsVisible) return false;
            return true;
        }
    }

    [HarmonyPatch(typeof(Player), nameof(Player.RecvInput))]
    public static class Player_RecvInput_Patch
    {
        public static bool Prefix()
        {
            if (ArchipelagoGUIRenderer.IsVisible) return false;
            return true;
        }
    }

    [HarmonyPatch(typeof(Player), nameof(Player.UpdateActionState))]
    public static class Player_UpdateActionState_Patch
    {
        public static bool Prefix()
        {
            if (ArchipelagoGUIRenderer.IsVisible) return false;
            return true;
        }
    }

    [HarmonyPatch(typeof(Player), nameof(Player.UpdatePayState))]
    public static class Player_UpdatePayState_Patch
    {
        public static bool Prefix()
        {
            if (ArchipelagoGUIRenderer.IsVisible) return false;
            return true;
        }
    }

    [HarmonyPatch(typeof(Game), nameof(Game.TriggerCoopPrompt))]
    public static class Game_TriggerCoopPrompt_Patch
    {
        public static bool Prefix()
        {
            if (ArchipelagoGUIRenderer.IsVisible) return false;
            return true;
        }
    }

    [HarmonyPatch(typeof(Game), nameof(Game.TriggerCoopEndPrompt))]
    public static class Game_TriggerCoopEndPrompt_Patch
    {
        public static bool Prefix()
        {
            if (ArchipelagoGUIRenderer.IsVisible) return false;
            return true;
        }
    }

    [HarmonyPatch]
    public static class Boat_Crash_Patch
    {
        private static Boat _currentTrackedBoat = null;
        private static int _currentBoatUsesLeft = 0;

        public static bool Prepare()
        {
            return typeof(Boat).GetMethod("Crash", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance) != null
                || typeof(Boat).GetMethod("Wreck", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance) != null;
        }

        public static System.Reflection.MethodBase TargetMethod()
        {
            var type = typeof(Boat);
            var method = type.GetMethod("Crash", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (method == null)
                method = type.GetMethod("Wreck", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            return method;
        }

        public static bool Prefix(Boat __instance)
        {
            int maxUses = Plugin.BoatUsesSetting;

            // Se configurado como 0 (inquebrável), nunca quebra
            if (maxUses == 0)
            {
                Plugin.Log.LogInfo("Boat travel: Boat is unbreakable. Preventing crash.");
                Plugin.incomingChat.Enqueue("<color=yellow>[System] Barco inquebrável! Viajou em segurança.</color>");
                return false;
            }

            // Se é uma instância de barco diferente, reinicia a durabilidade
            if (__instance != _currentTrackedBoat)
            {
                _currentTrackedBoat = __instance;
                _currentBoatUsesLeft = maxUses;
                Plugin.Log.LogInfo($"New boat tracked. Initial durability: {maxUses} uses.");
            }

            _currentBoatUsesLeft--;

            if (_currentBoatUsesLeft > 0)
            {
                Plugin.Log.LogInfo($"Boat travel: Boat survived. Uses left: {_currentBoatUsesLeft}.");
                Plugin.incomingChat.Enqueue($"<color=yellow>[System] Barco resistiu! Usos restantes: {_currentBoatUsesLeft}.</color>");
                return false; // impede a quebra
            }
            else
            {
                Plugin.Log.LogInfo("Boat travel: Boat reached maximum uses and broke.");
                Plugin.incomingChat.Enqueue("<color=red>[System] O barco quebrou após atingir o limite de viagens!</color>");
                _currentTrackedBoat = null;
                return true; // deixa quebrar
            }
        }
    }
}
