using System;
using System.IO;
using System.Linq;
using DeepCast.Core;
using Xunit;

namespace DeepCast.Core.Tests
{
    public class BasicsTests
    {
        [Fact]
        public void Rng_same_seed_same_sequence()
        {
            var a = new Rng(42); var b = new Rng(42);
            for (int i = 0; i < 1000; i++) Assert.Equal(a.NextUInt(), b.NextUInt());
        }

        [Fact]
        public void Rng_double_in_range_and_roughly_uniform()
        {
            var r = new Rng(7);
            double sum = 0;
            for (int i = 0; i < 20000; i++) { double v = r.NextDouble(); Assert.InRange(v, 0, 0.9999999); sum += v; }
            Assert.InRange(sum / 20000, 0.48, 0.52);
        }

        [Fact]
        public void FixedClock_is_frame_rate_independent()
        {
            var c60 = new FixedClock(); var c120 = new FixedClock();
            int s60 = 0, s120 = 0;
            for (int i = 0; i < 60; i++) s60 += c60.Advance(1.0 / 60);
            for (int i = 0; i < 120; i++) s120 += c120.Advance(1.0 / 120);
            Assert.Equal(120, s60);
            Assert.Equal(120, s120);
        }

        [Fact]
        public void FixedClock_clamps_hitches()
        {
            var c = new FixedClock();
            Assert.Equal(FixedClock.MaxStepsPerFrame, c.Advance(2.0));
        }

        [Fact]
        public void Core_sources_do_not_reference_UnityEngine()
        {
            var dir = FindCoreDir();
            foreach (var f in Directory.GetFiles(dir, "*.cs", SearchOption.AllDirectories))
                Assert.DoesNotContain("UnityEngine", File.ReadAllText(f));
        }

        internal static string FindCoreDir()
        {
            var d = new DirectoryInfo(AppContext.BaseDirectory);
            while (d != null && !Directory.Exists(Path.Combine(d.FullName, "DeepCast", "Assets", "DeepCast", "Core"))) d = d.Parent;
            Assert.NotNull(d);
            return Path.Combine(d.FullName, "DeepCast", "Assets", "DeepCast", "Core");
        }
    }

    public class CatalogTests
    {
        [Fact]
        public void Every_spot_fish_exists_and_matches_water()
        {
            foreach (var spot in Catalog.Spots)
            foreach (var f in spot.Fish)
            {
                var sp = Catalog.Get(f.SpeciesId);
                Assert.NotNull(sp);
                Assert.Equal(spot.Water, sp.Water); // 바다 어종은 강에서 안 나온다
                Assert.True(f.Weight > 0);
            }
        }

        [Fact]
        public void Species_ids_unique_and_ranges_valid()
        {
            Assert.Equal(Catalog.AllSpecies.Length, Catalog.AllSpecies.Select(s => s.Id).Distinct().Count());
            foreach (var s in Catalog.AllSpecies)
            {
                Assert.True(s.LenMin > 0 && s.LenMax > s.LenMin, s.Id);
                Assert.True(s.DepthMax > s.DepthMin, s.Id);
                Assert.True(s.NibbleMax >= s.NibbleMin, s.Id);
                Assert.InRange(s.NibbleMax, 0, BiteTimeline.MaxNibbles);
                Assert.True(s.MainWindow > Config.Standard.StrikePerfectWindow, s.Id);
                Assert.False(string.IsNullOrEmpty(s.Desc));
            }
        }

        [Fact]
        public void Ready_spots_have_fish_and_start_spot_is_free()
        {
            foreach (var s in Catalog.Spots.Where(s => s.Ready)) Assert.NotEmpty(s.Fish);
            Assert.True(new Profile().IsUnlocked(Catalog.GetSpot("hangang")));
            Assert.False(new Profile().IsUnlocked(Catalog.GetSpot("yeongheung")));
        }

        [Fact]
        public void Seasons_by_month()
        {
            Assert.Equal(Season.Winter, Catalog.SeasonOf(12));
            Assert.Equal(Season.Spring, Catalog.SeasonOf(4));
        }
    }

