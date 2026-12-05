using HarmonyLib;
using Steamworks;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace Multiplayer;

public class CursedData
{
    public static int MaxHealth = 3;

    //Constant In A Lobby
    public string name = "";
    public bool isHost = false;
    public bool isSpectating = false;
    public bool amOwner = false;

    //Things That Change Between Rounds
    public Character character = new WetDennis();

    //Things That Will Frequently Change
    public ScorePacket score = new ScorePacket(0);
    public int health = 3;
    public bool inBoss = false;

    public override string ToString()
    {
        string playerType = isHost ? "Host" : (isSpectating ? "Spectator" : "Other");

        return name + ":" + playerType + ":" + character.GetType().ToString();
    }

    public static CursedData LocalPlayer()
    {
        CursedData data = LobbyData.playerInfos.FirstOrDefault(p => p.data.amOwner).data;

        if (data == null) Log.LogError("Error: Local Player Is Null");

        return data;
    }
}

public static class LobbyData
{
    public static CSteamID lobbyId;
    public static List<ChallengeRun> challenges;
    public static int crownLevel;
    public static List<(string name, CursedData data)> playerInfos = new List<(string, CursedData)>();

    public static void WhipeAllData()
    {
        playerInfos = new List<(string, CursedData)>();
        challenges = new List<ChallengeRun>();
    }

    // This Cursed Data Functions
    public static void AddToLobby(this CursedData data)
    {
        playerInfos.Add((data.name, data));
    }
    public static void Remove(this CursedData data)
    {
        playerInfos.RemoveAll(p => p.data.name == data.name);
    }

    public static CursedData ToCursedData(this string dataString)
    {
        string[] stringDatas = dataString.Split(':');

        CursedData data = new CursedData();

        data.name = stringDatas[0];
        data.isHost = stringDatas[1] == "Host";
        data.isSpectating = stringDatas[1] == "Spectator";
        data.amOwner = stringDatas[0] == SteamFriends.GetPersonaName();
        data.character = (Character)System.Activator.CreateInstance(Character.GetAllCharacters().FirstOrDefault(c => c.ToString() == stringDatas[2]));
        
        return data;
    }
    public static CursedData GetOther()
    {
        return playerInfos.FirstOrDefault(p => !p.data.amOwner && !p.data.isSpectating).data;
    }
}

//=========================PATCHES FOR DATA============================
    //Pre-Game
[HarmonyPatch(typeof(CharacterSelectController), "CharacterTileButtonCallback")]
public static class AssignCursedDataCharacter
{
    public static void Postfix(ref Character ____activeCharacter, ref int ____crownIndex)
    {
        CursedData myData = CursedData.LocalPlayer();

        RpcCalls.ChangeCharacter(myData?.name ?? SteamFriends.GetPersonaName(), ____activeCharacter.GetType().ToString());

        if (myData != null && myData.isHost)
        {
            RpcCalls.ChangeAscension((____crownIndex + 1).ToString());
        }
    }
}

[HarmonyPatch(typeof(CharacterSelectController), "ArrowButtonCallback")]
public static class AssignCursedData
{
    public static void Postfix(ref int ____crownIndex)
    {
        CursedData myData = CursedData.LocalPlayer();

        if (myData != null && myData.isHost)
        {
            RpcCalls.ChangeAscension((____crownIndex + 1).ToString());
        }
    }
}

//Mid-Game
[HarmonyPatch(typeof(ScoreCalculation), "GetScoreFromScoreCalcInfo")]
public static class SendMyScore
{
    public static void Postfix(ref ScorePacket __result)
    {
        CursedData myData = CursedData.LocalPlayer();

        if (myData != null)
        {
            RpcCalls.UpdateScore(myData.name, (__result.Score).ToString());
        }
    }
}
[HarmonyPatch(typeof(TransitionController), "TransitionToNewScene")]
public static class ZeroMyScore
{
    public static void Postfix(string sceneString)
    {
        CursedData myData = CursedData.LocalPlayer();

        if (myData != null)
        {
            RpcCalls.UpdateScore(myData.name, 0.ToString());

            if(sceneString == SceneNames.BossDraftSceneName)
            {
                RpcCalls.EnterBoss(myData.name);
            }
            else if(sceneString == SceneNames.BossRewardSceneName)
            {
                RpcCalls.ExitBoss(myData.name);
            }
        }
    }
}