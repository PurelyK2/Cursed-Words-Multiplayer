using Steamworks;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace Multiplayer;

[AttributeUsage(AttributeTargets.Method, Inherited = false, AllowMultiple = false)]
public class CursedRPCs : Attribute
{
    public uint RpcId { get; }

    public CursedRPCs(uint rpcId)
    {
        RpcId = rpcId;
    }
}


//REMINDER: All Parameters MUST Be Strings!
public enum MultiplayerRPCs
{
    JoinLobby,
    LeaveLobby,
    SetHost,
    StartGame,
    ChangeCharacter,
    ChangeAscension,
    UpdateScore,
    EnterBoss,
    ExitBoss,
    SetHealth,
    RequestPlayer,
    SharePlayer,
    EndGame
}

public static class RpcCalls
{
    // Lobby
    [CursedRPCs((uint)MultiplayerRPCs.JoinLobby)]
    public static void JoinLobby(string name, string playerType)
    {
        CursedData newData = new CursedData();
        newData.name = name;
        newData.isHost = playerType == "Host";
        newData.isSpectating = playerType == "Spectator";
        newData.amOwner = name == SteamFriends.GetPersonaName();

        newData.AddToLobby();
        Log.LogInfo("Added " + name + " To The Lobby");

        if (newData.isHost)
        {
            CursedUI.startGameButtonObj.RecursiveSetActive(CursedUI.lobbyIDBackgroundObj.activeSelf);
        }
    }

    [CursedRPCs((uint)MultiplayerRPCs.LeaveLobby)]
    public static void LeaveLobby(string name, string playerType)
    {
        CursedData playerData = LobbyData.playerInfos.FirstOrDefault(p => p.name == name).data;

        if (playerData == null)
        {
            Log.LogError("Failed To Find Player " + name);
            return;
        }

        Log.LogInfo(name + " Has Left The Lobby");
        playerData.Remove();

        if (playerData.amOwner)
        {
            SetHost(LobbyData.playerInfos.FirstOrDefault(p => p.data.isSpectating = false).data?.name);

            SteamMatchmaking.LeaveLobby(LobbyData.lobbyId);
            LobbyData.lobbyId = CSteamID.Nil;
            Log.LogInfo("Leaving Lobby");
        }
    }

    [CursedRPCs((uint)MultiplayerRPCs.SetHost)]
    public static void SetHost(string playerName)
    {
        CursedData playerData = LobbyData.playerInfos.FirstOrDefault(p => p.name == playerName).data;

        if (playerData == null)
        {
            Log.LogError("Failed To Find New Host " + playerName);
            return;
        }

        playerData.isHost = true;

        if (playerData.amOwner)
        {
            Log.LogInfo("You Are Now Host");
        }
    }

    // Pre-Game
    [CursedRPCs((uint)MultiplayerRPCs.StartGame)]
    public static void StartGame(string HostData, string OtherData, string crownLevel)
    {
        BonesBoss.number = 0;

        int.TryParse(crownLevel, out int level);

        if (level == 0) return;

        CursedData hostData = HostData.ToCursedData();
        CursedData otherData = OtherData.ToCursedData();

        if (!LobbyData.playerInfos.Any(d => d.name == hostData.name)) hostData.AddToLobby();
        if (!LobbyData.playerInfos.Any(d => d.name == otherData.name)) otherData.AddToLobby();

        CursedData myData = LobbyData.playerInfos.FirstOrDefault(p => p.data.amOwner).data;

        if (myData == null)
        {
            Log.LogWarning("Error: Can't Find Own Player's Data");

            return;
        }

        Character myCharacter = myData.character ?? new WetDennis();

        Log.LogWarning(myCharacter.GetName());

        Player player = new Player();
        player.SetCharacter(myCharacter);

        GameStatics.LastChosenCharacter = myCharacter.GetType();

        RunProgress currentRunProgress = player.CurrentRunProgress;
        currentRunProgress.ActiveChallenges.Add(new MultiplayerChallenge());
        currentRunProgress.GetRandomBossDrafts();
        currentRunProgress.GetArchetypeExcludedItemTypes(player.MyCharacter.GetType());
        player.PopulateInventoryFromChallenge();

        currentRunProgress.Ascension = (AscensionLevel)(level - 1);

        if (currentRunProgress.Ascension >= AscensionLevel.LockedStampSlots)
        {
            for (int i = 0; i < 2; i++)
            {
                Item item = (Item)Activator.CreateInstance(typeof(StampPadlock));
                player.AddItemToInventory(item);
            }
        }
        if (currentRunProgress.Ascension >= AscensionLevel.LockedStickerSlots)
        {
            for (int j = 0; j < 2; j++)
            {
                Item item2 = (Item)Activator.CreateInstance(typeof(StickerPadlock));
                player.AddItemToInventory(item2);
            }
        }

        player.CurrentRunProgress.CurrentStage = 1;
        player.CurrentRunProgress.CurrentNodeType = NodeType.EncounterFirst;

        GameStatics.SetPlayer(player);
        GameStatics.SetCharacterSelectDefaultAscension(myCharacter.GetType(), currentRunProgress.Ascension);

        MusicController.OnLeaveMenuToBeginRun();
        AtmosController.OnMenuExit();
        GameObject.FindFirstObjectByType<TransitionController>().TransitionToNewScene(SceneNames.EncounterSceneName);

        if(hostData.amOwner)
        {
            foreach(CursedData data in LobbyData.playerInfos.Select(p => p.data))
            {
                SetHealth(data.name, CursedData.MaxHealth.ToString());
            }
        }
    }

