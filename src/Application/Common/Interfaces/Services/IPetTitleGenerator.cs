namespace Application.Common.Interfaces.Services;

public interface IPetTitleGenerator
{
    Task<string> Next(CancellationToken cancellationToken);
}
