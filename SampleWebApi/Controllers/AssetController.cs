using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SampleWebApi.Data;
using SampleWebApi.Models;
using SampleWebApi.Services;

namespace SampleWebApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AssetController : ControllerBase
    {
        private readonly AssetDbContext _context;
        private readonly CsvImportService _csvImportService;
        private readonly ImportProgressService _progressService;
        private readonly ILogger<AssetController> _logger;

        public AssetController(
            AssetDbContext context, 
            CsvImportService csvImportService,
            ImportProgressService progressService,
            ILogger<AssetController> logger)
        {
            _context = context;
            _csvImportService = csvImportService;
            _progressService = progressService;
            _logger = logger;
        }

        [HttpPost("import")]
        public async Task<IActionResult> ImportAssets()
        {
            try
            {
                // Get the path to the CSV file
                string csvFilePath = Path.Combine(Directory.GetCurrentDirectory(), "asset_data.csv");
                
                if (!System.IO.File.Exists(csvFilePath))
                {
                    await _progressService.ReportProgressAsync(
                        ImportProgressService.ImportStages.Failed, 
                        0, 
                        "CSV file not found");
                    return NotFound("CSV file not found");
                }

                // Check if we already have data
                if (await _context.Assets.AnyAsync())
                {
                    await _progressService.ReportProgressAsync(
                        ImportProgressService.ImportStages.Completed, 
                        100, 
                        "Data already imported");
                    return Ok("Data already imported");
                }

                // Import assets from CSV
                var assets = await _csvImportService.ImportAssetsFromCsvAsync(csvFilePath);
                
                // Check if we have any assets to import
                if (!assets.Any())
                {
                    return BadRequest("No valid assets found in the CSV file");
                }
                
                // Add to database with progress reporting
                await ImportAssetsToDatabase(assets);

                return Ok($"Successfully imported {assets.Count()} assets");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error importing assets");
                await _progressService.ReportProgressAsync(
                    ImportProgressService.ImportStages.Failed, 
                    0, 
                    $"Error: {ex.Message}");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }
        
        [HttpPost("import-file")]
        [RequestSizeLimit(209715200)] // 200 MB limit
        [RequestFormLimits(MultipartBodyLengthLimit = 209715200)] // 200 MB limit
        public async Task<IActionResult> ImportAssetsFromFile(IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                await _progressService.ReportProgressAsync(
                    ImportProgressService.ImportStages.Failed, 
                    0, 
                    "No file uploaded or file is empty");
                return BadRequest("No file uploaded or file is empty");
            }

            if (!file.FileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
            {
                await _progressService.ReportProgressAsync(
                    ImportProgressService.ImportStages.Failed, 
                    0, 
                    "Only CSV files are supported");
                return BadRequest("Only CSV files are supported");
            }

            try
            {
                // Use the stream directly without creating a temporary file
                using var stream = file.OpenReadStream();
                var assets = await _csvImportService.ImportAssetsFromStreamAsync(stream);
                
                // Check if we have any assets to import
                if (!assets.Any())
                {
                    return BadRequest("No valid assets found in the CSV file");
                }

                // Add to database with progress reporting
                await ImportAssetsToDatabase(assets);

                return Ok($"Successfully imported {assets.Count()} assets from uploaded file");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error importing assets from uploaded file");
                await _progressService.ReportProgressAsync(
                    ImportProgressService.ImportStages.Failed, 
                    0, 
                    $"Error: {ex.Message}");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }
        
        // Helper method to import assets to database with progress reporting
        private async Task ImportAssetsToDatabase(IEnumerable<Asset> assets)
        {
            var assetsList = assets.ToList();
            int totalAssets = assetsList.Count;
            
            // Adjust batch size based on total number of assets
            // Larger batch size for large datasets to improve performance
            int batchSize = totalAssets > 100000 ? 5000 : 
                           totalAssets > 10000 ? 1000 : 
                           totalAssets > 1000 ? 500 : 100;
            
            for (int i = 0; i < totalAssets; i += batchSize)
            {
                // Calculate the current batch
                var batch = assetsList.Skip(i).Take(batchSize).ToList();
                
                // Calculate progress percentage
                int progressPercentage = (int)((double)(i + batch.Count) / totalAssets * 100);
                
                // Report progress
                await _progressService.ReportProgressAsync(
                    ImportProgressService.ImportStages.Importing,
                    progressPercentage,
                    $"Importing assets {i + 1}-{Math.Min(i + batch.Count, totalAssets)} of {totalAssets}");
                
                // Add batch to database
                await _context.Assets.AddRangeAsync(batch);
                await _context.SaveChangesAsync();
            }
            
            // Report completion
            await _progressService.ReportProgressAsync(
                ImportProgressService.ImportStages.Completed,
                100,
                $"Successfully imported {totalAssets} assets");
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<Asset>>> GetAssets()
        {
            return await _context.Assets.ToListAsync();
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<Asset>> GetAsset(string id)
        {
            var asset = await _context.Assets.FindAsync(id);

            if (asset == null)
            {
                return NotFound();
            }

            return asset;
        }

        [HttpGet("status/{status}")]
        public async Task<ActionResult<IEnumerable<Asset>>> GetAssetsByStatus(string status)
        {
            return await _context.Assets
                .Where(a => a.Status.ToLower() == status.ToLower())
                .ToListAsync();
        }

        [HttpGet("maintenance-due")]
        public async Task<ActionResult<IEnumerable<Asset>>> GetAssetsDueForMaintenance()
        {
            var today = DateTime.Today;
            return await _context.Assets
                .Where(a => a.Next_Maintenance_Due <= today)
                .ToListAsync();
        }
    }
}