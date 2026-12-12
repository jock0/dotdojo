namespace DotDojo.Modules.Questions.IntegrationEvents;

/// <summary>Une réponse possible, telle que Questions la transmet aux autres modules.</summary>
public sealed record QuestionOptionModel(string Key, LocalizedTextModel Text);

/// <summary>Un texte en anglais et en français, tel que Questions le transmet aux autres modules.</summary>
public sealed record LocalizedTextModel(string En, string Fr);
