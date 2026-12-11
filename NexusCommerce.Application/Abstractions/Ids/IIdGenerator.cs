using System;
using System.Collections.Generic;
using System.Text;

namespace NexusCommerce.Application.Abstractions.Ids;


/// <summary>The only source of entity ids. Implemented by UuidV7IdGenerator in Infrastructure.</summary>
public interface IIdGenerator
{
    Guid NewId();
}



