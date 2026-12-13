global using static Multiplayer.Plugin;
global using static Multiplayer.Plugin.CoroutineHost;
global using Random = UnityEngine.Random;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using Steamworks;
using System.Reflection;
using UnityEngine;

namespace Multiplayer;

/*
 To Do:
- Make DLC Bosses
- Make Bosses Last All Grids
- Make Bosses Look Like They Win Or Lose Based On Who Won
- Make Bosses Wait For The Other Player And End At The Same Time
- Make Win/Loss Work Properly
- Make Wins And Losses Look Right On The End Game Summary Screen
- Make Other Players In Lobby Visible To Host And Other Players
- Remove Exit Game/Restart Button (Or Disable It)
- Remove Puzzle Grid If In Lobby
- Make Everything ONLY work if you're in a lobby
- Make Mod/DLC comparison checks
 */

[BepInPlugin("Purely_K2.Multiplayer", "Multiplayer Mod", "0.1.0")]
public class Plugin : BaseUnityPlugin
{
    #region Coroutine Host
    public class CoroutineHost : MonoBehaviour { }
    private static CoroutineHost _host;
    public static CoroutineHost Host
    {
        get
        {
            if (_host == null)
            {
                GameObject hostObj = new GameObject("StaticCoroutineHost");
                hostObj.hideFlags = HideFlags.HideAndDontSave;
                GameObject.DontDestroyOnLoad(hostObj);
                _host = hostObj.AddComponent<CoroutineHost>();
            }
            return _host;
        }
    }
    #endregion

    public static Plugin Instance;
    public static ManualLogSource Log => Instance.Logger;

    void Awake()
    {
        Instance = this;

        var harmony = new Harmony("Purely_K2.Sandbox");

        try
        {
            harmony.PatchAll();
            RpcManager.Initialize(harmony, Assembly.GetExecutingAssembly());
        }
        catch (System.Exception e)
        {
            Log.LogFatal(e);
        }

        try
        {
            CursedNetworking.SetUpNetworking();
            CursedUI.Awake();
        }
        catch (System.Exception e)
        {
            Log.LogFatal(e);
        }
    }
    void Update()
    {
        SteamAPI.RunCallbacks();

        CursedNetworking.CheckEndGame();
    }
}