    public class CastingTests
    {
        static readonly Config C = Config.Standard;

        [Fact]
        public void Judge_three_grades_with_config_windows()
        {
            Assert.Equal(CastGrade.Perfect, CastJudge.Judge(0.05, C));
            Assert.Equal(CastGrade.Perfect, CastJudge.Judge(-0.06, C));
            Assert.Equal(CastGrade.Good, CastJudge.Judge(0.10, C));
            Assert.Equal(CastGrade.Normal, CastJudge.Judge(0.3, C));
            Assert.Equal(CastGrade.Normal, CastJudge.Judge(double.NaN, C));
            Assert.Equal(CastGrade.Perfect, CastJudge.Judge(0.085, C, perfectBonus: 0.03)); // 미끼 슬롯 리듬 존 확대
        }

        [Fact]
        public void Perfect_flies_farther_and_tighter_than_normal()
        {
            double pd = 0, nd = 0, ps = 0, ns = 0;
            var r = new Rng(1);
            for (int i = 0; i < 400; i++)
            {
                var p = CastJudge.Resolve(0, 0.5, C.RingPerfectAt, 0, C, ref r, new Hotspot[0], 0);
                var n = CastJudge.Resolve(0, 0.5, double.NaN, 0, C, ref r, new Hotspot[0], 0);
                pd += p.Z; nd += n.Z; ps += Math.Abs(p.X); ns += Math.Abs(n.X);
                Assert.Equal(CastGrade.Perfect, p.Grade);
            }
            Assert.True(pd > nd * 1.15);
            Assert.True(ps < ns);
        }

        [Fact]
        public void Wind_pushes_landing_point()
        {
            var r1 = new Rng(3); var r2 = new Rng(3);
            var calm = CastJudge.Resolve(0, 0.5, C.RingPerfectAt, 0, C, ref r1, new Hotspot[0], 0);
            var windy = CastJudge.Resolve(0, 0.5, C.RingPerfectAt, -2, C, ref r2, new Hotspot[0], 0);
            Assert.True(windy.X < calm.X - 0.5);
        }

        [Fact]
        public void Hotspot_hit_detected()
        {
            var r = new Rng(5);
            CastJudge.Preview(0, 0.5, 0, C, out double x, out double z);
            var hs = new[] { new Hotspot { X = x, Z = z * (1 + C.PerfectDistanceBonus) } };
            var res = CastJudge.Resolve(0, 0.5, C.RingPerfectAt, 0, C, ref r, hs, 1);
            Assert.True(res.HitHotspot);
        }
    }

    public class SonarTests
    {
        static readonly Config C = Config.Standard;

        static WaterColumn Make(string spot, TimeOfDay t, ulong seed = 11)
        {
            var w = new WaterColumn();
            var r = new Rng(seed);
            w.Setup(Catalog.GetSpot(spot), t, Season.Winter, ref r, C);
            return w;
        }

        [Fact]
        public void Night_raises_catfish_probability_on_hangang()
        {
            int cat = Catalog.IndexOf(Catalog.Get("catfish"));
            Assert.True(Make("hangang", TimeOfDay.Night).Probability(cat) > Make("hangang", TimeOfDay.Day).Probability(cat) * 3);
        }

        [Fact]
        public void Contacts_only_from_spot_table()
        {
            for (ulong s = 1; s < 30; s++)
            {
                var w = Make("yeongheung", TimeOfDay.Dusk, s);
                var ids = Catalog.GetSpot("yeongheung").Fish.Select(f => f.SpeciesId).ToHashSet();
                foreach (var k in w.Contacts.Where(k => k.Alive)) Assert.Contains(k.Species.Id, ids);
            }
        }

