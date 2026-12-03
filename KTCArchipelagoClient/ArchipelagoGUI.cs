using System;
using System.Collections.Generic;
using UnityEngine;

namespace KTCArchipelagoClient
{
    /// <summary>
    /// Archipelago GUI overlay rendered by the injected MonoBehaviour's OnGUI callback.
    /// The component filters secondary cameras before forwarding the draw call.
    /// </summary>
    public static class ArchipelagoGUIRenderer
    {
        // ── State ──────────────────────────────────────────────────────────────
        private static Rect   _windowRect    = new Rect(50, 50, 450, 500);
        private static bool   _windowVisible = false;
        private static bool   _hudChatActive = false;
        private static string _hudChatInput  = "";
        public static bool IsVisible => _windowVisible || _hudChatActive || UnityEngine.Time.frameCount == _hudChatClosedFrame;
        public static bool IsWindowVisible => _windowVisible;
        private static bool   _cheatsUnlocked = false;
        private static string _cheatPasswordInput = "";
        private static bool   _showPasswordText = false;
        private static Texture2D _bgTexture  = null;
        private static Font   _gameFont      = null;
        private static int    _tabIndex      = 0;
        private static Vector2 _scrollPos    = Vector2.zero;
        private static Vector2 _itemsScrollPos = Vector2.zero;
        private static string _chatInput     = "";
        private static bool   _showOwnedOnly = false;
        private static bool   _isTyping      = false;
        private static Vector2 _hudScrollPos = Vector2.zero;
        private static int    _hudChatClosedFrame = -1;
        private static int    _hudChatOpenedFrame = -1;
        private static float  _hudLastActivityTime = 0f;

        private static readonly string[] _apItems = new string[]
        {
            "Stone Technology",
            "Iron Technology",
            "Standard Horse",
            "Starter Horse",
            "Draft Horse",
            "Wild Boar",
            "Warhorse",
            "Bear",
            "Lizard",
            "Unicorn",
            "Griffin",
            "Reindeer",
            "Undead Horse",
            "Sea Horse",
            "Stable Hermit",
            "Baker Hermit",
            "Ballista Hermit",
            "Berserker Hermit",
            "Brewery Hermit",
            "Horn Hermit",
            "Statue of Archery",
            "Statue of Building",
            "Statue of Scythe",
            "Statue of Knights",
            "Coin Pouch",
            "Gem Bag",
            "Bomb Blueprint",
            "Winter Trap",
            "Greed Attack Trap",
            "Wild Boar Trap"
        };

        // Connection fields (populated once from config, then editable live)
        private static string _serverUrl  = "localhost";
        private static string _serverPort = "38281";
        private static string _slotName   = "Player1";
        private static string _password   = "";

        private static readonly List<string> _chatMessages = new List<string>();

        // Track whether we have initialised the display fields from config
        private static bool _initialised = false;

        // ── Public helpers (called from Plugin) ────────────────────────────────
        public static void AddChatMessage(string msg)
        {
            _chatMessages.Add(msg);
            if (_chatMessages.Count > 100) _chatMessages.RemoveAt(0);
            _scrollPos.y = float.MaxValue; // auto-scroll
            _hudScrollPos.y = float.MaxValue; // auto-scroll HUD
            _hudLastActivityTime = UnityEngine.Time.unscaledTime;
        }

        private static bool IsItemOwned(string itemName)
        {
            if (Plugin.debugReceivedItems.Contains(itemName)) return true;
            lock (Plugin.itemsLock)
            {
                return Plugin.receivedItemsCache.Contains(itemName);
            }
        }

        // ── Called every frame from Plugin.RunGUIFrame (Harmony Camera.OnGUI) ─
        public static void Tick()
        {
            if (Plugin.BannerTimeRemaining > 0f)
                Plugin.AdvanceBanner(Time.unscaledDeltaTime);
            // Lazy-init display fields from config
            if (!_initialised)
            {
                _serverUrl  = Plugin.ConfigServerUrl.Value;
                _serverPort = Plugin.ConfigServerPort.Value.ToString();
                _slotName   = Plugin.ConfigSlotName.Value;
                _password   = Plugin.ConfigPassword.Value;
                _initialised = true;
            }

            if (_hudLastActivityTime == 0f)
            {
                _hudLastActivityTime = UnityEngine.Time.unscaledTime;
            }

            // Drain incoming chat messages on every tick
            while (Plugin.incomingChat.TryDequeue(out var m))
                AddChatMessage(m);
        }

