using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

#region Server Communication Models

[Serializable]
public class JackpotData
{
    public JackpotValues values;//jackpotfeature
}

[Serializable]
public class JackpotValues
{
    public string miniJackpot;
    public string minorJackpot;
    public string majorJackpot;
    public string grandJackpot;
}

[Serializable]
public class JackpotSyncData
{
    public string gameId;
    public JackpotValues values;
}

[Serializable]
public class ServerGameData
{
    public List<List<int>> lines;
    public List<double> bets;
    public double creditDivisor = 25;
    public int totalLines;
}

[Serializable]
public class ServerPlayer
{
    public double balance;
}

[Serializable]
public class ServerPosition
{
    public int row;
    public int col;
}

// ============================================================================
// Pirates Server Communication Models
// ============================================================================

[Serializable]
public class PiratesInitData
{
    public string id = "initData";
    public ServerGameData gameData;
    public PiratesFeatures features;
    public PiratesUIData uiData;
    public ServerPlayer player;
    public JackpotData jackpotData;
}

[Serializable]
public class PiratesFeatures
{
    public int totalLines;
    public TempleRichesFeature templeRiches;
    public WildMultiplierFeature wildMultiplier;
    public ScatterWheelFeature scatterWheel;
    public UltraWheelFeature ultraWheel;
    public NonMatchingPiratesPayFeature nonMatchingPiratesPay;
}

[Serializable]
public class TempleRichesFeature
{
    public bool enabled;
    public int multiplier;
    public List<int> excludedSymbols;
}

[Serializable]
public class WildMultiplierFeature
{
    public bool enabled;
    public List<int> multipliers;
    public int maxCumulative;
}

[Serializable]
public class ScatterWheelFeature
{
    public bool enabled;
    public int minTriggerCount;
    public int wheelCount;
    public List<ScatterWheelDef> wheels;
}

[Serializable]
public class ScatterWheelDef
{
    public int wheelId;
    public List<int> awards;
}

[Serializable]
public class UltraWheelFeature
{
    public bool enabled;
    public int minTriggerCount;
    public List<int> triggerReels;
    public List<int> wheel1Awards;
    public List<int> wheel2Awards;
    public List<int> wheel3Awards;
}

[Serializable]
public class NonMatchingPiratesPayFeature
{
    public bool enabled;
    public List<int> symbolIds;
    public int payout5x;
    public int payout4x;
    public int payout3x;
}

[Serializable]
public class PiratesUIData
{
    public PiratesPaylineData paylines;
}

[Serializable]
public class PiratesPaylineData
{
    public List<PiratesSymbolInfo> symbols;
}

[Serializable]
public class PiratesSymbolInfo
{
    public int id;
    public string name;
    public string group;
    public int payout5x;
    public int payout4x;
    public int payout3x;
    public string description;
}

[Serializable]
public class PiratesSpinResponse
{
    public bool success;
    public List<List<string>> matrix;
    public PiratesPayload payload;
}

[Serializable]
public class PiratesPayload
{
    public double betAmountPerLine;
    public double totalBetAmount;
    public double winAmount;
    public double linesWinAmount;
    public double grandTotalWin;
    public double netReturnRatio;
    public int activeLines;
    public List<PiratesLineWin> lineWins;
    public ScatterBonusResult scatterBonus;
    public object ultraWheel;   // legacy/placeholder shape (debug only)
    public object ultraBonus;   // REAL server shape (payload.ultraBonus)
}

[Serializable]
public class ScatterBonusResult
{
    public bool isTriggered;
    public List<ServerPosition> triggerPositions;
    public List<ScatterWheelSpin> wheelSpins;
    public double totalAward;
}

[Serializable]
public class ScatterWheelSpin
{
    public int wheelIndex;
    public int stopIndex;
    public double awardValue;
}

// Real server shape of payload.ultraBonus
[Serializable]
public class UltraBonusServerResult
{
    public bool isTriggered;
    public List<ServerPosition> triggerPositions;
    public List<UltraReelResult> reelResults;
    public List<UltraActiveWheel> activeWheels;
    public double totalAward;
}

[Serializable]
public class UltraReelResult
{
    public int reelIndex;              // 1..3
    public int bonusWheelStopIndex;
    public string wheelState;          // "active" | "inactive"
    public int assignedWheelIndex;     // 1..3 when active
}

