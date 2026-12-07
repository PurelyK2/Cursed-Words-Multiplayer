using HarmonyLib;
using nickeltin.SDF.Runtime;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Multiplayer;

public static class FoeBosses
{
    public static List<MultiplayerBoss> multiplayerBosses = new List<MultiplayerBoss>()
    {
        new RodBoss(),
        new NinaBoss(),
        new HayleyBoss(),
        new SamBoss(),
        new BonesBoss(),
        new OctaclesBoss(),
        new NatBoss(), //NOT IMPLEMENTED
        new SandyBoss(),
        new MegBoss(),
        new HumanBoss(), //NOT IMPLEMENTED
        new BeansBoss()
    };

    public static BossModifier BossFromCharacter(Character thisCharacter)
    {
        return (multiplayerBosses.FirstOrDefault(b => b.referenceCharacter.GetType() == thisCharacter.GetType()) as BossModifier) ?? new SandySaguaroBoss();
    }
}

public abstract class MultiplayerBoss : BossModifier
{
    public Character referenceCharacter;
    public bool useBaseBossSprites;

    public MultiplayerBoss(string name, Color uiColor, Type referenceCharacterType, bool UseBaseBossSprites = false)
    {
        referenceCharacter = (Character)Activator.CreateInstance(referenceCharacterType);

        this.DifficultyModifier = new List<int> { 1, 1, 1, 1, 1, 1 };
        this.DifficultyIncrease = new List<int> { 1, 1, 1, 1, 1, 1 };
        useBaseBossSprites = UseBaseBossSprites;
    }
    public override Sprite GetBossSprite()
    {
        if (useBaseBossSprites) return base.GetBossSprite();

        Sprite sprite = referenceCharacter.GetCharacterSprite();

        return referenceCharacter.GetCharacterSprite();
    }
    public override SDFSpriteMetadataAsset GetBossSDFSprite()
    {
        if (useBaseBossSprites) return base.GetBossSDFSprite();

        return referenceCharacter.GetCharacterSDFSprite();
    }
    public override Sprite GetBossTokenSprite()
    {
        if (useBaseBossSprites) return base.GetBossTokenSprite();

        return GetBossSprite();
    }
    public override SDFSpriteMetadataAsset GetBossTokenSDFSprite()
    {
        if (useBaseBossSprites) return base.GetBossTokenSDFSprite();

        return GetBossSDFSprite();
    }
    public override RuntimeAnimatorController GetRuntimeAnimatorController()
    {
        if (useBaseBossSprites) return base.GetRuntimeAnimatorController();

        return referenceCharacter.GetRuntimeAnimatorController();
    }

    public virtual void ApplyStartOfGridEffect(GridData gridData, List<BoardGenVizInfo> vizSteps, int gridNumber, bool isReroll) { }
    public virtual ScoreCalcVizInfo ApplyBossScoreModifier(List<TileSelection> tiles, List<ScoreCalcVizInfo> vizInfo) { return ScoreCalculation.GetNextStep(vizInfo); }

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
        public static void Postfix(ref List<TileSelection> tiles, ref List<ScoreCalcVizInfo> infoSteps, BossModifier bossModifier, ref ScoreCalcVizInfo __result)
        {
            if(bossModifier is MultiplayerBoss multiplayerBoss)
            {
                __result = multiplayerBoss.ApplyBossScoreModifier(tiles, infoSteps);
            }
        }
    }
}

public class RodBoss : MultiplayerBoss
{
    public RodBoss() : base("Rodman", new Color32(179, 128, 181, byte.MaxValue), typeof(WetDennis)) { }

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
            BoardGenVizInfo item2 = new BoardGenVizInfo(gridData, null, list, false, typeof(RodBoss), false, false, false, vizSteps[vizSteps.Count - 1].PlayerConsumableTiles);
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
            BoardGenVizInfo item2 = new BoardGenVizInfo(gridData, null, list2, false, typeof(RodBoss), false, false, false, vizSteps[vizSteps.Count - 1].PlayerConsumableTiles);
            vizSteps.Add(item2);
        }
    }

    public override string GetDescription()
    {
        return "Turns All Tiles On The Board Into Red, Blue, And Normal Tiles. Colored Tiles Are Forced To Be Uncursed";
    }
}
public class NinaBoss : MultiplayerBoss
{
    public NinaBoss() : base("Nina Nix", new Color32(49, 116, 123, byte.MaxValue), typeof(NinaNix)){}

