using System;
using DunyaMutfagi.Data;

namespace DunyaMutfagi.Menu
{
    /// <summary>Dünyadaki bir ülkenin yeri: kıta ve kıta içindeki ülke sırası.</summary>
    public readonly struct CountryRef
    {
        public readonly int continent;
        public readonly int country;

        public CountryRef(int continent, int country)
        {
            this.continent = continent;
            this.country = country;
        }

        public WorldData.Country Get(WorldData world) => world.continents[continent].countries[country];

        public override string ToString() => $"({continent},{country})";
    }

    /// <summary>
    /// Oyundan "Devam" ile menüye dönünce nereye gidileceği:
    /// son oynanan ülkede bitmemiş tarif varsa o ülkenin listesi açılır; bittiyse açılış sırasındaki
    /// bitmemiş ilk ülkeye uçak uçar; hiç kalmadıysa ana ekran gösterilir.
    /// </summary>
    public static class JourneyPlanner
    {
        public enum Kind { Home, ShowCountry, FlyToCountry }

        public readonly struct Plan
        {
            public readonly Kind kind;
            public readonly CountryRef from;
            public readonly CountryRef to;

            public Plan(Kind kind, CountryRef from, CountryRef to)
            {
                this.kind = kind;
                this.from = from;
                this.to = to;
            }
        }

        public static Plan Decide(WorldData world, LevelData lastLevel, Func<LevelData, bool> isCompleted)
        {
            if (world == null || lastLevel == null || !TryFindCountry(world, lastLevel, out var from))
                return new Plan(Kind.Home, default, default);

            if (HasUnfinishedDish(from.Get(world), isCompleted))
                return new Plan(Kind.ShowCountry, from, from);

            // Açılış sırasında bu ülkeden sonra gelen, bitmemiş tarifi olan ilk ülke
            bool passed = false;
            for (int ci = 0; ci < world.continents.Count; ci++)
            {
                var countries = world.continents[ci].countries;
                for (int i = 0; i < countries.Count; i++)
                {
                    if (!passed)
                    {
                        if (ci == from.continent && i == from.country) passed = true;
                        continue;
                    }
                    if (HasUnfinishedDish(countries[i], isCompleted))
                        return new Plan(Kind.FlyToCountry, from, new CountryRef(ci, i));
                }
            }
            return new Plan(Kind.Home, from, default);
        }

        public static bool TryFindCountry(WorldData world, LevelData level, out CountryRef result)
        {
            for (int ci = 0; ci < world.continents.Count; ci++)
            {
                var countries = world.continents[ci].countries;
                for (int i = 0; i < countries.Count; i++)
                    if (countries[i].dishes.Exists(d => d.level == level))
                    {
                        result = new CountryRef(ci, i);
                        return true;
                    }
            }
            result = default;
            return false;
        }

        static bool HasUnfinishedDish(WorldData.Country country, Func<LevelData, bool> isCompleted) =>
            country.dishes.Exists(d => d.level != null && !isCompleted(d.level));
    }
}