        [Fact]
        public void Sonar_shows_unknown_until_learned_and_level3()
        {
            var w = Make("hangang", TimeOfDay.Night);
            var k = w.Contacts.First(c => c.Alive);
            var buf = new SonarBlip[16];
            int n = SonarReader.Scan(w, k.X, k.Z, k.Depth, 1, i => true, C, buf);
            Assert.True(n > 0);
            Assert.True(buf.Take(n).All(b => b.Learned && !b.NameKnown));
            n = SonarReader.Scan(w, k.X, k.Z, k.Depth, 3, i => true, C, buf);
            Assert.True(buf.Take(n).All(b => b.NameKnown));
            n = SonarReader.Scan(w, k.X, k.Z, k.Depth, 3, i => false, C, buf);
            Assert.True(buf.Take(n).All(b => !b.NameKnown));
        }

        [Fact]
        public void Matching_rig_depth_bites_much_more()
        {
            int Bites(bool match)
            {
                int bites = 0;
                for (ulong s = 1; s <= 60; s++)
                {
                    var w = Make("paldang", TimeOfDay.Dusk, s);
                    var k = w.Contacts.First(c => c.Alive);
                    double rig = match ? k.Depth : (k.Depth > 7 ? 0.5 : k.Depth + 6);
                    var r = new Rng(s);
                    for (int i = 0; i < 120 * 3; i++)
                        if (w.RollBite(k.X, k.Z, rig, 1, 1.0 / 120, ref r, C) >= 0) { bites++; break; }
                }
                return bites;
            }
            Assert.True(Bites(true) > Bites(false) * 1.4);
        }
    }

    public class BiteTests
    {
        static readonly Config C = Config.Standard;

        [Fact]
        public void Strike_timing_windows()
        {
            var r = new Rng(9);
            var b = BiteTimeline.Create(Catalog.Get("crucian"), ref r);
            Assert.Equal(StrikeResult.TooEarly, b.Judge(b.MainAt - 0.05, C));
            Assert.Equal(StrikeResult.Perfect, b.Judge(b.MainAt + 0.1, C));
            Assert.Equal(StrikeResult.Good, b.Judge(b.MainAt + C.StrikePerfectWindow + 0.05, C));
            Assert.Equal(StrikeResult.TooLate, b.Judge(b.End + 0.01, C));
        }

        [Fact]
        public void Nibble_count_follows_species_pattern()
        {
            foreach (var sp in Catalog.AllSpecies)
            {
                var r = new Rng(13);
                for (int i = 0; i < 50; i++)
                {
                    var b = BiteTimeline.Create(sp, ref r);
                    Assert.InRange(b.NibbleCount, sp.NibbleMin, sp.NibbleMax);
                    for (int n = 1; n < b.NibbleCount; n++) Assert.True(b.Nibble(n) > b.Nibble(n - 1));
                    if (b.NibbleCount > 0) Assert.True(b.MainAt > b.Nibble(b.NibbleCount - 1));
                }
            }
        }

        [Fact]
        public void Float_sinks_fully_on_main_bite_only()
        {
            var r = new Rng(2);
            var b = BiteTimeline.Create(Catalog.Get("carp"), ref r);
            Assert.True(b.FloatSink(b.MainAt + 0.2) > 0.99);
            if (b.NibbleCount > 0) Assert.InRange(b.FloatSink(b.Nibble(0) + 0.08), 0.1, 0.4);
        }
    }

    public class CatchTests
    {
        [Fact]
        public void Big_fish_mult_doubles_trophy_rate()
        {
            int si = Catalog.IndexOf(Catalog.Get("carp"));
            int Trophies(double m)
            {
                var r = new Rng(77); int n = 0;
                for (int i = 0; i < 20000; i++) if (HookedFish.Roll(si, m, ref r).TopPercent <= 0.1) n++;
                return n;
            }
            double ratio = Trophies(2) / (double)Trophies(1);
            Assert.InRange(ratio, 1.8, 2.2);
        }