    public override ScoreCalcVizInfo ApplyBossScoreModifier(List<TileSelection> tiles, List<ScoreCalcVizInfo> vizInfo)
    {
        ScoreCalcVizInfo nextStep = ScoreCalculation.GetNextStep(vizInfo);

        nextStep.IsPulsingWholeWord = true;
        nextStep.BossModifierToPulse = typeof(NegativeMoney);
        nextStep.WordBonus = new WordBonusToken((long)(Mathf.Pow(-0.95f, tiles.Count) * 100), true, false);

        return nextStep;
    }

    public override string GetDescription()
    {
        return "For each tile in your word get ×-0.95 WORD SCORE";
    }
}
public class HayleyBoss : MultiplayerBoss
{
    public HayleyBoss() : base("Hayley Bayles", new Color32(86, 63, 115, byte.MaxValue), typeof(HayleyBayles)){}

    public override string GetDescription()
    {
        AddNumbers numbers = new AddNumbers();
        numbers.SetFloorAdjustedModification(GameStatics.GetPlayer().CurrentRunProgress.GetStage() - 1, false);

        return numbers.GetDescription();
    }

    public override void ApplyStartOfGridEffect(GridData gridData, List<BoardGenVizInfo> vizSteps, int gridNumber, bool isReroll)
    {
        AddNumbers numbers = new AddNumbers();
        numbers.SetFloorAdjustedModification(GameStatics.GetPlayer().CurrentRunProgress.GetStage() - 1, false);
        FloorAdjustedModification = numbers.FloorAdjustedModification;

        List<Tile> list = new List<Tile>();

        Log.LogDebug(FloorAdjustedModification);
        for (int i = 7; i < FloorAdjustedModification + 1; i++)
        {
            Tile tileForBossScatter3 = GridUtility.Singleton.GetTileForBossScatter(gridData, false, list);
            if (tileForBossScatter3 != null)
            {
                tileForBossScatter3.SetNumber(i);
                list.Add(tileForBossScatter3);
            }
        }
        if (list.Count > 0)
        {
            BoardGenVizInfo item = new BoardGenVizInfo(gridData, null, list, false, typeof(HayleyBoss), false, false, false, vizSteps[vizSteps.Count - 1].PlayerConsumableTiles);
            vizSteps.Add(item);
        }
    }
}
public class SamBoss : MultiplayerBoss
{
    static ChessPiece currentPiece = ChessPiece.Pawn;

    public SamBoss() : base("Sam Gambit", new Color32(170, 44, 63, byte.MaxValue), typeof(SamGambit))
    {
    }

    public override string GetDescription()
    {
        return $"You Can Only Move As The Selected Chess Piece (Currently: {currentPiece.ToString()})";
    }

    public override void ApplyStartOfGridEffect(GridData gridData, List<BoardGenVizInfo> vizSteps, int gridNumber, bool isReroll)
    {
        int pieceNum = Random.Range(1, 12);
        if (pieceNum > 6) pieceNum -= 5;
        currentPiece = (ChessPiece)pieceNum;
        if (currentPiece == ChessPiece.Queen) currentPiece = ChessPiece.King;

        EncounterSummaryDisplayController encounterController = GameObject.FindFirstObjectByType<EncounterSummaryDisplayController>();
        encounterController.ShowBoss(this);
        encounterController.PulseBossModifier();
    }

