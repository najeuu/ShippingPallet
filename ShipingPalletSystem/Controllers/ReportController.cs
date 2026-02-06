//using Microsoft.AspNetCore.Mvc;
//using Microsoft.EntityFrameworkCore;
//using ShippingPalletSystem.Data;
//using ShippingPalletSystem.Security;
//using ShippingPalletSystem.Services;
//using ShippingPalletSystem.ViewModels;
//using System;
//using System.Linq;
//using System.Threading.Tasks;

//namespace ShippingPalletSystem.Controllers
//{
//    [AuthorizationHandlerAttribute]
//    public class ReportController : Controller
//    {
//        private readonly ApplicationDbContext _context;
//        private readonly IReportService _reportService;

//        public ReportController(ApplicationDbContext context, IReportService reportService)
//        {
//            _context = context;
//            _reportService = reportService;
//        }

//        // GET: /Report/Index
//        public async Task<IActionResult> Index(
//            DateTime? fromDate,
//            DateTime? toDate,
//            string? badgeNo,
//            string? palletNo,
//            string? destination,
//            int page = 1)
//        {
//            var query = _context.LoadingRecords.AsQueryable();
//            if (fromDate.HasValue)
//                query = query.Where(x => x.CheckOutTime >= fromDate.Value);
//            if (toDate.HasValue)
//                query = query.Where(x => x.CheckOutTime <= toDate.Value.Date.AddDays(1).AddTicks(-1));
//            if (!string.IsNullOrEmpty(badgeNo))
//                query = query.Where(x => x.BadgeNo.Contains(badgeNo));
//            if (!string.IsNullOrEmpty(palletNo))
//                query = query.Where(x => x.PalletNo.Contains(palletNo));
//            if (!string.IsNullOrEmpty(destination))
//                query = query.Where(x => x.Destination == destination);

//            var totalRecords = await query.CountAsync();
//            var pageSize = 10;

//            var records = await query
//                .Include(r => r.TransportationUnit)
//                .OrderByDescending(x => x.CheckOutTime)
//                .Skip((page - 1) * pageSize)
//                .Take(pageSize)
//                .ToListAsync();

//            var viewModel = new ReportViewModel
//            {
//                FromDate = fromDate,
//                ToDate = toDate,
//                BadgeNo = badgeNo,
//                PalletNo = palletNo,
//                Destination = destination,
//                Records = records,
//                CurrentPage = page,
//                PageSize = pageSize,
//                TotalRecords = totalRecords,
//                TotalPages = (int)Math.Ceiling(totalRecords / (double)pageSize)  // sekarang boleh di-set
//            };

//            return View(viewModel);
//        }

//        // GET: /Report/ExportExcel
//        public async Task<IActionResult> ExportExcel(
//            DateTime? fromDate,
//            DateTime? toDate,
//            string? badgeNo,
//            string? palletNo,
//            string? destination)
//        {
//            var query = _context.LoadingRecords.AsQueryable();
//            if (fromDate.HasValue)
//                query = query.Where(x => x.CheckOutTime >= fromDate.Value);
//            if (toDate.HasValue)
//                query = query.Where(x => x.CheckOutTime <= toDate.Value.Date.AddDays(1).AddTicks(-1));
//            if (!string.IsNullOrEmpty(badgeNo))
//                query = query.Where(x => x.BadgeNo.Contains(badgeNo));
//            if (!string.IsNullOrEmpty(palletNo))
//                query = query.Where(x => x.PalletNo.Contains(palletNo));
//            if (!string.IsNullOrEmpty(destination))
//                query = query.Where(x => x.Destination == destination);

//            var records = await query
//                .Include(r => r.TransportationUnit)
//                .OrderByDescending(x => x.CheckOutTime)
//                .ToListAsync();

//            var excelData = _reportService.ExportToExcel(records);
//            var fileName = $"LoadingReport_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
//            return File(excelData, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
//        }