        [Fact]
        public void Length_and_weight_consistent()
        {
            var r = new Rng(4);
            foreach (var sp in Catalog.AllSpecies)
            {
                int si = Catalog.IndexOf(sp);
                for (int i = 0; i < 200; i++)
                {
                    var f = HookedFish.Roll(si, 1, ref r);
                    Assert.InRange(f.LengthCm, sp.LenMin * 0.98, sp.LenMax * 1.14);
                    Assert.InRange(f.WeightKg, sp.WeightKg(f.LengthCm) * 0.9 - 0.006, sp.WeightKg(f.LengthCm) * 1.1 + 0.006);
                }
            }
        }

        [Fact]
        public void Net_perfect_raises_price_and_half_cuts_it()
        {
            var sp = Catalog.Get("carp");
            var c = Config.Standard;
            int normal = Pricing.Value(sp, 3, NetGrade.Normal, false, 0, 1, c);
            Assert.True(Pricing.Value(sp, 3, NetGrade.Perfect, false, 0, 1, c) > normal * 1.25);
            Assert.True(Pricing.Value(sp, 3, NetGrade.Normal, true, 0, 1, c) < normal * 0.4);
        }
    }

    public class FightTests
    {
        static readonly Config C = Config.Standard;

        enum Bot { Smart, AlwaysReel, NeverReel }

        static FightOutcome Run(string species, Bot bot, ulong seed, double bigMult = 1, Tackle? tackle = null)
        {
            var r = new Rng(seed);
            var fish = HookedFish.Roll(Catalog.IndexOf(Catalog.Get(species)), bigMult, ref r);
            var f = new FightSim();
            f.Start(fish, 26, 1.0, tackle ?? Tackle.Basic, 0, C, seed * 31 + 7);
            for (int i = 0; i < 120 * 180 && f.Outcome == FightOutcome.Ongoing; i++)
            {
                bool reel;
                switch (bot)
                {
                    case Bot.AlwaysReel: reel = true; break;
                    case Bot.NeverReel: reel = false; break;
                    default:
                        // 사람처럼: 돌진·고텐션이면 놓고, 바늘털이는 손 떼고, 느슨하면 감기
                        reel = f.EventPhase != FightEventPhase.Jump && !f.Dashing && f.Tension < 0.82 && f.BreakMeter < 0.2;
                        if (f.SlackMeter > 0.4) reel = true;
                        break;
                }
                f.Step(1.0 / 120, reel, -f.FishDir);
            }
            return f.Outcome;
        }

        [Theory]
        [InlineData("crucian")]
        [InlineData("skygazer")]
        [InlineData("rockfish")]
        [InlineData("bass")]
        public void Smart_player_usually_lands(string species)
        {
            int landed = 0;
            for (ulong s = 1; s <= 40; s++) if (Run(species, Bot.Smart, s) == FightOutcome.Landed) landed++;
            Assert.True(landed >= 28, species + " landed " + landed + "/40");
        }

        [Fact]
        public void Always_reeling_a_big_catfish_breaks_the_line()
        {
            int broke = 0;
            for (ulong s = 1; s <= 30; s++) if (Run("catfish", Bot.AlwaysReel, s, 4) == FightOutcome.LineBreak) broke++;
            Assert.True(broke >= 20, "broke " + broke);
        }

        [Fact]
        public void Never_reeling_never_lands()
        {
            for (ulong s = 1; s <= 20; s++) Assert.NotEqual(FightOutcome.Landed, Run("carp", Bot.NeverReel, s));
        }

        [Fact]
        public void Stronger_line_helps_against_big_fish()
        {
            int weak = 0, strong = 0;
            var good = new Tackle { LineStrength = 1.48, ReelSpeed = 4.8 };
            for (ulong s = 1; s <= 40; s++)
            {
                if (Run("catfish", Bot.AlwaysReel, s, 4) == FightOutcome.Landed) weak++;
                if (Run("catfish", Bot.AlwaysReel, s, 4, good) == FightOutcome.Landed) strong++;
            }
            Assert.True(strong > weak, $"strong {strong} weak {weak}");
        }

        [Fact]
        public void Fight_is_deterministic()
        {
            Assert.Equal(Run("seabass", Bot.Smart, 5), Run("seabass", Bot.Smart, 5));
        }

