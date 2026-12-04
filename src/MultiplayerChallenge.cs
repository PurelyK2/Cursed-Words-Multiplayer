using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Multiplayer;

public class MultiplayerChallenge : ChallengeRun
{
    public MultiplayerChallenge()
    {
        this.ChallengeName = "Multiplayer";
        this.Description = "Fight Your Foe. Get The Higher Score To Win!";
        this.EliteQuest = false;
    }
}

[HarmonyPatch(typeof(SaveManager), "SetChallengeComplete", new System.Type[] { typeof(Type) } )]
public static class MultiplayerIsNeverOver
{
    public static bool Prefix(Type challengeType)
    {
        if(challengeType == typeof(MultiplayerChallenge))
        {
            return false;
        }

        return true;
    }
}