        public static void ToggleVisibility()
        {
            _windowVisible = !_windowVisible;
            if (_windowVisible)
            {
                _hudChatActive = false;
            }
            Plugin.Log.LogInfo($"[GUI] Visibility toggled → {_windowVisible}");
        }

        // ── Main OnGUI entry-point ─────────────────────────────────────────────
        public static void OnGUI()
        {
            if (!_windowVisible) return;
            if (Camera.current != null && (Camera.main == null || Camera.current != Camera.main)) return;

            _windowRect = GUILayout.Window(
                9981,
                _windowRect,
                (Action<int>)DrawWindow,
                "Archipelago Client (F11)");
        }

        // ── Window content ────────────────────────────────────────────────────
        private static void DrawWindow(int id)
        {
            GUILayout.BeginHorizontal();
            GUI.enabled = (_tabIndex != 0);
            if (GUILayout.Button("Connection")) _tabIndex = 0;
            
            GUI.enabled = (_tabIndex != 1);
            if (GUILayout.Button("Chat/Log")) _tabIndex = 1;
            
            GUI.enabled = (_tabIndex != 2);
            if (GUILayout.Button("Cheats")) _tabIndex = 2;
            
            GUI.enabled = (_tabIndex != 3);
            if (GUILayout.Button("Items List")) _tabIndex = 3;
            
            GUI.enabled = true;
            GUILayout.EndHorizontal();
            GUILayout.Space(8);

            switch (_tabIndex)
            {
                case 0: DrawConnectionTab(); break;
                case 1: DrawChatTab();       break;
                case 2: DrawCheatsTab();     break;
                case 3: DrawItemsTab();      break;
            }

            GUI.DragWindow();
        }

        // ── Connection tab ─────────────────────────────────────────────────────
        private static void DrawConnectionTab()
        {
            GUILayout.Label("<b>Archipelago Server Connection Settings</b>", new GUIStyle(GUI.skin.label) { richText = true });
            GUILayout.Label("<color=silver>Edit connection settings in your configuration file:\n<i>BepInEx/config/com.antigravity.ktcarchipelago.cfg</i>\nThen click 'Reload Config File' to apply here.</color>", new GUIStyle(GUI.skin.label) { richText = true });
            
            GUILayout.Space(8);

            GUILayout.BeginHorizontal();
            GUILayout.Label("Host:", GUILayout.Width(100));
            GUILayout.Label(_serverUrl);
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label("Port:", GUILayout.Width(100));
            GUILayout.Label(_serverPort);
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label("Slot Name:", GUILayout.Width(100));
            GUILayout.Label(_slotName);
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label("Password:", GUILayout.Width(100));
            GUILayout.Label(string.IsNullOrEmpty(_password) ? "(none)" : new string('*', _password.Length));
            GUILayout.EndHorizontal();

            GUILayout.Space(12);

            bool connected = Plugin.Session != null && Plugin.Session.Socket.Connected;
            string statusText = connected ? "Status: <color=lime>Connected</color>" : "Status: <color=red>Disconnected</color>";
            GUILayout.Label(statusText, new GUIStyle(GUI.skin.label) { richText = true });

            GUILayout.Space(8);

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Reload Config File", GUILayout.Height(30)))
            {
                if (Plugin.Instance != null && Plugin.Instance.Config != null)
                {
                    Plugin.Instance.Config.Reload();
                    _serverUrl  = Plugin.ConfigServerUrl.Value;
                    _serverPort = Plugin.ConfigServerPort.Value.ToString();
                    _slotName   = Plugin.ConfigSlotName.Value;
                    _password   = Plugin.ConfigPassword.Value;
                    AddChatMessage("<color=yellow>Config reloaded from com.antigravity.ktcarchipelago.cfg</color>");
                }
            }
            
            if (connected)
            {
                if (GUILayout.Button("Disconnect", GUILayout.Height(30)))
                    Plugin.Disconnect();
            }
            else
            {
                if (GUILayout.Button("Connect", GUILayout.Height(30)))
                {
                    Plugin.ConfigServerUrl.Value = _serverUrl;
                    if (int.TryParse(_serverPort, out int port))
                        Plugin.ConfigServerPort.Value = port;
                    Plugin.ConfigSlotName.Value = _slotName;
                    Plugin.ConfigPassword.Value = _password;
                    Plugin.Connect();
                }
            }
            GUILayout.EndHorizontal();
        }

