using System.Collections.Generic;

namespace ArenaKurs.Web.Services
{
    public enum ScoreMode
    {
        Tyt,
        Say,
        Ea,
        Soz,
        Ydt,
        Lgs
    }

    public class SubjectInput
    {
        public string Key { get; set; } = string.Empty;
        public int Correct { get; set; }
        public int Wrong { get; set; }
    }

    public class SubjectResult
    {
        public string Key { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public int MaxQuestions { get; set; }
        public int Correct { get; set; }
        public int Wrong { get; set; }
        public int Blank { get; set; }
        public double Net { get; set; }
        public bool WasAdjusted { get; set; }
    }

    public class YksCalculationRequest
    {
        public ScoreMode Mode { get; set; } = ScoreMode.Say;
        public double DiplomaGrade { get; set; } = 85.0;
        public bool IsBrokenObp { get; set; }
        public Dictionary<string, SubjectInput> Subjects { get; set; } = new();
    }

    public class LgsCalculationRequest
    {
        public Dictionary<string, SubjectInput> Subjects { get; set; } = new();
    }

    public class ScoreCalculationResult
    {
        public ScoreMode Mode { get; set; }
        public string ModeLabel { get; set; } = string.Empty;
        public string ReferenceYearNote { get; set; } = string.Empty;
        public bool IsValidForCalculation { get; set; }
        public string? ValidationMessage { get; set; }
        public bool HasInputWarnings { get; set; }

        public double DiplomaGradeUsed { get; set; }
        public double ObpValue { get; set; }
        public double ObpContribution { get; set; }

        public double TotalTytNet { get; set; }
        public double TotalAytOrYdtNet { get; set; }
        public double TotalLgsNet { get; set; }

        public double RawScore { get; set; }
        public double PlacementScore { get; set; }
        public string EstimatedRankingText { get; set; } = string.Empty;
        public string? EstimatedPercentileText { get; set; }

        public Dictionary<string, SubjectResult> SubjectResults { get; set; } = new();
    }

    public interface IScoreCalculationService
    {
        ScoreCalculationResult CalculateYks(YksCalculationRequest request);
        ScoreCalculationResult CalculateLgs(LgsCalculationRequest request);
        string GetClientConfigJson();
    }
}