[Serializable]
public class UltraActiveWheel
{
    public int wheelIndex;             // 1-based
    public int stopIndex;              // index into init wheel{N}Awards
    public double baseAward;
    public double finalAward;          // baseAward x bet per line
}

// Internal shape used by UltraBonusController (real data is converted into this)
[Serializable]
public class UltraWheelResult
{
    public bool isTriggered;
    public List<ServerPosition> triggerPositions;
    public List<int> bonusReels; // 3 lanes: 0 = empty, 1/2/3 = wheel icon type
    public List<UltraWheelSpin> wheelSpins;
    public double totalAward;
}

[Serializable]
public class UltraWheelSpin
{
    public int wheelId; // 1-3
    public int stopIndex;
    public double awardValue;
}

public static class UltraResultParser
{
    // TODO PIRATES: replace with real backend shape
    public static UltraWheelResult Parse(object payloadUltraWheel)
    {
        if (payloadUltraWheel == null) return null;

        string rawJson = null;
        try
        {
            if (payloadUltraWheel is Newtonsoft.Json.Linq.JToken jt)
            {
                if (jt.Type == Newtonsoft.Json.Linq.JTokenType.Null) return null;
                rawJson = jt.ToString(Newtonsoft.Json.Formatting.None);
            }
            else
            {
                rawJson = Newtonsoft.Json.JsonConvert.SerializeObject(payloadUltraWheel);
                if (string.IsNullOrEmpty(rawJson) || rawJson == "null") return null;
            }

            var token = Newtonsoft.Json.Linq.JToken.Parse(rawJson);
            if (!(token is Newtonsoft.Json.Linq.JObject obj) || obj["isTriggered"] == null)
            {
                UnityEngine.Debug.LogWarning($"[ULTRA RAW] {rawJson}");
                return null;
            }

            // REAL server shape (payload.ultraBonus): reelResults + activeWheels
            if (obj["reelResults"] != null || obj["activeWheels"] != null)
            {
                var real = obj.ToObject<UltraBonusServerResult>();
                if (real == null || !real.isTriggered) return null;

                var conv = new UltraWheelResult
                {
                    isTriggered = true,
                    triggerPositions = real.triggerPositions,
                    totalAward = real.totalAward,
                    bonusReels = new List<int> { 0, 0, 0 },
                    wheelSpins = new List<UltraWheelSpin>()
                };

                if (real.reelResults != null)
                {
                    foreach (var r in real.reelResults)
                    {
                        if (r == null) continue;
                        int lane = r.reelIndex - 1;               // reelIndex 1..3 = left/middle/right bonus lane
                        if (lane < 0 || lane > 2) continue;
                        bool active = string.Equals(r.wheelState, "active", StringComparison.OrdinalIgnoreCase);
                        conv.bonusReels[lane] = active ? Math.Max(1, Math.Min(3, r.assignedWheelIndex)) : 0;
                    }
                }

                if (real.activeWheels != null)
                {
                    foreach (var w in real.activeWheels)
                    {
                        if (w == null || w.wheelIndex < 1 || w.wheelIndex > 3) continue;
                        conv.wheelSpins.Add(new UltraWheelSpin { wheelId = w.wheelIndex, stopIndex = w.stopIndex, awardValue = w.finalAward });
                    }
                }

                if (conv.wheelSpins.Count == 0)
                {
                    UnityEngine.Debug.LogWarning($"[ULTRA RAW] no activeWheels: {rawJson}");
                    return null;
                }
                return conv;
            }

            var parsed = Newtonsoft.Json.JsonConvert.DeserializeObject<UltraWheelResult>(rawJson);
            if (parsed == null)
            {
                UnityEngine.Debug.LogWarning($"[ULTRA RAW] {rawJson}");
                return null;
            }

            if (!parsed.isTriggered) return null;

            bool validReels = parsed.bonusReels != null && parsed.bonusReels.Count >= 3;
            bool validSpins = parsed.wheelSpins != null && parsed.wheelSpins.Count > 0;
            if (validSpins)
            {
                foreach (var spin in parsed.wheelSpins)
                {
                    if (spin == null || spin.wheelId < 1 || spin.wheelId > 3)
                    {
                        validSpins = false;
                        break;
                    }
                }
            }

            if (!validReels || !validSpins)
            {
                UnityEngine.Debug.LogWarning($"[ULTRA RAW] {rawJson}");
                return null;
            }

            return parsed;
        }
        catch (Exception)
        {
            UnityEngine.Debug.LogWarning($"[ULTRA RAW] {rawJson ?? payloadUltraWheel.ToString()}");
            return null;
        }
    }

