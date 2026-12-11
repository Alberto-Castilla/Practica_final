using Microsoft.EntityFrameworkCore;
using RealtorApi.Infrastructure.Handlers;
using RealtorApi.Infrastructure.Persistence;

namespace RealtorApi.Features.Properties.DeleteProperty;

public sealed class DeletePropertyHandler(
    AppDbContext dbContext,
    ILogger<DeletePropertyHandler> logger) : IHandler
{
    internal async Task<DeletePropertyHandlerResult> HandleAsync(
        DeletePropertyCommand command,
        CancellationToken cancellationToken)
    {
        if (command.Id is null)
        {
            throw new InvalidOperationException("DeletePropertyHandler recibió un id no parseado.");
        }

        var property = await dbContext.Properties.FindAsync(
            new object[] { command.Id.Value },
            cancellationToken);

        if (property is null)
        {
            logger.LogInformation(
                "Eliminación de propiedad: no encontrada. PropertyId={PropertyId}",
                command.Id.Value);

            return DeletePropertyHandlerResult.PropertyNotFound();
        }

        dbContext.Properties.Remove(property);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);

            logger.LogInformation(
                "Propiedad '{PropertyId}' eliminada correctamente.",
                command.Id.Value);

            return DeletePropertyHandlerResult.Success();
        }
        catch (DbUpdateConcurrencyException exception)
        {
            logger.LogInformation(
                exception,
                "La propiedad '{PropertyId}' fue eliminada por una solicitud concurrente.",
                command.Id.Value);

            return DeletePropertyHandlerResult.PropertyNotFound();
        }
    }
}

internal sealed record DeletePropertyHandlerResult(bool Succeeded, bool NotFound)
{
    public static DeletePropertyHandlerResult Success() => new(true, false);

    public static DeletePropertyHandlerResult PropertyNotFound() => new(false, true);
}