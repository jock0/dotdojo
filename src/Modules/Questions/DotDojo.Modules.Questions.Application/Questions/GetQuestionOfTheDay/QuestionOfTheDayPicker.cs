using System.Buffers.Binary;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using DotDojo.Modules.Questions.Domain.Questions;

namespace DotDojo.Modules.Questions.Application.Questions.GetQuestionOfTheDay;

/// <summary>Picks the question of a day among the published ones: the same for every visitor and every process.</summary>
internal static class QuestionOfTheDayPicker
{
    /// <summary>The question of that day, or null while the bank has no published question.</summary>
    internal static async Task<Question?> PickAsync(
        IQuestionRepository questionRepository,
        DateOnly day,
        CancellationToken cancellationToken)
    {
        IReadOnlyList<string> published = await questionRepository.GetPublishedIdsAsync(cancellationToken);
        if (published.Count == 0)
        {
            return null;
        }

        return await questionRepository.GetAsync(published[PickIndex(day, published.Count)], cancellationToken);
    }

    /// <summary>
    /// The same index for every visitor of a day, spread over the bank: a hash of the date, never string.GetHashCode,
    /// which changes from one process to the next.
    /// </summary>
    internal static int PickIndex(DateOnly day, int count)
    {
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)));
        return (int)(BinaryPrimitives.ReadUInt32BigEndian(hash) % (uint)count);
    }
}