    public static ScatterBonusResult ValidateScatter(ScatterBonusResult scatter)
    {
        if (scatter == null || !scatter.isTriggered) return scatter;

        bool validPositions = scatter.triggerPositions != null && scatter.triggerPositions.Count > 0;
        bool validSpins = scatter.wheelSpins != null && scatter.wheelSpins.Count > 0;
        // More scatter symbols than wheels is valid (max one wheel per type) — only require both lists.
        bool countsMatch = validPositions && validSpins;

        if (countsMatch)
        {
            foreach (var p in scatter.triggerPositions)
            {
                if (p == null || p.col < 0 || p.col >= 5 || p.row < 0 || p.row >= 3)
                {
                    countsMatch = false;
                    break;
                }
            }
            foreach (var s in scatter.wheelSpins)
            {
                if (s == null)
                {
                    countsMatch = false;
                    break;
                }
            }
        }

        if (!countsMatch)
        {
            string rawJson = Newtonsoft.Json.JsonConvert.SerializeObject(scatter);
            UnityEngine.Debug.LogWarning($"[SCATTER RAW] {rawJson}");
            return null;
        }

        return scatter;
    }
}

[Serializable]
public class PiratesLineWin
{
    public int lineIndex;
    public List<PositionWrap> positions;
    public double payout;
    public double basePayout;
    public Newtonsoft.Json.Linq.JToken winningSymbolId;
    public string symbolName;
    public int matchCount;
    public int wildMultiplier;
    public int templeRichesMultiplier;
    public int wildsUsed;
    public List<WildDetail> wildDetails;

    public int GetWinningSymbolId()
    {
        if (winningSymbolId == null) return 0;
        if (winningSymbolId.Type == Newtonsoft.Json.Linq.JTokenType.Array && winningSymbolId.HasValues)
            return winningSymbolId[0].ToObject<int>();
        if (winningSymbolId.Type == Newtonsoft.Json.Linq.JTokenType.Integer)
            return winningSymbolId.ToObject<int>();
        int.TryParse(winningSymbolId.ToString(), out int parsed);
        return parsed;
    }
}

[Serializable]
public class PositionWrap
{
    public List<int> position;
}

[Serializable]
public class WildDetail
{
    public int col;
    public int row;
    public int multiplier;
}

// ============================================================================
// Client-Side Spin Request
// ============================================================================

[Serializable]
public class SpinRequest
{
    public string type = "SPIN";
    public SpinPayload payload;
}

[Serializable]
public class SpinPayload
{
    public int betIndex;
}

[Serializable]
public class JackpotOpenRequest
{
    public string type = "JACKPOT_OPEN";
    public JackpotOpenPayload payload = new JackpotOpenPayload();
}

[Serializable]
public class JackpotOpenPayload
{
  public string tier;
}


#endregion

#region Game Configuration (Client Side Converted)

public static class PiratesSymbols
{
    public const int Anchor = 0;
    public const int Cannon = 1;
    public const int Hat = 2;
    public const int Pirate = 3;
    public const int Bomb = 4;
    public const int A = 5;
    public const int K = 6;
    public const int Q = 7;
    public const int J = 8;
    public const int Wild = 9;
    public const int TempleRiches = 10;
    public const int ScatterWheel = 11;
    public const int UltraWheel = 12;
}

[Serializable]
public class GameConfig
{
    public int reelCount = 5;
    public int rowCount = 3;
    public int symbolCount = 13;
    public int paylineCount = 30;
    public List<List<int>> paylines;
    public List<double> availableBets;
    public List<SymbolInfo> symbols;

    // Wild & Special Symbol configuration
    public int wildSymbolId = PiratesSymbols.Wild;
    public int scatterSymbolId = PiratesSymbols.ScatterWheel;
    public int templeRichesSymbolId = PiratesSymbols.TempleRiches;
    public int ultraWheelSymbolId = PiratesSymbols.UltraWheel;

    public int betMultiplier = 1;
    public double creditDivisor = 30;  // TODO PIRATES: remove creditDivisor after 4.5
    public int maxWinMultiplier = 10000;
    public int minWinMultiplier = 10;

