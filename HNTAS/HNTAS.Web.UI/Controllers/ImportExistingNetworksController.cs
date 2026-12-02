using CsvHelper;
using HNTAS.Api.Client.Model;
using HNTAS.Web.UI.Helpers;
using HNTAS.Web.UI.Services.Core;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics.CodeAnalysis;
using System.Text;

namespace HNTAS.Web.UI.Controllers
{
    [ExcludeFromCodeCoverage]
    public class ImportExistingNetworksController : Controller
    {
        private readonly IImportExistingNetworksService _importExistingNetworksService;
        private readonly ILogger<ImportExistingNetworksController> _logger;
        public ImportExistingNetworksController(IImportExistingNetworksService importExistingNetworksService, ILogger<ImportExistingNetworksController> logger)
        {
            _importExistingNetworksService = importExistingNetworksService;
            _logger = logger;
        }
        public IActionResult Index()
        {
            ViewBag.DisplayResult = false;
            this.ShowBackButton("UserAccount", "Dashboard");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(IFormFile csvFile)
        {
            ViewBag.DisplayResult = false;
            this.ShowBackButton("UserAccount", "Dashboard");

            // 1. Basic Validation
            if (csvFile == null || csvFile.Length == 0)
            {
                ModelState.AddModelError("csvFile", "Select a CSV file to upload");
                return View("Index");
            }

            var fileExtension = Path.GetExtension(csvFile.FileName).ToLower();
            if (fileExtension != ".csv")
            {
                ModelState.AddModelError("csvFile", "The selected file must be a CSV");
                return View("Index");
            }

            try
            {
                using var stream = csvFile.OpenReadStream();
                var result = new ImportResult
                {
                    Errors = new List<string>()
                };
                var csvParser = new CsvParser();
                if (!csvParser.TryParseHeaders(stream, out var headerIndex, out var error))
                {
                    result.Errors.Add(error);
                    return View("Index", result);
                }
                int lineNumber = 1;
                var ofgemDataList = new List<OfgemImportData>();
                
                await foreach (var line in CsvParser.ReadLinesAsync(stream, CancellationToken.None))
                {
                    lineNumber++;
                    if (string.IsNullOrWhiteSpace(line)) continue;

                    try
                    {
                        var row = ParseCsvRow(line, headerIndex);
                        if (!ValidateRow(row, lineNumber, result))
                        {
                            continue;
                        }
                        ofgemDataList.Add(row);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error processing CSV line {Line}", lineNumber);                        
                        result.Errors.Add($"Line {lineNumber}: {ex.Message}");
                    }
                }

                if (result.Errors.Any())
                {
                    return View("Index", result);
                }
                result = await _importExistingNetworksService.ImportCsv(ofgemDataList);
                ViewBag.DisplayResult = true;
                return View("Index", result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error reading the CSV file");
                ModelState.AddModelError("", "There was a problem reading the file. Ensure it is not password protected");
                return View("Index");
            }
        }

        private bool ValidateRow(OfgemImportData row, int lineNumber, ImportResult result)
        {
            var missingFields = new List<string>();

            if (string.IsNullOrWhiteSpace(row.EmailId)) missingFields.Add("EmailId");
            if (string.IsNullOrWhiteSpace(row.HnName)) missingFields.Add("HnName");

            if (!string.IsNullOrWhiteSpace(row.HnId))
            {
                var hnIdNumberPart = row.HnId?.Replace("HN", "");
                if (!string.IsNullOrWhiteSpace(hnIdNumberPart) && int.TryParse(hnIdNumberPart, out int hnIdNumber))
                {
                    if (hnIdNumber < 1 || hnIdNumber > 2000000)
                    {
                        missingFields.Add("HnId is out of expected range (HN0000001 to HN2000000)");
                    }
                }
            }
            else
            {
                missingFields.Add("HnId");
            }

            var hasOrgIdentifier = !string.IsNullOrWhiteSpace(row.CompaniesHouseNo);
            if (!hasOrgIdentifier)
            {
                missingFields.Add("Organisation details (CompaniesHouseNo or Name+Address+Postcode)");
            }

            if (missingFields.Any())
            {
                result.Errors.Add($"Line {lineNumber}: Missing required fields: {string.Join(", ", missingFields)}");
                return false;
            }

            return true;
        }

        private OfgemImportData ParseCsvRow(string line, Dictionary<string, int> headerIndex)
        {
            var cells = CsvParser.SplitCsvLine(line);

            return new OfgemImportData
            {
                EmailId = CsvParser.GetCell(cells, headerIndex, "EmailId"),
                OneLoginId = CsvParser.GetCell(cells, headerIndex, "OneLoginId"),
                OrganisationName = CsvParser.GetCell(cells, headerIndex, "OrganisationName"),
                OrgStreetAddress = CsvParser.GetCell(cells, headerIndex, "OrgStreetAddress"),
                OrgTown = CsvParser.GetCell(cells, headerIndex, "OrgTown"),
                OrgPostcode = CsvParser.GetCell(cells, headerIndex, "OrgPostcode"),
                PhoneNumber = CsvParser.GetCell(cells, headerIndex, "PhoneNumber"),
                CompaniesHouseNo = CsvParser.GetCell(cells, headerIndex, "CompaniesHouseNo"),
                DateOfRegistration = CsvParser.GetCell(cells, headerIndex, "DateOfRegistration"),
                HnId = CsvParser.GetCell(cells, headerIndex, "HnId"),
                HnName = CsvParser.GetCell(cells, headerIndex, "HnName"),
                DateOfHnRegistration = CsvParser.GetCell(cells, headerIndex, "DateOfHnRegistration"),
                EcStreetAddress = CsvParser.GetCell(cells, headerIndex, "EcStreetAddress"),
                EcTown = CsvParser.GetCell(cells, headerIndex, "EcTown"),
                EcPostcode = CsvParser.GetCell(cells, headerIndex, "EcPostcode"),
                EcLatitude = CsvParser.GetCell(cells, headerIndex, "ECLatitude"),
                EcLongitude = CsvParser.GetCell(cells, headerIndex, "ECLongitude")
            };
        }
    }
    internal class CsvParser
    {
        public bool TryParseHeaders(Stream stream, out Dictionary<string, int> headerIndex, out string error)
        {
            headerIndex = new Dictionary<string, int>();
            error = string.Empty;

            using var reader = new StreamReader(stream, leaveOpen: true);
            var headerLine = reader.ReadLine();

            if (string.IsNullOrWhiteSpace(headerLine))
            {
                error = "CSV is missing a header row.";
                return false;
            }

            var headers = SplitCsvLine(headerLine);
            headerIndex = headers
                .Select((h, i) => new { h, i })
                .ToDictionary(x => x.h.Trim(), x => x.i, StringComparer.OrdinalIgnoreCase);

            stream.Position = 0; // Reset for reading lines
            return true;
        }

        public static async IAsyncEnumerable<string> ReadLinesAsync(Stream stream, CancellationToken ct)
        {
            using var reader = new StreamReader(stream);
            await reader.ReadLineAsync(); // Skip header

            string? line;
            while ((line = await reader.ReadLineAsync()) != null)
            {
                if (ct.IsCancellationRequested)
                    yield break;

                yield return line;
            }
        }

        public static string[] SplitCsvLine(string line)
        {
            var values = new List<string>();
            bool inQuotes = false;
            var sb = new StringBuilder();

            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];

                if (c == '"' && (i == 0 || line[i - 1] != '\\'))
                {
                    inQuotes = !inQuotes;
                    continue;
                }

                if (c == ',' && !inQuotes)
                {
                    values.Add(sb.ToString());
                    sb.Clear();
                }
                else
                {
                    sb.Append(c);
                }
            }

            values.Add(sb.ToString());
            return values.ToArray();
        }

        public static string GetCell(string[] cells, Dictionary<string, int> headerIndex, string col)
        {
            return headerIndex.TryGetValue(col, out int index) && index < cells.Length
                ? cells[index]
                : string.Empty;
        }
    }
}
