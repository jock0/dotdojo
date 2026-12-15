using DotDojo.Modules.Diffusion.Application.LinkedIn;
using FluentValidation;

namespace DotDojo.Modules.Diffusion.Application.Posts.PublishQuestionOfTheDay;

internal sealed class PublishQuestionOfTheDayCommandValidator : AbstractValidator<PublishQuestionOfTheDayCommand>
{
    public PublishQuestionOfTheDayCommandValidator()
    {
        RuleFor(c => c.Language)
            .Must(Languages.IsSupported)
            .WithMessage("The language must be fr or en");
        RuleFor(c => c.PublicBaseUrl)
            .Must(url => url is { IsAbsoluteUri: true } && (url.Scheme == Uri.UriSchemeHttps || url.Scheme == Uri.UriSchemeHttp))
            .WithMessage("The public address must be an absolute http(s) address");
    }
}