    // Pirates features
    public PiratesFeatures piratesFeatures;
}

[Serializable]
public class SymbolInfo
{
    public int id;
    public string name;
    public List<double> multipliers;
    public bool isWild;
    public bool isScatter;
    public int wildMultiplier = 1;
    public int minMatch;
}

#endregion

#region Player & Game State (Client Side)

[Serializable]
public class PlayerData
{
    public double balance;
    public int currentBetIndex;
}

[Serializable]
public class SpinResult
{
    public List<List<int>> resultMatrix;  // Client uses int matrix
    public double winAmount;
    public double grandTotalWin;
    public List<WinLine> winLines;
    public PlayerData playerData;
    public ScatterData scatterData;
    public OverlayScatterData overlayScatterData; // Keep for safety/UI compilation
    public Dictionary<string, int> stickyWilds;  // Keep for safety/UI compilation
    
    // Pirates feature data
    public List<WildDetail> wildDetails;
    public ScatterBonusResult scatterBonus;
    public UltraWheelResult ultraWheel;

    public double GetTotalFeatureDeferredWins()
    {
        double deferred = 0;
        if (scatterBonus != null && scatterBonus.isTriggered)
        {
            deferred += scatterBonus.totalAward;
        }
        if (ultraWheel != null && ultraWheel.isTriggered)
        {
            deferred += ultraWheel.totalAward;
        }
        return deferred;
    }
}

[Serializable]
public class WinLine
{
    public int lineId;
    public int symbolId;
    public List<int> positions;  // Flat list: [row * 5 + col]
    public double winAmount;
    public int templeRichesMultiplier;
}

[Serializable]
public class ScatterData
{
    public bool isTriggered;
    public int scatterCount;
    public double winAmount;
}

[Serializable]
public class OverlayScatterData
{
    public bool isTriggered;
    public int count;
    public List<List<int>> positions;
}

#endregion

#region Platform Communication

[Serializable]
public class AuthData
{
    public string token;
    public string socketURL;
    public string nameSpace;
}

#endregion

#region Enums

public enum GameState
{
    Initializing,
    Idle,
    Spinning,
    Stopping,
    ShowingWin
}

public enum SpinSpeed
{
    Normal,
    Turbo,
    QuickSpin
}

public enum WinPopupType
{
    RegularWin          // Normal credit win
}

#endregion

#region Helper Classes for Conversion

/// <summary>
/// Converts server data to client GameConfig
/// </summary>
public static class InitDataConverter
{
    internal static GameConfig ConvertPiratesInit(PiratesInitData serverData)
    {
        int totalLines = (serverData.gameData != null && serverData.gameData.totalLines > 0)
            ? serverData.gameData.totalLines
            : 30;

        var config = new GameConfig
        {
            reelCount = 5,
            rowCount = 3,
            symbolCount = serverData.uiData?.paylines?.symbols != null ? serverData.uiData.paylines.symbols.Count : 13,
            paylineCount = totalLines,
            paylines = serverData.gameData?.lines,
            availableBets = serverData.gameData?.bets,
            creditDivisor = totalLines, // TODO PIRATES: remove creditDivisor after 4.5
            betMultiplier = 1,
            wildSymbolId = PiratesSymbols.Wild,
            scatterSymbolId = PiratesSymbols.ScatterWheel,
            templeRichesSymbolId = PiratesSymbols.TempleRiches,
            ultraWheelSymbolId = PiratesSymbols.UltraWheel,
            piratesFeatures = serverData.features,
            symbols = new List<SymbolInfo>()
        };

        if (serverData.uiData?.paylines?.symbols != null)
        {
            foreach (var s in serverData.uiData.paylines.symbols)
            {
                config.symbols.Add(new SymbolInfo
                {
                    id = s.id,
                    name = s.name,
                    multipliers = new List<double> { s.payout5x, s.payout4x, s.payout3x },
                    isWild = s.id == PiratesSymbols.Wild,
                    isScatter = s.id == PiratesSymbols.ScatterWheel
                });
            }
        }

        return config;
    }

    internal static PlayerData ConvertToPlayerData(ServerPlayer serverPlayer, int defaultBetIndex = 0)
    {
        return new PlayerData
        {
            balance = serverPlayer.balance,
            currentBetIndex = defaultBetIndex
        };
    }