        [Fact]
        public void Jump_release_succeeds_and_costs_stamina()
        {
            // 농어는 바늘털이가 잦다. 이벤트 중 손을 떼면 성공해야 한다.
            for (ulong s = 1; s <= 30; s++)
            {
                var r = new Rng(s);
                var f = new FightSim();
                f.Start(HookedFish.Roll(Catalog.IndexOf(Catalog.Get("seabass")), 1, ref r), 25, 1, Tackle.Basic, 0, C, s);
                for (int i = 0; i < 120 * 60 && f.Outcome == FightOutcome.Ongoing; i++)
                {
                    bool jump = f.EventPhase == FightEventPhase.Jump;
                    double before = f.Stamina;
                    f.Step(1.0 / 120, !jump && f.Tension < 0.8, -f.FishDir);
                    for (int e = 0; e < f.Events.Count; e++)
                    {
                        Assert.NotEqual(FightEventKind.JumpFail, f.Events[e].Kind);
                        if (f.Events[e].Kind == FightEventKind.JumpSuccess) Assert.True(f.Stamina <= before - C.JumpStaminaHit + 1e-9 || f.Stamina == 0);
                    }
                    f.Events.Clear();
                }
            }
        }

        [Fact]
        public void Shark_mash_success_and_failure()
        {
            FightSim Make(ulong s)
            {
                var r = new Rng(s);
                var f = new FightSim();
                f.Start(HookedFish.Roll(Catalog.IndexOf(Catalog.Get("rockfish")), 1, ref r), 28, 1, Tackle.Basic, 1.0, C, s);
                for (int i = 0; i < 120 * 30 && f.EventPhase != FightEventPhase.SharkMash && f.Outcome == FightOutcome.Ongoing; i++)
                    f.Step(1.0 / 120, f.Tension < 0.6, 0);
                return f;
            }
            var ok = Make(3);
            Assert.Equal(FightEventPhase.SharkMash, ok.EventPhase);
            for (int i = 0; i < C.SharkMashTaps; i++) ok.SharkTap();
            Assert.True(ok.SharkCleared);
            Assert.False(ok.Half);

            var bad = Make(3);
            for (int i = 0; i < 120 * 4; i++) bad.Step(1.0 / 120, false, 0);
            Assert.True(bad.Half);
        }

        [Fact]
        public void Guess_options_contain_answer_once()
        {
            var r = new Rng(8);
            var buf = new int[4];
            foreach (var spot in Catalog.Spots.Where(s => s.Ready))
            foreach (var f in spot.Fish)
            {
                int ans = Catalog.IndexOf(Catalog.Get(f.SpeciesId));
                int n = GuessQuiz.Build(ans, spot, ref r, buf);
                Assert.InRange(n, 3, 4);
                Assert.Equal(1, buf.Take(n).Count(x => x == ans));
                Assert.Equal(n, buf.Take(n).Distinct().Count());
            }
        }
    }

    public class NetTests
    {
        [Fact]
        public void Scoop_at_overlap_is_perfect()
        {
            var n = new NetLanding();
            n.Start(Catalog.Get("carp"), Config.Standard, 1);
            for (int i = 0; i < 10000 && Math.Abs(n.FishOffset) > 0.02; i++) n.Step(1.0 / 240);
            Assert.Equal(NetGrade.Perfect, n.Scoop());
        }

        [Fact]
        public void Three_misses_still_land_as_normal_or_escape()
        {
            var n = new NetLanding();
            n.Start(Catalog.Get("carp"), Config.Standard, 2);
            for (int k = 0; k < 3 && !n.Done; k++)
            {
                for (int i = 0; i < 10000 && Math.Abs(n.FishOffset) < 0.6; i++) n.Step(1.0 / 240);
                n.Scoop();
            }
            Assert.True(n.Done);
            Assert.True(n.Escaped || n.Grade == NetGrade.Normal);
        }
    }

