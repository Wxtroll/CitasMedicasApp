using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace CitasMedicasApp.Data;

public static class Catalogos
{
    // El índice único sigue siendo la autoridad aunque dos usuarios guarden a la vez.
    public static async Task<bool> GuardarCatalogoAsync(this CitasMedicasContext db,
        ModelStateDictionary errores, string campoUnico, string mensajeDuplicado)
    {
        try
        {
            await db.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            errores.AddModelError(campoUnico, mensajeDuplicado);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 8152 or 2628 })
        {
            errores.AddModelError("", "Uno de los textos supera la longitud permitida. Revisa los campos.");
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 547 })
        {
            errores.AddModelError("", "Revisa los valores seleccionados. Alguno ya no es válido.");
        }
        return false;
    }

    public static async Task<bool> EliminarDelCatalogoAsync(this CitasMedicasContext db, object registro)
    {
        db.Remove(registro);
        try
        {
            await db.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateConcurrencyException) { return true; } // Ya se eliminó en otra sesión.
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 547 })
        {
            return false;
        }
    }
}
