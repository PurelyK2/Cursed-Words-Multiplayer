using HarmonyLib;
using Steamworks;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace Multiplayer;

public class CursedNetworking
{
    #region Public Variables
    private static Callback<LobbyChatMsg_t> _lobbyChatMsgCallback;
    private static Callback<LobbyCreated_t> _lobbyCreatedCallback;
    #endregion

    public static void SetUpNetworking()
    {
        Environment.SetEnvironmentVariable("SteamAppId", "3856460");
        Environment.SetEnvironmentVariable("SteamGameId", "3856460");

        if (!Packsize.Test() || !DllCheck.Test())
        {
            Log.LogError("Steamworks binary mismatch or missing steam_api64.dll.");
            return;
        }

        if (!SteamAPI.Init())
        {
            Log.LogError("SteamAPI.Init() failed. Make sure Steam is running.");
            return;
        }

        Log.LogWarning($"Connected to Steam as {SteamFriends.GetPersonaName()}");

        _lobbyChatMsgCallback = Callback<LobbyChatMsg_t>.Create(OnGetData);
        _lobbyCreatedCallback = Callback<LobbyCreated_t>.Create(OnLobbyCreated);
    }
    
    // Lobby Stuff
    public static void HostLobby()
    {
        SteamMatchmaking.CreateLobby(ELobbyType.k_ELobbyTypePublic, 2);
        Log.LogInfo("Made Lobby for " + SteamFriends.GetPersonaName());
    }
    static void OnLobbyCreated(LobbyCreated_t callback)
    {
        if(callback.m_eResult != EResult.k_EResultOK)
        {
            Log.LogWarning("Failed To Make Lobby");
        }

        Log.LogInfo("Lobby Created");
        TestLobbyCreation();
    }

    // RPC Stuff
    public static void SendRpcCall(string methodName, object[] parameters)
    {
        byte[] payload = Encoding.UTF8.GetBytes($"RPC|{methodName}|{string.Join("|", parameters.Select(p => p.ToString()))}");
        SteamMatchmaking.SendLobbyChatMsg(LobbyData.lobbyId, payload, payload.Length);
    }
    static void OnGetData(LobbyChatMsg_t callback)
    {
        byte[] buffer = new byte[4096];

        int bytesRead = SteamMatchmaking.GetLobbyChatEntry(
            (CSteamID)callback.m_ulSteamIDLobby,
            (int)callback.m_iChatID,
            out CSteamID senderId,
            buffer,
            buffer.Length,
            out EChatEntryType chatEntryType
        );

        if (bytesRead > 0)
        {
            string message = Encoding.UTF8.GetString(buffer, 0, bytesRead).TrimEnd('\0');
            string dataType = message.Substring(0, message.IndexOf('|'));
            message = message.Substring(message.IndexOf('|') + 1);

            switch(dataType)
            {
                case "STRING":
                    break;
                case "RPC":
                    string[] arguments = message.Split('|');
                    if (uint.TryParse(arguments[0], out uint rpcInt))
                    {
                        // Get all methods
                        foreach (Type type in Assembly.GetExecutingAssembly().GetTypes())
                        {
                            foreach (MethodInfo method in type.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
                            {
                                var attr = method.GetCustomAttribute<CustomRpcAttribute>();
                                if (attr == null) continue;

                                arguments = arguments.Where(s => Array.IndexOf(arguments, s) > 0).ToArray();
                                method.Invoke(RpcManager.RegisteredRpcs[rpcInt], arguments);
                            }
                        }
                    }
                    else
                    {
                        Log.LogWarning("Failed To Parce RPC: " + message);
                    }
                    break;
                case "CHAR":
                    Character character = null;
                    foreach(Type charType in Character.GetAllCharacters())
                    {
                        if(charType.ToString() == message)
                        {
                            character = (Character)Activator.CreateInstance(charType);
                        }
                    }

                    if(character == null)
                    {
                        Log.LogWarning("Failed To Parce Character: " + message);
                    }
                    break;
                default:
                    Log.LogWarning("Unknown Data Type: " + dataType);
                    break;
            }
        }
    }
    
    [CustomRpcAttribute((uint)MultiplayerRPCs.Test)]
    public static void TestLobbyCreation()
    {
        Log.LogInfo("Test");
    }
}
