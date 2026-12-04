using Kad2.Core.Models;
using Kad2.Core.Stats;

namespace Kad2.Core.Exam;

/// <summary>Bir sorunun seçim önceliği. Küçük olan önce gelir.</summary>
public enum SelectionTier
{
    /// <summary>Hiç görülmemiş.</summary>
    Unseen = 0,

    /// <summary>Son cevabı yanlış.</summary>
    LastWrong = 1,

    /// <summary>Doğru bilinmiş; en uzun süredir görülmeyen önce gelir.</summary>
    Seen = 2,
}

/// <summary>
/// Bir kitabın havuzundan sınav sorularını seçer.
/// Öncelik: (1) hiç görülmemiş, (2) son cevabı yanlış, (3) en uzun süredir görülmemiş.
/// Eşit öncelikli sorular arasından seçerken bölümlere dengeli dağıtılır, eşitlikte rastgele.
/// </summary>
public static class QuestionSelector
{
    public static SelectionTier TierOf(Question question, IReadOnlyDictionary<string, QuestionStat> stats)
    {
        if (!stats.TryGetValue(question.Id, out var stat) || stat.TotalCount == 0)
        {
            return SelectionTier.Unseen;
        }

        return stat.LastCorrect ? SelectionTier.Seen : SelectionTier.LastWrong;
    }

    public static IReadOnlyList<Question> Select(
        IReadOnlyList<Question> pool,
        IReadOnlyDictionary<string, QuestionStat> stats,
        int count,
        Random random)
    {
        if (count <= 0 || pool.Count == 0)
        {
            return Array.Empty<Question>();
        }

        var selected = new List<Question>(Math.Min(count, pool.Count));
        var takenPerChapter = new Dictionary<string, int>(StringComparer.Ordinal);

        // Aynı önceliğe sahip sorular tek grupta toplanır; gruplar sırayla tüketilir.
        foreach (var group in RankGroups(pool, stats))
        {
            if (selected.Count >= count)
            {
                break;
            }

            TakeBalanced(group, count - selected.Count, takenPerChapter, random, selected);
        }

        return selected;
    }

    /// <summary>
    /// Eşit öncelikli soru grupları, öncelik sırasına göre. Üçüncü katmanda sorular
    /// son cevap zamanına göre sıralanır; yalnızca aynı zamana sahip olanlar aynı grupta olur.
    /// </summary>
    private static IEnumerable<List<Question>> RankGroups(
        IReadOnlyList<Question> pool,
        IReadOnlyDictionary<string, QuestionStat> stats)
    {
        var byTier = pool
            .GroupBy(q => TierOf(q, stats))
            .OrderBy(g => (int)g.Key);

        foreach (var tier in byTier)
        {
            if (tier.Key != SelectionTier.Seen)
            {
                yield return tier.ToList();
                continue;
            }

            var ordered = tier
                .GroupBy(q => stats[q.Id].LastAnsweredAt)
                .OrderBy(g => g.Key);

            foreach (var sameTime in ordered)
            {
                yield return sameTime.ToList();
            }
        }
    }

    /// <summary>
    /// Gruptan en çok <paramref name="need"/> soru alır. Her adımda o ana dek en az soru
    /// alınmış bölüm seçilir, eşitlikte rastgele; böylece sorular bölümlere yayılır.
    /// </summary>
    private static void TakeBalanced(
        List<Question> group,
        int need,
        Dictionary<string, int> takenPerChapter,
        Random random,
        List<Question> selected)
    {
        var remaining = group
            .GroupBy(q => q.ChapterId, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.ToList(), StringComparer.Ordinal);

        while (need > 0 && remaining.Count > 0)
        {
            var minTaken = remaining.Keys.Min(c => takenPerChapter.TryGetValue(c, out var t) ? t : 0);
            var candidates = remaining.Keys
                .Where(c => (takenPerChapter.TryGetValue(c, out var t) ? t : 0) == minTaken)
                .OrderBy(c => c, StringComparer.Ordinal)
                .ToList();

            var chapterId = candidates[random.Next(candidates.Count)];
            var questions = remaining[chapterId];
            var index = random.Next(questions.Count);

            selected.Add(questions[index]);
            questions.RemoveAt(index);
            takenPerChapter[chapterId] = minTaken + 1;
            need--;

            if (questions.Count == 0)
            {
                remaining.Remove(chapterId);
            }
        }
    }
}
