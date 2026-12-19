using System;
using System.Globalization;
using System.Text;

namespace DeepCast.Core
{
    /// <summary>도감(어탁첩) 한 칸 (DC-09)</summary>
    public struct DexEntry
    {
        public int Count;
        public double MaxLengthCm, MaxWeightKg, BestTopPercent;
        public int BestStars;
        public bool Registered => Count > 0;
    }

    public enum Gear { Finder, Reel, Rod, Boat }

    /// <summary>등록 결과 (정체 공개 화면에 NEW · NEW RECORD 표시)</summary>
    public struct DexUpdate
    {
        public bool IsNew;
        public bool NewRecord;
        public int DexNo;
        public int RegisteredBefore, RegisteredAfter;
    }

    /// <summary>
    /// 플레이어 진행 상황: 골드, 장비 레벨(DC-14), 도감(DC-09), 미끼 티켓(DC-13).
    /// 저장은 <see cref="Serialize"/>/<see cref="Deserialize"/>의 버전 있는 텍스트 형식 (Runtime이 PlayerPrefs에 씀).
    /// </summary>
    public sealed class Profile
    {
        public const int SaveVersion = 1;
        public const int MaxGearLevel = 5;

        public int Gold;
        public readonly int[] GearLevels = { 1, 1, 1, 1 };
        public readonly DexEntry[] Dex = new DexEntry[Catalog.AllSpecies.Length];
        public int BaitTickets = 1;
        public int LastTicketDay;      // 매일 무료 1장 지급 기록 (yyyymmdd)
        public int Trips;
        public int TotalCatches;
        public string LastSpot = "hangang";

        public int Level(Gear g) => GearLevels[(int)g];

        public int RegisteredCount
        {
            get { int n = 0; foreach (var d in Dex) if (d.Registered) n++; return n; }
        }

        public bool IsRegistered(int speciesIndex) => speciesIndex >= 0 && speciesIndex < Dex.Length && Dex[speciesIndex].Registered;

        public DexUpdate Register(in CatchRecord r)
        {
            ref var d = ref Dex[r.SpeciesIndex];
            var u = new DexUpdate { DexNo = r.SpeciesIndex + 1, RegisteredBefore = RegisteredCount };
            u.IsNew = !d.Registered;
            u.NewRecord = !u.IsNew && !r.Half && r.LengthCm > d.MaxLengthCm;
            d.Count++;
            if (!r.Half)
            {
                if (r.LengthCm > d.MaxLengthCm) d.MaxLengthCm = r.LengthCm;
                if (r.WeightKg > d.MaxWeightKg) d.MaxWeightKg = r.WeightKg;
                if (d.BestTopPercent <= 0 || r.TopPercent < d.BestTopPercent) d.BestTopPercent = r.TopPercent;
            }
            if (r.Stars > d.BestStars) d.BestStars = r.Stars;
            TotalCatches++;
            u.RegisteredAfter = RegisteredCount;
            return u;
        }

        // ── 장비 강화 (DC-14) ──
        /// <summary>다음 레벨 비용. 최대 레벨이면 0.</summary>
        public static int UpgradeCost(Gear g, int currentLevel)
        {
            if (currentLevel >= MaxGearLevel) return 0;
            int[] baseCost = { 900, 700, 800, 1500 };
            return (int)(baseCost[(int)g] * Math.Pow(2.1, currentLevel - 1));
        }

        public bool TryUpgrade(Gear g)
        {
            int lv = Level(g);
            int cost = UpgradeCost(g, lv);
            if (cost <= 0 || Gold < cost) return false;
            Gold -= cost;
            GearLevels[(int)g] = lv + 1;
            return true;
        }

        public Tackle Tackle(double knotBuff = 0) => new Tackle
        {
            LineStrength = (1.0 + 0.12 * (Level(Gear.Rod) - 1)) * (1 + knotBuff),
            ReelSpeed = 3.0 * (1 + 0.15 * (Level(Gear.Reel) - 1)),
        };

        public static string GearName(Gear g)
        {
            switch (g)
            {
                case Gear.Finder: return "어군탐지기";
                case Gear.Reel: return "릴";
                case Gear.Rod: return "낚싯대·라인";
                default: return "보트";
            }
        }

        public static string GearEffect(Gear g, int level)
        {
            switch (g)
            {
                case Gear.Finder: return level >= 3 ? "학습한 반응에 어종 이름 표시" : (level == 2 ? "반응 마릿수 표시 · 의암호 해금" : "기본 반응 표시");
                case Gear.Reel: return "감기 속도 +" + (15 * (level - 1)) + "%";
                case Gear.Rod: return "줄 강도 +" + (12 * (level - 1)) + "%";
                default: return level >= 2 ? "바다 낚시터 해금 (영흥도)" : "민물 낚시터";
            }
        }

