using System;
using System.Linq;
using UnityEngine;

namespace FerryPop
{
    public static class Catalog
    {
        // Populate an initialized instance so older files inherit missing settings.
        // An explicit zero is meaningful for boosters and must survive loading.
        public static LevelData FromJson(string json)
        {
            var level = new LevelData();
            JsonUtility.FromJsonOverwrite(json, level);
            level.boosters ??= new BoosterLimits();
            return level;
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