    [CursedRPCs((uint)MultiplayerRPCs.ChangeCharacter)]
    public static void ChangeCharacter(string playerName, string charType)
    {
        Character newCharacter = (Character)Activator.CreateInstance(Character.GetAllCharacters().FirstOrDefault(c => c.ToString() == charType));

        if (newCharacter == null)
        {
            Log.LogError("Error: Invalid Character");
            return;
        }

        CursedData playerData = LobbyData.playerInfos.FirstOrDefault(p => p.name == playerName).data;

        if (playerData == null)
        {
            RequestPlayer(playerName);
            return;
        }

        playerData.character = newCharacter;
        Log.LogInfo($"Changed {playerName}'s Character To {newCharacter.GetName()}");
    }

    [CursedRPCs((uint)MultiplayerRPCs.ChangeAscension)]
    public static void ChangeAscension(string newAscension)
    {
        int.TryParse(newAscension, out int ascension);

        if (ascension > 0)
        {
            LobbyData.crownLevel = ascension;
            Log.LogWarning("Changed Ascension to " + (ascension - 1));
        }
        else
        {
            Log.LogWarning("Failed To Parse Ascension");
        }
    }

    // Mid-Game
    [CursedRPCs((uint)MultiplayerRPCs.UpdateScore)]
    public static void UpdateScore(string player, string score)
    {
        ScorePacket scorePacket = new ScorePacket(long.Parse(score));

        CursedData playerData = LobbyData.playerInfos.FirstOrDefault(p => p.data.name == player).data;

        if(playerData == null)
        {
            Log.LogError("Error: Couldn't Find Player To Update Score For");
            return;
        }

        playerData.score = scorePacket;
        Log.LogInfo($"Updated {player}'s score to {scorePacket.Score}");
    }

    [CursedRPCs((uint)MultiplayerRPCs.EnterBoss)]
    public static void EnterBoss(string player)
    {
        CursedData playerData = LobbyData.playerInfos.FirstOrDefault(p => p.data.name == player).data;

        if (playerData == null)
        {
            Log.LogError("Failed To Get Player For Enter Boss Data");
            return;
        }

        Log.LogInfo(player + " Has Entered The Boss");
        playerData.inBoss = true;
    }

    [CursedRPCs((uint)MultiplayerRPCs.ExitBoss)]
    public static void ExitBoss(string player)
    {
        CursedData playerData = LobbyData.playerInfos.FirstOrDefault(p => p.data.name == player).data;

        if (playerData == null)
        {
            Log.LogError("Failed To Get Player For Exit Boss Data");
            return;
        }

        Log.LogInfo(player + " Has Left The Boss");
        playerData.inBoss = false;
    }

    [CursedRPCs((uint)MultiplayerRPCs.SetHealth)]
    public static void SetHealth(string player, string health)
    {
        CursedData playerData = LobbyData.playerInfos.FirstOrDefault(p => p.data.name == player).data;

        if (playerData == null)
        {
            RequestPlayer(player);
            return;
        }

        playerData.health = int.Parse(health);
        Log.LogInfo(player + "'s Health Has Been Set To " + int.Parse(health));
    }

    [CursedRPCs((uint)MultiplayerRPCs.RequestPlayer)]
    public static void RequestPlayer(string player)
    {
        if (!CursedData.LocalPlayer().isHost) return;

        SharePlayer(LobbyData.playerInfos.FirstOrDefault(p => p.data.name == player).data?.ToString());
    }

    [CursedRPCs((uint)MultiplayerRPCs.SharePlayer)]
    public static void SharePlayer(string playerData)
    {
        CursedData data = playerData.ToCursedData();

        Log.LogInfo("Received Player: " + playerData);
        data.AddToLobby();
    }
    
    [CursedRPCs((uint)MultiplayerRPCs.EndGame)] // MAKE ONLY CALL-ABLE BY HOST!
    public static void EndGame(string winner)
    {
        Log.LogInfo("Trying To End Game");

        EncounterController encounterController = GameObject.FindFirstObjectByType<EncounterController>();

        if (encounterController != null)
        {
            if (winner != CursedData.LocalPlayer().name)
                encounterController.DevFailEncounter();
            else
                encounterController.DevWinGame();

            Log.LogInfo("Successfully Ended Game");
        }
    }
}