namespace DotDojo.Modules.Progression.Domain.Belts;

/// <summary>Les six ceintures d'un thème, de la blanche à la noire (ADR 0010).</summary>
public enum Belt
{
    /// <summary>Le départ : aucun point maîtrisé exigé.</summary>
    White = 0,

    /// <summary>20 % des points du thème maîtrisés.</summary>
    Yellow = 1,

    /// <summary>40 % des points du thème maîtrisés.</summary>
    Green = 2,

    /// <summary>60 % des points du thème maîtrisés.</summary>
    Blue = 3,

    /// <summary>75 % des points du thème maîtrisés.</summary>
    Brown = 4,

    /// <summary>90 % des points du thème maîtrisés, dont au moins une question senior ou expert.</summary>
    Black = 5
}
