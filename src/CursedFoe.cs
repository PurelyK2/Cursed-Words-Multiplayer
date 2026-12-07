using HarmonyLib;
using Steamworks;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

namespace Multiplayer;

public static class CursedFoe
{
    // Put character sprite instead of boss sprite, have it there every time
    [HarmonyPatch(typeof(EncounterController), "Start")]
    public static class Start
    {
        public static void Postfix(ref EncounterSummaryDisplayController ____encounterSummaryDisplayController, ref ScorePacket ____totalTarget, ref ScorePacket ____remainingTarget, ref RectTransform ____leftPanelRT)
        {
            if (LobbyData.lobbyId == CSteamID.Nil) return;

            BossModifier thisBoss = FoeBosses.BossFromCharacter(LobbyData.GetOther()?.character ?? CursedData.LocalPlayer().character);
            thisBoss.SetFloorAdjustedModification(GameStatics.GetPlayer().CurrentRunProgress.GetStage() - 1, false);

            ____encounterSummaryDisplayController.ShowBoss(thisBoss);
            ____totalTarget = GameStatics.GetPlayer().CurrentRunProgress.GetCurrentEncounterTarget();
            ____remainingTarget = ____totalTarget;
            ____encounterSummaryDisplayController.SetInitialDisplayedTargetValue(____totalTarget);
            List<Image> leftImages = ____leftPanelRT.GetComponentsInChildren<Image>().ToList();

            Log.LogDebug(string.Join("\n", leftImages));

            if (leftImages.Count == 0) return;

            RectTransform leftRect = leftImages.FirstOrDefault(i => i.gameObject.name == "AnimatedEnemy").GetComponent<RectTransform>();

            if (thisBoss is MultiplayerBoss multiBoss && multiBoss.useBaseBossSprites) return;

            leftRect.localScale = new Vector3(leftRect.localScale.x * -1f, leftRect.localScale.y, leftRect.localScale.z);
        }
    }

    // Make All Bosses The Foe As A Boss (Use Custom Bosses For All)
    [HarmonyPatch(typeof(RunProgress), "GetRandomBossDrafts")]
    public static class DraftBosses
    {
        public static void Postfix(ref List<BossDraft> ___BossDrafts)
        {
            List<BossDraft> bossDrafts = new List<BossDraft>();

            int i;
            for (i = 0; i < 5; i++)
            {
                BossDraft thisDraft = new BossDraft();

                thisDraft.AvailableBosses = new List<BossModifier>() { FoeBosses.BossFromCharacter(LobbyData.GetOther()?.character ?? CursedData.LocalPlayer().character) };
                thisDraft.AvailableBosses.Add(thisDraft.AvailableBosses[0]);

                thisDraft.AvailableBosses[0].SetFloorAdjustedModification(i, false);
                thisDraft.AvailableBosses[1].SetFloorAdjustedModification(i, false);

                bossDrafts.Add(thisDraft);
            }

            ___BossDrafts = bossDrafts;
        }
    }
}
