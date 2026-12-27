using System.Collections.Generic;
using System.Linq;
using Hp2BaseMod;
using HpuGirls = HuniePopUltimate.Girls;
using HpuLocations = HuniePopUltimate.LocationIds;
using UnityEngine;

namespace ExtraPairs;

/// <summary>
/// Enforces:
/// 1) If SingleDate is installed (and enabled by config), Tiffany x Audrey unlocks only after dating Tiffany
///    on a single-date and reaching lovers with Audrey on a single-date.
/// 2) When enabled by config, before meeting Tiffany x Audrey, Tiffany and Audrey only appear at
///    HuniePop Ultimate sim/date locations (excluding the meeting for their pair at the Airport).
/// </summary>
internal static class LocationAndSingleDateGating
{
    private static readonly HashSet<RelativeId> HPU_RESTRICTED_GIRLS = new()
    {
        HpuGirls.Tiffany,
        HpuGirls.Audrey
    };

    private static ExpandedLocationManager _hookedLocationManager;

    public static void Initialize()
    {
        ModInterface.Events.FinderSlotsPopulate += OnFinderSlotsPopulate;
        ModInterface.Events.PreLoadPlayerFile += OnPreLoadPlayerFile;
        ModInterface.Events.PostFinderSlotsPopulate += OnPostFinderSlotsPopulate;
        ModInterface.Events.LocationManagerReady += OnLocationManagerReady;
    }

    public static void Cleanup()
    {
        ModInterface.Events.FinderSlotsPopulate -= OnFinderSlotsPopulate;
        ModInterface.Events.PreLoadPlayerFile -= OnPreLoadPlayerFile;
        ModInterface.Events.PostFinderSlotsPopulate -= OnPostFinderSlotsPopulate;
        ModInterface.Events.LocationManagerReady -= OnLocationManagerReady;

        if (_hookedLocationManager != null)
        {
            _hookedLocationManager.PreLocationDepart -= OnPreLocationDepart;
            _hookedLocationManager = null;
        }
    }

    private static void OnLocationManagerReady(LocationManager locationManager)
    {
        if (_hookedLocationManager != null)
        {
            _hookedLocationManager.PreLocationDepart -= OnPreLocationDepart;
        }

        _hookedLocationManager = locationManager?.GetExpansion();
        if (_hookedLocationManager != null)
        {
            _hookedLocationManager.PreLocationDepart += OnPreLocationDepart;
        }
    }

    private static void OnFinderSlotsPopulate(FinderSlotPopulateEventArgs args)
    {
        if (args == null || !Plugin.HasSingleDate || !Plugin.EnablePairMeetingRequirements.Value)
        {
            return;
        }

        var tiffanyAudreyDef = GetTiffanyAudreyPairDef();
        if (tiffanyAudreyDef == null)
        {
            return;
        }

        var pairFile = Game.Persistence?.playerFile?.GetPlayerFileGirlPair(tiffanyAudreyDef);
        if (pairFile != null && pairFile.relationshipType != GirlPairRelationshipType.UNKNOWN)
        {
            return;
        }

        if (!SingleDateBridge.HasMetSingleDatePrerequisites(HpuGirls.Tiffany, HpuGirls.Audrey))
        {
            args.RemovePairFromAllPools(Ids.Pairs.TiffanyAudrey);
        }
    }

    private static void OnPreLoadPlayerFile(PlayerFile playerFile)
    {
        RelocateDisplacedFinderSlots(playerFile);
    }

    private static void OnPostFinderSlotsPopulate(PlayerFile playerFile)
    {
        RelocateDisplacedFinderSlots(playerFile);
    }

    private static void RelocateDisplacedFinderSlots(PlayerFile playerFile)
    {
        if (!Plugin.RestrictToHpuLocationsBeforeMeeting.Value
            || playerFile?.finderSlots == null
            || IsTiffanyAudreyMet(playerFile))
        {
            return;
        }

        var tiffanyAudreyDef = GetTiffanyAudreyPairDef();

        var displacedSlots = playerFile.finderSlots
            .Where(s => s?.girlPairDefinition != null
                && s.girlPairDefinition != tiffanyAudreyDef
                && HasHpuRestrictedGirl(s.girlPairDefinition)
                && !IsHpuSimLocation(s.locationDefinition))
            .ToList();

        if (displacedSlots.Count == 0)
        {
            return;
        }

        var hpuSimSlots = playerFile.finderSlots
            .Where(s => s != null
                && IsHpuSimLocation(s.locationDefinition)
                && s.locationDefinition != playerFile.locationDefinition)
            .ToList();

        foreach (var sourceSlot in displacedSlots)
        {
            var targetSlot = hpuSimSlots.FirstOrDefault(s => s.girlPairDefinition == null)
                ?? hpuSimSlots.FirstOrDefault(s =>
                    s.girlPairDefinition != tiffanyAudreyDef
                    && !HasHpuRestrictedGirl(s.girlPairDefinition)
                    && playerFile.GetPlayerFileGirlPair(s.girlPairDefinition)?.relationshipType != GirlPairRelationshipType.UNKNOWN)
                ?? hpuSimSlots.FirstOrDefault(s =>
                    s.girlPairDefinition != tiffanyAudreyDef
                    && !HasHpuRestrictedGirl(s.girlPairDefinition));

            if (targetSlot == null)
            {
                break;
            }

            SwapSlotContents(sourceSlot, targetSlot);
        }
    }