        // ── Chat tab ───────────────────────────────────────────────────────────
        private static void DrawChatTab()
        {
            // Intercept Enter key inside OnGUI to send chat
            Event e = Event.current;
            if (e != null && e.type == EventType.KeyDown && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter))
            {
                if (!string.IsNullOrEmpty(_chatInput.Trim()))
                {
                    Plugin.SendChatMessage(_chatInput.Trim());
                    _chatInput = "";
                }
                e.Use();
            }

            GUILayout.Label("Archipelago Messages (Items & Commands)");

            _scrollPos = GUILayout.BeginScrollView(_scrollPos, GUILayout.Height(280));
            var style = new GUIStyle(GUI.skin.label) { wordWrap = true, richText = true };
            foreach (var msg in _chatMessages)
                GUILayout.Label(msg, style);
            GUILayout.EndScrollView();

            if (Event.current != null && Event.current.type == EventType.MouseDown)
            {
                _isTyping = false;
            }

            GUILayout.BeginHorizontal();
            GUILayout.Label("<b>Command:</b>", GUILayout.Width(75));
            
            var inputStyle = new GUIStyle(GUI.skin.textField);
            
            string displayTxt = _chatInput + (_isTyping && (UnityEngine.Time.unscaledTime % 1f < 0.5f) ? "_" : "");
            
            if (GUILayout.Button(displayTxt, inputStyle, GUILayout.ExpandWidth(true), GUILayout.Height(24)))
            {
                _isTyping = true;
            }

            if (_isTyping && Event.current != null && Event.current.type == EventType.KeyDown)
            {
                if (Event.current.keyCode == KeyCode.Backspace)
                {
                    if (_chatInput.Length > 0)
                    {
                        _chatInput = _chatInput.Substring(0, _chatInput.Length - 1);
                    }
                    Event.current.Use();
                }
                else if (Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter)
                {
                    if (!string.IsNullOrEmpty(_chatInput))
                    {
                        Plugin.SendChatMessage(_chatInput);
                        _chatInput = "";
                    }
                    Event.current.Use();
                }
                else if (Event.current.character != 0)
                {
                    char c = Event.current.character;
                    // Accept printable ASCII and standard Latin characters
                    if (c >= ' ' && c != '\r' && c != '\n' && c != '\t') 
                    {
                        _chatInput += c;
                    }
                    Event.current.Use();
                }
            }

            if (GUILayout.Button("Send", GUILayout.Width(60)))
            {
                if (!string.IsNullOrEmpty(_chatInput.Trim()))
                {
                    Plugin.SendChatMessage(_chatInput.Trim());
                    _chatInput = "";
                }
            }
            if (GUILayout.Button("Clear", GUILayout.Width(60)))
            {
                _chatInput = "";
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(4);
            GUILayout.Label("<b>Quick Server Commands</b>", new GUIStyle(GUI.skin.label) { richText = true });
            
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("!help")) Plugin.SendChatMessage("!help");
            if (GUILayout.Button("!status")) Plugin.SendChatMessage("!status");
            if (GUILayout.Button("!missing")) Plugin.SendChatMessage("!missing");
            if (GUILayout.Button("!hint (all)")) Plugin.SendChatMessage("!hint");
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Hint Gem Bag")) Plugin.SendChatMessage("!hint Gem Bag");
            if (GUILayout.Button("Hint Hermits")) Plugin.SendChatMessage("!hint Stable Hermit");
            if (GUILayout.Button("Hint Coin Pouch")) Plugin.SendChatMessage("!hint Coin Pouch");
            if (GUILayout.Button("Hint Statues")) Plugin.SendChatMessage("!hint Statue of Archery");
            GUILayout.EndHorizontal();
        }

