using Steamworks;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Multiplayer;

public class CursedData
{
    //Constant In A Lobby
    public string name = "";
    public int playerId = -1;
    public bool isHost = false;
    public bool isSpectating = false;

    //Things That Change Between Rounds
    public Character character;
    public bool isReady = false;

    //Things That Will Frequently Change
    public long score;
    public int health;
    public bool inBoss;
}

public static class LobbyData
{
    public static CSteamID lobbyId;
    public static List<ChallengeRun> challenges;
    public static int lobbyCode = -1;
    public static List<(string name, CursedData data)> playerInfos = new List<(string, CursedData)>();

    public static void WhipeAllData()
    {
        playerInfos = new List<(string, CursedData)>();
        challenges = new List<ChallengeRun>();
        lobbyCode = -1;
    }

    // This Cursed Data Functions
    public static void AddToLobby(this CursedData data)
    {
        playerInfos.Add((data.name, data));
    }
    public static void Set(this CursedData data)
    {
        playerInfos.RemoveAll(p => p.data.name == data.name);
        data.AddToLobby();
    }
    public static void Remove(this CursedData data)
    {
        playerInfos.RemoveAll(p => p.data.name == data.name);
    }
}