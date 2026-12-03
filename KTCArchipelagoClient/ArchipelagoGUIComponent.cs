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
        private bool overlayWasActive;
        private bool savedCursorVisible;
        private CursorLockMode savedCursorLockState;
        private bool savedForceVisibleCursor;

        public void Update()
        {
            // F11 toggles GUI overlay globally, including in the main menu!
            if (Input.GetKeyDown(KeyCode.F11))
            {
                ArchipelagoGUIRenderer.ToggleVisibility();
            }

            // Enter key toggles HUD chat if main F11 menu is closed
            bool isPlaying = Managers.Inst != null && Managers.Inst.game != null && Managers.Inst.game.state == Game.State.Playing;
            if (isPlaying && !ArchipelagoGUIRenderer.IsWindowVisible && !ArchipelagoGUIRenderer.IsHUDChatActive && Input.GetKeyDown(KeyCode.Return))
            {
                ArchipelagoGUIRenderer.ActivateHUDChat();
            }

            // Tick GUI state
            ArchipelagoGUIRenderer.Tick();

            bool overlayActive = ArchipelagoGUIRenderer.IsVisible;
            if (overlayActive && !overlayWasActive)
            {
                savedCursorVisible = Cursor.visible;
                savedCursorLockState = Cursor.lockState;
                savedForceVisibleCursor = CursorSystem.InstExists && CursorSystem.Inst.forceVisibleCursor;
            }

            // Force mouse visibility and unlock if GUI is visible
            if (overlayActive)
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
                if (overlayWasActive)
                {
                    Cursor.visible = savedCursorVisible;
                    Cursor.lockState = savedCursorLockState;
                }
                if (CursorSystem.InstExists && CursorSystem.Inst.forceVisibleCursor != savedForceVisibleCursor)
                {
                    try
                    {
                        CursorSystem.Inst.SetForceVisibleCursor(savedForceVisibleCursor);
                    }
                    catch (Exception ex)
                    {
                        Plugin.Log.LogError($"Error setting force visible cursor to false: {ex}");
                    }
                }
            }
            overlayWasActive = overlayActive;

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
            if (Camera.current != null && (Camera.main == null || Camera.current != Camera.main)) return;
            Plugin.DrawBanner();
            ArchipelagoGUIRenderer.OnGUI();
            ArchipelagoGUIRenderer.DrawHUDChat();
        }
    }
}