    private static void OnPreLocationDepart(LocationDepartArgs args)
    {
        if (!Plugin.RestrictToHpuLocationsBeforeMeeting.Value)
        {
            return;
        }

        var playerFile = Game.Persistence?.playerFile;
        var locationDef = args?.to;
        var girlPairDef = args?.girlPairDef;
        if (playerFile == null || locationDef == null || girlPairDef == null)
        {
            return;
        }

        if (!IsDateLocation(locationDef))
        {
            return;
        }

        var tiffanyAudreyDef = GetTiffanyAudreyPairDef();
        if (girlPairDef == tiffanyAudreyDef || IsTiffanyAudreyMet(playerFile) || !HasHpuRestrictedGirl(girlPairDef))
        {
            return;
        }

        if (IsHpuDateLocation(locationDef))
        {
            return;
        }

        var replacement = PickValidHpuDateLocation(playerFile);
        if (replacement != null)
        {
            args.to = replacement;
        }
    }

    private static void SwapSlotContents(PlayerFileFinderSlot a, PlayerFileFinderSlot b)
    {
        var tempPair = a.girlPairDefinition;
        var tempFlipped = a.sidesFlipped;

        a.girlPairDefinition = b.girlPairDefinition;
        a.sidesFlipped = b.sidesFlipped;

        b.girlPairDefinition = tempPair;
        b.sidesFlipped = tempFlipped;
    }

    private static LocationDefinition PickValidHpuDateLocation(PlayerFile playerFile)
    {
        var currentTime = (ClockDaytimeType)(playerFile.daytimeElapsed % 4);
        var hpuDates = Game.Data.Locations.GetAll()
            .Where(l => l != null && IsHpuLocation(l) && l.GetExpansion().AllowNormal)
            .ToList();

        var timeMatching = hpuDates
            .Where(l => l.GetExpansion().DateTimes?.Contains(currentTime) == true)
            .ToList();

        var pool = timeMatching.Count > 0 ? timeMatching : hpuDates;
        if (pool.Count == 0)
        {
            return null;
        }

        return pool[Random.Range(0, pool.Count)];
    }

    private static GirlPairDefinition GetTiffanyAudreyPairDef()
    {
        var runtimeId = ModInterface.Data.GetRuntimeDataId(GameDataType.GirlPair, Ids.Pairs.TiffanyAudrey);
        return runtimeId >= 0 ? Game.Data.GirlPairs.Get(runtimeId) : null;
    }

    private static bool IsTiffanyAudreyMet(PlayerFile playerFile)
    {
        var tiffanyAudreyDef = GetTiffanyAudreyPairDef();
        if (tiffanyAudreyDef == null || playerFile == null)
        {
            return false;
        }

        var pairFile = playerFile.GetPlayerFileGirlPair(tiffanyAudreyDef);
        return pairFile != null && pairFile.relationshipType != GirlPairRelationshipType.UNKNOWN;
    }

    private static bool HasHpuRestrictedGirl(GirlPairDefinition pairDef)
    {
        if (pairDef == null)
        {
            return false;
        }

        return IsHpuRestrictedGirl(pairDef.girlDefinitionOne) || IsHpuRestrictedGirl(pairDef.girlDefinitionTwo);
    }

    private static bool IsHpuRestrictedGirl(GirlDefinition girlDef)
    {
        if (girlDef == null)
        {
            return false;
        }

        var dataId = ModInterface.Data.GetDataId(GameDataType.Girl, girlDef.id);
        return HPU_RESTRICTED_GIRLS.Contains(dataId);
    }

    private static bool IsHpuLocation(LocationDefinition locDef)
    {
        if (locDef == null)
        {
            return false;
        }

        var dataId = ModInterface.Data.GetDataId(GameDataType.Location, locDef.id);
        return dataId.SourceId == HuniePopUltimate.Plugin.ModId;
    }

    private static bool IsHpuSimLocation(LocationDefinition locDef)
        => IsHpuLocation(locDef) && locDef.GetExpansion().AllowSim;

    private static bool IsHpuDateLocation(LocationDefinition locDef)
    {
        if (!IsHpuLocation(locDef))
        {
            return false;
        }

        var dataId = ModInterface.Data.GetDataId(GameDataType.Location, locDef.id);
        return locDef.GetExpansion().AllowNormal || dataId == HpuLocations.BedRoomDate;
    }

    private static bool IsDateLocation(LocationDefinition locDef)
    {
        if (locDef == null)
        {
            return false;
        }

        if (locDef.locationType == LocationType.DATE || locDef.GetExpansion().AllowNormal)
        {
            return true;
        }

        var dataId = ModInterface.Data.GetDataId(GameDataType.Location, locDef.id);
        return dataId == HpuLocations.BedRoomDate;
    }
}
