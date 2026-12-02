using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace ArenaKurs.Web.Services
{
    public class ScoreCalculationService : IScoreCalculationService
    {
        private const string YksReferenceNote = "Tahmini Puan: 2025 ÖSYM YKS soru dağılımları ve 0,5 ham net kuralı referans alınarak hesaplanır. 2027 sınavının standart sapma ve test ortalamaları yayımlanmadığından sonuçlar kesin değil, tahmini değerlerdir.";
        private const string LgsReferenceNote = "Tahmini Puan: 2025 MEB LGS 4:1 ağırlık katsayıları ve 3 yanlış 1 doğruyu götürür kuralı referans alınarak hesaplanır. 2027 sınavının standart sapması sınav sonrası belirleneceğinden sonuçlar tahmini değerlerdir.";

        public sealed record SubjectDefinition(string Key, string Name, string Group, int MaxQuestions);
        public sealed record RankPoint(double Score, int Rank);
        public sealed record PercentilePoint(double Score, double Percentile);

        private static readonly Dictionary<string, SubjectDefinition> SubjectCatalog = new()
        {
            // TYT (120 Questions)
            ["tytTurkce"] = new("tytTurkce", "Türkçe", "TYT", 40),
            ["tytSosyal"] = new("tytSosyal", "Sosyal Bilimler", "TYT", 20),
            ["tytMat"] = new("tytMat", "Temel Matematik", "TYT", 40),
            ["tytFen"] = new("tytFen", "Fen Bilimleri", "TYT", 20),

            // AYT Sayısal / EA / Sözel (Relevant tests)
            ["aytMat"] = new("aytMat", "AYT Matematik", "AYT_MAT", 40),
            ["aytFizik"] = new("aytFizik", "Fizik", "AYT_FEN", 14),
            ["aytKimya"] = new("aytKimya", "Kimya", "AYT_FEN", 13),
            ["aytBiyo"] = new("aytBiyo", "Biyoloji", "AYT_FEN", 13),

            ["aytEdebiyat"] = new("aytEdebiyat", "Türk Dili ve Edebiyatı", "AYT_EDSOS1", 24),
            ["aytTarih1"] = new("aytTarih1", "Tarih-1", "AYT_EDSOS1", 10),
            ["aytCografya1"] = new("aytCografya1", "Coğrafya-1", "AYT_EDSOS1", 6),

            ["aytTarih2"] = new("aytTarih2", "Tarih-2", "AYT_SOS2", 11),
            ["aytCografya2"] = new("aytCografya2", "Coğrafya-2", "AYT_SOS2", 11),
            ["aytFelsefe"] = new("aytFelsefe", "Felsefe Grubu", "AYT_SOS2", 12),
            ["aytDin"] = new("aytDin", "Din Kültürü ve Ahlak Bilgisi", "AYT_SOS2", 6),

            // YDT (80 Questions)
            ["ydt"] = new("ydt", "Yabancı Dil (YDT)", "YDT", 80),

            // LGS (90 Questions)
            ["lgsTurkce"] = new("lgsTurkce", "Türkçe", "LGS", 20),
            ["lgsMat"] = new("lgsMat", "Matematik", "LGS", 20),
            ["lgsFen"] = new("lgsFen", "Fen Bilimleri", "LGS", 20),
            ["lgsInkilap"] = new("lgsInkilap", "T.C. İnkılap Tarihi", "LGS", 10),
            ["lgsDin"] = new("lgsDin", "Din Kültürü ve Ahlak Bilgisi", "LGS", 10),
            ["lgsIngilizce"] = new("lgsIngilizce", "Yabancı Dil (İngilizce)", "LGS", 10)
        };

        // Reference piecewise ranking curves calibrated to published 2025 ÖSYM YKS distributions (Placement Score -> Approximate Rank)
        private static readonly Dictionary<ScoreMode, RankPoint[]> YksRankCurves = new()
        {
            [ScoreMode.Tyt] = new RankPoint[]
            {
                new(560, 1), new(540, 250), new(515, 1800), new(485, 9500),
                new(450, 28000), new(410, 75000), new(370, 165000), new(330, 310000),
                new(290, 560000), new(250, 950000), new(200, 1550000), new(150, 2200000)
            },
            [ScoreMode.Say] = new RankPoint[]
            {
                new(560, 1), new(545, 450), new(525, 2800), new(500, 9500),
                new(470, 24000), new(440, 46000), new(400, 88000), new(360, 155000),
                new(320, 245000), new(280, 380000), new(230, 620000), new(180, 950000)
            },
            [ScoreMode.Ea] = new RankPoint[]
            {
                new(555, 1), new(525, 350), new(495, 2200), new(465, 8500),
                new(430, 24000), new(395, 52000), new(360, 98000), new(320, 185000),
                new(280, 340000), new(240, 590000), new(190, 980000)
            },
            [ScoreMode.Soz] = new RankPoint[]
            {
                new(550, 1), new(515, 250), new(480, 1400), new(445, 5800),
                new(410, 16500), new(375, 42000), new(340, 92000), new(300, 195000),
                new(260, 380000), new(210, 690000)
            },
            [ScoreMode.Ydt] = new RankPoint[]
            {
                new(555, 1), new(520, 320), new(490, 1600), new(455, 5500),
                new(420, 13000), new(385, 26000), new(345, 48000), new(300, 82000),
                new(250, 130000)
            }
        };

        // Reference piecewise LGS percentile curve calibrated to published 2025 MEB LGS distribution
        private static readonly PercentilePoint[] LgsPercentileCurve = new PercentilePoint[]
        {
            new(500.0, 0.01), new(495.0, 0.08), new(490.0, 0.18), new(480.0, 0.65),
            new(465.0, 1.80), new(450.0, 3.80), new(430.0, 7.80), new(400.0, 15.50),
            new(370.0, 25.00), new(340.0, 37.50), new(300.0, 56.00), new(250.0, 78.00),
            new(200.0, 95.00)
        };

        // Reference coefficients normalized so base 100 + max net pool = 500.00 raw score (max 560.00 placement)
        private static readonly Dictionary<string, double> TytWeights = new()
        {
            ["tytTurkce"] = 3.28,
            ["tytSosyal"] = 3.38,
            ["tytMat"] = 3.42,
            ["tytFen"] = 3.22
        };

        // TYT 40% contribution inside AYT/YDT (max 160.00 net points)
        private static readonly Dictionary<string, double> TytInAytWeights = new()
        {
            ["tytTurkce"] = 1.31,
            ["tytSosyal"] = 1.35,
            ["tytMat"] = 1.37,
            ["tytFen"] = 1.29
        };

        // SAY 60% AYT contribution (max 240.00 net points)
        private static readonly Dictionary<string, double> SayWeights = new()
        {
            ["aytMat"] = 3.00,
            ["aytFizik"] = 2.86,
            ["aytKimya"] = 3.07,
            ["aytBiyo"] = 3.08
        };

        // EA 60% AYT contribution (max 240.00 net points)
        private static readonly Dictionary<string, double> EaWeights = new()
        {
            ["aytMat"] = 3.00,
            ["aytEdebiyat"] = 3.00,
            ["aytTarih1"] = 2.80,
            ["aytCografya1"] = 3.333
        };

        // SÖZ 60% AYT contribution (max 240.00 net points)
        private static readonly Dictionary<string, double> SozWeights = new()
        {
            ["aytEdebiyat"] = 3.00,
            ["aytTarih1"] = 2.80,
            ["aytCografya1"] = 3.333,
            ["aytTarih2"] = 2.91,
            ["aytCografya2"] = 2.91,
            ["aytFelsefe"] = 3.00,
            ["aytDin"] = 3.33
        };

        private const double YdtWeight = 3.00;

        // LGS standard 2025 MEB reference weights (core subjects ~4x ratio vs ~1x verbal secondary, ceiling 500)
        private static readonly Dictionary<string, double> LgsWeights = new()
        {
            ["lgsTurkce"] = 4.35,
            ["lgsMat"] = 4.46,
            ["lgsFen"] = 3.96,
            ["lgsInkilap"] = 1.86,
            ["lgsDin"] = 1.91,
            ["lgsIngilizce"] = 1.62
        };
        private const double LgsBaseScore = 194.75;

        public ScoreCalculationResult CalculateYks(YksCalculationRequest request)
        {
            if (request.Mode == ScoreMode.Lgs)
                return CalculateLgs(new LgsCalculationRequest { Subjects = request.Subjects });

            var result = new ScoreCalculationResult
            {
                Mode = request.Mode,
                ModeLabel = GetModeLabel(request.Mode),
                ReferenceYearNote = YksReferenceNote
            };

            // Validate & normalize Diploma Grade (50 - 100)
            double diploma = request.DiplomaGrade;
            if (double.IsNaN(diploma) || double.IsInfinity(diploma)) diploma = 85.0;
            if (diploma < 50.0) { diploma = 50.0; result.HasInputWarnings = true; }
            if (diploma > 100.0) { diploma = 100.0; result.HasInputWarnings = true; }

            result.DiplomaGradeUsed = Math.Round(diploma, 2);
            result.ObpValue = Math.Round(diploma * 5.0, 2);
            double obpMult = request.IsBrokenObp ? 0.06 : 0.12;
            result.ObpContribution = Math.Round(result.ObpValue * obpMult, 2);

            // Evaluate all YKS subjects
            bool adjusted = false;
            foreach (var def in SubjectCatalog.Values.Where(s => s.Group != "LGS"))
            {
                request.Subjects.TryGetValue(def.Key, out var inp);
                var subRes = EvaluateSubject(def, inp?.Correct ?? 0, inp?.Wrong ?? 0, 4.0);
                if (subRes.WasAdjusted) adjusted = true;
                result.SubjectResults[def.Key] = subRes;
            }
            result.HasInputWarnings = result.HasInputWarnings || adjusted;

            double Net(string key) => result.SubjectResults.TryGetValue(key, out var sr) ? sr.Net : 0.0;

            double tytTurkce = Net("tytTurkce");
            double tytSosyal = Net("tytSosyal");
            double tytMat = Net("tytMat");
            double tytFen = Net("tytFen");

            result.TotalTytNet = Math.Round(tytTurkce + tytSosyal + tytMat + tytFen, 2);

            bool tytRuleMet = tytTurkce >= 0.5 || tytMat >= 0.5;

            if (!tytRuleMet)
            {
                result.IsValidForCalculation = false;
                result.ValidationMessage = "ÖSYM kuralları gereği TYT puanının hesaplanabilmesi için Türkçe veya Temel Matematik testlerinin en az birinden 0,5 ve üzeri ham net yapılmalıdır.";
                return result;
            }

            if (request.Mode == ScoreMode.Tyt)
            {
                double tytRaw = 100.0
                    + (tytTurkce * TytWeights["tytTurkce"])
                    + (tytSosyal * TytWeights["tytSosyal"])
                    + (tytMat * TytWeights["tytMat"])
                    + (tytFen * TytWeights["tytFen"]);

                tytRaw = Math.Clamp(tytRaw, 100.0, 500.0);
                double tytPlacement = Math.Clamp(tytRaw + result.ObpContribution, 100.0, 560.0);

                result.IsValidForCalculation = true;
                result.RawScore = Math.Round(tytRaw, 2);
                result.PlacementScore = Math.Round(tytPlacement, 2);
                result.EstimatedRankingText = EstimateYksRankText(ScoreMode.Tyt, tytPlacement);
                return result;
            }

            // AYT / YDT Mode check (0.5 rule on relevant second session)
            double tytContrib = 100.0
                + (tytTurkce * TytInAytWeights["tytTurkce"])
                + (tytSosyal * TytInAytWeights["tytSosyal"])
                + (tytMat * TytInAytWeights["tytMat"])
                + (tytFen * TytInAytWeights["tytFen"]);

            double rawScore = 100.0;
            bool secondSessionRuleMet = false;

            switch (request.Mode)
            {
                case ScoreMode.Say:
                    double aytMatSay = Net("aytMat");
                    double aytFenSay = Net("aytFizik") + Net("aytKimya") + Net("aytBiyo");
                    result.TotalAytOrYdtNet = Math.Round(aytMatSay + aytFenSay, 2);
                    secondSessionRuleMet = aytMatSay >= 0.5 || aytFenSay >= 0.5;
                    if (!secondSessionRuleMet)
                    {
                        result.IsValidForCalculation = false;
                        result.ValidationMessage = "SAY puanının hesaplanabilmesi için AYT Matematik veya AYT Fen Bilimleri testlerinin en az birinden 0,5 ve üzeri net yapılmalıdır.";
                        return result;
                    }
                    rawScore = tytContrib
                        + (aytMatSay * SayWeights["aytMat"])
                        + (Net("aytFizik") * SayWeights["aytFizik"])
                        + (Net("aytKimya") * SayWeights["aytKimya"])
                        + (Net("aytBiyo") * SayWeights["aytBiyo"]);
                    break;

                case ScoreMode.Ea:
                    double aytMatEa = Net("aytMat");
                    double aytEdSos1Ea = Net("aytEdebiyat") + Net("aytTarih1") + Net("aytCografya1");
                    result.TotalAytOrYdtNet = Math.Round(aytMatEa + aytEdSos1Ea, 2);
                    secondSessionRuleMet = aytMatEa >= 0.5 || aytEdSos1Ea >= 0.5;
                    if (!secondSessionRuleMet)
                    {
                        result.IsValidForCalculation = false;
                        result.ValidationMessage = "EA puanının hesaplanabilmesi için AYT Matematik veya Türk Dili ve Edebiyatı-Sosyal Bilimler-1 testlerinin en az birinden 0,5 ve üzeri net yapılmalıdır.";
                        return result;
                    }
                    rawScore = tytContrib
                        + (aytMatEa * EaWeights["aytMat"])
                        + (Net("aytEdebiyat") * EaWeights["aytEdebiyat"])
                        + (Net("aytTarih1") * EaWeights["aytTarih1"])
                        + (Net("aytCografya1") * EaWeights["aytCografya1"]);
                    break;

                case ScoreMode.Soz:
                    double aytEdSos1Soz = Net("aytEdebiyat") + Net("aytTarih1") + Net("aytCografya1");
                    double aytSos2Soz = Net("aytTarih2") + Net("aytCografya2") + Net("aytFelsefe") + Net("aytDin");
                    result.TotalAytOrYdtNet = Math.Round(aytEdSos1Soz + aytSos2Soz, 2);
                    secondSessionRuleMet = aytEdSos1Soz >= 0.5 || aytSos2Soz >= 0.5;
                    if (!secondSessionRuleMet)
                    {
                        result.IsValidForCalculation = false;
                        result.ValidationMessage = "SÖZ puanının hesaplanabilmesi için Edebiyat-Sosyal-1 veya Sosyal Bilimler-2 testlerinin en az birinden 0,5 ve üzeri net yapılmalıdır.";
                        return result;
                    }
                    rawScore = tytContrib
                        + (Net("aytEdebiyat") * SozWeights["aytEdebiyat"])
                        + (Net("aytTarih1") * SozWeights["aytTarih1"])
                        + (Net("aytCografya1") * SozWeights["aytCografya1"])
                        + (Net("aytTarih2") * SozWeights["aytTarih2"])
                        + (Net("aytCografya2") * SozWeights["aytCografya2"])
                        + (Net("aytFelsefe") * SozWeights["aytFelsefe"])
                        + (Net("aytDin") * SozWeights["aytDin"]);
                    break;

                case ScoreMode.Ydt:
                    double ydtNet = Net("ydt");
                    result.TotalAytOrYdtNet = Math.Round(ydtNet, 2);
                    secondSessionRuleMet = ydtNet >= 0.5;
                    if (!secondSessionRuleMet)
                    {
                        result.IsValidForCalculation = false;
                        result.ValidationMessage = "DİL puanının hesaplanabilmesi için YDT testinden en az 0,5 ve üzeri net yapılmalıdır.";
                        return result;
                    }
                    rawScore = tytContrib + (ydtNet * YdtWeight);
                    break;
            }

            rawScore = Math.Clamp(rawScore, 100.0, 500.0);
            double placement = Math.Clamp(rawScore + result.ObpContribution, 100.0, 560.0);

            result.IsValidForCalculation = true;
            result.RawScore = Math.Round(rawScore, 2);
            result.PlacementScore = Math.Round(placement, 2);
            result.EstimatedRankingText = EstimateYksRankText(request.Mode, placement);
            return result;
        }

        public ScoreCalculationResult CalculateLgs(LgsCalculationRequest request)
        {
            var result = new ScoreCalculationResult
            {
                Mode = ScoreMode.Lgs,
                ModeLabel = GetModeLabel(ScoreMode.Lgs),
                ReferenceYearNote = LgsReferenceNote
            };

            bool adjusted = false;
            foreach (var def in SubjectCatalog.Values.Where(s => s.Group == "LGS"))
            {
                request.Subjects.TryGetValue(def.Key, out var inp);
                var subRes = EvaluateSubject(def, inp?.Correct ?? 0, inp?.Wrong ?? 0, 3.0);
                if (subRes.WasAdjusted) adjusted = true;
                result.SubjectResults[def.Key] = subRes;
            }
            result.HasInputWarnings = adjusted;

            double Net(string key) => result.SubjectResults.TryGetValue(key, out var sr) ? sr.Net : 0.0;

            double totalNet = Net("lgsTurkce") + Net("lgsMat") + Net("lgsFen") + Net("lgsInkilap") + Net("lgsDin") + Net("lgsIngilizce");
            result.TotalLgsNet = Math.Round(totalNet, 2);

            if (result.SubjectResults.Values.All(v => v.Correct == 0 && v.Wrong == 0))
            {
                result.IsValidForCalculation = false;
                result.ValidationMessage = "LGS puan tahmini için en az bir dersten doğru veya yanlış sayısı giriniz.";
                return result;
            }

            double score = LgsBaseScore
                + (Net("lgsTurkce") * LgsWeights["lgsTurkce"])
                + (Net("lgsMat") * LgsWeights["lgsMat"])
                + (Net("lgsFen") * LgsWeights["lgsFen"])
                + (Net("lgsInkilap") * LgsWeights["lgsInkilap"])
                + (Net("lgsDin") * LgsWeights["lgsDin"])
                + (Net("lgsIngilizce") * LgsWeights["lgsIngilizce"]);

            score = Math.Clamp(score, 100.0, 500.0);

            result.IsValidForCalculation = true;
            result.RawScore = Math.Round(score, 2);
            result.PlacementScore = Math.Round(score, 2);
            result.EstimatedPercentileText = EstimateLgsPercentileText(score);
            result.EstimatedRankingText = result.EstimatedPercentileText ?? string.Empty;
            return result;
        }

        private static SubjectResult EvaluateSubject(SubjectDefinition def, int correct, int wrong, double penaltyDivisor)
        {
            bool wasAdjusted = false;
            if (correct < 0) { correct = 0; wasAdjusted = true; }
            if (wrong < 0) { wrong = 0; wasAdjusted = true; }
            if (correct > def.MaxQuestions) { correct = def.MaxQuestions; wasAdjusted = true; }
            if (correct + wrong > def.MaxQuestions)
            {
                wrong = def.MaxQuestions - correct;
                wasAdjusted = true;
            }

            int blank = def.MaxQuestions - correct - wrong;
            double net = correct - (wrong / penaltyDivisor);

            return new SubjectResult
            {
                Key = def.Key,
                Name = def.Name,
                MaxQuestions = def.MaxQuestions,
                Correct = correct,
                Wrong = wrong,
                Blank = blank,
                Net = Math.Round(net, 2),
                WasAdjusted = wasAdjusted
            };
        }

        private static string EstimateYksRankText(ScoreMode mode, double placementScore)
        {
            if (!YksRankCurves.TryGetValue(mode, out var curve) || curve.Length == 0)
                return "Bu puan türü için referans sıralama verisi bulunmamaktadır.";

            double minScore = curve[^1].Score;
            if (placementScore < minScore)
            {
                return $"2025 ÖSYM referans aralığının ({minScore:0} puan) altında kaldığı için tahmini sıralama üretilemedi.";
            }

            if (placementScore >= curve[0].Score)
            {
                return $"İlk {curve[0].Rank:N0} – 150 (2025 ÖSYM Referans)";
            }

            for (int i = 0; i < curve.Length - 1; i++)
            {
                var upper = curve[i];
                var lower = curve[i + 1];
                if (placementScore <= upper.Score && placementScore >= lower.Score)
                {
                    double ratio = (upper.Score - placementScore) / (upper.Score - lower.Score);
                    int estRank = (int)Math.Round(upper.Rank + ratio * (lower.Rank - upper.Rank));
                    int lowBand = Math.Max(1, (int)(estRank * 0.88));
                    int highBand = Math.Max(lowBand + 50, (int)(estRank * 1.12));
                    return $"~ {estRank:N0} (Yaklaşık {lowBand:N0} – {highBand:N0} bandı, 2025 ÖSYM Referansı)";
                }
            }

            return "Referans sıralama aralığı dışında.";
        }

        private static string EstimateLgsPercentileText(double score)
        {
            if (score < 200.0)
            {
                return "2025 MEB referans aralığının (200 puan) altında kaldığı için yüzdelik dilim tahmin edilemedi.";
            }

            if (score >= 499.0)
            {
                return "%0,01 – %0,05 (2025 MEB Referansı)";
            }

            for (int i = 0; i < LgsPercentileCurve.Length - 1; i++)
            {
                var upper = LgsPercentileCurve[i];
                var lower = LgsPercentileCurve[i + 1];
                if (score <= upper.Score && score >= lower.Score)
                {
                    double ratio = (upper.Score - score) / (upper.Score - lower.Score);
                    double estPct = upper.Percentile + ratio * (lower.Percentile - upper.Percentile);
                    double lowPct = Math.Max(0.01, estPct * 0.85);
                    double highPct = Math.Min(99.9, estPct * 1.15);
                    return $"~ %{estPct:0.00} (Yaklaşık %{lowPct:0.00} – %{highPct:0.00} dilimi, 2025 MEB Referansı)";
                }
            }

            return "Referans dilim aralığı dışında.";
        }

        private static string GetModeLabel(ScoreMode mode) => mode switch
        {
            ScoreMode.Tyt => "TYT (Temel Yeterlilik Testi)",
            ScoreMode.Say => "AYT Sayısal (SAY)",
            ScoreMode.Ea => "AYT Eşit Ağırlık (EA)",
            ScoreMode.Soz => "AYT Sözel (SÖZ)",
            ScoreMode.Ydt => "YDT (Yabancı Dil)",
            ScoreMode.Lgs => "LGS (8. Sınıf Merkezi Sınav)",
            _ => "Puan Hesaplama"
        };

        public string GetClientConfigJson()
        {
            var payload = new
            {
                yksReferenceNote = YksReferenceNote,
                lgsReferenceNote = LgsReferenceNote,
                subjects = SubjectCatalog.Values,
                tytWeights = TytWeights,
                tytInAytWeights = TytInAytWeights,
                sayWeights = SayWeights,
                eaWeights = EaWeights,
                sozWeights = SozWeights,
                ydtWeight = YdtWeight,
                lgsWeights = LgsWeights,
                lgsBaseScore = LgsBaseScore,
                yksRankCurves = YksRankCurves.ToDictionary(k => k.Key.ToString(), v => v.Value),
                lgsPercentileCurve = LgsPercentileCurve
            };
            return JsonSerializer.Serialize(payload);
        }
    }
}
