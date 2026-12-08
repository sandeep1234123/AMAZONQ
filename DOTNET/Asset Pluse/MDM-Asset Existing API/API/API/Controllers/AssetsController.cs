using BusinessIntelligence.Interface;
using BusinessIntelligence.MyProvider.Data;
using BusinessIntelligence.MyProvider.Data.Assets;
using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System;
using System.IO;
using System.Linq;

namespace API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AssetsController : BaseWebApiController
    {
        private readonly IAssetsService _assetsService;
        private readonly ILogger<AssetsController> _logger;
        private readonly IValidator<AssetsRequest> _validator;
        public AssetsController(IAssetsService assetsService, ILogger<AssetsController> logger, IValidator<AssetsRequest> validator)
        {
            _assetsService = assetsService;
            _logger = logger;
            _validator = validator;
        }

        [HttpPost]
        public AssetResponse Post(AssetsRequest request)
        {
            if (request is null || string.IsNullOrEmpty(request.FilePath) || string.IsNullOrEmpty(request.AssetType))
            {
                string parameter = string.IsNullOrEmpty(request.FilePath) ? "request.FilePath" : "request.AssetType";
                throw new ArgumentNullException(parameter);
            }

            request.FilePath = $"{Directory.GetCurrentDirectory()}\\Upload\\{request.FilePath}.xlsx";
            _logger.LogInformation($"Processing {DateTime.Now}");
            return _assetsService.ManageAssetData(request);
        }

        [HttpPost("PostWithException")]
        public CommandResponse<AssetResponse> PostWithException(AssetsRequest request)
        {
            AssetResponse response = new AssetResponse();

            return ExecuteGeneric(() =>
            {
                var validate = _validator.Validate(request);
                if (!validate.IsValid)
                {
                    response.ErrorsDescription = validate.Errors.Select(x => x.ErrorMessage).ToList();
                    return response;
                }
                else
                {
                    if (string.IsNullOrEmpty(request.FilePath) || string.IsNullOrEmpty(request.AssetType))
                    {
                        request.FilePath = $"{Directory.GetCurrentDirectory()}\\Upload\\meterdetail.xlsx";
                        request.AssetType = "MeterInsert";
                    }
                    return _assetsService.ManageAssetData(request);
                }
            });
        }

        [HttpGet("GetAssetTemplates")]
        public AssetTypeResponse GetAssetType()
        {
            return _assetsService.GetAssetTypes();
        }

        [HttpGet("GetAssetSampleFile")]
        public IActionResult GetAssetType(string assestType)
        {
            MemoryStream dataStream = _assetsService.GetAssetTypeByName(assestType);
            return File(dataStream, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", assestType);
        }

        [HttpPost("AssetFileUpload")]
        public IActionResult AssetFileUpload(IFormFile file, [FromForm] string assetType)
        {
            if (file is null || file.Length == 0 || string.IsNullOrEmpty(assetType))
            {
                string parameter = string.IsNullOrEmpty(assetType) ? "assetType" : "file";
                throw new ArgumentNullException(parameter);
            }

            string ext = Path.GetExtension(file.FileName);

            if (ext.ToLower() == ".xlsx" || ext.ToLower() == ".xls")
            {
                string targetFolder = $"{Directory.GetCurrentDirectory()}\\Upload";

                using (var stream = new FileStream(Path.Combine(targetFolder, file.FileName), FileMode.Create))
                {
                    file.CopyTo(stream);
                }

                AssetsRequest request = new AssetsRequest { AssetType = assetType };
                request.FilePath = $"{Directory.GetCurrentDirectory()}\\Upload\\{file.FileName}";
                _logger.LogInformation($"Processing {DateTime.Now}");
                _assetsService.ManageAssetData(request);
            }

            return Ok();
        }
    }
}
