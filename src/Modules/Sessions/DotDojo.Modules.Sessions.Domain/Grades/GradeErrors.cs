using DotDojo.Common.Domain;
using DotDojo.Common.Domain.Grades;

namespace DotDojo.Modules.Sessions.Domain.Grades;

/// <summary>Ce qui peut empêcher de passer un examen de grade (ADR 0011).</summary>
public static class GradeErrors
{
    /// <summary>Un examen de grade se passe avec l'identifiant anonyme : sans lui, la ceinture ne serait retenue nulle part.</summary>
    public static readonly Error LearnerRequired = Error.Problem(
        "Grades.LearnerRequired",
        "A grade exam needs the learner id");

    /// <summary>En mode libre, rien n'est compté : il n'y a pas d'examen de grade.</summary>
    public static readonly Error FreeMode = Error.Conflict(
        "Grades.FreeMode",
        "No grade exam in free mode: switch back to Dojo mode");

    /// <summary>La blanche ne se passe pas : c'est la ceinture de départ.</summary>
    public static readonly Error NoExam = Error.Problem(
        "Grades.NoExam",
        "The white belt has no exam");

    /// <summary>Le grade est déjà acquis.</summary>
    public static Error AlreadyEarned(Grade grade) => Error.Conflict(
        "Grades.AlreadyEarned",
        $"The {grade} belt is already earned");

    /// <summary>Les grades se passent dans l'ordre : seul le suivant est ouvert à l'apprenant.</summary>
    public static Error NotNext(Grade grade, Grade next) => Error.Conflict(
        "Grades.NotNext",
        $"The {grade} belt comes after the {next} belt");

    /// <summary>Un examen raté se repasse après 24 heures.</summary>
    public static Error RetakeTooSoon(Grade grade, DateTime availableOnUtc) => Error.Conflict(
        "Grades.RetakeTooSoon",
        $"The {grade} belt exam can be taken again from {availableOnUtc:O}");

    /// <summary>La banque n'a pas encore deux fois les questions que l'examen tire, famille par famille.</summary>
    public static Error NotOpen(Grade grade) => Error.Conflict(
        "Grades.NotOpen",
        $"The {grade} belt exam is not open yet: the question bank is too small");
}
