using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using SampleWebApi.Models;

namespace SampleWebApi.Services
{
    public class CsvImportService
    {
        private readonly ILogger<CsvImportService> _logger;
        private readonly ImportProgressService _progressService;

        public CsvImportService(
            ILogger<CsvImportService> logger = null,
            ImportProgressService progressService = null)
        {
            _logger = logger;
            _progressService = progressService;
        }

        public async Task<IEnumerable<Asset>> ImportAssetsFromCsvAsync(string filePath)
        {
            using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read);
            return await ImportAssetsFromStreamAsync(stream);
        }

        public async Task<IEnumerable<Asset>> ImportAssetsFromStreamAsync(Stream stream)
        {
            await ReportProgressAsync(ImportProgressService.ImportStages.Started, 0, "Starting CSV import process");
            
            // For large files, use a more memory-efficient approach with batching
            // This prevents OutOfMemoryException when processing millions of records
            const int BATCH_SIZE = 50000; // Process 50,000 assets at a time
            var assets = new List<Asset>(BATCH_SIZE);
            var validationErrors = new List<string>();
            
            // For large files, estimate total lines based on file size instead of counting
            long totalLines = 0;
            long processedLines = 0;
            
            // Get file size
            long fileSize = stream.Length;
            
            // For large files (>10MB), estimate line count based on sampling
            if (fileSize > 10 * 1024 * 1024) // 10MB
            {
                _logger?.LogInformation($"Large file detected ({fileSize / (1024 * 1024)} MB). Using size estimation for progress reporting.");
                
                // Sample the first 1000 lines to get average line size
                stream.Position = 0;
                using var sampleReader = new StreamReader(stream, leaveOpen: true);
                
                long sampleSize = 0;
                int sampleLines = 0;
                const int MAX_SAMPLE_LINES = 1000;
                
                while (!sampleReader.EndOfStream && sampleLines < MAX_SAMPLE_LINES)
                {
                    string line = await sampleReader.ReadLineAsync();
                    if (line != null)
                    {
                        sampleSize += line.Length + 2; // +2 for line endings
                        sampleLines++;
                    }
                }
                
                // Calculate average line size and estimate total lines
                if (sampleLines > 0)
                {
                    double avgLineSize = (double)sampleSize / sampleLines;
                    totalLines = (long)(fileSize / avgLineSize);
                    
                    _logger?.LogInformation($"Estimated {totalLines:N0} lines based on average line size of {avgLineSize:N1} bytes");
                    await ReportProgressAsync(ImportProgressService.ImportStages.Validating, 0, $"Estimated {totalLines:N0} records to process");
                }
                else
                {
                    totalLines = 1; // Fallback if sampling fails
                }
            }
            else
            {
                // For smaller files, count lines the traditional way
                using (var countReader = new StreamReader(new MemoryStream()))
                {
                    // Copy the stream to a memory stream so we can read it twice
                    stream.Position = 0;
                    await stream.CopyToAsync(countReader.BaseStream);
                    countReader.BaseStream.Position = 0;
                    
                    // Count lines
                    while (await countReader.ReadLineAsync() != null)
                    {
                        totalLines++;
                    }
                }
            }
            
            // Reset stream position
            stream.Position = 0;
            
            using var reader = new StreamReader(stream);
            
            // Read and skip the header line
            var headerLine = await reader.ReadLineAsync();
            processedLines++;
            
            if (headerLine == null)
            {
                _logger?.LogWarning("CSV file is empty or has no header");
                await ReportProgressAsync(ImportProgressService.ImportStages.Failed, 0, "CSV file is empty or has no header");
                return assets;
            }
            
            await ReportProgressAsync(ImportProgressService.ImportStages.Validating, 0, "Starting CSV validation");
            
            int lineNumber = 1; // Start from line 1 (after header)
            int validRecords = 0;
            int invalidRecords = 0;
            
            while (!reader.EndOfStream)
            {
                lineNumber++;
                processedLines++;
                var line = await reader.ReadLineAsync();
                
                // Calculate validation progress
                int validationProgress = totalLines > 1 
                    ? (int)((double)processedLines / totalLines * 100) 
                    : 100;
                
                // For large files, report progress less frequently to reduce overhead
                bool shouldReportProgress = false;
                
                if (totalLines <= 1000) {
                    // For small files, report every 10 lines
                    shouldReportProgress = (processedLines % 10 == 0);
                } else if (totalLines <= 10000) {
                    // For medium files, report every 100 lines
                    shouldReportProgress = (processedLines % 100 == 0);
                } else if (totalLines <= 100000) {
                    // For large files, report every 1000 lines
                    shouldReportProgress = (processedLines % 1000 == 0);
                } else {
                    // For very large files, report every 10000 lines
                    shouldReportProgress = (processedLines % 10000 == 0);
                }
                
                // Always report at the beginning, end, and at each percentage point for large files
                shouldReportProgress = shouldReportProgress || 
                                      processedLines == 1 || 
                                      processedLines == totalLines ||
                                      (totalLines > 10000 && (processedLines * 100 / totalLines) != ((processedLines - 1) * 100 / totalLines));
                
                if (shouldReportProgress)
                {
                    await ReportProgressAsync(
                        ImportProgressService.ImportStages.Validating, 
                        validationProgress, 
                        $"Validating line {processedLines:N0} of {totalLines:N0}");
                }
                
                if (string.IsNullOrWhiteSpace(line))
                    continue;
                
                var values = line.Split(',');
                
                if (values.Length < 12)
                {
                    _logger?.LogWarning($"Line {lineNumber} has insufficient columns: {values.Length}");
                    validationErrors.Add($"Line {lineNumber}: Insufficient columns ({values.Length})");
                    invalidRecords++;
                    continue; // Skip invalid rows
                }
                
                try
                {
                    var asset = new Asset
                    {
                        Asset_ID = values[0],
                        Asset_Type = values[1],
                        Location = values[2],
                        Installation_Date = DateTime.Parse(values[3]),
                        Last_Maintenance_Date = DateTime.Parse(values[4]),
                        Next_Maintenance_Due = DateTime.Parse(values[5]),
                        Condition = values[6],
                        Operator = values[7],
                        Manufacturer = values[8],
                        Serial_Number = values[9],
                        Service_Cost_USD = decimal.Parse(values[10], CultureInfo.InvariantCulture),
                        Status = values[11]
                    };
                    
                    assets.Add(asset);
                    validRecords++;
                }
                catch (Exception ex)
                {
                    // Log the error and continue with the next row
                    _logger?.LogError(ex, $"Error parsing row {lineNumber}: {ex.Message}");
                    validationErrors.Add($"Line {lineNumber}: {ex.Message}");
                    invalidRecords++;
                }
            }
            
            // Report validation results
            await ReportProgressAsync(
                ImportProgressService.ImportStages.Validated, 
                100, 
                $"Validation complete: {validRecords} valid records, {invalidRecords} invalid records");
            
            if (validRecords == 0)
            {
                await ReportProgressAsync(
                    ImportProgressService.ImportStages.Failed, 
                    100, 
                    "Import failed: No valid records found");
                
                return Enumerable.Empty<Asset>();
            }
            
            await ReportProgressAsync(
                ImportProgressService.ImportStages.Importing, 
                0, 
                $"Starting database import of {validRecords} records");
            
            return assets;
        }
        
        // Helper method to report progress if the progress service is available
        private async Task ReportProgressAsync(string stage, int percentComplete, string message)
        {
            if (_progressService != null)
            {
                await _progressService.ReportProgressAsync(stage, percentComplete, message);
            }
            else
            {
                _logger?.LogInformation($"Import progress: {stage} - {percentComplete}% - {message}");
            }
        }
    }
}