//        // GET: /Report/Print
//        public async Task<IActionResult> Print(
//            DateTime? fromDate,
//            DateTime? toDate,
//            string? badgeNo,
//            string? palletNo,
//            string? destination)
//        {
//            var query = _context.LoadingRecords.AsQueryable();
//            if (fromDate.HasValue)
//                query = query.Where(x => x.CheckOutTime >= fromDate.Value);
//            if (toDate.HasValue)
//                query = query.Where(x => x.CheckOutTime <= toDate.Value.Date.AddDays(1).AddTicks(-1));
//            if (!string.IsNullOrEmpty(badgeNo))
//                query = query.Where(x => x.BadgeNo.Contains(badgeNo));
//            if (!string.IsNullOrEmpty(palletNo))
//                query = query.Where(x => x.PalletNo.Contains(palletNo));
//            if (!string.IsNullOrEmpty(destination))
//                query = query.Where(x => x.Destination == destination);

//            var records = await query
//                .Include(r => r.TransportationUnit)
//                .OrderByDescending(x => x.CheckOutTime)
//                .ToListAsync();

//            var totalRecords = records.Count;

//            var viewModel = new ReportViewModel
//            {
//                FromDate = fromDate,
//                ToDate = toDate,
//                BadgeNo = badgeNo,
//                PalletNo = palletNo,
//                Destination = destination,
//                Records = records,
//                TotalRecords = totalRecords
//                // TotalPages tidak wajib diisi di sini karena biasanya print tanpa pagination
//            };

