namespace Kad2.Core;

/// <summary>Ayarlanabilir sabitler. Sınav tarihi değişirse yalnızca burası güncellenir.</summary>
public static class ExamSettings
{
    /// <summary>Gerçek sınav tarihi.</summary>
    public static readonly DateOnly ExamDate = new(2026, 12, 22);

    /// <summary>localStorage anahtarları. Şema değişirse sürüm artırılır.</summary>
    public const string QuestionStatsKey = "stats_questions_v1";

    public const string ExamRecordsKey = "stats_exams_v1";

    public const string ExamInProgressKey = "exam_in_progress_v1";

    public static int DaysUntilExam(DateOnly today) => ExamDate.DayNumber - today.DayNumber;

    /// <summary>"Sınava 18 gün" / "Sınav bugün" / "Sınav geçti".</summary>
    public static string CountdownLabel(DateOnly today)
    {
        var days = DaysUntilExam(today);
        return days switch
        {
            > 1 => $"Sınava {days} gün",
            1 => "Sınava 1 gün",
            0 => "Sınav bugün",
            _ => "Sınav tarihi geçti",
        };
    }
}