        private static void TryUnlockCheats()
        {
            if (_cheatPasswordInput == "ktcarchipelago")
            {
                _cheatsUnlocked = true;
                _cheatPasswordInput = "";
                AddChatMessage("<color=lime>[System] Cheats tab unlocked successfully.</color>");
            }
            else
            {
                AddChatMessage("<color=red>[System] Incorrect password!</color>");
            }
        }

        // ── Cheats tab ─────────────────────────────────────────────────────────
        private static void DrawCheatsTab()
        {
            if (!_cheatsUnlocked)
            {
                GUILayout.Label("<b>🔒 Cheats Tab is Locked</b>", new GUIStyle(GUI.skin.label) { richText = true });
                GUILayout.Space(8);
                GUILayout.Label("Enter password to unlock cheats:");

                // Captura manual de entrada do teclado para a senha (evita TextEditor no IL2CPP)
                Event ev = Event.current;
                if (ev != null)
                {
                    // Verifica Ctrl+V (Colar)
                    bool isPaste = (ev.type == EventType.KeyDown && 
                                   ((ev.modifiers & EventModifiers.Control) != 0 || (ev.modifiers & EventModifiers.Command) != 0) && 
                                   ev.keyCode == KeyCode.V);
                    
                    if (isPaste)
                    {
                        string clipboardText = GUIUtility.systemCopyBuffer;
                        if (!string.IsNullOrEmpty(clipboardText))
                        {
                            clipboardText = clipboardText.Replace("\r", "").Replace("\n", "").Replace("\t", "");
                            _cheatPasswordInput += clipboardText;
                        }
                        ev.Use();
                    }
                    else if (ev.type == EventType.KeyDown)
                    {
                        if (ev.keyCode == KeyCode.Return || ev.keyCode == KeyCode.KeypadEnter)
                        {
                            TryUnlockCheats();
                            ev.Use();
                        }
                        else if (ev.keyCode == KeyCode.Backspace)
                        {
                            if (_cheatPasswordInput.Length > 0)
                            {
                                _cheatPasswordInput = _cheatPasswordInput.Substring(0, _cheatPasswordInput.Length - 1);
                            }
                            ev.Use();
                        }
                        else if (ev.character != 0)
                        {
                            char c = ev.character;
                            if (c >= ' ' && c != '\r' && c != '\n' && c != '\t')
                            {
                                _cheatPasswordInput += c;
                            }
                            ev.Use();
                        }
                    }
                }

                GUILayout.BeginHorizontal();
                var inputStyle = new GUIStyle(GUI.skin.textField);
                
                string maskedPassword = _showPasswordText ? _cheatPasswordInput : new string('*', _cheatPasswordInput.Length);
                string displayTxt = maskedPassword + ((UnityEngine.Time.unscaledTime % 1f < 0.5f) ? "_" : "");
                
                // Desenhamos como uma Box para evitar erros no IL2CPP
                GUILayout.Box(displayTxt, inputStyle, GUILayout.Width(150), GUILayout.Height(24));
                
                _showPasswordText = GUILayout.Toggle(_showPasswordText, "Show Password");
                
                if (GUILayout.Button("Unlock", GUILayout.Width(80)))
                {
                    TryUnlockCheats();
                }
                GUILayout.EndHorizontal();
                return;
            }

            GUILayout.Label("<b>Player Cheats</b>", new GUIStyle(GUI.skin.label) { richText = true });
            
            bool stamina = GUILayout.Toggle(Plugin.InfiniteStaminaEnabled, "Infinite Stamina (Cheat)");
            if (stamina != Plugin.InfiniteStaminaEnabled)
            {
                Plugin.InfiniteStaminaEnabled = stamina;
                Plugin.ConfigInfiniteStamina.Value = stamina;
                Plugin.Instance.Config.Save();
                AddChatMessage(stamina ? "<color=lime>[Cheat] Infinite Stamina enabled.</color>" : "<color=yellow>[Cheat] Infinite Stamina disabled.</color>");
            }

            GUILayout.Space(6);
            GUILayout.Label("<b>Add Resources</b>", new GUIStyle(GUI.skin.label) { richText = true });
            if (Plugin.LocalPlayer != null)
            {
                GUILayout.Label("Detected Player: <color=lime>Active</color>", new GUIStyle(GUI.skin.label) { richText = true });
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Add 10 Coins"))
                {
                    try
                    {
                        if (Plugin.LocalPlayer.wallet != null)
                        {
                            Plugin.LocalPlayer.wallet.AddCurrency(CurrencyType.Coins, 10);
                            AddChatMessage("<color=yellow>[Cheat] Added 10 Coins.</color>");
                        }
                        else
                        {
                            AddChatMessage("<color=red>[Cheat] Wallet not found on LocalPlayer!</color>");
                        }
                    }
                    catch (Exception ex)
                    {
                        Plugin.Log.LogError($"Error adding Coins: {ex}");
                    }
                }
                if (GUILayout.Button("Add 10 Gems"))
                {
                    try
                    {
                        if (Plugin.LocalPlayer.wallet != null)
                        {
                            Plugin.LocalPlayer.wallet.AddCurrency(CurrencyType.Gems, 10);
                            AddChatMessage("<color=yellow>[Cheat] Added 10 Gems.</color>");
                        }
                        else
                        {
                            AddChatMessage("<color=red>[Cheat] Wallet not found on LocalPlayer!</color>");
                        }
                    }
                    catch (Exception ex)
                    {
                        Plugin.Log.LogError($"Error adding Gems: {ex}");
                    }
                }
                if (GUILayout.Button("Clear Money Bag"))
                {
                    try
                    {
                        var wallet = Plugin.LocalPlayer.wallet;
                        if (wallet != null)
                        {
                            try { wallet.RemoveCurrency(CurrencyType.Coins, wallet.Coins); } catch { }
                            try { wallet.RemoveCurrency(CurrencyType.Gems, wallet.Gems); } catch { }
                            try { wallet.SetCurrency(CurrencyType.Coins, 0); } catch { }
                            try { wallet.SetCurrency(CurrencyType.Gems, 0); } catch { }
                            
                            // Clear visual currency bag directly using IL2CPP mapped property/method
                            try
                            {
                                if (wallet._currencyBag != null)
                                {
                                    wallet._currencyBag.Clear();
                                }
                            }
                            catch (Exception ex)
                            {
                                Plugin.Log.LogWarning($"Could not clear visual currencyBag: {ex.Message}");
                            }

                            AddChatMessage("<color=yellow>[Cheat] Wallet cleared.</color>");
                        }
                        else
                        {
                            AddChatMessage("<color=red>[Cheat] Wallet not found on LocalPlayer!</color>");
                        }
                    }
                    catch (Exception ex)
                    {
                        Plugin.Log.LogError($"Error clearing Wallet: {ex}");
                        AddChatMessage($"<color=red>Error: {ex.Message}</color>");
                    }
                }
                GUILayout.EndHorizontal();
            }
            else
            {
                GUILayout.Label("Detected Player: <color=red>None (Load/start game first)</color>", new GUIStyle(GUI.skin.label) { richText = true });
                GUI.enabled = false;
                GUILayout.BeginHorizontal();
                GUILayout.Button("Add 10 Coins");
                GUILayout.Button("Add 10 Gems");
                GUILayout.Button("Clear Money Bag");
                GUILayout.EndHorizontal();
                GUI.enabled = true;
            }

            GUILayout.Space(12);
            GUILayout.Label("<b>Rapid Testing & Simulating Cheats</b>", new GUIStyle(GUI.skin.label) { richText = true });
            GUILayout.Space(4);

            GUILayout.Label("Mock Received Items:");
            GUILayout.BeginHorizontal();
            DrawToggleButton("Stone Technology");
            DrawToggleButton("Iron Technology");
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            DrawToggleButton("Griffin");
            DrawToggleButton("Stable Hermit");
            DrawToggleButton("Bomb Blueprint");
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            DrawToggleButton("Statue of Archery");
            if (GUILayout.Button("Clear All Debug Items"))
            {
                Plugin.debugReceivedItems.Clear();
                Plugin.UpdateFromArchipelago();
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(12);
            GUILayout.Label("Simulate Game Check Events:");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Merchant I-1"))  Plugin.CheckLocation("Island 1 - Merchant Spawn");
            if (GUILayout.Button("Stone Mine I-2"))  Plugin.CheckLocation("Island 2 - Stone Mine");
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Dock Portal I-1")) Plugin.CheckLocation("Island 1 - Dock Portal");
            if (GUILayout.Button("Cliff Portal I-1"))Plugin.CheckLocation("Island 1 - Cliff Portal");
            GUILayout.EndHorizontal();

            GUILayout.Space(16);
            if (GUILayout.Button("Lock Cheats Tab", GUILayout.Width(150)))
            {
                _cheatsUnlocked = false;
                AddChatMessage("<color=yellow>[System] Cheats tab locked.</color>");
            }
        }

        private static void DrawToggleButton(string item)
        {
            bool has = Plugin.debugReceivedItems.Contains(item);
            string label = has ? $"Remove {item}" : $"Add {item}";
            if (GUILayout.Button(label))
            {
                if (has) Plugin.debugReceivedItems.Remove(item);
                else     Plugin.debugReceivedItems.Add(item);
                Plugin.UpdateFromArchipelago();
            }
        }

        private static void DrawItemsTab()
        {
            GUILayout.Label("<b>Archipelago Items List & Actions</b>", new GUIStyle(GUI.skin.label) { richText = true });
            GUILayout.Label("<color=silver>Click 'Hint' to ask the server for this item's location.\nClick 'Mock' to toggle having this item in-game (cheats).</color>", new GUIStyle(GUI.skin.label) { richText = true });
            GUILayout.Space(8);

            int ownedCount = 0;
            foreach (var item in _apItems)
            {
                if (IsItemOwned(item)) ownedCount++;
            }

            GUILayout.BeginHorizontal();
            GUILayout.Label($"<b>Obtained:</b> <color=lime>{ownedCount}</color> / {_apItems.Length}", new GUIStyle(GUI.skin.label) { richText = true });
            _showOwnedOnly = GUILayout.Toggle(_showOwnedOnly, "Show Owned Only");
            GUILayout.EndHorizontal();
            GUILayout.Space(4);

            _itemsScrollPos = GUILayout.BeginScrollView(_itemsScrollPos, GUILayout.Height(280));
            foreach (var item in _apItems)
            {
                bool isOwned = IsItemOwned(item);
                if (_showOwnedOnly && !isOwned) continue;

                GUILayout.BeginHorizontal();
                string displayItem = isOwned ? $"<color=lime>{item}</color>" : $"<color=silver>{item}</color>";
                GUILayout.Label(displayItem, new GUIStyle(GUI.skin.label) { richText = true }, GUILayout.Width(220));
                
                if (GUILayout.Button("Hint", GUILayout.Width(60)))
                {
                    Plugin.SendChatMessage($"!hint {item}");
                }
                
                bool hasMock = Plugin.debugReceivedItems.Contains(item);
                string mockLabel = hasMock ? "<color=red>Remove Mock</color>" : "<color=lime>Add Mock</color>";
                var btnStyle = new GUIStyle(GUI.skin.button) { richText = true };
                if (GUILayout.Button(mockLabel, btnStyle, GUILayout.Width(110)))
                {
                    if (_cheatsUnlocked)
                    {
                        if (hasMock) Plugin.debugReceivedItems.Remove(item);
                        else         Plugin.debugReceivedItems.Add(item);
                        Plugin.UpdateFromArchipelago();
                    }
                }
                
                GUILayout.EndHorizontal();
            }
            GUILayout.EndScrollView();
        }

        public static bool IsHUDChatActive => _hudChatActive;

        private static Texture2D GetBackgroundTexture()
        {
            if (_bgTexture != null) return _bgTexture;
            _bgTexture = new Texture2D(1, 1);
            _bgTexture.SetPixel(0, 0, new Color(0f, 0f, 0f, 0.45f));
            _bgTexture.Apply();
            return _bgTexture;
        }

        public static Font GetGameFont()
        {
            if (_gameFont != null) return _gameFont;
            try
            {
                var fonts = UnityEngine.Resources.FindObjectsOfTypeAll<Font>();
                foreach (var f in fonts)
                {
                    if (f != null && !string.IsNullOrEmpty(f.name) && 
                        (f.name.Contains("df") || f.name.Contains("font") || f.name.Contains("Standard") || f.name.Contains("Game") || f.name.Contains("Pixel") || f.name.Contains("Kingdom")))
                    {
                        _gameFont = f;
                        break;
                    }
                }
                if (_gameFont == null && fonts.Length > 0)
                {
                    _gameFont = fonts[0];
                }
            }
            catch { }
            return _gameFont;
        }

        public static void ActivateHUDChat()
        {
            if (_windowVisible) return;
            _hudChatActive = true;
            _hudChatOpenedFrame = UnityEngine.Time.frameCount;
            _hudChatInput = "";
            _hudLastActivityTime = UnityEngine.Time.unscaledTime;
        }

        public static void DrawHUDChat()
        {
            if (_windowVisible) return;
            if (_chatMessages.Count == 0 && !_hudChatActive) return;

            // Mantém atividade atualizada se o chat estiver ativo digitando
            if (_hudChatActive)
            {
                _hudLastActivityTime = UnityEngine.Time.unscaledTime;
            }

            // Calcula tempo de inatividade para fade-out
            float elapsed = UnityEngine.Time.unscaledTime - _hudLastActivityTime;
            float alpha = 1f;

            if (!_hudChatActive)
            {
                if (elapsed > 10f) return; // Oculta totalmente após 10 segundos
                if (elapsed > 7f)
                {
                    alpha = Mathf.Clamp01(1f - (elapsed - 7f) / 3f); // Fade-out suave entre 7 e 10 segundos
                }
            }

            // Escala dinâmica baseada na altura da tela usando GUI.matrix
            float scale = Mathf.Max(1f, Screen.height / 540f);

            // Salva a matriz e cor originais da GUI
            Matrix4x4 originalMatrix = GUI.matrix;
            Color originalColor = GUI.color;

            // Aplica a matriz de escala (todos os desenhos dentro deste bloco serão redimensionados)
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1f));