    [HarmonyPatch(typeof(GridUtilitySingleton), "GetValidNextTiles")]
    public static class TheGambit_Patch
    {
        public static void Postfix(ref GridUtilitySingleton __instance, ref List<TileSelection> __result, ref GridData gridData, ref TileSelectionManager tileSelectionManager, ref List<Tile> currentTiles)
        {
            if (!GameStatics.GetPlayer().CurrentRunProgress.GetCurrentBossDraft().AvailableBosses.Any(b => b is SamBoss) || GameStatics.GetPlayer().CurrentRunProgress.CurrentNodeType != NodeType.Boss) return;

            if (currentTiles.Count > 0 && currentTiles[currentTiles.Count - 1].MyGlyphType != GlyphType.Chess && currentPiece != ChessPiece.King && currentPiece != ChessPiece.Queen)
            {
                Tile tile = currentTiles[currentTiles.Count - 1];
                List<TileSelection> validTiles = new List<TileSelection>();

                List<Item> inventory = GameStatics.GetPlayer().GetAllItems(false);
                bool hasHungrySnake = inventory.Exists((Item item) => item is HungrySnake);

                Vector2Int coordinates = tile.Coordinates;
                Vector2Int dimensions = gridData.GetDimensions();

                List<Vector2Int> moveLocations = new List<Vector2Int>();
                switch(currentPiece)
                {
                    case ChessPiece.Pawn:
                        moveLocations.AddRange(new List<Vector2Int>()
                        {
                            new Vector2Int(0, 1),
                            new Vector2Int(0, 2),
                            new Vector2Int(1, 1),
                            new Vector2Int(-1, 1)
                        });
                        break;
                    case ChessPiece.Knight:
                        moveLocations.AddRange(new List<Vector2Int>()
                        {
                            new Vector2Int(1, 2),
                            new Vector2Int(-1, 2),
                            new Vector2Int(1, -2),
                            new Vector2Int(-1, -2),
                            new Vector2Int(2, 1),
                            new Vector2Int(-2, 1),
                            new Vector2Int(2, -1),
                            new Vector2Int(-2, -1)
                        });
                        break;
                    case ChessPiece.Bishop:
                        moveLocations.AddRange(new List<Vector2Int>()
                        {
                            new Vector2Int(1, 1),
                            new Vector2Int(-1, 1),
                            new Vector2Int(1, -1),
                            new Vector2Int(-1, -1)
                        });
                        break;
                    case ChessPiece.Rook:
                        moveLocations.AddRange(new List<Vector2Int>()
                        {
                            new Vector2Int(0, 1),
                            new Vector2Int(1, 0),
                            new Vector2Int(0, -1),
                            new Vector2Int(-1, 0)
                        });
                        break;
                }

                foreach(Vector2Int b in moveLocations)
                {
                    int i = 0;
                    Vector2Int vector2Int = tile.Coordinates;
                    while (i < 100)
                    {
                        i++;
                        vector2Int += b;
                        if (hasHungrySnake)
                        {
                            vector2Int = new Vector2Int((vector2Int.x + dimensions.x) % dimensions.x, vector2Int.y);
                        }
                        if (!gridData.IsValidCoordinate(vector2Int) || vector2Int.Equals(tile.Coordinates))
                        {
                            break;
                        }
                        Tile tileToCheck = gridData.GetTileAtCoordinates(vector2Int);

                        TileSelection tileSelection = validTiles.Find((TileSelection selection) => selection.SelectedTile == tileToCheck);
                        if (tileSelection != null)
                        {
                            tileSelection.MoveDistance = Mathf.Max(i, tileSelection.MoveDistance);
                        }
                        else
                        {
                            validTiles.Add(new TileSelection(tileToCheck, TileSelectionMethod.ChessMove, tileToCheck.IsDisplayingAsVariableLetter(tileSelectionManager, null), null, i, default(Vector2Int)));
                        }

                    }
                }

                __result = validTiles;
            }
        }
    }
}
public class BonesBoss : MultiplayerBoss
{
    public static int number = 0;

    public BonesBoss() : base("Bones The Dog", new Color32(74, 111, 180, byte.MaxValue), typeof(BonesTheDog))
    {
        DifficultyModifier = new List<int>()
        {
            50,
            75,
            100,
            125,
            150,
            175
        };

        DifficultyIncrease = new List<int>()
        {
            25,
            25,
            25,
            25,
            25,
            25
        };
    }

    public override string GetDescription()
    {
        return $"Get -{Mathf.Ceil((float)number * (float)FloorAdjustedModification / 100f)} WORD SCORE (Decreased for each tile you've used this game)";
    }

    public override ScoreCalcVizInfo ApplyBossScoreModifier(List<TileSelection> tiles, List<ScoreCalcVizInfo> vizInfo)
    {
        ScoreCalcVizInfo nextStep = ScoreCalculation.GetNextStep(vizInfo);

        nextStep.IsPulsingWholeWord = true;
        nextStep.BossModifierToPulse = typeof(BonesBoss);
        nextStep.WordBonus = new WordBonusToken((long)Mathf.Ceil((float)number * (float)FloorAdjustedModification / 100f) * -1, false, false);

        return nextStep;
    }

