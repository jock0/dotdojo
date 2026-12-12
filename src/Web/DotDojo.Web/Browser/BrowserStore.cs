using Microsoft.JSInterop;

namespace DotDojo.Web.Browser;

/// <summary>
/// Ce que DotDojo garde dans le navigateur (localStorage) : l'identifiant anonyme de l'ADR 0007, rien qui identifie
/// une personne ; la langue, elle, se lit dans l'adresse.
/// </summary>
internal sealed class BrowserStore(IJSRuntime js)
{
    private const string LearnerKey = "dotdojo.learnerId";

    /// <summary>L'identifiant de l'apprenant de ce navigateur, tiré au hasard à la première visite.</summary>
    public async Task<Guid> GetOrCreateLearnerIdAsync()
    {
        // Only callable once the component is interactive (after the first render): prerendering has no browser.
        string? stored = await js.InvokeAsync<string?>("localStorage.getItem", LearnerKey);
        if (Guid.TryParse(stored, out Guid learnerId) && learnerId != Guid.Empty)
        {
            return learnerId;
        }

        learnerId = Guid.NewGuid();
        await js.InvokeVoidAsync("localStorage.setItem", LearnerKey, learnerId.ToString());
        return learnerId;
    }
}
