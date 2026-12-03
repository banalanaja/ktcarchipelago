using System;
using UnityEngine;
using BepInEx.Unity.IL2CPP;

namespace KTCArchipelagoClient
{
    public class ArchipelagoGUIComponent : MonoBehaviour
    {
        public ArchipelagoGUIComponent(IntPtr ptr) : base(ptr) { }

        public void Awake()
        {
            Plugin.Log.LogInfo("ArchipelagoGUIComponent Awake");
        }

        private float autoLoadTimer = 1.5f;
        private bool autoLoadAttempted = false;

        public void Update()
        {
            // F11 toggles GUI overlay globally, including in the main menu!
            if (Input.GetKeyDown(KeyCode.F11))
            {
                ArchipelagoGUIRenderer.ToggleVisibility();
            }

            // Enter key toggles HUD chat if main F11 menu is closed
            if (!ArchipelagoGUIRenderer.IsWindowVisible && !ArchipelagoGUIRenderer.IsHUDChatActive && Input.GetKeyDown(KeyCode.Return))
            {
                ArchipelagoGUIRenderer.ActivateHUDChat();
            }

            // Tick GUI state
            ArchipelagoGUIRenderer.Tick();

            // Force mouse visibility and unlock if GUI is visible
            if (ArchipelagoGUIRenderer.IsVisible)
            {
                Cursor.visible = true;
                Cursor.lockState = CursorLockMode.None;
                if (CursorSystem.InstExists && !CursorSystem.Inst.forceVisibleCursor)
                {
                    try
                    {
                        CursorSystem.Inst.SetForceVisibleCursor(true);
                    }
                    catch (Exception ex)
                    {
                        Plugin.Log.LogError($"Error setting force visible cursor to true: {ex}");
                    }
                }
            }
            else
            {
                if (CursorSystem.InstExists && CursorSystem.Inst.forceVisibleCursor)
                {
                    try
                    {
                        CursorSystem.Inst.SetForceVisibleCursor(false);
                    }
                    catch (Exception ex)
                    {
                        Plugin.Log.LogError($"Error setting force visible cursor to false: {ex}");
                    }
                }
            }

            // Auto-load logic - only count down when game is fully in Menu state
            if (Plugin.ConfigAutoLoadSave != null && Plugin.ConfigAutoLoadSave.Value && !autoLoadAttempted)
            {
                if (Managers.Inst != null && Managers.Inst.game != null && Managers.Inst.game.state == Game.State.Menu)
                {
                    autoLoadTimer -= Time.deltaTime;
                    if (autoLoadTimer <= 0f)
                    {
                        autoLoadAttempted = true;
                        Plugin.Log.LogInfo($"[AutoLoad] Auto-loading save slot {Plugin.ConfigAutoLoadSlot.Value}...");
                        try
                        {
                            Managers.Inst.game.ForceLoadSlot(Plugin.ConfigAutoLoadSlot.Value);
                        }
                        catch (Exception ex)
                        {
                            Plugin.Log.LogError($"[AutoLoad] Error calling ForceLoadSlot: {ex}");
                        }
                    }
                }
            }
        }

        public void OnGUI()
        {
            Plugin.DrawBanner();
            ArchipelagoGUIRenderer.OnGUI();
            ArchipelagoGUIRenderer.DrawHUDChat();
        }
    }
}