    public class ProfileTests
    {
        [Fact]
        public void Save_roundtrip()
        {
            var p = new Profile { Gold = 12480, BaitTickets = 2, LastSpot = "paldang" };
            p.GearLevels[(int)Gear.Finder] = 3;
            var rec = new CatchRecord { SpeciesIndex = 3, LengthCm = 87.2, WeightKg = 7.91, TopPercent = 0.06, Net = NetGrade.Perfect };
            p.Register(rec);
            var q = Profile.Deserialize(p.Serialize());
            Assert.Equal(12480, q.Gold);
            Assert.Equal(3, q.Level(Gear.Finder));
            Assert.Equal("paldang", q.LastSpot);
            Assert.Equal(1, q.Dex[3].Count);
            Assert.Equal(87.2, q.Dex[3].MaxLengthCm, 3);
            Assert.Equal(3, q.Dex[3].BestStars);
        }

        [Fact]
        public void Corrupt_or_empty_save_is_safe()
        {
            Assert.Equal(0, Profile.Deserialize(null).Gold);
            Assert.Equal(0, Profile.Deserialize("garbage").Gold);
            var q = Profile.Deserialize("v=1\ngold=abc\ngear=9,x\ndex.unknownfish=1,2,3,4,5\ndex.carp=1,bad\nspot=nowhere\n");
            Assert.Equal(0, q.Gold);
            Assert.Equal(Profile.MaxGearLevel, q.Level(Gear.Finder));
            Assert.Equal("hangang", q.LastSpot);
        }

        [Fact]
        public void Register_flags_new_and_record()
        {
            var p = new Profile();
            var a = p.Register(new CatchRecord { SpeciesIndex = 0, LengthCm = 50 });
            Assert.True(a.IsNew);
            Assert.Equal(1, a.RegisteredAfter);
            var b = p.Register(new CatchRecord { SpeciesIndex = 0, LengthCm = 60 });
            Assert.False(b.IsNew);
            Assert.True(b.NewRecord);
            Assert.False(p.Register(new CatchRecord { SpeciesIndex = 0, LengthCm = 40 }).NewRecord);
        }

        [Fact]
        public void Upgrade_costs_gold_and_caps()
        {
            var p = new Profile { Gold = 100000 };
            for (int i = 0; i < 10; i++) p.TryUpgrade(Gear.Reel);
            Assert.Equal(Profile.MaxGearLevel, p.Level(Gear.Reel));
            Assert.True(p.Gold < 100000);
            Assert.False(new Profile { Gold = 10 }.TryUpgrade(Gear.Reel));
            Assert.True(p.Tackle().ReelSpeed > Tackle.Basic.ReelSpeed);
        }

        [Fact]
        public void Daily_ticket_once_per_day()
        {
            var p = new Profile { BaitTickets = 0 };
            Assert.True(p.GrantDailyTicket(20261219));
            Assert.False(p.GrantDailyTicket(20261219));
            Assert.True(p.GrantDailyTicket(20261220));
            Assert.Equal(2, p.BaitTickets);
        }
    }

