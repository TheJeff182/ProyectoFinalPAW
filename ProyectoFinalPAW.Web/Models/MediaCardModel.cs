using ProyectoFinalPAW.Core.Export;

namespace ProyectoFinalPAW.Web.Models;

// Se reúnen los datos que necesita una tarjeta: el item, su fuente y si el usuario ya lo marcó como favorito.
// El item del estándar (ExportItem) no trae el id de su fuente, por eso se envía aparte.
public record MediaCardModel(ExportItem Item, string SourceId, bool IsFavorite = false, bool CanFavorite = false);
