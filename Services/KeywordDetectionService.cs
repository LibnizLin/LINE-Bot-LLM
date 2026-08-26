namespace LineBotLLM.Services;

public interface IKeywordDetectionService
{
    IReadOnlySet<string> DetectKeywords(string message);
}

public class KeywordDetectionService : IKeywordDetectionService
{
    private static readonly Dictionary<string, string[]> KeywordMap = new()
    {
        ["lab_report"] = ["檢驗", "報告", "血糖", "糖化血色素", "hba1c", "膽固醇", "三酸甘油脂", "肌酸酐", "抽血", "化驗"],
        ["education_record"] = ["衛教", "衛教紀錄", "上次衛教", "衛教師"],
        ["clinic_schedule"] = ["門診", "掛號", "預約", "看診", "時刻表", "診次", "醫生", "醫師"],
    };

    public IReadOnlySet<string> DetectKeywords(string message)
    {
        var detected = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var lower = message.ToLowerInvariant();

        foreach (var (category, keywords) in KeywordMap)
        {
            foreach (var kw in keywords)
            {
                if (lower.Contains(kw.ToLowerInvariant()))
                {
                    detected.Add(category);
                    break;
                }
            }
        }

        return detected;
    }
}
