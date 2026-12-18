using System;

namespace FerryPop
{
    // Starting stock for the whole campaign. Spend a copy, never the configuration.
    [Serializable]
    public sealed class BoosterStock
    {
        public const int MaxUses = 99;
        public int undo = 5;
        public int shuffle = 2;
        public int reserve = 3;
        public int magnet = 2;

        public BoosterStock Copy() => (BoosterStock)MemberwiseClone();

        public void Validate()
        {
            void Check(int uses, string name)
            {
                if (uses < 0 || uses > MaxUses)
                    throw new ArgumentException($"Số lượt {name} phải từ 0 đến {MaxUses}.");
            }
            Check(undo, "Hoàn tác");
            Check(shuffle, "Tráo xe");
            Check(reserve, "Dự bị");
            Check(magnet, "Nam châm");
        }
    }
}
