using System.Data;
using Application.Common.Interfaces.Services;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Services;

public class PetTitleGenerator(ApplicationDbContext context) : IPetTitleGenerator
{
    public async Task<string> Next(CancellationToken cancellationToken)
    {
        var connection = context.Database.GetDbConnection();
        var shouldClose = connection.State != ConnectionState.Open;

        if (shouldClose)
        {
            await connection.OpenAsync(cancellationToken);
        }

        try
        {
            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT nextval('pet_title_seq')";

            var result = await command.ExecuteScalarAsync(cancellationToken);
            var nextValue = Convert.ToInt64(result);

            return $"PET-{DateTime.UtcNow.Year}-{nextValue:D6}";
        }
        finally
        {
            if (shouldClose)
            {
                await connection.CloseAsync();
            }
        }
    }
}
