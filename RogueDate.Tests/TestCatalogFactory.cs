using System;
using System.Collections.Generic;
using Hp2BaseMod;
using Hp2BaseMod.Serialization;
using RogueDate.Data;
using RogueDate.Systems;
using Xunit;

[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace RogueDate.Tests;

internal static class TestCatalogFactory
{
    public static RogueGirlCatalog CreateStandard(int girlCount = 8)
    {
        var catalog = new RogueGirlCatalog();
        var tokens = RogueBalanceConfig.AllTokenAffectionIds;

        for (var i = 1; i <= girlCount; i++)
        {
            var id = new RelativeId(-1, i);
            catalog.AddGirl(new RogueGirlMetadata
            {
                GirlId = id,
                Name = $"Girl{i}",
                FavoriteTokenId = tokens[(i - 1) % tokens.Count],
                LeastFavoriteTokenId = tokens[i % tokens.Count],
                BaggagePool = new List<RelativeId>
                {
                    new(-1, 100 + i * 3),
                    new(-1, 101 + i * 3),
                    new(-1, 102 + i * 3)
                }
            });
        }

        // Standard compatible pairs: (1,2), (3,4), (5,6), (7,8), plus cross-pair (1,3) & (2,4) if >=4
        for (var i = 1; i + 1 <= girlCount; i += 2)
        {
            catalog.AddCompatiblePair(new RelativeId(-1, i), new RelativeId(-1, i + 1));
        }

        if (girlCount >= 4)
        {
            catalog.AddCompatiblePair(new RelativeId(-1, 1), new RelativeId(-1, 3));
            catalog.AddCompatiblePair(new RelativeId(-1, 2), new RelativeId(-1, 4));
        }

        catalog.LocationIds.Add(LocationId.MassageSpa);
        catalog.LocationIds.Add(LocationId.Aquarium);
        catalog.LocationIds.Add(LocationId.Casino);
        catalog.LocationIds.Add(LocationId.RoyalSuite);

        catalog.DateGifts.Add(new RogueDateGiftInfo
        {
            ItemId = new RelativeId(-1, 50),
            Name = "Test Plushie",
            Description = "Removes Broken Hearts."
        });

        return catalog;
    }

    public sealed class DictResolver : ISourceIdResolver
    {
        private readonly Dictionary<int, string> _idToGuid = new();
        private readonly Dictionary<string, int> _guidToId = new(StringComparer.OrdinalIgnoreCase);

        public DictResolver(params (int id, string guid)[] entries)
        {
            _idToGuid[-1] = "HP2";
            _guidToId["HP2"] = -1;
            foreach (var (id, guid) in entries)
            {
                _idToGuid[id] = guid;
                _guidToId[guid] = id;
            }
        }

        public string GetSourceGuid(int sourceId) => _idToGuid[sourceId];
        public int GetSourceId(string sourceGuid) => _guidToId[sourceGuid];
    }
}
