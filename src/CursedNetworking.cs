using HarmonyLib;
using JetBrains.Annotations;
using Steamworks;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;
using TMPro;
using UnityEngine;

namespace Multiplayer;

public class CursedNetworking
{
    private static Callback<LobbyChatMsg_t> _lobbyChatMsgCallback;
    private static CallResult<LobbyCreated_t> _lobbyCreatedCallResult;
    private static Callback<LobbyMatchList_t> _lobbyMatchListCallback;
    static List<CSteamID> listOfLobbies = new List<CSteamID>();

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
        _lobbyCreatedCallResult = CallResult<LobbyCreated_t>.Create(OnLobbyCreated);
        _lobbyMatchListCallback = Callback<LobbyMatchList_t>.Create(OnLobbyMatchList);
    }
    
    // Lobby Stuff
    public static void HostLobby()
    {
        SteamAPICall_t apiCall = SteamMatchmaking.CreateLobby(ELobbyType.k_ELobbyTypePublic, 2);
        _lobbyCreatedCallResult.Set(apiCall);
        Log.LogInfo("Made Lobby for " + SteamFriends.GetPersonaName());
        CursedUI.lobbyIDObj.GetComponent<TextMeshProUGUI>().text = "Creating Lobby...";
    }
    static void OnLobbyCreated(LobbyCreated_t callback, bool ioFailure)
    {
        if(callback.m_eResult != EResult.k_EResultOK || ioFailure)
        {
            Log.LogWarning("Failed To Make Lobby");
        }

        LobbyData.lobbyId = new CSteamID(callback.m_ulSteamIDLobby);

        Log.LogInfo("Lobby Created: " + callback.m_ulSteamIDLobby);
        RpcCalls.JoinLobby(SteamFriends.GetPersonaName(), "Host");
        string lobbyCode = callback.m_ulSteamIDLobby.ToString().Substring(callback.m_ulSteamIDLobby.ToString().Length - 5);
        Log.LogWarning(lobbyCode);
        SteamMatchmaking.SetLobbyData(new CSteamID(callback.m_ulSteamIDLobby), "Lobby Code", lobbyCode.Trim());
        CursedUI.lobbyIDObj.GetComponent<TextMeshProUGUI>().text = lobbyCode.Trim();
    }
    static void OnLobbyMatchList(LobbyMatchList_t callback)
    {
        listOfLobbies.Clear();


        for (int i = 0; i < callback.m_nLobbiesMatching; i++)
        {
            CSteamID tempLobbyID = SteamMatchmaking.GetLobbyByIndex(i);
            listOfLobbies.Add(tempLobbyID);
        }

        Log.LogWarning(string.Join("\n", listOfLobbies));

        string inputLobbyCode = CursedUI.inputFieldTextObj.GetComponent<TextMeshProUGUI>().text.Trim();
        foreach (var lobby in listOfLobbies)
        {
            ulong thisLobbyID = lobby.m_SteamID;
            if ((thisLobbyID % 100000).ToString("D5") == inputLobbyCode)
            {
                Log.LogInfo("Found Lobby");
                SteamMatchmaking.JoinLobby(lobby);

                return;
            }
            else if (inputLobbyCode == "" && SteamMatchmaking.GetNumLobbyMembers(lobby) == 1)
            {
                SteamMatchmaking.JoinLobby(lobby);
                return;
            }
        }
        if (inputLobbyCode == "")
            CursedUI.lobbyIDObj.GetComponent<TextMeshProUGUI>().text = "NO LOBBY FOUND";
        else
            CursedUI.lobbyIDObj.GetComponent<TextMeshProUGUI>().text = "LOBBY NOT FOUND";
    }
    public static void TryJoinLobby()
    {
        SteamMatchmaking.AddRequestLobbyListResultCountFilter(100);
        SteamAPICall_t lobbyRequest = SteamMatchmaking.RequestLobbyList();
        CursedUI.lobbyIDObj.GetComponent<TextMeshProUGUI>().text = "Searching...";

        CursedUI.HideAllUI();

        CursedUI.hideLobbyButtonObj.RecursiveSetActive(true);
        CursedUI.lobbyMenuObj.SetActive(true);
        CursedUI.scrollViewObj.SetActive(true);
        CursedUI.lobbyIDBackgroundObj.RecursiveSetActive(true);
        CursedUI.lobbyIDObj.SetActive(true);
        CursedUI.backButtonObj.SetActive(true);
    }

    // RPC Stuff
    public static void SendRpcCall(uint rpcInt, object[] parameters)
    {
        byte[] payload = Encoding.UTF8.GetBytes($"RPC|{rpcInt + (parameters.Count() > 0 ? "|" : "") + string.Join("|", parameters.Select(p => p.ToString()))}");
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
                case "RPC":
                    string[] arguments = message.Split('|');
                    if (uint.TryParse(arguments[0], out uint rpcInt))
                    {
                        arguments = arguments.Where(s => Array.IndexOf(arguments, s) > 0).ToArray();
                        RpcManager.doingRPC = true;
                        RpcManager.RegisteredRpcs[rpcInt].Invoke(null, arguments);
                        RpcManager.doingRPC = false;
                    }
                    else
                    {
                        Log.LogWarning("Failed To Parce RPC: " + message);
                    }
                    break;
                default:
                    Log.LogWarning("Unknown Data Type: " + dataType);
                    break;
            }
        }
    }

    // Other
    public static void CheckEndGame()
    {
        if (!LobbyData.playerInfos.Any(p => p.data.amOwner)) return;

        if (!(CursedData.LocalPlayer()?.isHost ?? false)) return;

        foreach (CursedData data in LobbyData.playerInfos.Select(p => p.data))
        {
            if(data.health <= 0)
            {
                RpcCalls.EndGame(LobbyData.playerInfos.FirstOrDefault(p => p.data != data && !p.data.isSpectating).data?.name ?? LobbyData.playerInfos[0].name);
            }
        }
    }
}

//=============================================HARMONY PATCHES===================================================

[HarmonyPatch(typeof(CharacterSelectController), "SelectCharacterButtonCallback")]
public static class OnlyHostStartsGame
{
    public static bool Prefix()
    {
        if(LobbyData.lobbyId != CSteamID.Nil)
        {
            CursedData myData = LobbyData.playerInfos.FirstOrDefault(p => p.data.amOwner).data;

            if(myData != null && myData.isHost)
            {
                CursedData hostData = LobbyData.playerInfos.FirstOrDefault(p => p.data.isHost).data;
                CursedData otherData = LobbyData.playerInfos.FirstOrDefault(p => (!p.data.isHost && !p.data.isSpectating) || true).data;

                if (LobbyData.crownLevel == 0) LobbyData.crownLevel = 1;

                if (hostData == null)
                {
                    Log.LogWarning("Error: No Host");
                    return true;
                }
                if (otherData == null)
                {
                    Log.LogWarning("Error: Other Player Doesn't Exist");
                    return true;
                }

                RpcCalls.StartGame(hostData.ToString(), otherData.ToString(), LobbyData.crownLevel.ToString());

                return false;
            }

            return false;
        }

        return true;
    }
}
