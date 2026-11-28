using System.Collections;
using System.Collections.Concurrent;
using System.Reflection;
using BookTracker.Web.Data;
using BookTracker.Web.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Filters;

/// <summary>
/// Los 100 CRUD del panel /Admin muestran y capturan las fechas en hora del centro de México,
/// mientras que la base de datos (PostgreSQL timestamptz y SQL Server datetime2) las guarda en UTC.
/// - GET: antes de dibujar la vista, las fechas de la entidad (o de la lista) se pasan de UTC a hora local.
///   La entidad se separa del DbContext para que el cambio nunca llegue a la base de datos.
/// - POST (Create/Edit): las fechas capturadas en el formulario (hora local) se pasan a UTC antes de guardar.
/// </summary>
public sealed class AdminLocalTimeFilter : IActionFilter, IResultFilter
{
    private const string AdminControllersNamespace = "BookTracker.Web.Controllers_Admin";
    private const string EntityNamespace = "BookTracker.Web.Models";

    private static readonly ConcurrentDictionary<Type, PropertyInfo[]> DateProperties = new();

    public void OnActionExecuting(ActionExecutingContext context)
    {
        if (!IsAdminCrud(context.ActionDescriptor) || HttpMethods.IsGet(context.HttpContext.Request.Method))
        {
            return;
        }

        foreach (var argument in context.ActionArguments.Values)
        {
            if (argument is not null && IsEntity(argument.GetType()))
            {
                Convert(argument, toUtc: true);
            }
        }
    }

    public void OnActionExecuted(ActionExecutedContext context) { }

    public void OnResultExecuting(ResultExecutingContext context)
    {
        // En un POST que vuelve a mostrar el formulario (validación fallida) los campos salen del ModelState: no se tocan
        if (!IsAdminCrud(context.ActionDescriptor) || !HttpMethods.IsGet(context.HttpContext.Request.Method))
        {
            return;
        }

        if (context.Result is ViewResult { ViewData.Model: null } createView &&
            context.ActionDescriptor is ControllerActionDescriptor { ActionName: "Create" } cad &&
            NewEntityWithDefaults(cad.ControllerName) is { } nuevo)
        {
            createView.ViewData.Model = nuevo;
        }

        if (context.Result is not ViewResult { ViewData.Model: { } model })
        {
            return;
        }

        var db = context.HttpContext.RequestServices.GetService<BookTrackerContext>();
        if (IsEntity(model.GetType()))
        {
            Detach(db, model);
            Convert(model, toUtc: false);
        }
        else if (model is IEnumerable items and not string)
        {
            foreach (var item in items)
            {
                if (item is not null && IsEntity(item.GetType()))
                {
                    Detach(db, item);
                    Convert(item, toUtc: false);
                }
            }
        }
    }

    public void OnResultExecuted(ResultExecutedContext context) { }

    /// <summary>
    /// Formulario "Crear" con los valores por omisión del DDL (constructores de Models/EntityDefaults.cs)
    /// y la fecha/hora actual en las fechas obligatorias, en lugar de campos vacíos o 0001-01-01.
    /// </summary>
    private static object? NewEntityWithDefaults(string controllerName)
    {
        var type = typeof(BookTracker.Web.Models.Usuario).Assembly.GetType($"{EntityNamespace}.{controllerName}");
        if (type is null || type.GetConstructor(Type.EmptyTypes) is null)
        {
            return null;
        }

        var entity = Activator.CreateInstance(type)!;
        var utcNow = DateTime.UtcNow;
        foreach (var prop in type.GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(p => p.CanWrite))
        {
            if (prop.PropertyType == typeof(DateTime))
            {
                prop.SetValue(entity, utcNow); // se pasa a hora local más abajo, como cualquier fecha
            }
            else if (prop.PropertyType == typeof(DateOnly))
            {
                prop.SetValue(entity, DateOnly.FromDateTime(MexicoTime.ToLocal(utcNow)));
            }
        }

        return entity;
    }

    private static bool IsAdminCrud(Microsoft.AspNetCore.Mvc.Abstractions.ActionDescriptor descriptor) =>
        descriptor is ControllerActionDescriptor cad && cad.ControllerTypeInfo.Namespace == AdminControllersNamespace;

    private static bool IsEntity(Type type) => type.IsClass && type.Namespace == EntityNamespace;

    private static void Detach(BookTrackerContext? db, object entity)
    {
        if (db is null)
        {
            return;
        }

        var entry = db.Entry(entity);
        if (entry.State != EntityState.Detached)
        {
            entry.State = EntityState.Detached;
        }
    }

    private static void Convert(object entity, bool toUtc)
    {
        foreach (var prop in DateProperties.GetOrAdd(entity.GetType(), FindDateProperties))
        {
            switch (prop.GetValue(entity))
            {
                case DateTime value:
                    prop.SetValue(entity, toUtc ? MexicoTime.ToUtc(value) : MexicoTime.ToLocal(value));
                    break;
            }
        }
    }

    private static PropertyInfo[] FindDateProperties(Type type) =>
        type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.CanRead && p.CanWrite &&
                        (p.PropertyType == typeof(DateTime) || p.PropertyType == typeof(DateTime?)))
            .ToArray();
}
