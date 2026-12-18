using System;
using System.Linq;
using UnityEngine;

namespace FerryPop
{
    public static class Catalog
    {
        // Populate an initialized instance so a legacy file keeps the seven-berth
        // default. An explicit zero still reaches validation as an invalid value.
        public static LevelData FromJson(string json)
        {
            var level = new LevelData();
            JsonUtility.FromJsonOverwrite(json, level);
            level.firstClearRewards ??= new BoosterReward();
            return level;
        }

        public static BoosterStock ParseBoosters(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) throw new ArgumentException("Tệp kho booster trống.");
            var stock = new BoosterStock();
            JsonUtility.FromJsonOverwrite(json, stock);
            stock.assistance ??= new LossAssistance();
            return stock;
        }

        public static BoosterStock LoadBoosters()
        {
            var asset = Resources.Load<TextAsset>("BoosterStock");
            if (!asset) throw new InvalidOperationException("Không tìm thấy Resources/BoosterStock.json.");
            var stock = ParseBoosters(asset.text);
            stock.Validate();
            return stock;
        }

        public static LevelData[] Load()
        {
            var levels = Resources.LoadAll<TextAsset>("Levels")
                .Select(x => FromJson(x.text))
                .OrderBy(level => level.id).ToArray();
            if (levels.Length == 0) throw new InvalidOperationException("No levels found.");
            for (int i = 0; i < levels.Length; i++)
            {
                levels[i].Validate();
                if (i > 0 && levels[i].id == levels[i-1].id)
                    throw new ArgumentException("Duplicate level id " + levels[i].id);
            }
            return levels;
        }
    }
}
