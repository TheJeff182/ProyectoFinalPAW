using ProyectoFinalPAW.Core.Entities;
using ProyectoFinalPAW.Core.Interfaces;
using ProyectoFinalPAW.Web.Models;
using ProyectoFinalPAW.Web.Services;

namespace ProyectoFinalPAW.Web.Pages;

// Se agrupan las tarjetas de una misma fuente para mostrarlas bajo un solo título.
public record ImportedGroup(string SourceName, string? Category, List<MediaCardModel> Cards);

// Se muestran los artículos importados (IsImported = true), agrupados por fuente.
public class ImportadosModel(IContentRepository content, IFavoriteRepository favorites, ICurrentUser currentUser)
    : CardPageModel(favorites, currentUser)
{
    // Fuentes con sus tarjetas.
    public List<ImportedGroup> Groups { get; private set; } = [];

    // Total de artículos importados.
    public int Total => Groups.Sum(g => g.Cards.Count);

    public async Task OnGetAsync(CancellationToken ct)
    {
        var items = await content.GetImportedAsync(ct);

        // Se cargan los favoritos del usuario para pintar el corazón lleno en los que ya marcó.
        await LoadFavoritesAsync(ct);

        Groups = items
            .GroupBy(i => i.SourceId)
            .Select(g => new ImportedGroup(
                g.First().Source?.Name ?? g.Key,
                g.First().Source?.Category,
                g.Select(i => Card(i.SourceId, i.ToExportItem())).ToList()))
            .ToList();
    }
}