    internal static SpinResult ConvertPiratesResult(PiratesSpinResponse serverResponse, double currentBalance, double betAmount, GameConfig gameConfig)
    {
        var payload = serverResponse.payload ?? new PiratesPayload();
        double winAmountVal = payload.winAmount;
        double grandTotalWinVal = payload.grandTotalWin > 0 ? payload.grandTotalWin : winAmountVal;
        double totalPay = payload.totalBetAmount > 0
            ? payload.totalBetAmount
            : ((gameConfig != null && gameConfig.paylineCount > 0) ? betAmount * gameConfig.paylineCount : betAmount * 30);
        double newBalance = CalculateNewBalance(currentBalance, totalPay, winAmountVal);

        var winLines = new List<WinLine>();
        var allWilds = new List<WildDetail>();

        if (payload.lineWins != null)
        {
            foreach (var lw in payload.lineWins)
            {
                var flatPositions = new List<int>();
                if (lw.positions != null)
                {
                    int take = lw.matchCount > 0 ? Math.Min(lw.matchCount, lw.positions.Count) : lw.positions.Count;
                    for (int i = 0; i < take; i++)
                    {
                        var posList = lw.positions[i]?.position;
                        if (posList != null && posList.Count >= 2)
                        {
                            int row = posList[0];
                            int col = posList[1];
                            flatPositions.Add(row * 5 + col);
                        }
                    }
                }

                winLines.Add(new WinLine
                {
                    lineId = lw.lineIndex,
                    symbolId = lw.GetWinningSymbolId(),
                    positions = flatPositions,
                    winAmount = lw.payout,
                    templeRichesMultiplier = lw.templeRichesMultiplier
                });

                if (lw.wildDetails != null)
                {
                    foreach (var wd in lw.wildDetails)
                    {
                        if (wd != null && !allWilds.Any(w => w.row == wd.row && w.col == wd.col))
                        {
                            allWilds.Add(wd);
                        }
                    }
                }
            }
        }

        return new SpinResult
        {
            resultMatrix = ConvertReelsToMatrix(serverResponse.matrix, gameConfig),
            winAmount = winAmountVal,
            grandTotalWin = grandTotalWinVal,
            winLines = winLines,
            wildDetails = allWilds,
            scatterBonus = UltraResultParser.ValidateScatter(payload.scatterBonus),
            ultraWheel = UltraResultParser.Parse(payload.ultraBonus ?? payload.ultraWheel),
            playerData = new PlayerData
            {
                balance = newBalance,
                currentBetIndex = 0
            }
        };
    }

    private static List<List<int>> ConvertReelsToMatrix(List<List<string>> serverMatrix, GameConfig gameConfig)
    {
        var sourceReels = serverMatrix;
        int rowCount = gameConfig != null ? gameConfig.rowCount : 3;

        if (sourceReels == null || sourceReels.Count == 0)
        {
            UnityEngine.Debug.LogError("Invalid server reels/matrix: sourceReels is null or empty");
            return GenerateDefaultMatrix(rowCount);
        }

        int totalRows = sourceReels.Count;
        int totalCols = sourceReels[0].Count;

        var matrix = new List<List<int>>();

        for (int col = 0; col < totalCols; col++)
        {
            var column = new List<int>();
            for (int row = 0; row < totalRows; row++)
            {
                if (col >= sourceReels[row].Count)
                {
                    UnityEngine.Debug.LogError($"Invalid server data at row {row}, col {col}");
                    column.Add(0);
                    continue;
                }

                string symbolStr = sourceReels[row][col];
                if (!int.TryParse(symbolStr, out int symbolId))
                {
                    UnityEngine.Debug.LogError($"Failed to parse symbol: {symbolStr}");
                    column.Add(0);
                    continue;
                }

                column.Add(symbolId);
            }
            matrix.Add(column);
        }

        return matrix;
    }

    private static List<List<int>> GenerateDefaultMatrix(int rowCount)
    {
        var matrix = new List<List<int>>();
        for (int col = 0; col < 5; col++)
        {
            var column = new List<int>();
            for (int row = 0; row < rowCount; row++)
            {
                column.Add(0);
            }
            matrix.Add(column);
        }
        return matrix;
    }

    private static double CalculateNewBalance(double currentBalance, double totalPay, double winAmount)
    {
        return currentBalance + winAmount;
    }
}

#endregion
