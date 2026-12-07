using System.Collections.Generic;
using NUnit.Framework;
using UrbanGenesis.Simulation;

namespace UrbanGenesis.Tests
{
    [TestFixture]
    public class UxTests
    {
        private static CitySimulation Town()
        {
            var city = new CitySimulation(5);
            city.Treasury.Enable(1e7);
            city.SpawnChance = 1.0;
            city.Economy.DemandDrivesGrowth = false;
            city.PlaceRoad(city.PlanRoad(new Vec2(-300, 0), null, new Vec2(0, 0), RoadType.Street));
            city.PlaceRoad(city.PlanRoad(new Vec2(0, 0), null, new Vec2(300, 0), RoadType.Street));
            return city;
        }

        [Test]
        public void TheZoneGuideListsBuildingsSizesAndPeople()
        {
            CitySimulation city = Town();
            foreach (ZoneType zone in new[] { ZoneType.Residential, ZoneType.DenseResidential, ZoneType.Commercial, ZoneType.Industrial })
            {
                string text = ZoneGuide.Describe(city, zone);
                StringAssert.Contains("plots", text);
                StringAssert.Contains("tax a week", text);
                StringAssert.Contains("Demand now", text);
            }

            StringAssert.Contains("residents", ZoneGuide.Describe(city, ZoneType.Residential));
            StringAssert.Contains("jobs", ZoneGuide.Describe(city, ZoneType.Industrial));
        }

        [Test]
        public void NothingBlocksGrowthInAFreshCity()
        {
            CitySimulation city = Town();
            Assert.AreEqual("", city.Economy.GrowthBlocker(ZoneType.Residential));
            Assert.AreEqual("", city.Economy.GrowthBlocker(ZoneType.None));
        }

        [Test]
        public void ReachingAMilestoneRaisesAnEventWithItsIndex()
        {
            CitySimulation city = Town();
            var reached = new List<int>();
            city.MilestoneReached += i => reached.Add(i);
            city.FillZone(new Vec2(-150, 12), ZoneType.Residential);
            city.FillZone(new Vec2(-150, -12), ZoneType.Residential);
            city.FillZone(new Vec2(150, 12), ZoneType.Residential);
            city.FillZone(new Vec2(150, -12), ZoneType.Residential);
            for (int i = 0; i < 800 && reached.Count == 0; i++) { city.Step(); }
            Assert.AreEqual(1, reached.Count);
            Assert.AreEqual(0, reached[0]);
        }

        [Test]
        public void SpeedLevelsMapToTheirMultipliers()
        {
            Assert.AreEqual(0.0, TickClock.MultiplierOf(0));
            Assert.AreEqual(1.0, TickClock.MultiplierOf(1));
            Assert.AreEqual(8.0, TickClock.MultiplierOf(TickClock.MaxSpeedLevel));
        }
    }
}
