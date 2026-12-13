using Microsoft.JSInterop;

namespace DotDojo.Web.Browser;

/// <summary>
/// Ce que DotDojo garde dans le navigateur (localStorage) : l'identifiant anonyme de l'ADR 0007 et la ceinture, rien
/// qui identifie une personne ; la langue, elle, se lit dans l'adresse.
/// </summary>
internal sealed class BrowserStore(IJSRuntime js)
{
    private const string LearnerKey = "dotdojo.learnerId";

    // Read by wwwroot/sensei.js, which dresses the sensei of every page in the visitor's belt (ADR 0011).
    private const string BeltKey = "dotdojo.belt";

    /// <summary>Retient la ceinture de l'apprenant pour le sensei des pages, et l'applique à celui de la page en cours.</summary>
    public async Task SaveBeltAsync(string belt)
    {
        await js.InvokeVoidAsync("localStorage.setItem", BeltKey, belt);
        await js.InvokeVoidAsync("dotdojoSensei.apply");
    }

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
