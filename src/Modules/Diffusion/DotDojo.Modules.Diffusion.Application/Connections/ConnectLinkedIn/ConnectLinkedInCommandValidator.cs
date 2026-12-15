using FluentValidation;

namespace DotDojo.Modules.Diffusion.Application.Connections.ConnectLinkedIn;

internal sealed class ConnectLinkedInCommandValidator : AbstractValidator<ConnectLinkedInCommand>
{
    public ConnectLinkedInCommandValidator()
    {
        // The message never quotes the code.
        RuleFor(c => c.Code).NotEmpty().WithMessage("The authorization code is missing");
    }
}
