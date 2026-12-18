using System;
using System.Collections.Generic;

namespace FerryPop
{
    // The same snapshot owns the wallet and all one-time receipts. An award
    // is committed before the animation and cannot be paid again by replaying it.
    [Serializable]
    public sealed class CampaignSave
    {
        public int undoDelta, shuffleDelta, reserveDelta, magnetDelta;
        public List<StageRecord> stages = new List<StageRecord>();
    }

    [Serializable]
    public sealed class StageRecord
    {
        public string key;
        public bool cleared, hintGiven, hintPending, firstGiven, secondGiven;
        public int losses;
    }

    public sealed class CampaignProgress
    {
        readonly CampaignSave data;
        readonly BoosterStock start;
        StageRecord stage;
        bool countedLoss;

        public BoosterStock Stock { get; }
        public bool HintPending => stage.hintPending && Stock.assistance.enabled && Stock.Empty;
        public int Losses => stage.losses;

        public CampaignProgress(BoosterStock initial, CampaignSave snapshot = null)
        {
            initial.Validate();
            start = initial.Copy();
            data = snapshot ?? new CampaignSave();
            data.stages ??= new List<StageRecord>();
            Stock = initial.Copy();
            Stock.isBalance = true;
            Stock.undo = Math.Max(0, start.undo + data.undoDelta);
            Stock.shuffle = Math.Max(0, start.shuffle + data.shuffleDelta);
            Stock.reserve = Math.Max(0, start.reserve + data.reserveDelta);
            Stock.magnet = Math.Max(0, start.magnet + data.magnetDelta);
        }

        public CampaignSave Snapshot()
        {
            data.undoDelta = Stock.undo - start.undo;
            data.shuffleDelta = Stock.shuffle - start.shuffle;
            data.reserveDelta = Stock.reserve - start.reserve;
            data.magnetDelta = Stock.magnet - start.magnet;
            return data;
        }

        public bool Cleared(string key) => data.stages.Exists(s => s.key == key && s.cleared);

        // Only a real load begins a new attempt. Undo and failed rescues redraw
        // the current attempt and cannot advance a loss streak.
        public bool Begin(string key)
        {
            stage = data.stages.Find(s => s.key == key);
            if (stage == null)
            {
                stage = new StageRecord { key = key };
                data.stages.Add(stage);
            }
            countedLoss = false;
            bool guide = HintPending;
            stage.hintPending = false;
            return guide;
        }

        BoosterReward Grant(BoosterReward reward)
        {
            if (reward == null || reward.Empty) return null;
            reward.Validate();
            Stock.undo += reward.undo;
            Stock.shuffle += reward.shuffle;
            Stock.reserve += reward.reserve;
            Stock.magnet += reward.magnet;
            return reward.Copy();
        }

        public BoosterReward Win(BoosterReward rewards)
        {
            stage.losses = 0;
            stage.hintPending = false;
            if (stage.cleared) return null;
            var grant = Grant(rewards);
            stage.cleared = true;
            return grant;
        }

        public BoosterReward Lose()
        {
            if (countedLoss) return null;
            countedLoss = true;
            var rule = Stock.assistance;
            if (stage.cleared || !rule.enabled || !Stock.Empty) return null;

            stage.losses = Math.Min(BoosterStock.MaxUses, stage.losses + 1);
            if (stage.losses >= rule.hintAt && !stage.hintGiven)
            {
                stage.hintGiven = true;
                stage.hintPending = true;
            }
            if (stage.losses >= rule.firstAt && !stage.firstGiven)
            {
                stage.firstGiven = true;
                return Grant(rule.firstReward);
            }
            if (stage.losses >= rule.secondAt && !stage.secondGiven)
            {
                stage.secondGiven = true;
                return Grant(rule.secondReward);
            }
            return null;
        }
    }
}
