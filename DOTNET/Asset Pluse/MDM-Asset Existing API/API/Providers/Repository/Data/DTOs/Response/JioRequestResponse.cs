using Providers.Repository.Data.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Providers.Repository.Data.DTOs.Response;

public class JioRequestResponse
{
    public List<JioRequestDto> Requests { get; set; }

    public int TotalRecords { get; set; }

    public int Page { get; set; }

    public int PageSize { get; set; }

    public int TotalPages { get; set; }

    public int StartRecord { get; set; }

    public int EndRecord { get; set; }
}