    public class SessionTests
    {
        /// <summary>사람처럼 노는 자동 플레이어로 하루를 끝까지 돌려 본다.</summary>
        static FishingSession PlayDay(ulong seed, string spot = "hangang")
        {
            var profile = new Profile();
            profile.GearLevels[(int)Gear.Boat] = 2;
            var s = new FishingSession(Config.Standard, profile, seed);
            Assert.True(s.StartTrip(Catalog.GetSpot(spot), TripBuffs.None, 12));
            double dt = 1.0 / 120;
            for (int i = 0; i < 120 * 60 * 30 && s.Phase != Phase.DayEnd; i++)
            {
                bool reel = false;
                switch (s.Phase)
                {
                    case Phase.Aim:
                        // 탐지기에 보이는 반응 쪽으로 던지고 수심을 맞춘다
                        var k = s.Water.Contacts.First(c => c.Alive);
                        s.SetAim(Math.Atan2(k.X, k.Z), (Math.Sqrt(k.X * k.X + k.Z * k.Z) - 8) / 30.0);
                        s.SetRigDepth(k.Depth);
                        s.ReleaseAim();
                        break;
                    case Phase.CastRing:
                        if (s.PhaseTime >= Config.Standard.RingPerfectAt) s.Tap();
                        break;
                    case Phase.Waiting:
                        if (s.PhaseTime > 25) s.ReelIn();
                        break;
                    case Phase.Biting:
                        if (s.PhaseTime >= s.Bite.MainAt + 0.1) s.Tap();
                        break;
                    case Phase.Fight:
                        var f = s.FightSim;
                        if (s.GuessChoice < 0) s.Guess(0);
                        if (f.EventPhase == FightEventPhase.SharkMash) s.Tap();
                        reel = f.EventPhase != FightEventPhase.Jump && !f.Dashing && f.Tension < 0.82 && f.BreakMeter < 0.2;
                        if (f.SlackMeter > 0.4) reel = true;
                        s.Step(dt, reel, -f.FishDir);
                        continue;
                    case Phase.Net:
                        if (Math.Abs(s.NetLanding.FishOffset) < 0.05) s.Tap();
                        break;
                    case Phase.HitCut:
                    case Phase.StrikeMiss:
                    case Phase.Lost:
                    case Phase.Reveal:
                        if (s.PhaseTime > 1.0) s.Tap();
                        break;
                }
                s.Step(dt, reel, 0);
                s.Events.Clear();
            }
            return s;
        }

        [Fact]
        public void A_full_day_catches_fish_and_ends()
        {
            var s = PlayDay(2026);
            Assert.Equal(Phase.DayEnd, s.Phase);
            Assert.True(s.TodayCatches.Count >= 4, "catches " + s.TodayCatches.Count);
            Assert.True(s.Profile.RegisteredCount >= 2);
            int gold = s.Settle();
            Assert.True(gold > 0);
            Assert.Equal(gold, s.Profile.Gold);
        }

        [Fact]
        public void Sea_spot_day_works()
        {
            var s = PlayDay(99, "yeongheung");
            Assert.Equal(Phase.DayEnd, s.Phase);
            Assert.All(s.TodayCatches, c => Assert.Equal(Water.Salt, c.Species.Water));
        }

        [Fact]
        public void Same_seed_same_day()
        {
            var a = PlayDay(7); var b = PlayDay(7);
            Assert.Equal(a.TodayCatches.Select(c => c.LengthCm), b.TodayCatches.Select(c => c.LengthCm));
        }

        [Fact]
        public void Early_strike_costs_bait()
        {
            var s = new FishingSession(Config.Standard, new Profile(), 5);
            s.StartTrip(Catalog.GetSpot("hangang"), TripBuffs.None, 12);
            var k = s.Water.Contacts.First(c => c.Alive);
            s.SetAim(Math.Atan2(k.X, k.Z), (Math.Sqrt(k.X * k.X + k.Z * k.Z) - 8) / 30.0);
            s.SetRigDepth(k.Depth);
            s.ReleaseAim();
            int bait = s.Bait;
            for (int i = 0; i < 120 * 120 && s.Phase != Phase.Biting; i++)
            {
                s.Step(1.0 / 120, false, 0);
                if (s.Phase == Phase.Waiting && s.PhaseTime > 30) { s.ReelIn(); s.ReleaseAim(); }
            }
            Assert.Equal(Phase.Biting, s.Phase);
            s.Tap(); // 본신 전에 탭
            if (s.Bite.MainAt > 0.01)
            {
                Assert.Equal(Phase.StrikeMiss, s.Phase);
                Assert.Equal(bait - 1, s.Bait);
                Assert.Equal(StrikeResult.TooEarly, s.LastStrike);
            }
        }

        [Fact]
        public void Locked_spot_cannot_start()
        {
            var s = new FishingSession(Config.Standard, new Profile(), 1);
            Assert.False(s.StartTrip(Catalog.GetSpot("yeongheung"), TripBuffs.None, 12));
            Assert.False(s.StartTrip(Catalog.GetSpot("jeju"), TripBuffs.None, 12));
        }
    }
}
