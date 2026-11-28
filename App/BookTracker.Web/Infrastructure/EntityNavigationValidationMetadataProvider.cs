using System.Collections;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;

namespace BookTracker.Web.Infrastructure;

/// <summary>
/// Las entidades generadas por scaffolding (BookTracker.Web.Models) tienen propiedades de navegación no anulables
/// (por ejemplo <c>IdUsuarioNavigation</c>). ASP.NET Core las trata como [Required] implícito y, como los formularios
/// CRUD solo envían la llave foránea (<c>IdUsuario</c>), el ModelState quedaba inválido y la edición no se guardaba
/// sin mostrar ningún error. Las navegaciones no se capturan en los formularios: se quitan de la validación.
/// La llave foránea sigue validándose y la integridad la garantiza la FK en la base de datos.
/// </summary>
public sealed class EntityNavigationValidationMetadataProvider : IValidationMetadataProvider
{
    private const string EntityNamespace = "BookTracker.Web.Models";

    public void CreateValidationMetadata(ValidationMetadataProviderContext context)
    {
        if (context.Key.MetadataKind != ModelMetadataKind.Property ||
            context.Key.ContainerType?.Namespace != EntityNamespace ||
            !IsNavigationType(context.Key.ModelType))
        {
            return;
        }

        context.ValidationMetadata.IsRequired = false;
        context.ValidationMetadata.ValidateChildren = false;
        for (var i = context.ValidationMetadata.ValidatorMetadata.Count - 1; i >= 0; i--)
        {
            if (context.ValidationMetadata.ValidatorMetadata[i] is RequiredAttribute)
            {
                context.ValidationMetadata.ValidatorMetadata.RemoveAt(i);
            }
        }
    }

    private static bool IsNavigationType(Type type)
    {
        if (type.IsClass && type != typeof(string) && type.Namespace == EntityNamespace)
        {
            return true; // referencia a otra entidad
        }

        return type.IsGenericType &&
               typeof(IEnumerable).IsAssignableFrom(type) &&
               type.GetGenericArguments() is [var element] &&
               element.Namespace == EntityNamespace; // colección inversa
    }
}