    [HarmonyPatch(typeof(EncounterController), "SubmitWord")]
    public static class AddBonesScore
    {
        public static void Prefix(ref List<TileSelection> tiles)
        {
            number += tiles.Count;
        }
    }
}
public class OctaclesBoss : MultiplayerBoss
{
    public OctaclesBoss() : base("Octacles", new Color32(49, 49, 58, byte.MaxValue), typeof(Octacles))
    {
    }
    public override string GetDescription()
    {
        return "Replace all Cursed Tiles with one random Curse Type from any Archetype";
    }
    public override void ApplyStartOfGridEffect(GridData gridData, List<BoardGenVizInfo> vizSteps, int gridNumber, bool isReroll)
    {
        List<Tile> list = new List<Tile>();

        int glyphNum = Random.Range(1, 15);
        if (glyphNum == 8) glyphNum = 15;
        GlyphType thisGlyphType = (GlyphType)glyphNum;

        Log.LogInfo(thisGlyphType.ToString());

        foreach(Tile tile in gridData.GetAvailableTiles().Where(t => t.MyGlyphType != GlyphType.Letter))
        {
            switch(thisGlyphType)
            {
                case GlyphType.Letter:
                    tile.SetToRandomLetter();
                    tile.SetToBeLowerCase(tile.GetValueForDisplay());
                    break;
                case GlyphType.Number:
                    tile.SetToRandomNumber();
                    break;
                case GlyphType.Fraction:
                    tile.SetToRandomFraction();
                    break;
                case GlyphType.Chess:
                    tile.SetToRandomChessPiece();
                    break;
                case GlyphType.BespokeCard:
                    tile.SetToRandomLetter();
                    tile.SetSuit((Suit)Random.Range(1, 5));
                    break;
                case GlyphType.Currency:
                    tile.SetToRandomCurrency();
                    break;
                case GlyphType.ScatteredItem:
                    tile.SetToRandomItem();
                    break;
                case GlyphType.Wire:
                    tile.SetWire(Wires.GetRandomWire());
                    break;
                case GlyphType.Dice:
                    tile.SetRandomDice();
                    break;
                case GlyphType.HyperCurse:
                    tile.SetRandomHyperCurse();
                    break;
                case GlyphType.Domino:
                    tile.SetRandomDomino();
                    break;
                case GlyphType.Zodiac:
                    tile.SetZodiacSymbol(Zodiac.GetRandomSymbol());
                    break;
                case GlyphType.Bracket:
                    tile.SetBracket(Brackets.GetRandomBracket());
                    break;

            }
            list.Add(tile);
        }

        if (list.Count > 0)
        {
            BoardGenVizInfo item2 = new BoardGenVizInfo(gridData, null, list, false, typeof(OctaclesBoss), false, false, false, vizSteps[vizSteps.Count - 1].PlayerConsumableTiles);
            vizSteps.Add(item2);
        }
    }
}
public class NatBoss : MultiplayerBoss
{
    static List<Item> blockedItems = new List<Item>();
    static List<GameObject> blockerObjects = new List<GameObject>();
    public NatBoss() : base("Nat-H4", new Color32(195, 113, 188, byte.MaxValue), typeof(NathaServo))
    {
        DifficultyModifier = new List<int>()
        {
            1,
            1,
            2,
            2,
            3,
            3
        };
        DifficultyIncrease = new List<int>()
        {
            1,
            1,
            1,
            1,
            1,
            1
        };
    }

    public override string GetDescription()
    {
        return $"START OF GRID: Disables {FloorAdjustedModification} item{(FloorAdjustedModification > 1 ? "s" : "")}";
    }