            // Aplica opacidade do fade-out
            if (alpha < 1f)
            {
                GUI.color = new Color(originalColor.r, originalColor.g, originalColor.b, originalColor.a * alpha);
            }

            // Coordenadas no espaço virtual (que serão multiplicadas por scale no posicionamento real)
            float xVirt = 15f / scale;
            float yVirt = 50f / scale;
            
            // Tamanho de fonte virtual e alturas virtuais
            int fontVirtualSize = 13; 
            float msgHeight = 18f;
            
            // Altura máxima proporcional a 8 mensagens
            int visibleMsgs = 8;
            int msgsCount = _chatMessages.Count;
            float totalMsgHeight = Mathf.Min(visibleMsgs, Mathf.Max(1, msgsCount)) * msgHeight;
            
            float boxWidth = 350f; 
            float boxHeight = totalMsgHeight + 12f;
            float inputHeight = 22f;

            if (_hudChatActive) 
                boxHeight += inputHeight + 6f;

            var labelStyle = new GUIStyle(GUI.skin.label);
            var font = GetGameFont();
            if (font != null) labelStyle.font = font;
            labelStyle.richText = true;
            labelStyle.wordWrap = true;
            labelStyle.fontSize = fontVirtualSize;

            var boxStyle = new GUIStyle(GUI.skin.box);
            boxStyle.normal.background = GetBackgroundTexture();
            GUI.Box(new Rect(xVirt, yVirt, boxWidth, boxHeight), "", boxStyle);

