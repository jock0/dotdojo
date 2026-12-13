using System.Security.Cryptography;
using System.Text;

namespace DotDojo.Common.Domain;

/// <summary>
/// L'ordre d'affichage des réponses possibles d'une question : mélangé, pour que la place de la bonne réponse ne dise
/// rien, mais stable pour une même graine (un kata, un examen, un jour du widget), pour qu'un rechargement ne le change
/// pas. Les options gardent leur clé : seule la lettre affichée suit la position.
/// </summary>
public static class OptionOrder
{
    /// <summary>Les options dans l'ordre d'affichage pour cette graine (par exemple l'identifiant de session et la question).</summary>
    public static IReadOnlyList<T> Shuffle<T>(IEnumerable<T> options, Func<T, string> key, string seed)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(key);

        return [.. options.OrderBy(option => Rank(seed, key(option)), StringComparer.Ordinal)];
    }

    /// <summary>La lettre affichée à une position : A pour la première, B pour la deuxième…</summary>
    public static string Letter(int position) => ((char)('A' + position)).ToString();

    private static string Rank(string seed, string key) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{seed}|{key}")));
}
