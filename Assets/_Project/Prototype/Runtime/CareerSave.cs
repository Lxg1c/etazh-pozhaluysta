using System;
using UnityEngine;

namespace Etazh.Prototype
{
    internal static class CareerSave
    {
        private const string Key = "Etazh.Career.v1";

        [Serializable]
        private struct Data
        {
            public int Completed;
            public int Money;
            public Upgrade Owned;
            public Upgrade Installed;
            public int Missions;
            public int Level;
            public int SpeedLevel;
        }

        internal static Career Load(out int refund)
        {
            refund = 0;
            if (!PlayerPrefs.HasKey(Key))
                return new Career();
            try
            {
                var data = JsonUtility.FromJson<Data>(PlayerPrefs.GetString(Key));
                // Saves before permanent levels used two separate capacity modules.
                const Upgrade oldCabin = (Upgrade)4;
                const Upgrade oldCables = (Upgrade)8;
                int credit = 0;
                if (data.Level == 0)
                {
                    if ((data.Owned & oldCabin) != 0) credit += 980;
                    if ((data.Owned & oldCables) != 0) credit += 450;
                    data.Owned &= ~(oldCabin | oldCables);
                    data.Installed &= ~(oldCabin | oldCables);
                }
                var career = new Career(data.Completed, data.Money + credit, data.Owned, data.Installed,
                    data.Missions, data.Level == 0 ? 1 : data.Level, data.SpeedLevel == 0 ? 1 : data.SpeedLevel);
                refund = credit;
                return career;
            }
            catch (ArgumentException)
            {
                Debug.LogWarning("Не удалось прочитать сохранение карьеры.");
                return new Career();
            }
        }

        internal static void Store(Career career)
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(new Data
            {
                Completed = career.Completed, Money = career.Money, Missions = career.Missions,
                Owned = career.Owned, Installed = career.Installed, Level = career.Level, SpeedLevel = career.SpeedLevel
            }));
            PlayerPrefs.Save();
        }
    }
}
