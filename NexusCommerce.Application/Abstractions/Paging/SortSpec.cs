using System;
using System.Collections.Generic;
using System.Text;

namespace NexusCommerce.Application.Abstractions.Paging;

public readonly record struct SortSpec(string Field, bool Descending);
