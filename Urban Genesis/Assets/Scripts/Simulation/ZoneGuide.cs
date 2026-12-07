using System;
using System.Collections.Generic;
using System.Text;

namespace UrbanGenesis.Simulation
{
    /// <summary>
    /// What a zone type will grow, in plain words: building kinds and sizes, people or jobs, rough income, and what it needs.
    /// Shown when the player picks a zone tool, so they know what they are asking for.
    /// </summary>
    public static class ZoneGuide
    {
        public static string Name(ZoneType zone)
        {
            switch (zone)
            {
                case ZoneType.Residential: return "Residential zone";
                case ZoneType.DenseResidential: return "Dense residential zone";
                case ZoneType.Commercial: return "Commercial zone";
                case ZoneType.Industrial: return "Industrial zone";
                default: return "Zone";
            }
        }

        public static string ShapeName(BuildingShape shape)
        {
            var sb = new StringBuilder();
            string raw = shape.ToString();
            for (int i = 0; i < raw.Length; i++)
            {
                if (i > 0 && char.IsUpper(raw[i])) { sb.Append(' '); }
                sb.Append(i > 0 && char.IsUpper(raw[i]) ? char.ToLowerInvariant(raw[i]) : raw[i]);
            }

            return sb.ToString();
        }

        /// <summary>One line about the zone and one line per kind of building it grows.</summary>
        public static string Describe(CitySimulation sim, ZoneType zone)
        {
            var text = new StringBuilder();
            text.Append(Name(zone)).Append(": ");
            switch (zone)
            {
                case ZoneType.Residential: text.Append("small houses; the city's homes and its workers."); break;
                case ZoneType.DenseResidential: text.Append("apartment blocks and high-rises: many homes on little land."); break;
                case ZoneType.Commercial: text.Append("shops, offices and malls: jobs, and places residents shop."); break;
                default: text.Append("sheds, warehouses and factories: jobs, and the goods that shops sell."); break;
            }

            text.Append("\nFree to zone, buildings grow by themselves where there is road frontage and demand. They need power, water and sewage (once the city has 100 residents) and a road to reach jobs and shops.\n");
            EconomyParameters p = sim.Economy.Parameters;
            CityTreasury t = sim.Treasury;
            var seen = new HashSet<string>();
            foreach (BuildingTemplate b in BuildingCatalog.ForZone(zone))
            {
                string key = b.Shape + "/" + b.Width + "x" + b.Depth;
                if (!seen.Add(key)) { continue; }
                double floors = (b.MinFloors + b.MaxFloors) / 2.0;
                text.Append("- ").Append(ShapeName(b.Shape)).Append(", ").Append(b.Width).Append("x").Append(b.Depth).Append(" plots");
                if (b.Homes > 0)
                {
                    double people = b.Homes * 3.0;
                    text.Append(": about ").Append((int)Math.Round(people)).Append(" residents, up to ")
                        .Append(CitySimulation.FormatMoney(people * p.WorkingShare * t.TaxPerEmployedWorkerPerWeek)).Append(" tax a week");
                }
                else
                {
                    EconomyProfile profile = p.ProfileOf(b.Shape);
                    double units = b.Width * b.Depth * floors;
                    double jobs = profile.Jobs * units;
                    double income = jobs * t.TaxPerEmployedWorkerPerWeek + (zone == ZoneType.Commercial ? profile.Service * units * t.TaxPerShopperServedPerWeek : 0.0);
                    text.Append(": about ").Append((int)Math.Round(jobs)).Append(" jobs, up to ").Append(CitySimulation.FormatMoney(income)).Append(" tax a week");
                }

                text.Append('\n');
            }

            double demand = sim.Economy.DemandFor(zone);
            text.Append("Demand now: ").Append((int)Math.Round(Math.Max(0.0, Math.Min(1.0, demand)) * 100.0)).Append("%");
            string blocker = sim.Economy.GrowthBlocker(zone);
            if (blocker.Length > 0) { text.Append("\n").Append(blocker); }
            return text.ToString();
        }
    }
}
