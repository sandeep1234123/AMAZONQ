using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Providers.Repository.Data.Mapper;

public static class SourceHelper
{
    public static string AppendSource(string existing, string newSource)
    {
        if (string.IsNullOrWhiteSpace(existing))
            return newSource;

        var list = existing.Split(',').Select(x => x.Trim()).ToList();

        if (list.Contains(newSource))
            return existing;

        return $"{existing},{newSource}";
    }
}