    public override void ApplyStartOfGridEffect(GridData gridData, List<BoardGenVizInfo> vizSteps, int gridNumber, bool isReroll)
    {
    }
}
public class SandyBoss : MultiplayerBoss
{
    static List<Tile> CurrentlyActiveConsumableTiles = new List<Tile>();
    public SandyBoss() : base("Sandy Saguaro", new Color32(105, 155, 91, byte.MaxValue), typeof(SandySaguaro), true)
    {
        PrefabFileName = "BossCactus";
        SpriteFileName = "Cactus";
        AudioPrefix = "Cactus";
        DifficultyModifier = new List<int>
        {
            2,
            2,
            2,
            2,
            2,
            2
        };
        DifficultyIncrease = new List<int>
        {
            0,
            0,
            0,
            0,
            0,
            0
        };
    }

    public override string GetDescription()
    {
        return $"Destroys your tile rack. Gives you {FloorAdjustedModification} unchangeable tiles which must be used in your word.";
    }
    public override ScoreCalcVizInfo ApplyBossScoreModifier(List<TileSelection> tiles, List<ScoreCalcVizInfo> vizInfo)
    {
        CurrentlyActiveConsumableTiles.Clear();

        return base.ApplyBossScoreModifier(tiles, vizInfo);
    }
    public override void ApplyStartOfGridEffect(GridData gridData, List<BoardGenVizInfo> vizSteps, int gridNumber, bool isReroll)
    {
        CurrentlyActiveConsumableTiles.Clear();

        BoardGenVizInfo item = new BoardGenVizInfo(gridData, null, null, false, typeof(SandyBoss), false, false, false, GenerateConsumableTiles(gridData));
        vizSteps.Add(item);
    }
    public Tile[] GenerateConsumableTiles(GridData gridData)
    {
        List<Tile> list = new List<Tile>();
        List<Tile> list2 = new List<Tile>();
        for (int i = 0; i < 5; i++)
        {
            Tile tile = new Tile();
            tile.SetGlyphType(GlyphType.Blank);
            list2.Add(tile);
        }
        string text = Vocabulary.GetValidWordFromTiles(list2, list2, new List<BossModifier>(), gridData, null).Words[0];
        int num = Random.Range(0, text.Length);
        int index = (num + Random.Range(1, text.Length)) % text.Length;
        string item = text[num].ToString();
        string item2 = text[index].ToString();
        List<string> list3 = new List<string>
        {
            item,
            item2
        };
        for (int j = 0; j < 2; j++)
        {
            Tile tile2 = new Tile();
            tile2.SetTileType(TileType.Cactus);
            tile2.SetLetter(list3[j]);
            tile2.IsSellingPrevented = true;
            tile2.IsSandyBossTile = true;
            list.Add(tile2);
        }
        CurrentlyActiveConsumableTiles = list;
        Tile[] array = new Tile[10];
        for (int k = 0; k < 2; k++)
        {
            array[k] = list[k];
        }
        return array;
    }

    [HarmonyPatch(typeof(CurrentWordController), "DisplayWordAndScore")]
    public static class InvalidateWord
    {
        public static void Prefix(ref List<Tile> wordTiles, ref WordValidity validity)
        {
            List<Tile> tiles = wordTiles;
            if (CurrentlyActiveConsumableTiles.Exists((Tile tile) => !tiles.Exists((Tile wordTile) => wordTile.IsCopy(tile))) && wordTiles.Count > 0)
            {
                validity = WordValidity.BlockedByBoss;
            }
        }
    }
}
public class MegBoss : MultiplayerBoss
{
    public MegBoss() : base("Cretaceous Meg", new Color32(0, 126, 143, byte.MaxValue), typeof(Spike), true)
    {
        PrefabFileName = "BossDino";
        SpriteFileName = "Dinosaur";
        AudioPrefix = "Dinosaur";
    }

    public override string GetDescription()
    {
        return "Steals All Your Money Every Grid";
    }

