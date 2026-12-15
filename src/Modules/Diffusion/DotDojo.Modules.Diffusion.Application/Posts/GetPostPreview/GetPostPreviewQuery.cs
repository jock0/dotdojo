using DotDojo.Common.Application.Messaging;
using DotDojo.Common.Domain;
using DotDojo.Modules.Diffusion.Application.Abstractions.Cards;
using DotDojo.Modules.Diffusion.Application.LinkedIn;

namespace DotDojo.Modules.Diffusion.Application.Posts.GetPostPreview;

/// <summary>
/// Ce que le post de la question du jour <paramref name="Day"/> dirait, sans rien envoyer ni réserver : la page de
/// gestion le rappelle avant de publier pour de bon. Un échec <see cref="DiffusionErrors.NoQuestion"/> tant que la
/// banque est vide.
/// </summary>
/// <param name="Day">Le jour (UTC) de la question.</param>
/// <param name="Language">La langue du post : <c>fr</c> ou <c>en</c>.</param>
/// <param name="PublicBaseUrl">L'adresse publique du site, pour le lien du post.</param>
public sealed record GetPostPreviewQuery(DateOnly Day, string Language, Uri PublicBaseUrl) : IQuery<PostPreview>;

/// <summary>Le post tel qu'il partirait.</summary>
/// <param name="Day">Le jour (UTC) de la question.</param>
/// <param name="Language">La langue du post.</param>
/// <param name="Theme">Le thème de la question, dans la langue du post.</param>
/// <param name="Level">Le niveau de la question.</param>
/// <param name="Commentary">Le texte du post, au format little, tel qu'il part.</param>
public sealed record PostPreview(DateOnly Day, string Language, string Theme, string Level, string Commentary);

internal sealed class GetPostPreviewQueryHandler(IQuestionOfTheDayCardSource cards)
    : IQueryHandler<GetPostPreviewQuery, PostPreview>
{
    public async Task<Result<PostPreview>> Handle(GetPostPreviewQuery request, CancellationToken cancellationToken)
    {
        QuestionOfTheDayCard? card = await cards.GetAsync(request.Day, request.Language, cancellationToken);
        if (card is null)
        {
            return Result.Failure<PostPreview>(DiffusionErrors.NoQuestion);
        }

        return new PostPreview(
            request.Day,
            request.Language,
            card.ThemeLabel,
            card.Level,
            PostCommentary.Compose(card, request.Language, request.PublicBaseUrl));
    }
}
