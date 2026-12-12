namespace DotDojo.Modules.Questions.Domain.Questions;

/// <summary>
/// Un texte en anglais et en français ; l'anglais est obligatoire, le français peut attendre sa traduction.
/// </summary>
public sealed record LocalizedText(string En, string Fr);
