using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Domain.ValueObjects;

namespace CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application.User.Commands.UpdateJob;

/// <summary>
/// Updates the job information of a user in the directory.
/// </summary>
/// <param name="Id">The identifier of the user in the platform. <example>7c9e6679-7425-40de-944b-e07fc1f90ae7</example></param>
/// <param name="Job">The job information of the user.</param>
[DtoGenerator]
public record UpdateJobCommand(Guid Id, JobInfo Job) : ICommand;

public class Validator : AbstractValidator<UpdateJobCommand>
{
    public Validator()
    {
        RuleFor(x => x.Id).NotEmpty().NotNull();
        RuleFor(x => x.Job).NotEmpty().NotNull();
    }
}
