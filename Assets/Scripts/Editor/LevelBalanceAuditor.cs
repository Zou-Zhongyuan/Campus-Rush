#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class LevelBalanceAuditor
{
    [Serializable]
    private sealed class ShiftCatalog
    {
        public ShiftEntry[] shifts;
    }

    [Serializable]
    private sealed class ShiftEntry
    {
        public string id;
        public string name;
        public int limit;
        public int[] stars;
        public int count;
    }

    private sealed class OrderRow
    {
        public string Level;
        public int OrderIndex;
        public int Release;
        public string Pickup;
        public string Dropoff;
        public int Fee;
        public int Deadline;
    }

    private static readonly string[] ExpectedShiftIds = new string[] { "1", "2", "3", "S1", "S2" };

    [MenuItem("Campus Rush/Audit Level Balance & Pacing")]
    public static void Audit()
    {
        string dataDir = Path.Combine(Application.dataPath, "Data");
        string configPath = Path.Combine(dataDir, "ShiftsConfig.json");
        string schedulePath = Path.Combine(dataDir, "OrderSchedule.csv");

        if (!File.Exists(configPath))
        {
            throw new InvalidOperationException("Missing ShiftsConfig.json at: " + configPath);
        }

        if (!File.Exists(schedulePath))
        {
            throw new InvalidOperationException("Missing OrderSchedule.csv at: " + schedulePath);
        }

        ShiftCatalog catalog = JsonUtility.FromJson<ShiftCatalog>(File.ReadAllText(configPath, Encoding.UTF8));
        if (catalog == null || catalog.shifts == null)
        {
            throw new InvalidOperationException("Failed to parse shifts from ShiftsConfig.json.");
        }

        Dictionary<string, ShiftEntry> shiftMap = new Dictionary<string, ShiftEntry>(StringComparer.Ordinal);
        for (int i = 0; i < catalog.shifts.Length; i++)
        {
            ShiftEntry entry = catalog.shifts[i];
            if (entry == null || string.IsNullOrEmpty(entry.id))
            {
                throw new InvalidOperationException("Encountered an empty shift entry in ShiftsConfig.json.");
            }
            if (shiftMap.ContainsKey(entry.id))
            {
                throw new InvalidOperationException("Duplicate shift id in ShiftsConfig.json: " + entry.id);
            }
            shiftMap[entry.id] = entry;
        }

        for (int i = 0; i < ExpectedShiftIds.Length; i++)
        {
            if (!shiftMap.ContainsKey(ExpectedShiftIds[i]))
            {
                throw new InvalidOperationException("Missing expected shift id: " + ExpectedShiftIds[i]);
            }
        }

        Dictionary<string, List<OrderRow>> ordersByShift = LoadOrderSchedule(schedulePath);
        StringBuilder report = new StringBuilder();
        report.AppendLine("[LevelBalanceAuditor] Campus Rush Shift & Hazard Audit");

        for (int i = 0; i < ExpectedShiftIds.Length; i++)
        {
            string shiftId = ExpectedShiftIds[i];
            ShiftEntry shift = shiftMap[shiftId];

            if (shift.stars == null || shift.stars.Length != 3)
            {
                throw new InvalidOperationException("Shift " + shiftId + " must define exactly 3 star thresholds.");
            }

            if (!(0 < shift.stars[0] && shift.stars[0] < shift.stars[1] && shift.stars[1] < shift.stars[2]))
            {
                throw new InvalidOperationException("Shift " + shiftId + " star thresholds must be strictly increasing.");
            }

            List<OrderRow> rows;
            if (!ordersByShift.TryGetValue(shiftId, out rows))
            {
                throw new InvalidOperationException("No orders found in OrderSchedule.csv for shift: " + shiftId);
            }

            if (rows.Count != shift.count)
            {
                throw new InvalidOperationException(
                    "Order count mismatch for shift " + shiftId + ": expected " + shift.count + ", got " + rows.Count);
            }

            int[] releases = new int[rows.Count];
            int[] dues = new int[rows.Count];
            int[] fees = new int[rows.Count];

            for (int r = 0; r < rows.Count; r++)
            {
                OrderRow row = rows[r];
                if (row.OrderIndex != r + 1)
                {
                    throw new InvalidOperationException(
                        "Order sequence gap in shift " + shiftId + " at row " + (r + 1));
                }

                if (row.Release < 0 || row.Deadline <= row.Release || row.Deadline > shift.limit)
                {
                    throw new InvalidOperationException(
                        "Invalid release/deadline window in shift " + shiftId + " order #" + row.OrderIndex);
                }

                if (string.Equals(row.Pickup, row.Dropoff, StringComparison.Ordinal))
                {
                    throw new InvalidOperationException(
                        "Pickup and drop-off cannot match in shift " + shiftId + " order #" + row.OrderIndex);
                }

                releases[r] = row.Release;
                dues[r] = row.Deadline;
                fees[r] = row.Fee;
            }

            ShiftHazardForecast.WavePacingSummary summary = ShiftHazardForecast.SummarizeOrders(i + 1, releases, dues, fees);
            if (summary.TotalFee < shift.stars[2])
            {
                throw new InvalidOperationException(
                    "Shift " + shiftId + " total fee RM " + summary.TotalFee +
                    " is below 3-star threshold RM " + shift.stars[2]);
            }

            report.AppendLine(string.Format(
                CultureInfo.InvariantCulture,
                "  Shift {0} ({1}): {2} orders, {3}s limit, RM {4} total (3* >= RM {5}), min/avg window {6}s/{7:0.0}s [{8}]",
                shift.id,
                shift.name,
                summary.OrderCount,
                shift.limit,
                summary.TotalFee,
                shift.stars[2],
                summary.MinWindowSec,
                summary.AverageWindowSec,
                summary.PressureTier));
        }

        VerifyHazardTransitions(report);
        Debug.Log(report.ToString());
    }

    private static void VerifyHazardTransitions(StringBuilder report)
    {
        float[] clocks = new float[] { 0f, 25f, 35f, 50f, 65f, 80f };
        ShiftHazardForecast.HazardPhase[] expectedL2 = new ShiftHazardForecast.HazardPhase[]
        {
            ShiftHazardForecast.HazardPhase.Inactive,
            ShiftHazardForecast.HazardPhase.Approaching,
            ShiftHazardForecast.HazardPhase.Active,
            ShiftHazardForecast.HazardPhase.Cleared,
            ShiftHazardForecast.HazardPhase.Cleared,
            ShiftHazardForecast.HazardPhase.Cleared
        };
        ShiftHazardForecast.HazardPhase[] expectedL3 = new ShiftHazardForecast.HazardPhase[]
        {
            ShiftHazardForecast.HazardPhase.Inactive,
            ShiftHazardForecast.HazardPhase.Inactive,
            ShiftHazardForecast.HazardPhase.Inactive,
            ShiftHazardForecast.HazardPhase.Approaching,
            ShiftHazardForecast.HazardPhase.Active,
            ShiftHazardForecast.HazardPhase.Cleared
        };

        for (int i = 0; i < clocks.Length; i++)
        {
            ShiftHazardForecast.HazardStatus s2 = ShiftHazardForecast.Evaluate(1, false, clocks[i]);
            if (!s2.HasHazard || s2.Phase != expectedL2[i])
            {
                throw new InvalidOperationException(
                    "Unexpected Level 2 hazard phase at " + clocks[i] + "s: " + s2.Phase);
            }

            ShiftHazardForecast.HazardStatus s3 = ShiftHazardForecast.Evaluate(2, false, clocks[i]);
            if (!s3.HasHazard || s3.Phase != expectedL3[i])
            {
                throw new InvalidOperationException(
                    "Unexpected Level 3 hazard phase at " + clocks[i] + "s: " + s3.Phase);
            }
        }

        ShiftHazardForecast.HazardStatus l1Status = ShiftHazardForecast.Evaluate(0, false, 35f);
        ShiftHazardForecast.HazardStatus s2Challenge = ShiftHazardForecast.Evaluate(1, true, 35f);
        if (l1Status.HasHazard || s2Challenge.HasHazard)
        {
            throw new InvalidOperationException("Level 1 and Challenge S2 must not activate main-shift hazards.");
        }

        ShiftHazardForecast.EndlessSeedPreset[] presets = ShiftHazardForecast.SeedPresets;
        if (presets == null || presets.Length != 4)
        {
            throw new InvalidOperationException("Expected 4 Endless seed presets in ShiftHazardForecast.");
        }

        report.AppendLine("  Hazard state checks (0/25/35/50/65/80s): PASS | Endless seed presets: " + presets.Length);
    }

    private static Dictionary<string, List<OrderRow>> LoadOrderSchedule(string csvPath)
    {
        string[] lines = File.ReadAllLines(csvPath, Encoding.UTF8);
        if (lines.Length <= 1)
        {
            throw new InvalidOperationException("OrderSchedule.csv has no order rows.");
        }

        Dictionary<string, List<OrderRow>> map = new Dictionary<string, List<OrderRow>>(StringComparer.Ordinal);
        for (int i = 1; i < lines.Length; i++)
        {
            string line = lines[i].Trim();
            if (string.IsNullOrEmpty(line))
            {
                continue;
            }

            string[] cols = line.Split(',');
            if (cols.Length != 7)
            {
                throw new InvalidOperationException("Malformed CSV row at line " + (i + 1) + ": " + line);
            }

            OrderRow row = new OrderRow
            {
                Level = cols[0].Trim(),
                OrderIndex = int.Parse(cols[1].Trim(), CultureInfo.InvariantCulture),
                Release = int.Parse(cols[2].Trim(), CultureInfo.InvariantCulture),
                Pickup = cols[3].Trim(),
                Dropoff = cols[4].Trim(),
                Fee = int.Parse(cols[5].Trim(), CultureInfo.InvariantCulture),
                Deadline = int.Parse(cols[6].Trim(), CultureInfo.InvariantCulture)
            };

            List<OrderRow> list;
            if (!map.TryGetValue(row.Level, out list))
            {
                list = new List<OrderRow>();
                map[row.Level] = list;
            }
            list.Add(row);
        }

        return map;
    }
}
#endif
