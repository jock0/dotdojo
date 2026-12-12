using DotDojo.Common.Application.Messaging;
using DotDojo.Common.Domain;
using DotDojo.Modules.Questions.Application.Abstractions.Data;
using DotDojo.Modules.Questions.Domain.Questions;

namespace DotDojo.Modules.Questions.Application.Questions.RepublishQuestions;

internal sealed class RepublishQuestionsCommandHandler(IQuestionRepository questionRepository, IUnitOfWork unitOfWork)
    : ICommandHandler<RepublishQuestionsCommand, int>
{
    public async Task<Result<int>> Handle(RepublishQuestionsCommand request, CancellationToken cancellationToken)
    {
        IReadOnlyList<Question> questions = await questionRepository.GetPublishedAsync(cancellationToken);

        int republished = questions.Count(q => q.Republish());

        // Nothing changes in the questions: SaveChanges only writes the events to the outbox.
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return republished;
    }
}
