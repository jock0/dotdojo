using DotDojo.Common.Application.Messaging;
using DotDojo.Modules.Sessions.Application.Katas.GetKata;

namespace DotDojo.Modules.Sessions.Application.Exams.GetExam;

/// <summary>
/// Un examen et toutes ses questions, avec le temps restant ; les bonnes réponses et les explications n'apparaissent
/// qu'une fois l'examen terminé.
/// </summary>
public sealed record GetExamQuery(Guid SessionId) : IQuery<ExamResponse>;

/// <summary>
/// Un examen vu de l'écran : le temps restant (nul pour un examen de grade sans chrono), les questions et, à la fin
/// seulement, le score. Pour un examen de grade, <paramref name="Grade"/> nomme la ceinture visée et
/// <paramref name="Passed"/> dit, à la fin, s'il est réussi (ADR 0011).
/// </summary>
public sealed record ExamResponse(
    Guid SessionId,
    string ThemeCode,
    string? Level,
    DateTime? EndsAtUtc,
    int? RemainingSeconds,
    bool IsCompleted,
    int QuestionCount,
    int AnsweredCount,
    int? CorrectCount,
    IReadOnlyList<ExamQuestionResponse> Questions,
    string? Grade,
    bool? Passed);

/// <summary>
/// Une question d'examen, avec la réponse choisie ; la correction est nulle tant que l'examen court. Son thème donne
/// sa famille, pour le détail du résultat. <paramref name="AnswerCount"/> dit combien de réponses sont attendues, sans
/// dire lesquelles.
/// </summary>
public sealed record ExamQuestionResponse(
    string Id,
    string Level,
    bool HasSeveralAnswers,
    int AnswerCount,
    TextResponse Statement,
    IReadOnlyList<OptionResponse> Options,
    IReadOnlyList<string> SelectedKeys,
    ExamCorrectionResponse? Correction,
    string ThemeCode);

/// <summary>La correction d'une question d'examen, donnée à la fin : juste ou non, bonnes réponses, explication.</summary>
public sealed record ExamCorrectionResponse(bool IsCorrect, IReadOnlyList<string> CorrectKeys, TextResponse Explanation);
