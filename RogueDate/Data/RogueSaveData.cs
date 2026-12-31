using System;
using System.Collections.Generic;
using Hp2BaseMod;
using RogueDate.Modding;

namespace RogueDate.Data;

[Serializable]
public sealed class RogueRunRecord
{
    public string TimestampUtc { get; set; }
    public bool Victory { get; set; }
    public int DatesCompleted { get; set; }
    public int WingsEarned { get; set; }
    public List<RelativeId> Challenges { get; set; } = new();
    public List<string> BossPairNames { get; set; } = new();
}

[Serializable]
public sealed class RogueProfileData
{
    public int SlotIndex { get; set; }
    public bool IntroCutsceneSeen { get; set; }
    public int RunsAttempted { get; set; }
    public int RunsCompleted { get; set; }

    public List<RelativeId> ClearedChallenges { get; set; } = new();
    public List<RelativeId> UnlockedPassiveGifts { get; set; } = new();
    public List<RelativeId> UnlockedOutfits { get; set; } = new();
    public List<RogueRunRecord> RunHistory { get; set; } = new();
    public RogueRunState ActiveRun { get; set; }

    public int HighestChallengeCleared
    {
        get
        {
            if (ClearedChallenges == null || ClearedChallenges.Count == 0) return 0;
            var highest = 0;
            for (var i = 0; i < ClearedChallenges.Count; i++)
            {
                var ch = RogueModInterface.Challenges.Get(ClearedChallenges[i]);
                if (ch != null && ch.Order > highest)
                {
                    highest = ch.Order;
                }
            }
            return highest;
        }
    }

    public bool HasClearedChallenge(RelativeId challengeId)
        => challengeId != RelativeId.Default
        && ClearedChallenges != null
        && ClearedChallenges.Contains(challengeId);

    public bool TryMarkChallengeCleared(RelativeId challengeId)
    {
        if (challengeId == RelativeId.Default || HasClearedChallenge(challengeId)) return false;
        ClearedChallenges.Add(challengeId);
        return true;
    }

    public void Clean()
    {
        ClearedChallenges ??= new List<RelativeId>();
        UnlockedPassiveGifts ??= new List<RelativeId>();
        UnlockedOutfits ??= new List<RelativeId>();
        RunHistory ??= new List<RogueRunRecord>();
        ActiveRun?.Clean();
    }
}

[Serializable]
public sealed class RogueSaveData
{
    public bool SkipCutscenes { get; set; }
    public bool HologramAllGirls { get; set; }
    public List<RogueProfileData> Profiles { get; set; } = new();

    public RogueProfileData GetOrCreateProfile(int slotIndex)
    {
        for (var i = 0; i < Profiles.Count; i++)
        {
            if (Profiles[i].SlotIndex == slotIndex) return Profiles[i];
        }

        var profile = new RogueProfileData { SlotIndex = slotIndex };
        profile.Clean();
        Profiles.Add(profile);
        return profile;
    }

    public void Clean()
    {
        Profiles ??= new List<RogueProfileData>();
        for (var i = 0; i < Profiles.Count; i++)
        {
            Profiles[i]?.Clean();
        }
    }
}
