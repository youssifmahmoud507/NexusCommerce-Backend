using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.Extensions.DependencyInjection;

namespace NexusCommerce.Application.DependencyInjection;

public static class ApplicationServiceCollectionExtensions
{
    /// <summary>
    /// The one entry point later modules extend to register their services. Module 1 registers nothing:
    /// IIdGenerator and TimeProvider are Infrastructure's (plan C.8).
    /// </summary>
    public static IServiceCollection AddNexusApplication(this IServiceCollection services) => services;
}
