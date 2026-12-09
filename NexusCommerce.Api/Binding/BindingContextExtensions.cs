using System.Reflection;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace NexusCommerce.Api.Binding;

public static class BindingContextExtensions
{
    /// <summary>
    /// The attribute on the action parameter being bound (matched by name; if there is no name match,
    /// the first parameter that carries the attribute).
    /// </summary>
    public static TAttribute? GetParameterAttribute<TAttribute>(this ModelBindingContext context)
        where TAttribute : Attribute
    {
        if (context.ActionContext.ActionDescriptor is not ControllerActionDescriptor descriptor)
        {
            return null;
        }

        var parameters = descriptor.MethodInfo.GetParameters();
        var byName = parameters.FirstOrDefault(p => string.Equals(p.Name, context.FieldName, StringComparison.Ordinal));

        return byName?.GetCustomAttribute<TAttribute>()
               ?? parameters.Select(p => p.GetCustomAttribute<TAttribute>()).FirstOrDefault(a => a is not null);
    }
}