            // Processa eventos de teclado manualmente para evitar TextField (que causa erros no IL2CPP devido a TextEditor expurgado)
            if (_hudChatActive)
            {
                Event ev = Event.current;
                if (ev != null)
                {
                    // Verifica Ctrl+V (Colar)
                    bool isPaste = (ev.type == EventType.KeyDown && 
                                   ((ev.modifiers & EventModifiers.Control) != 0 || (ev.modifiers & EventModifiers.Command) != 0) && 
                                   ev.keyCode == KeyCode.V);
                    
                    if (isPaste)
                    {
                        string clipboardText = GUIUtility.systemCopyBuffer;
                        if (!string.IsNullOrEmpty(clipboardText))
                        {
                            clipboardText = clipboardText.Replace("\r", "").Replace("\n", "").Replace("\t", "");
                            _hudChatInput += clipboardText;
                        }
                        ev.Use();
                    }
                    else if (ev.type == EventType.KeyDown)
                    {
                        if ((ev.keyCode == KeyCode.Return || ev.keyCode == KeyCode.KeypadEnter) &&
                            UnityEngine.Time.frameCount != _hudChatOpenedFrame)
                        {
                            if (!string.IsNullOrEmpty(_hudChatInput.Trim()))
                            {
                                Plugin.SendChatMessage(_hudChatInput.Trim());
                            }
                            _hudChatInput = "";
                            _hudChatActive = false;
                            _hudChatClosedFrame = UnityEngine.Time.frameCount;
                            _hudLastActivityTime = UnityEngine.Time.unscaledTime; // garante mais 10s visível após fechar
                            ev.Use();
                        }
                        else if (ev.keyCode == KeyCode.Escape)
                        {
                            _hudChatInput = "";
                            _hudChatActive = false;
                            _hudChatClosedFrame = UnityEngine.Time.frameCount;
                            _hudLastActivityTime = UnityEngine.Time.unscaledTime; // garante mais 10s visível após fechar
                            ev.Use();
                        }
                        else if (ev.keyCode == KeyCode.Backspace)
                        {
                            if (_hudChatInput.Length > 0)
                            {
                                _hudChatInput = _hudChatInput.Substring(0, _hudChatInput.Length - 1);
                            }
                            ev.Use();
                        }
                        else if (ev.character != 0)
                        {
                            char c = ev.character;
                            // Aceita caracteres imprimíveis
                            if (c >= ' ' && c != '\r' && c != '\n' && c != '\t')
                            {
                                _hudChatInput += c;
                            }
                            ev.Use();
                        }
                    }
                }
            }

