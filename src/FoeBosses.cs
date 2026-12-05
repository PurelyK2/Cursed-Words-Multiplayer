using HarmonyLib;
using nickeltin.SDF.Runtime;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace Multiplayer;

public static class FoeBosses
{
    public static List<MultiplayerBoss> multiplayerBosses = new List<MultiplayerBoss>()
    {
        new RodmanBoss()
    };

    public static BossModifier BossFromCharacter(Character thisCharacter)
    {
        return (multiplayerBosses.FirstOrDefault(b => b.referenceCharacter.GetType() == thisCharacter.GetType()) as BossModifier) ?? new SandySaguaroBoss();
    }
}

public abstract class MultiplayerBoss : BossModifier
{
    public Character referenceCharacter;
    string Description;

    public MultiplayerBoss(string name, string description, Color uiColor, Type referenceCharacterType)
    {
        referenceCharacter = (Character)Activator.CreateInstance(referenceCharacterType);
        Description = description;
    }
    public override string GetDescription()
    {
        return Description;
    }
    public override Sprite GetBossSprite()
    {
        Sprite sprite = referenceCharacter.GetCharacterSprite();

        return referenceCharacter.GetCharacterSprite();
    }
    public override SDFSpriteMetadataAsset GetBossSDFSprite()
    {
        return referenceCharacter.GetCharacterSDFSprite();
    }
    public override Sprite GetBossTokenSprite()
    {
        return GetBossSprite();
    }
    public override SDFSpriteMetadataAsset GetBossTokenSDFSprite()
    {
        return GetBossSDFSprite();
    }
    public override RuntimeAnimatorController GetRuntimeAnimatorController()
    {
        return referenceCharacter.GetRuntimeAnimatorController();
    }

    public virtual void ApplyStartOfGridEffect(GridData gridData, List<BoardGenVizInfo> vizSteps, int gridNumber, bool isReroll) { }
    public virtual void ApplyBossScoreModifier() { }

    //Basic Patches
    [HarmonyPatch(typeof(GridUtilitySingleton), "MakeStartOfGridBossAdjustments")]
    public static class BossGridModifiers
    {
        public static void Postfix(ref List<BossModifier> bossModifiers, ref GridData gridData, ref List<BoardGenVizInfo> vizSteps, ref int gridNumber, ref bool isReroll)
        {
            foreach(BossModifier bossModifier in bossModifiers)
            {
                if (bossModifier is MultiplayerBoss boss)
                {
                    boss.ApplyStartOfGridEffect(gridData, vizSteps, gridNumber, isReroll);
                }
            }
        }
    }
    [HarmonyPatch(typeof(ScoreCalculation), "ApplyBossModifier")]
    public static class BossScoreModifiers
    {
        public static void Postfix(ref BossModifier bossModifier)
        {
            if(bossModifier is MultiplayerBoss multiplayerBoss)
            {
                multiplayerBoss.ApplyBossScoreModifier();
            }
        }
    }
}

public class RodmanBoss : MultiplayerBoss
{
    public RodmanBoss() : base("Rodman", "Turns All Tiles On The Board Into Red, Blue, And Normal Tiles. Colored Tiles Are Forced To Be Uncursed", new Color32(179, 128, 181, byte.MaxValue), typeof(WetDennis)) { }

    public override void ApplyStartOfGridEffect(GridData gridData, List<BoardGenVizInfo> vizSteps, int gridNumber, bool isReroll)
    {
        List<Tile> list = new List<Tile>();

        foreach(Tile tile in gridData.GetAvailableTiles())
        {
            int type = Random.Range(0, 5);
            if (type == 4) type = 0; // double chance of normal

            tile.SetTileType((TileType)type);
            list.Add(tile);
        }
        if (list.Count > 0)
        {
            BoardGenVizInfo item2 = new BoardGenVizInfo(gridData, null, list, false, typeof(RodmanBoss), false, false, false, vizSteps[vizSteps.Count - 1].PlayerConsumableTiles);
            vizSteps.Add(item2);
        }

        List<Tile> list2 = new List<Tile>();

        foreach(Tile tile in gridData.GetAvailableTiles())
        {
            if(tile.GetTileType() != TileType.Normal && (tile.GetGlyphType() != GlyphType.Letter))
            {
                tile.SetToRandomLetter();
                tile.CardSuit = Suit.None;
                list2.Add(tile);
            }
            if(tile.GetTileType() != TileType.Normal && tile.CardSuit != Suit.None)
            {
                tile.CardSuit = Suit.None;
                list2.Add(tile);
            }
        }
        if (list2.Count > 0)
        {
            BoardGenVizInfo item2 = new BoardGenVizInfo(gridData, null, list2, false, typeof(RodmanBoss), false, false, false, vizSteps[vizSteps.Count - 1].PlayerConsumableTiles);
            vizSteps.Add(item2);
        }
    }
}

// Nina "For each tile in your word get ×-0.95 WORD SCORE"
// Hayley (Literally Just Bison Boss)
// Sam "Can only move like the selected chess piece (Currently: Pawn)"
// Bones "Get -0 WORD SCORE. Decreased by 1 for each tile in your word." (counts even outside of boss)
// Octacles "All Curses Are Swapped With Random Curses
// Nat "Disables 1 random item(s) for the grid."
// Sandy "Forces You To Use 2 Cactus Tiles, Clears Your Tile Rack"
// Meg "Sets Your Money To Zero After The Boss"
// Human Boy "At Scoring, Decreases One Sticker By One Level For The Rest Of The Encounter"
// Beans "Get Word Score * 0.25 * Number Of Colors In Your Word (Max 1.5)"

// Rodman2 "Make All Letters Lowercase, Non-Lowercase Tiles Get 0x Tile Score"
// Nina2 "Does A Different Thing Based On Which Horoscope Is Rolled For The Grid"
// Hayley2 (Literally Bison Boss But Negative)
// Sam2 "Can Only Move To Tiles With A BASE SCORE Within +-1 Of The One You're Coming From"
// Bones2 "Rolls A Die To Determine A Multiplier To Your WORD SCORE Between 0.25 and 2"
// Octacles2 "Scatters X Hypercurse Tiles"
// Nat2 "Every Other Tile Is The Same As The One Before It" (Or Something That Just dupes tiles basically)
// Sandy2 "All Tiles On Your Grid Become Forever Tiles"
// Meg2 "Any Tiles Outside Of Brackets Get 0.25x Tile Score"
// Human Boy2 "Scatters X radioactive tiles that you MUST use in your word"
// Crystal "Gives (100 - x)/100 * WORD SCORE (x is the amount of money you have)"