        public bool IsUnlocked(Spot s) => s.Ready && Level(Gear.Boat) >= s.BoatLevel && Level(Gear.Finder) >= s.FinderLevel;

        /// <summary>매일 무료 미끼 티켓 1장 (DC-13). 날짜가 바뀌었으면 지급하고 true.</summary>
        public bool GrantDailyTicket(int yyyymmdd)
        {
            if (LastTicketDay == yyyymmdd) return false;
            LastTicketDay = yyyymmdd;
            BaitTickets = Math.Min(BaitTickets + 1, 9);
            return true;
        }

        // ── 저장 / 복원 ──
        public string Serialize()
        {
            var ci = CultureInfo.InvariantCulture;
            var sb = new StringBuilder();
            sb.Append("v=").Append(SaveVersion).Append('\n');
            sb.Append("gold=").Append(Gold).Append('\n');
            sb.Append("gear=").Append(string.Join(",", GearLevels)).Append('\n');
            sb.Append("tickets=").Append(BaitTickets).Append('\n');
            sb.Append("ticketDay=").Append(LastTicketDay).Append('\n');
            sb.Append("trips=").Append(Trips).Append('\n');
            sb.Append("catches=").Append(TotalCatches).Append('\n');
            sb.Append("spot=").Append(LastSpot).Append('\n');
            for (int i = 0; i < Dex.Length; i++)
            {
                var d = Dex[i];
                if (!d.Registered) continue;
                sb.Append("dex.").Append(Catalog.AllSpecies[i].Id).Append('=')
                  .Append(d.Count).Append(',')
                  .Append(d.MaxLengthCm.ToString("0.0", ci)).Append(',')
                  .Append(d.MaxWeightKg.ToString("0.00", ci)).Append(',')
                  .Append(d.BestTopPercent.ToString("0.0000", ci)).Append(',')
                  .Append(d.BestStars).Append('\n');
            }
            return sb.ToString();
        }

        /// <summary>깨진 줄·모르는 키·모르는 어종은 건너뜁니다 (이전·이후 버전 호환). 비었거나 버전이 없으면 새 프로필.</summary>
        public static Profile Deserialize(string text)
        {
            var p = new Profile();
            if (string.IsNullOrEmpty(text)) return p;
            var ci = CultureInfo.InvariantCulture;
            int version = 0;
            foreach (var raw in text.Split('\n'))
            {
                int eq = raw.IndexOf('=');
                if (eq <= 0) continue;
                string k = raw.Substring(0, eq).Trim(), v = raw.Substring(eq + 1).Trim();
                try
                {
                    switch (k)
                    {
                        case "v": version = int.Parse(v, ci); break;
                        case "gold": p.Gold = Math.Max(0, int.Parse(v, ci)); break;
                        case "gear":
                            var g = v.Split(',');
                            for (int i = 0; i < g.Length && i < p.GearLevels.Length; i++)
                                p.GearLevels[i] = Math.Max(1, Math.Min(MaxGearLevel, int.Parse(g[i], ci)));
                            break;
                        case "tickets": p.BaitTickets = Math.Max(0, int.Parse(v, ci)); break;
                        case "ticketDay": p.LastTicketDay = int.Parse(v, ci); break;
                        case "trips": p.Trips = int.Parse(v, ci); break;
                        case "catches": p.TotalCatches = int.Parse(v, ci); break;
                        case "spot": p.LastSpot = v; break;
                        default:
                            if (k.StartsWith("dex.", StringComparison.Ordinal))
                            {
                                var sp = Catalog.Get(k.Substring(4));
                                if (sp == null) break;
                                var f = v.Split(',');
                                p.Dex[Catalog.IndexOf(sp)] = new DexEntry
                                {
                                    Count = int.Parse(f[0], ci),
                                    MaxLengthCm = double.Parse(f[1], ci),
                                    MaxWeightKg = double.Parse(f[2], ci),
                                    BestTopPercent = double.Parse(f[3], ci),
                                    BestStars = int.Parse(f[4], ci),
                                };
                            }
                            break;
                    }
                }
                catch (FormatException) { }
                catch (IndexOutOfRangeException) { }
                catch (OverflowException) { }
            }
            if (version <= 0) return new Profile();
            if (Catalog.GetSpot(p.LastSpot) == null) p.LastSpot = "hangang";
            return p;
        }
    }
}
