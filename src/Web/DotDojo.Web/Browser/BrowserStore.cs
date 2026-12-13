using Microsoft.JSInterop;

namespace DotDojo.Web.Browser;

/// <summary>
/// Ce que DotDojo garde dans le navigateur (localStorage) : l'identifiant anonyme de l'ADR 0007 et la dernière
/// ceinture vue (pour le sensei), rien qui identifie une personne ; la langue, elle, se lit dans l'adresse.
/// </summary>
internal sealed class BrowserStore(IJSRuntime js)
{
    private const string LearnerKey = "dotdojo.learnerId";

    /// <summary>
    /// Fait relire la ceinture par le sensei de la page (wwwroot/sensei.js) : après un examen de grade, sans attendre
    /// la page suivante.
    /// </summary>
    public async Task RefreshSenseiAsync() => await js.InvokeVoidAsync("dotdojoSensei.refresh");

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