    public override ScoreCalcVizInfo ApplyBossScoreModifier(List<TileSelection> tiles, List<ScoreCalcVizInfo> vizInfo)
    {
        ScoreCalcVizInfo nextStep = ScoreCalculation.GetNextStep(vizInfo);

        if (nextStep.Money == 0) return base.ApplyBossScoreModifier(tiles, vizInfo);

        int num = nextStep.Money;
        nextStep.Money = 0;
        nextStep.IsPulsingMoney = true;
        nextStep.BossModifierToPulse = typeof(MegBoss);
        if (nextStep.EarningsBreakdown.ContainsKey("Robbed by Boss"))
        {
            Dictionary<string, int> earningsBreakdown = nextStep.EarningsBreakdown;
            earningsBreakdown["Robbed by Boss"] = earningsBreakdown["Robbed by Boss"] - num;
        }
        else
        {
            nextStep.EarningsBreakdown["Robbed by Boss"] = 0 - num;
        }

        return nextStep;
    }
}
public class HumanBoss : MultiplayerBoss
{
    List<Item> downgradedStickers = new List<Item>();
    public HumanBoss() : base("Human Boy", new Color32(97, 100, 144, byte.MaxValue), typeof(SockHead), true)
    {
        PrefabFileName = "BossHumanBoy";
        SpriteFileName = "SockHead";
        AudioPrefix = "SockHead";

        DifficultyModifier = new List<int>()
        {
            1,
            1,
            1,
            2,
            2,
            2
        };
    }

    public override string GetDescription()
    {
        return $"At Scoring: Decreases {FloorAdjustedModification} Sticker{(FloorAdjustedModification != 1 ? "s" : "")} By 1 Level For The Rest Of The Encounter";
    }

    public override ScoreCalcVizInfo ApplyBossScoreModifier(List<TileSelection> tiles, List<ScoreCalcVizInfo> vizInfo)
    {
        DowngradeSticker();

        return base.ApplyBossScoreModifier(tiles, vizInfo);
    }

    void DowngradeSticker()
    {

    }
}
public class BeansBoss : MultiplayerBoss
{
    public BeansBoss() : base("Beans", new Color32(90, 2, 49, byte.MaxValue), typeof(PrismaticBean), true)
    {
        PrefabFileName = "BossCrystal";
        SpriteFileName = "Crystal";
        AudioPrefix = "Astronaut";
    }

    public override string GetDescription()
    {
        return "Get WORD SCORE x Unique Tile Colours Used x 0.125 (Max 1)";
    }

    public ScoreCalcVizInfo ApplyAfterScoreModifier(List<TileSelection> tiles, List<ScoreCalcVizInfo> vizInfo)
    {
        ScoreCalcVizInfo nextStep = ScoreCalculation.GetNextStep(vizInfo);

        nextStep.IsPulsingWholeWord = true;
        nextStep.BossModifierToPulse = typeof(BeansBoss);

        List<TileType> colors = new List<TileType>();
        foreach(Tile tile in tiles.Select(t => t.SelectedTile))
        {
            if (!colors.Contains(tile.MyTileType))
            {
                colors.Add(tile.MyTileType);
                Log.LogDebug("Found Color: " + tile.MyTileType.ToString());
            }
        }

        nextStep.WordBonus = new WordBonusToken((long)(Mathf.Clamp(0.125f * (float)colors.Count, 0, 1) * 100f), true, false);

        return nextStep;
    }

    [HarmonyPatch(typeof(ScoreCalculation), "CalculateOverallScore")]
    public static class BeansMult
    {
        public static void Postfix(ref List<ScoreCalcVizInfo> __result, ref List<BossModifier> bossModifiers, ref List<TileSelection> tileSelections)
        {
            foreach(BossModifier modifier in bossModifiers)
            {
                if (modifier is BeansBoss beans)
                {
                    __result.Add(beans.ApplyAfterScoreModifier(tileSelections, __result));
                }

            }
        }
    }
}


// Rodman2 "Make All Letters Lowercase, Non-Lowercase Tiles Get 0x Tile Score"
// Nina2 "Does A Different Thing Based On Which Horoscope Is Rolled For The Grid"
// Hayley2 (Literally Bison Boss But Negative)
// Sam2 "Can Only Move To Tiles With A BASE SCORE Within +-1 Of The One You're Coming From"
// Bones2 "Rolls A Die To Determine A Multiplier To Your WORD SCORE Between 0.25 and 2"
// Octacles2 "Scatters X Hypercurse Tiles"
// Nat2 "Your word must start and end with the same letter/symbol"
// Sandy2 "All Tiles On Your Grid Become Forever Tiles"
// Meg2 "Scatters A Pair Of Brackets You MUST Use"
// Human Boy2 "Scatters X radioactive tiles that you MUST use in your word"
// Crystal "Gives (100 - x)/100 * WORD SCORE (x is the amount of money you have)"