            // Área de Mensagens com ScrollView
            GUILayout.BeginArea(new Rect(xVirt + 7f, yVirt + 5f, boxWidth - 14f, totalMsgHeight));
            
            // Só permitimos scroll no HUD chat se ele estiver ativo (mouse desbloqueado), 
            // caso contrário ele faz auto-scroll automático para o final.
            if (!_hudChatActive)
            {
                _hudScrollPos.y = float.MaxValue;
            }

            _hudScrollPos = GUILayout.BeginScrollView(_hudScrollPos, false, false, GUILayout.Width(boxWidth - 14f), GUILayout.Height(totalMsgHeight));
            foreach (var msg in _chatMessages)
            {
                GUILayout.Label(msg, labelStyle, GUILayout.Height(msgHeight));
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();

            if (_hudChatActive)
            {
                GUILayout.BeginArea(new Rect(xVirt + 7f, yVirt + 7f + totalMsgHeight, boxWidth - 14f, inputHeight));
                GUILayout.BeginHorizontal();
                GUILayout.Label("Chat:", labelStyle, GUILayout.Width(35f));
                
                string cursor = (UnityEngine.Time.unscaledTime % 1f < 0.5f) ? "_" : "";
                string displayInput = _hudChatInput + cursor;
                
                var inputStyle = new GUIStyle(GUI.skin.textField);
                if (font != null) inputStyle.font = font;
                inputStyle.fontSize = fontVirtualSize;
                
                // Desenhamos uma Box estilo TextField para evitar erros de TextEditor no IL2CPP
                GUILayout.Box(displayInput, inputStyle, GUILayout.Width(boxWidth - 55f), GUILayout.Height(inputHeight));
                
                GUILayout.EndHorizontal();
                GUILayout.EndArea();
            }

            // Restaura a matriz e a cor originais
            GUI.matrix = originalMatrix;
            GUI.color = originalColor;
        }
    }
}