//            return View(viewModel);
//        }
//    }
//}

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShippingPalletSystem.Data;
using ShippingPalletSystem.Security;
using ShippingPalletSystem.Services;
using ShippingPalletSystem.ViewModels;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace ShippingPalletSystem.Controllers
{
    [AuthorizationHandlerAttribute]
    public class ReportController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IReportService _reportService;

        public ReportController(ApplicationDbContext context, IReportService reportService)
        {
            _context = context;
            _reportService = reportService;
        }

        // GET: /Report/Index (Summary Table)
        public async Task<IActionResult> Index(
            DateTime? fromDate,
            DateTime? toDate,
            string? searchTU,
            string? destination,
            int page = 1)
        {
            var query = _context.LoadingRecords.AsQueryable();

            if (fromDate.HasValue)
                query = query.Where(x => x.CheckOutTime >= fromDate.Value);
            if (toDate.HasValue)
                query = query.Where(x => x.CheckOutTime <= toDate.Value.Date.AddDays(1).AddTicks(-1));
            if (!string.IsNullOrEmpty(searchTU))
                query = query.Where(x => x.TransportationUnit != null && x.TransportationUnit.Code.Contains(searchTU));
            if (!string.IsNullOrEmpty(destination))
                query = query.Where(x => x.Destination == destination);

            var records = await query
                .Include(r => r.TransportationUnit)
                .OrderByDescending(x => x.CheckOutTime)
                .ToListAsync();

            // ========== CREATE SUMMARY DATA ==========
            var summaryData = records
    .GroupBy(r => new {
        TUCode = r.TransportationUnit?.Code ?? "NO TU",
        Date = r.CheckOutTime.Date,
        Destination = r.Destination // ← BARU
    })
    .Select(tuGroup => new TUSummaryViewModel
    {
        TUCode = tuGroup.Key.TUCode,
        CreatedDate = tuGroup.Min(r => r.CheckOutTime),
        Status = "OPEN",
        Destination = tuGroup.Key.Destination, // ← BARU
        TotalPallets = tuGroup.Select(r => r.PalletNo).Distinct().Count(),
        TotalLots = tuGroup.Count(),
        TotalBoxes = tuGroup.Sum(r => r.QtyBox),

        Pallets = tuGroup
            .GroupBy(r => r.PalletNo)
            .Select(palletGroup => new PalletSummaryViewModel
            {
                PalletNo = palletGroup.Key,
                TotalLots = palletGroup.Count(),
                TotalBoxes = palletGroup.Sum(r => r.QtyBox)
            })
            .ToList()
    })
    .OrderByDescending(x => x.CreatedDate)
    .ToList();

            var totalRecords = summaryData.Count;
            var pageSize = 10;

            // Pagination
            var paginatedData = summaryData
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            var viewModel = new ReportViewModel
            {
                FromDate = fromDate,
                ToDate = toDate,
                SearchTU = searchTU,
                Destination = destination,
                SummaryData = paginatedData,
                CurrentPage = page,
                PageSize = pageSize,
                TotalRecords = totalRecords,
                TotalPages = (int)Math.Ceiling(totalRecords / (double)pageSize)
            };

            return View(viewModel);
        }

        // GET: /Report/GetTUDetails (AJAX - untuk expand detail)
        public async Task<IActionResult> GetTUDetails(string tuCode, DateTime date)
        {
            var records = await _context.LoadingRecords
                .Include(r => r.TransportationUnit)
                .Where(r => r.TransportationUnit.Code == tuCode && r.CheckOutTime.Date == date.Date)
                .OrderBy(r => r.PalletNo)
                .ThenBy(r => r.CheckOutTime)
                .ToListAsync();

            var pallets = records
                .GroupBy(r => r.PalletNo)
                .Select(palletGroup => new
                {
                    PalletNo = palletGroup.Key,
                    TotalLots = palletGroup.Count(),
                    TotalBoxes = palletGroup.Sum(r => r.QtyBox),
                    Lots = palletGroup.Select((lot, index) => new
                    {
                        RowNumber = index + 1,
                        LotNo = lot.LotNo,
                        BadgeNo = lot.BadgeNo,
                        Time = lot.CheckOutTime.ToString("HH:mm"),
                        QtyBox = lot.QtyBox
                    }).ToList()
                })
                .ToList();

            return Json(pallets);
        }

        // GET: /Report/ExportExcel
        public async Task<IActionResult> ExportExcel(
            DateTime? fromDate,
            DateTime? toDate,
            string? searchTU,
            string? destination)
        {
            var query = _context.LoadingRecords.AsQueryable();

            if (fromDate.HasValue)
                query = query.Where(x => x.CheckOutTime >= fromDate.Value);
            if (toDate.HasValue)
                query = query.Where(x => x.CheckOutTime <= toDate.Value.Date.AddDays(1).AddTicks(-1));
            if (!string.IsNullOrEmpty(searchTU))
                query = query.Where(x => x.TransportationUnit != null && x.TransportationUnit.Code.Contains(searchTU));
            if (!string.IsNullOrEmpty(destination))
                query = query.Where(x => x.Destination == destination);

            var records = await query
                .Include(r => r.TransportationUnit)
                .OrderByDescending(x => x.CheckOutTime)
                .ToListAsync();

            var excelData = _reportService.ExportToExcel(records);
            var fileName = $"LoadingReport_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
            return File(excelData, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
        }

        // GET: /Report/Print
        public async Task<IActionResult> Print(
            DateTime? fromDate,
            DateTime? toDate,
            string? searchTU,
            string? destination)
        {
            var query = _context.LoadingRecords.AsQueryable();

            if (fromDate.HasValue)
                query = query.Where(x => x.CheckOutTime >= fromDate.Value);
            if (toDate.HasValue)
                query = query.Where(x => x.CheckOutTime <= toDate.Value.Date.AddDays(1).AddTicks(-1));
            if (!string.IsNullOrEmpty(searchTU))
                query = query.Where(x => x.TransportationUnit != null && x.TransportationUnit.Code.Contains(searchTU));
            if (!string.IsNullOrEmpty(destination))
                query = query.Where(x => x.Destination == destination);

            var records = await query
                .Include(r => r.TransportationUnit)
                .OrderByDescending(x => x.CheckOutTime)
                .ToListAsync();

            var totalRecords = records.Count;

            var viewModel = new ReportViewModel
            {
                FromDate = fromDate,
                ToDate = toDate,
                SearchTU = searchTU,
                Destination = destination,
                Records = records,
                TotalRecords = totalRecords
            };

            return View(viewModel);
        }
    }
}