using System;

namespace FerryPop
{
    [Serializable]
    public sealed class BoosterReward
    {
        public int undo, shuffle, reserve, magnet;
        public bool Empty => undo == 0 && shuffle == 0 && reserve == 0 && magnet == 0;
        public BoosterReward Copy() => (BoosterReward)MemberwiseClone();
        public void Validate() => BoosterStock.CheckCounts(undo, shuffle, reserve, magnet, BoosterStock.MaxUses);
    }

    [Serializable]
    public sealed class LossAssistance
    {
        public bool enabled = true;
        public int hintAt = 2, firstAt = 3, secondAt = 5;
        public BoosterReward firstReward = new BoosterReward { undo = 1 };
        public BoosterReward secondReward = new BoosterReward { reserve = 1 };

        public LossAssistance Copy()
        {
            var copy = (LossAssistance)MemberwiseClone();
            copy.firstReward = firstReward.Copy();
            copy.secondReward = secondReward.Copy();
            return copy;
        }

        public void Validate()
        {
            if (hintAt < 1 || firstAt <= hintAt || secondAt <= firstAt || secondAt > BoosterStock.MaxUses)
                throw new ArgumentException("Ba mốc thua phải tăng dần từ 1 đến 99.");
            if (firstReward == null || secondReward == null)
                throw new ArgumentException("Thiếu quà hỗ trợ.");
            firstReward.Validate();
            secondReward.Validate();
        }
    }

    [Serializable]
    public sealed class BoosterStock
    {
        public const int MaxUses = 99;
        public int undo = 3;
        public int shuffle = 1;
        public int reserve = 1;
        public int magnet = 1;
        public LossAssistance assistance = new LossAssistance();

        // Starting counts and individual grants are bounded in the editor.
        // A running balance can exceed 99 after several first clears.
        [NonSerialized] internal bool isBalance;
        public bool Empty => undo == 0 && shuffle == 0 && reserve == 0 && magnet == 0;

        public BoosterStock Copy()
        {
            var copy = (BoosterStock)MemberwiseClone();
            copy.assistance = assistance.Copy();
            return copy;
        }

        public void Validate()
        {
            CheckCounts(undo, shuffle, reserve, magnet, isBalance ? int.MaxValue : MaxUses);
            if (assistance == null) throw new ArgumentException("Thiếu cấu hình hỗ trợ.");
            assistance.Validate();
        }

        internal static void CheckCounts(int undo, int shuffle, int reserve, int magnet, int max)
        {
            void Check(int uses, string name)
            {
                if (uses < 0 || uses > max)
                    throw new ArgumentException($"Số lượt {name} phải từ 0 đến {max}.");
            }
            Check(undo, "Hoàn tác");
            Check(shuffle, "Tráo xe");
            Check(reserve, "Dự bị");
            Check(magnet, "Nam châm");
        }
    }
}
