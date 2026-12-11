using System.Net;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Refit;
using RealtorWeb.Services.Api.Properties;

namespace RealtorWeb.Features.Properties.List;

public enum PropertyListStateType
{
    Loading,
    Empty,
    Error
}

public partial class PropertyList : ComponentBase, IAsyncDisposable
{
    private const int DefaultPageSize = 9;

    private CancellationTokenSource? cancellationTokenSource;
    private PagedPropertyListResponse? response;
    private string? errorMessage;
    private string? deleteSuccessMessage;
    private string? deleteErrorMessage;
    private Guid? deletingPropertyId;
    private bool isLoading = true;
    private int currentPage = 1;
    private long requestVersion;

    [Inject] private IPropertiesApi PropertiesApi { get; set; } = default!;

    [Inject] private IJSRuntime JSRuntime { get; set; } = default!;

    protected override async Task OnInitializedAsync()
    {
        await LoadPageAsync(currentPage);
    }

    private bool CanGoNext => response?.HasNext == true;

    private bool CanGoPrevious => response?.HasPrevious == true;

    private async Task LoadPageAsync(int page)
    {
        requestVersion++;
        var version = requestVersion;

        if (cancellationTokenSource is not null)
        {
            await cancellationTokenSource.CancelAsync();
            cancellationTokenSource.Dispose();
        }

        cancellationTokenSource = new CancellationTokenSource();
        var cancellationToken = cancellationTokenSource.Token;

        isLoading = true;
        errorMessage = null;
        StateHasChanged();

        try
        {
            var pageResponse = await PropertiesApi.GetPropertiesAsync(page, DefaultPageSize, cancellationToken);

            if (version != requestVersion)
            {
                return;
            }

            response = pageResponse;
            currentPage = pageResponse.Page;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return;
        }
        catch (Exception)
        {
            if (version != requestVersion)
            {
                return;
            }

            response = null;
            errorMessage = "No fue posible recuperar las propiedades. Intenta nuevamente.";
        }
        finally
        {
            if (version == requestVersion)
            {
                isLoading = false;
                StateHasChanged();
            }
        }
    }

    private Task ReloadAsync() => LoadPageAsync(currentPage);

    private async Task DeletePropertyAsync(PropertyListItem property)
    {
        if (deletingPropertyId.HasValue)
        {
            return;
        }

        bool confirmed;

        try
        {
            confirmed = await JSRuntime.InvokeAsync<bool>(
                "confirm",
                $"¿Eliminar la propiedad \"{property.Title}\"?");
        }
        catch (Exception)
        {
            deleteSuccessMessage = null;
            deleteErrorMessage = "No fue posible solicitar la confirmación. Intenta nuevamente.";
            return;
        }

        if (!confirmed)
        {
            return;
        }

        deletingPropertyId = property.Id;
        deleteSuccessMessage = null;
        deleteErrorMessage = null;

        try
        {
            await PropertiesApi.DeletePropertyAsync(property.Id.ToString("D"));
            await RemoveDeletedPropertyAsync(property.Id);
            deleteSuccessMessage = $"La propiedad \"{property.Title}\" fue eliminada.";
        }
        catch (ApiException apiException) when (apiException.StatusCode == HttpStatusCode.NotFound)
        {
            deleteErrorMessage = "La propiedad ya no está disponible. Actualiza el listado e inténtalo de nuevo.";
        }
        catch (Exception)
        {
            deleteErrorMessage = "No fue posible completar la eliminación. La propiedad permanece en el listado.";
        }
        finally
        {
            deletingPropertyId = null;
        }
    }

    private async Task RemoveDeletedPropertyAsync(Guid propertyId)
    {
        if (response is null)
        {
            return;
        }

        var remainingItems = response.Items
            .Where(item => item.Id != propertyId)
            .ToArray();
        var totalItems = Math.Max(0, response.TotalItems - 1);
        var totalPages = totalItems == 0
            ? 0
            : (int)Math.Ceiling(totalItems / (double)response.PageSize);
        var targetPage = totalPages == 0 ? 1 : Math.Min(response.Page, totalPages);

        response = response with
        {
            Items = remainingItems,
            Page = targetPage,
            TotalItems = totalItems,
            TotalPages = totalPages,
            HasNext = targetPage < totalPages,
            HasPrevious = targetPage > 1
        };
        currentPage = targetPage;

        if (remainingItems.Length == 0 && totalItems > 0)
        {
            await LoadPageAsync(targetPage);
        }
    }

    private Task NextAsync()
    {
        if (!CanGoNext)
        {
            return Task.CompletedTask;
        }

        return LoadPageAsync(currentPage + 1);
    }

    private Task PreviousAsync()
    {
        if (!CanGoPrevious)
        {
            return Task.CompletedTask;
        }

        return LoadPageAsync(currentPage - 1);
    }

    public async ValueTask DisposeAsync()
    {
        if (cancellationTokenSource is not null)
        {
            await cancellationTokenSource.CancelAsync();
            cancellationTokenSource.Dispose();
        }
    }
}
