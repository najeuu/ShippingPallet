//using Microsoft.AspNetCore.Mvc;
//using Microsoft.EntityFrameworkCore;
//using ShippingPalletSystem.Data;
//using ShippingPalletSystem.Models;
//using ShippingPalletSystem.Security;
//using ShippingPalletSystem.Services;
//using ShippingPalletSystem.ViewModels;
//using System;
//using System.Collections.Generic;
//using System.IO;
//using System.Linq;
//using System.Threading.Tasks;

//namespace ShippingPalletSystem.Controllers
//{
//    public class LoadingController : Controller
//    {
//        private readonly ApplicationDbContext _context;
//        private readonly IPalletService _palletService;
//        private readonly ILogger<LoadingController> _logger;

//        public LoadingController(ApplicationDbContext context, IPalletService palletService, ILogger<LoadingController> logger)
//        {
//            _context = context;
//            _palletService = palletService;
//            _logger = logger;
//        }

//        // ============================================================
//        // INDEX - Menampilkan daftar pallet dengan filter dan pagination
//        // ============================================================
//        public async Task<IActionResult> Index(DateTime? fromDate, DateTime? toDate, string? searchTerm, string? status, int page = 1)
//        {
//            // Start dengan query pallet dengan TU
//            var query = _context.Pallets
//                .Include(p => p.TransportationUnit)
//                .AsQueryable();

//            // ============ FILTER TANGGAL ============
//            if (fromDate.HasValue)
//            {
//                var startDate = fromDate.Value.Date;
//                query = query.Where(p => p.CreatedAt >= startDate);
//            }

//            if (toDate.HasValue)
//            {
//                var endDate = toDate.Value.Date.AddDays(1).AddTicks(-1); // Sampai akhir hari
//                query = query.Where(p => p.CreatedAt <= endDate);
//            }

//            // ============ FILTER SEARCH ============
//            if (!string.IsNullOrEmpty(searchTerm))
//            {
//                var normalizedSearch = searchTerm.Trim();

//                // Cari pallet berdasarkan Destination dan TU dari LoadingRecords
//                var matchingPalletNos = await _context.LoadingRecords
//                    .Where(lr =>
//                        lr.Destination.Contains(normalizedSearch) ||
//                        (lr.TransportationUnit != null && lr.TransportationUnit.Code.Contains(normalizedSearch)))
//                    .Select(lr => lr.PalletNo)
//                    .Distinct()
//                    .ToListAsync();

//                // Filter pallet: cari di PalletNo langsung ATAU yang match dari LoadingRecords ATAU dari TU
//                query = query.Where(p =>
//                    p.PalletNo.Contains(normalizedSearch) ||
//                    matchingPalletNos.Contains(p.PalletNo) ||
//                    (p.TransportationUnit != null && p.TransportationUnit.Code.Contains(normalizedSearch)));
//            }

//            // ============ FILTER STATUS ============
//            if (!string.IsNullOrEmpty(status))
//            {
//                if (status.Equals("Open", StringComparison.OrdinalIgnoreCase))
//                {
//                    query = query.Where(p => p.Status == "Open");
//                }
//                else if (status.Equals("Closed", StringComparison.OrdinalIgnoreCase))
//                {
//                    query = query.Where(p => p.Status == "Closed");
//                }
//            }

//            // ============ PAGINATION ============
//            const int pageSize = 15;
//            var totalRecords = await query.CountAsync();
//            var pallets = await query
//                .OrderByDescending(p => p.CreatedAt)
//                .Skip((page - 1) * pageSize)
//                .Take(pageSize)
//                .ToListAsync();

//            // ============ LOAD DATA TAMBAHAN ============
//            var palletNos = pallets.Select(p => p.PalletNo).ToList();

//            // Hitung jumlah lot per pallet
//            var lotCounts = palletNos.Any()
//                ? await _context.LoadingRecords
//                    .Where(lr => palletNos.Contains(lr.PalletNo))
//                    .GroupBy(lr => lr.PalletNo)
//                    .Select(g => new { PalletNo = g.Key, Count = g.Count() })
//                    .ToDictionaryAsync(x => x.PalletNo, x => x.Count)
//                : new Dictionary<string, int>();

//            // Ambil destination dari lot pertama tiap pallet
//            var destinations = palletNos.Any()
//                ? await _context.LoadingRecords
//                    .Where(lr => palletNos.Contains(lr.PalletNo))
//                    .GroupBy(lr => lr.PalletNo)
//                    .Select(g => new
//                    {
//                        PalletNo = g.Key,
//                        Destination = g.OrderBy(x => x.CheckOutTime).First().Destination
//                    })
//                    .ToDictionaryAsync(x => x.PalletNo, x => x.Destination ?? "-")
//                : new Dictionary<string, string>();

//            // Hitung total box per pallet
//            var totalBoxes = palletNos.Any()
//                ? await _context.LoadingRecords
//                    .Where(lr => palletNos.Contains(lr.PalletNo))
//                    .GroupBy(lr => lr.PalletNo)
//                    .Select(g => new { PalletNo = g.Key, TotalBoxes = g.Sum(x => x.QtyBox) })
//                    .ToDictionaryAsync(x => x.PalletNo, x => x.TotalBoxes)
//                : new Dictionary<string, int>();

//            // Ambil TU code per pallet
//            var transportationUnits = palletNos.Any()
//                ? await _context.LoadingRecords
//                    .Where(lr => palletNos.Contains(lr.PalletNo) && lr.TransportationUnit != null)
//                    .GroupBy(lr => lr.PalletNo)
//                    .Select(g => new
//                    {
//                        PalletNo = g.Key,
//                        TransportationUnit = g.First().TransportationUnit!.Code.Trim().ToUpper()
//                    })
//                    .ToDictionaryAsync(x => x.PalletNo, x => x.TransportationUnit ?? "-")
//                : new Dictionary<string, string>();

//            // ============ VIEW MODEL ============
//            var vm = new LoadingListViewModel
//            {
//                FromDate = fromDate,
//                ToDate = toDate,
//                SearchTerm = searchTerm,
//                StatusFilter = status,
//                Pallets = pallets,
//                TotalRecords = totalRecords,
//                CurrentPage = page,
//                PageSize = pageSize,
//                PalletLotCounts = lotCounts,
//                PalletDestinations = destinations,
//                PalletTotalBoxes = totalBoxes,
//                PalletTransportationUnits = transportationUnits
//            };

//            return View(vm);
//        }

//        // ============================================================
//        // DETAIL - Menampilkan detail isi pallet
//        // ============================================================
//        [AuthorizationHandlerAttribute]
//        [HttpGet]
//        public async Task<IActionResult> Detail(string palletNo)
//        {
//            if (string.IsNullOrEmpty(palletNo)) return NotFound();

//            var pallet = await _context.Pallets
//                .Include(p => p.LoadingRecords)
//                .ThenInclude(lr => lr.Employee)
//                .FirstOrDefaultAsync(p => p.PalletNo == palletNo);

//            if (pallet == null) return NotFound();

//            var employee = HttpContext.Items["CurrentEmployee"] as Employees;

//            var transportationUnit = await _context.LoadingRecords
//                .Where(lr => lr.PalletNo == palletNo && lr.TransportationUnit != null)
//                .Select(lr => lr.TransportationUnit!.Code.Trim().ToUpper())
//                .FirstOrDefaultAsync() ?? "-";

//            var vm = new PalletDetailViewModel
//            {
//                PalletNo = pallet.PalletNo,
//                Status = pallet.Status ?? "Unknown",
//                CreatedAt = pallet.CreatedAt,
//                ClosedBy = pallet.ClosedBy,
//                ClosedAt = pallet.ClosedAt,
//                Notes = pallet.Notes,
//                LotEntries = pallet.LoadingRecords.OrderByDescending(x => x.CheckOutTime).ToList(),
//                CurrentEmployeeId = employee?.Id ?? 0,
//                TransportationUnit = transportationUnit
//            };

//            return View(vm);
//        }

//        // ============================================================
//        // QUICK SCAN GET - Form untuk scan loading
//        // ============================================================
//        [AuthorizationHandlerAttribute]
//        public async Task<IActionResult> QuickScan(string? palletNo = null)
//        {
//            var employee = HttpContext.Items["CurrentEmployee"] as Employees;
//            var vm = new QuickScanViewModel();

//            // PERBAIKAN: Ambil semua TU yang IsOpen = true, urutkan berdasarkan yang terbaru dibuat
//            ViewBag.OpenTUs = await _context.TransportationUnits
//                .Where(t => t.IsOpen)
//                .OrderByDescending(t => t.CreatedAt)
//                .ToListAsync();

//            // Jika ada parameter palletNo (dari redirect setelah close pallet), reset form
//            if (!string.IsNullOrEmpty(palletNo))
//            {
//                var lastRecord = await _context.LoadingRecords
//                    .Where(r => r.PalletNo == palletNo)
//                    .OrderByDescending(r => r.CheckOutTime)
//                    .FirstOrDefaultAsync();

//                vm.PalletNo = palletNo;
//                vm.Destination = lastRecord?.Destination?.Trim() ?? string.Empty;
//                vm.TransportationUnit = lastRecord?.TransportationUnit?.Code.Trim().ToUpper() ?? string.Empty;
//                vm.BadgeNo = string.Empty;
//                vm.QtyBox = 0; // ✅ Default 0

//                TempData.Remove("KeepBadge");
//                TempData.Remove("KeepDestination");
//                TempData.Remove("KeepPallet");
//                TempData.Remove("KeepTU");
//            }
//            else
//            {
//                // Reset semua field
//                vm.BadgeNo = string.Empty;
//                vm.Destination = string.Empty;
//                vm.TransportationUnit = string.Empty;
//                vm.PalletNo = string.Empty;
//                vm.QtyBox = 0; // ✅ Default 0

//                TempData.Remove("KeepBadge");
//                TempData.Remove("KeepDestination");
//                TempData.Remove("KeepPallet");
//                TempData.Remove("KeepTU");
//            }

//            // Restore dari TempData jika ada (setelah submit sukses)
//            if (TempData["KeepBadge"] is string badge) vm.BadgeNo = badge;
//            if (TempData["KeepDestination"] is string dest) vm.Destination = dest;
//            if (TempData["KeepPallet"] is string pallet) vm.PalletNo = pallet;
//            if (TempData["KeepTU"] is string tuCode) vm.TransportationUnit = tuCode;

//            var selectedTU = vm.TransportationUnit ?? TempData["KeepTU"] as string;
//            selectedTU = selectedTU?.Trim().ToUpper();

//            // Load open pallets berdasarkan TU yang dipilih
//            if (!string.IsNullOrWhiteSpace(selectedTU))
//            {
//                vm.OpenPallets = await _palletService.GetOpenPalletsForTU(selectedTU);

//                // PERBAIKAN: Suggest next pallet HANYA kalau tidak ada pallet open di TU ini
//                if (vm.OpenPallets == null || !vm.OpenPallets.Any())
//                {
//                    vm.SuggestedNextPallet = await _palletService.GetNextPalletNumber(selectedTU);
//                }
//                else
//                {
//                    vm.SuggestedNextPallet = null; // Ada pallet open, jangan suggest
//                }
//            }
//            else
//            {
//                // Kalau belum pilih TU, tampilkan semua open pallets
//                vm.OpenPallets = await _palletService.GetOpenPallets();
//                if (vm.OpenPallets == null || !vm.OpenPallets.Any())
//                {
//                    vm.SuggestedNextPallet = await _palletService.GetNextPalletNumber(null);
//                }
//                else
//                {
//                    vm.SuggestedNextPallet = null;
//                }
//            }

//            // Cek apakah pallet yang dipilih masih valid untuk TU yang dipilih
//            if (!string.IsNullOrWhiteSpace(vm.PalletNo) && !string.IsNullOrWhiteSpace(selectedTU))
//            {
//                var palletBelongsToThisTU = await _context.LoadingRecords
//                    .AnyAsync(lr => lr.PalletNo == vm.PalletNo &&
//                                   lr.TransportationUnit != null &&
//                                   lr.TransportationUnit.Code.Trim().ToUpper() == selectedTU);

//                if (!palletBelongsToThisTU)
//                {
//                    vm.PalletNo = string.Empty;
//                    TempData.Remove("KeepPallet");
//                }
//            }

//            // Load jumlah lot per pallet untuk ditampilkan di dropdown
//            vm.PalletLotCounts = await _palletService.GetPalletLotCounts(vm.OpenPallets ?? new List<string>());

//            TempData.Keep();
//            return View(vm);
//        }

//        // ============================================================
//        // QUICK SCAN POST - Submit lot baru ke pallet
//        // ============================================================
//        [AuthorizationHandlerAttribute]
//        [HttpPost]
//        [ValidateAntiForgeryToken]
//        public async Task<IActionResult> QuickScan(QuickScanViewModel model)
//        {
//            var employee = HttpContext.Items["CurrentEmployee"] as Employees;

//            try
//            {
//                _logger.LogInformation("=== QuickScan POST Started ===");
//                _logger.LogInformation("Model Data: TU={TU}, Badge={Badge}, Pallet={Pallet}, Destination={Dest}, Lot={Lot}, QtyBox={Qty}",
//                    model.TransportationUnit, model.BadgeNo, model.PalletNo, model.Destination, model.LotNo, model.QtyBox);

//                // ============ VALIDASI MODEL ============
//                if (!ModelState.IsValid)
//                {
//                    var errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage);
//                    _logger.LogWarning("ModelState Invalid: {Errors}", string.Join("; ", errors));
//                    return Json(new { success = false, message = "Data tidak valid: " + string.Join("; ", errors) });
//                }

//                // ============ VALIDASI EMPLOYEE ============
//                if (employee == null)
//                {
//                    _logger.LogError("Employee is NULL from HttpContext");
//                    return Json(new { success = false, message = "Sesi user tidak valid. Silakan login ulang." });
//                }

//                // ============ VALIDASI BADGE ============
//                if (employee.BadgeNo != model.BadgeNo.Trim())
//                {
//                    _logger.LogWarning("Badge mismatch: Employee={EmpBadge}, Input={InputBadge}", employee.BadgeNo, model.BadgeNo);
//                    return Json(new { success = false, message = "Badge tidak cocok dengan akun Anda!" });
//                }

//                // ============ VALIDASI TU ============
//                if (string.IsNullOrWhiteSpace(model.TransportationUnit))
//                {
//                    _logger.LogWarning("TU is empty");
//                    return Json(new { success = false, message = "Transportation Unit wajib diisi!" });
//                }

//                // ✅ VALIDASI QTY BOX - TIDAK BOLEH 0 ATAU NEGATIF
//                if (model.QtyBox <= 0)
//                {
//                    _logger.LogWarning("QtyBox is zero or negative: {QtyBox}", model.QtyBox);
//                    return Json(new { success = false, message = "❌ Qty Box harus lebih dari 0!" });
//                }

//                // ============ VALIDASI FORMAT PALLET ============
//                if (!_palletService.IsValidPalletNumber(model.PalletNo.Trim()))
//                {
//                    _logger.LogWarning("Invalid pallet format: {Pallet}", model.PalletNo);
//                    return Json(new { success = false, message = "Format Pallet No tidak valid!" });
//                }

//                // ============ CEK/BUAT TRANSPORTATION UNIT ============
//                var tuCode = model.TransportationUnit.Trim().ToUpper();
//                var transportUnit = await _context.TransportationUnits
//                    .FirstOrDefaultAsync(t => t.Code == tuCode);

//                if (transportUnit == null)
//                {
//                    // TU belum ada, buat baru
//                    _logger.LogInformation("Creating new TU: {TU}", tuCode);
//                    transportUnit = new TransportationUnit
//                    {
//                        Code = tuCode,
//                        IsOpen = true,
//                        CreatedAt = DateTime.Now
//                    };
//                    _context.TransportationUnits.Add(transportUnit);
//                    await _context.SaveChangesAsync();
//                    _logger.LogInformation("TU created successfully with ID {Id}", transportUnit.Id);
//                }

//                // Cek apakah TU masih open
//                if (!transportUnit.IsOpen)
//                {
//                    _logger.LogWarning("TU {TU} is closed", tuCode);
//                    return Json(new { success = false, message = $"TU '{tuCode}' sedang Closed / tidak aktif." });
//                }

//                int tuId = transportUnit.Id;

//                // ============ CEK PALLET ============
//                var pallet = await _context.Pallets
//                    .FirstOrDefaultAsync(p => p.PalletNo == model.PalletNo && p.TransportationUnitId == tuId);

//                bool isNewPallet = pallet == null;

//                // Cek apakah pallet sudah ditutup
//                if (!isNewPallet && pallet!.Status == "Closed")
//                {
//                    _logger.LogWarning("Pallet {Pallet} sudah closed di TU {TuId}", model.PalletNo, tuId);
//                    return Json(new { success = false, message = $"Pallet {model.PalletNo} sudah ditutup!" });
//                }

//                // RULE: Satu TU hanya boleh punya 1 pallet open
//                if (isNewPallet)
//                {
//                    var hasOpenPalletInTU = await _context.Pallets
//                        .AnyAsync(p => p.TransportationUnitId == tuId && p.Status == "Open");

//                    if (hasOpenPalletInTU)
//                    {
//                        _logger.LogWarning("TU {TU} sudah ada open pallet, tidak boleh buat baru", tuCode);
//                        return Json(new
//                        {
//                            success = false,
//                            message = $"❌ Tidak boleh buat pallet baru!\n\nTU '{tuCode}' masih punya pallet yang OPEN.\nTutup dulu pallet yang open sebelum buat yang baru."
//                        });
//                    }
//                }

//                // ============ CEK DESTINATION ============
//                // Destination harus konsisten dalam 1 pallet
//                var firstRecordInThisPalletAndTU = await _context.LoadingRecords
//                    .Where(r => r.PalletNo == model.PalletNo && r.TransportationUnitId == tuId)
//                    .OrderBy(r => r.CheckOutTime)
//                    .FirstOrDefaultAsync();

//                if (firstRecordInThisPalletAndTU != null)
//                {
//                    // Sudah ada lot sebelumnya, destination harus sama
//                    if (!string.Equals(model.Destination.Trim(), firstRecordInThisPalletAndTU.Destination.Trim(), StringComparison.OrdinalIgnoreCase))
//                    {
//                        _logger.LogWarning("Destination mismatch di pallet {Pallet} TU {TuId}: Lama {Old} → Baru {New}",
//                            model.PalletNo, tuId, firstRecordInThisPalletAndTU.Destination, model.Destination);
//                        return Json(new { success = false, message = $"Destination tidak boleh diganti! Sudah tercatat di pallet ini: {firstRecordInThisPalletAndTU.Destination}" });
//                    }
//                }
//                else
//                {
//                    // Lot pertama di pallet ini, destination bebas
//                    _logger.LogInformation("Lot pertama di pallet {Pallet} TU {TuId} → destination bebas: {Dest}",
//                        model.PalletNo, tuId, model.Destination);
//                }

//                // ✅ CLEAN LOT NUMBER - Hapus prefix "1T" jika ada
//                string cleanedLotNo = model.LotNo.Trim().ToUpper();
//                if (cleanedLotNo.StartsWith("1T") && cleanedLotNo.Length > 2)
//                {
//                    cleanedLotNo = cleanedLotNo.Substring(2);
//                    _logger.LogInformation("Lot prefix '1T' removed: {Original} -> {Cleaned}", model.LotNo, cleanedLotNo);
//                }

//                // ✅ CEK DUPLIKAT - Lot tidak boleh sama dalam 1 pallet (setelah di-clean)
//                var duplicate = await _context.LoadingRecords
//                    .AnyAsync(r => r.PalletNo == model.PalletNo && r.LotNo == cleanedLotNo);

//                if (duplicate)
//                {
//                    _logger.LogWarning("Duplicate lot {Lot} in pallet {Pallet} TU {TuId}", cleanedLotNo, model.PalletNo, tuId);
//                    return Json(new
//                    {
//                        success = false,
//                        message = $"❌ Lot '{cleanedLotNo}' sudah ada di pallet ini!\n\nSilakan cek kembali nomor lot yang di-scan."
//                    });
//                }

//                // ============ BUAT PALLET BARU JIKA BELUM ADA ============
//                if (isNewPallet)
//                {
//                    _logger.LogInformation("Creating new pallet: {Pallet} untuk TU {TuId}", model.PalletNo, tuId);
//                    pallet = new Pallet
//                    {
//                        PalletNo = model.PalletNo,
//                        TransportationUnitId = tuId,
//                        Status = "Open",
//                        CreatedAt = DateTime.Now,
//                        CreatedByEmployeeId = employee.Id
//                    };
//                    _context.Pallets.Add(pallet);
//                    await _context.SaveChangesAsync();
//                    _logger.LogInformation("Pallet {Pallet} created successfully for TU {TuId}", model.PalletNo, tuId);
//                }

//                // ============ SIMPAN LOADING RECORD ============
//                _logger.LogInformation("Creating loading record for lot {Lot} di pallet {Pallet} TU {TuId}", cleanedLotNo, model.PalletNo, tuId);

//                var record = new LoadingRecord
//                {
//                    CheckOutTime = DateTime.Now,
//                    TransportationUnitId = tuId,
//                    BadgeNo = model.BadgeNo.Trim(),
//                    Destination = model.Destination.Trim(),
//                    PalletNo = model.PalletNo,
//                    LotNo = cleanedLotNo, // ✅ Simpan lot yang sudah di-clean
//                    QtyBox = model.QtyBox,
//                    EmployeeId = employee.Id,
//                    CreatedAt = DateTime.Now
//                };

//                _context.LoadingRecords.Add(record);
//                await _context.SaveChangesAsync();

//                _logger.LogInformation("✅ Loading record saved successfully for lot {Lot}", cleanedLotNo);

//                // Keep data untuk form berikutnya
//                TempData["KeepBadge"] = model.BadgeNo.Trim();
//                TempData["KeepDestination"] = model.Destination.Trim();
//                TempData["KeepPallet"] = model.PalletNo;
//                TempData["KeepTU"] = tuCode;

//                return Json(new { success = true });
//            }
//            catch (DbUpdateException dbEx)
//            {
//                var innerMsg = dbEx.InnerException?.Message ?? dbEx.Message;
//                _logger.LogError(dbEx, "DbUpdateException saat save: {Message}. Inner: {Inner}", dbEx.Message, innerMsg);
//                return Json(new { success = false, message = "Gagal menyimpan data: " + innerMsg });
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, "❌ UNHANDLED ERROR in QuickScan POST");
//                return Json(new { success = false, message = "Terjadi kesalahan sistem: " + ex.Message });
//            }
//        }

//        // ============================================================
//        // GET NEXT PALLET FOR TU - AJAX endpoint untuk update dropdown pallet
//        // ============================================================
//        [HttpGet]
//        public async Task<IActionResult> GetNextPalletForTU(string tuCode)
//        {
//            try
//            {
//                if (string.IsNullOrWhiteSpace(tuCode))
//                {
//                    return Json(new { success = false, message = "TU code kosong" });
//                }

//                tuCode = tuCode.Trim().ToUpper();

//                // Ambil daftar pallet yang masih open untuk TU ini
//                var openPallets = await _palletService.GetOpenPalletsForTU(tuCode);
//                var palletLotCounts = await _palletService.GetPalletLotCounts(openPallets ?? new List<string>());

//                string? nextPallet = null;

//                // Suggest next pallet number HANYA jika tidak ada pallet open
//                if (openPallets == null || !openPallets.Any())
//                {
//                    nextPallet = await _palletService.GetNextPalletNumber(tuCode);
//                }

//                return Json(new
//                {
//                    success = true,
//                    nextPallet = nextPallet,
//                    openPallets = openPallets,
//                    palletLotCounts = palletLotCounts
//                });
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, "Error getting next pallet for TU {TuCode}", tuCode);
//                return Json(new { success = false, message = ex.Message });
//            }
//        }

//using Microsoft.AspNetCore.Mvc;
//using Microsoft.EntityFrameworkCore;
//using ShippingPalletSystem.Data;
//using ShippingPalletSystem.Models;
//using ShippingPalletSystem.Security;
//using ShippingPalletSystem.Services;
//using ShippingPalletSystem.ViewModels;
//using System;
//using System.Collections.Generic;
//using System.IO;
//using System.Linq;
//using System.Threading.Tasks;

//namespace ShippingPalletSystem.Controllers
//{
//    public class LoadingController : Controller
//    {
//        private readonly ApplicationDbContext _context;
//        private readonly IPalletService _palletService;
//        private readonly ILogger<LoadingController> _logger;

//        public LoadingController(ApplicationDbContext context, IPalletService palletService, ILogger<LoadingController> logger)
//        {
//            _context = context;
//            _palletService = palletService;
//            _logger = logger;
//        }

//        // ============================================================
//        // INDEX - Menampilkan daftar pallet dengan filter dan pagination
//        // ============================================================
//        public async Task<IActionResult> Index(DateTime? fromDate, DateTime? toDate, string? searchTerm, string? status, int page = 1)
//        {
//            // Start dengan query pallet dengan TU
//            var query = _context.Pallets
//                .Include(p => p.TransportationUnit)
//                .AsQueryable();

//            // ============ FILTER TANGGAL ============
//            if (fromDate.HasValue)
//            {
//                var startDate = fromDate.Value.Date;
//                query = query.Where(p => p.CreatedAt >= startDate);
//            }

//            if (toDate.HasValue)
//            {
//                var endDate = toDate.Value.Date.AddDays(1).AddTicks(-1); // Sampai akhir hari
//                query = query.Where(p => p.CreatedAt <= endDate);
//            }

//            // ============ FILTER SEARCH ============
//            if (!string.IsNullOrEmpty(searchTerm))
//            {
//                var normalizedSearch = searchTerm.Trim();

//                // Cari pallet berdasarkan Destination dan TU dari LoadingRecords
//                var matchingPalletNos = await _context.LoadingRecords
//                    .Where(lr =>
//                        lr.Destination.Contains(normalizedSearch) ||
//                        (lr.TransportationUnit != null && lr.TransportationUnit.Code.Contains(normalizedSearch)))
//                    .Select(lr => lr.PalletNo)
//                    .Distinct()
//                    .ToListAsync();

//                // Filter pallet: cari di PalletNo langsung ATAU yang match dari LoadingRecords ATAU dari TU
//                query = query.Where(p =>
//                    p.PalletNo.Contains(normalizedSearch) ||
//                    matchingPalletNos.Contains(p.PalletNo) ||
//                    (p.TransportationUnit != null && p.TransportationUnit.Code.Contains(normalizedSearch)));
//            }

//            // ============ FILTER STATUS ============
//            if (!string.IsNullOrEmpty(status))
//            {
//                if (status.Equals("Open", StringComparison.OrdinalIgnoreCase))
//                {
//                    query = query.Where(p => p.Status == "Open");
//                }
//                else if (status.Equals("Closed", StringComparison.OrdinalIgnoreCase))
//                {
//                    query = query.Where(p => p.Status == "Closed");
//                }
//            }

//            // ============ PAGINATION ============
//            const int pageSize = 15;
//            var totalRecords = await query.CountAsync();
//            var pallets = await query
//                .OrderByDescending(p => p.CreatedAt)
//                .Skip((page - 1) * pageSize)
//                .Take(pageSize)
//                .ToListAsync();

//            // ============ LOAD DATA TAMBAHAN ============
//            var palletNos = pallets.Select(p => p.PalletNo).ToList();

//            // Hitung jumlah lot per pallet
//            var lotCounts = palletNos.Any()
//                ? await _context.LoadingRecords
//                    .Where(lr => palletNos.Contains(lr.PalletNo))
//                    .GroupBy(lr => lr.PalletNo)
//                    .Select(g => new { PalletNo = g.Key, Count = g.Count() })
//                    .ToDictionaryAsync(x => x.PalletNo, x => x.Count)
//                : new Dictionary<string, int>();

//            // Ambil destination dari lot pertama tiap pallet
//            var destinations = palletNos.Any()
//                ? await _context.LoadingRecords
//                    .Where(lr => palletNos.Contains(lr.PalletNo))
//                    .GroupBy(lr => lr.PalletNo)
//                    .Select(g => new
//                    {
//                        PalletNo = g.Key,
//                        Destination = g.OrderBy(x => x.CheckOutTime).First().Destination
//                    })
//                    .ToDictionaryAsync(x => x.PalletNo, x => x.Destination ?? "-")
//                : new Dictionary<string, string>();

//            // Hitung total box per pallet
//            var totalBoxes = palletNos.Any()
//                ? await _context.LoadingRecords
//                    .Where(lr => palletNos.Contains(lr.PalletNo))
//                    .GroupBy(lr => lr.PalletNo)
//                    .Select(g => new { PalletNo = g.Key, TotalBoxes = g.Sum(x => x.QtyBox) })
//                    .ToDictionaryAsync(x => x.PalletNo, x => x.TotalBoxes)
//                : new Dictionary<string, int>();

//            // Ambil TU code per pallet
//            var transportationUnits = palletNos.Any()
//                ? await _context.LoadingRecords
//                    .Where(lr => palletNos.Contains(lr.PalletNo) && lr.TransportationUnit != null)
//                    .GroupBy(lr => lr.PalletNo)
//                    .Select(g => new
//                    {
//                        PalletNo = g.Key,
//                        TransportationUnit = g.First().TransportationUnit!.Code.Trim().ToUpper()
//                    })
//                    .ToDictionaryAsync(x => x.PalletNo, x => x.TransportationUnit ?? "-")
//                : new Dictionary<string, string>();

//            // ============ VIEW MODEL ============
//            var vm = new LoadingListViewModel
//            {
//                FromDate = fromDate,
//                ToDate = toDate,
//                SearchTerm = searchTerm,
//                StatusFilter = status,
//                Pallets = pallets,
//                TotalRecords = totalRecords,
//                CurrentPage = page,
//                PageSize = pageSize,
//                PalletLotCounts = lotCounts,
//                PalletDestinations = destinations,
//                PalletTotalBoxes = totalBoxes,
//                PalletTransportationUnits = transportationUnits
//            };

//            return View(vm);
//        }

//        // ============================================================
//        // DETAIL - Menampilkan detail isi pallet
//        // ============================================================
//        [AuthorizationHandlerAttribute]
//        [HttpGet]
//        public async Task<IActionResult> Detail(string palletNo)
//        {
//            if (string.IsNullOrEmpty(palletNo)) return NotFound();

//            var pallet = await _context.Pallets
//                .Include(p => p.LoadingRecords)
//                .ThenInclude(lr => lr.Employee)
//                .FirstOrDefaultAsync(p => p.PalletNo == palletNo);

//            if (pallet == null) return NotFound();

//            var employee = HttpContext.Items["CurrentEmployee"] as Employees;

//            var transportationUnit = await _context.LoadingRecords
//                .Where(lr => lr.PalletNo == palletNo && lr.TransportationUnit != null)
//                .Select(lr => lr.TransportationUnit!.Code.Trim().ToUpper())
//                .FirstOrDefaultAsync() ?? "-";

//            var vm = new PalletDetailViewModel
//            {
//                PalletNo = pallet.PalletNo,
//                Status = pallet.Status ?? "Unknown",
//                CreatedAt = pallet.CreatedAt,
//                ClosedBy = pallet.ClosedBy,
//                ClosedAt = pallet.ClosedAt,
//                Notes = pallet.Notes,
//                LotEntries = pallet.LoadingRecords.OrderByDescending(x => x.CheckOutTime).ToList(),
//                CurrentEmployeeId = employee?.Id ?? 0,
//                TransportationUnit = transportationUnit
//            };

//            return View(vm);
//        }

//        // ============================================================
//        // QUICK SCAN GET - Form untuk scan loading
//        // ============================================================
//        [AuthorizationHandlerAttribute]
//        public async Task<IActionResult> QuickScan(string? palletNo = null)
//        {
//            var employee = HttpContext.Items["CurrentEmployee"] as Employees;
//            var vm = new QuickScanViewModel();

//            // PERBAIKAN: Ambil semua TU yang IsOpen = true, urutkan berdasarkan yang terbaru dibuat
//            ViewBag.OpenTUs = await _context.TransportationUnits
//                .Where(t => t.IsOpen)
//                .OrderByDescending(t => t.CreatedAt)
//                .ToListAsync();

//            // Jika ada parameter palletNo (dari redirect setelah close pallet), reset form
//            if (!string.IsNullOrEmpty(palletNo))
//            {
//                var lastRecord = await _context.LoadingRecords
//                    .Where(r => r.PalletNo == palletNo)
//                    .OrderByDescending(r => r.CheckOutTime)
//                    .FirstOrDefaultAsync();

//                vm.PalletNo = palletNo;
//                vm.Destination = lastRecord?.Destination?.Trim() ?? string.Empty;
//                vm.TransportationUnit = lastRecord?.TransportationUnit?.Code.Trim().ToUpper() ?? string.Empty;
//                vm.BadgeNo = string.Empty;
//                vm.QtyBox = 0;

//                TempData.Remove("KeepBadge");
//                TempData.Remove("KeepDestination");
//                TempData.Remove("KeepPallet");
//                TempData.Remove("KeepTU");
//            }
//            else
//            {
//                // Reset semua field
//                vm.BadgeNo = string.Empty;
//                vm.Destination = string.Empty;
//                vm.TransportationUnit = string.Empty;
//                vm.PalletNo = string.Empty;
//                vm.QtyBox = 0;

//                TempData.Remove("KeepBadge");
//                TempData.Remove("KeepDestination");
//                TempData.Remove("KeepPallet");
//                TempData.Remove("KeepTU");
//            }

//            // Restore dari TempData jika ada (setelah submit sukses)
//            if (TempData["KeepBadge"] is string badge) vm.BadgeNo = badge;
//            if (TempData["KeepDestination"] is string dest) vm.Destination = dest;
//            if (TempData["KeepPallet"] is string pallet) vm.PalletNo = pallet;
//            if (TempData["KeepTU"] is string tuCode) vm.TransportationUnit = tuCode;

//            var selectedTU = vm.TransportationUnit ?? TempData["KeepTU"] as string;
//            selectedTU = selectedTU?.Trim().ToUpper();

//            // Load open pallets berdasarkan TU yang dipilih
//            if (!string.IsNullOrWhiteSpace(selectedTU))
//            {
//                vm.OpenPallets = await _palletService.GetOpenPalletsForTU(selectedTU);

//                // PERBAIKAN: Suggest next pallet HANYA kalau tidak ada pallet open di TU ini
//                if (vm.OpenPallets == null || !vm.OpenPallets.Any())
//                {
//                    vm.SuggestedNextPallet = await _palletService.GetNextPalletNumber(selectedTU);
//                }
//                else
//                {
//                    vm.SuggestedNextPallet = null; // Ada pallet open, jangan suggest
//                }
//            }
//            else
//            {
//                // Kalau belum pilih TU, tampilkan semua open pallets
//                vm.OpenPallets = await _palletService.GetOpenPallets();

//                if (vm.OpenPallets == null || !vm.OpenPallets.Any())
//                {
//                    vm.SuggestedNextPallet = await _palletService.GetNextPalletNumber(null);
//                }
//                else
//                {
//                    vm.SuggestedNextPallet = null;
//                }
//            }

//            // Cek apakah pallet yang dipilih masih valid untuk TU yang dipilih
//            if (!string.IsNullOrWhiteSpace(vm.PalletNo) && !string.IsNullOrWhiteSpace(selectedTU))
//            {
//                var palletBelongsToThisTU = await _context.LoadingRecords
//                    .AnyAsync(lr => lr.PalletNo == vm.PalletNo &&
//                                   lr.TransportationUnit != null &&
//                                   lr.TransportationUnit.Code.Trim().ToUpper() == selectedTU);

//                if (!palletBelongsToThisTU)
//                {
//                    vm.PalletNo = string.Empty;
//                    TempData.Remove("KeepPallet");
//                }
//            }

//            // Load jumlah lot per pallet untuk ditampilkan di dropdown
//            vm.PalletLotCounts = await _palletService.GetPalletLotCounts(vm.OpenPallets ?? new List<string>());

//            TempData.Keep();
//            return View(vm);
//        }

//        // ============================================================
//        // QUICK SCAN POST - Submit lot baru ke pallet
//        // ============================================================
//        [AuthorizationHandlerAttribute]
//        [HttpPost]
//        [ValidateAntiForgeryToken]
//        public async Task<IActionResult> QuickScan(QuickScanViewModel model)
//        {
//            var employee = HttpContext.Items["CurrentEmployee"] as Employees;

//            try
//            {
//                _logger.LogInformation("=== QuickScan POST Started ===");
//                _logger.LogInformation("Model Data: TU={TU}, Badge={Badge}, Pallet={Pallet}, Destination={Dest}, Lot={Lot}, QtyBox={Qty}",
//                    model.TransportationUnit, model.BadgeNo, model.PalletNo, model.Destination, model.LotNo, model.QtyBox);

//                // ============ VALIDASI MODEL ============
//                if (!ModelState.IsValid)
//                {
//                    var errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage);
//                    _logger.LogWarning("ModelState Invalid: {Errors}", string.Join("; ", errors));
//                    return Json(new { success = false, message = "Data tidak valid: " + string.Join("; ", errors) });
//                }

//                // ============ VALIDASI EMPLOYEE ============
//                if (employee == null)
//                {
//                    _logger.LogError("Employee is NULL from HttpContext");
//                    return Json(new { success = false, message = "Sesi user tidak valid. Silakan login ulang." });
//                }

//                // ============ VALIDASI BADGE ============
//                if (employee.BadgeNo != model.BadgeNo.Trim())
//                {
//                    _logger.LogWarning("Badge mismatch: Employee={EmpBadge}, Input={InputBadge}", employee.BadgeNo, model.BadgeNo);
//                    return Json(new { success = false, message = "Badge tidak cocok dengan akun Anda!" });
//                }

//                // ============ VALIDASI TU ============
//                if (string.IsNullOrWhiteSpace(model.TransportationUnit))
//                {
//                    _logger.LogWarning("TU is empty");
//                    return Json(new { success = false, message = "Transportation Unit wajib diisi!" });
//                }

//                // ✅ VALIDASI QTY BOX - TIDAK BOLEH 0 ATAU NEGATIF
//                if (model.QtyBox <= 0)
//                {
//                    _logger.LogWarning("QtyBox is zero or negative: {QtyBox}", model.QtyBox);
//                    return Json(new { success = false, message = "❌ Qty Box harus lebih dari 0!" });
//                }

//                // ============ VALIDASI FORMAT PALLET ============
//                if (!_palletService.IsValidPalletNumber(model.PalletNo.Trim()))
//                {
//                    _logger.LogWarning("Invalid pallet format: {Pallet}", model.PalletNo);
//                    return Json(new { success = false, message = "Format Pallet No tidak valid!" });
//                }

//                // ============ CEK/BUAT TRANSPORTATION UNIT ============
//                var tuCode = model.TransportationUnit.Trim().ToUpper();
//                var transportUnit = await _context.TransportationUnits
//                    .FirstOrDefaultAsync(t => t.Code == tuCode);

//                if (transportUnit == null)
//                {
//                    // TU belum ada, buat baru
//                    _logger.LogInformation("Creating new TU: {TU}", tuCode);
//                    transportUnit = new TransportationUnit
//                    {
//                        Code = tuCode,
//                        IsOpen = true,
//                        CreatedAt = DateTime.Now
//                    };
//                    _context.TransportationUnits.Add(transportUnit);
//                    await _context.SaveChangesAsync();
//                    _logger.LogInformation("TU created successfully with ID {Id}", transportUnit.Id);
//                }

//                // Cek apakah TU masih open
//                if (!transportUnit.IsOpen)
//                {
//                    _logger.LogWarning("TU {TU} is closed", tuCode);
//                    return Json(new { success = false, message = $"TU '{tuCode}' sedang Closed / tidak aktif." });
//                }

//                int tuId = transportUnit.Id;

//                // ============ CEK PALLET ============
//                var pallet = await _context.Pallets
//                    .FirstOrDefaultAsync(p => p.PalletNo == model.PalletNo && p.TransportationUnitId == tuId);

//                bool isNewPallet = pallet == null;

//                // Cek apakah pallet sudah ditutup
//                if (!isNewPallet && pallet!.Status == "Closed")
//                {
//                    _logger.LogWarning("Pallet {Pallet} sudah closed di TU {TuId}", model.PalletNo, tuId);
//                    return Json(new { success = false, message = $"Pallet {model.PalletNo} sudah ditutup!" });
//                }

//                // RULE: Satu TU hanya boleh punya 1 pallet open
//                if (isNewPallet)
//                {
//                    var hasOpenPalletInTU = await _context.Pallets
//                        .AnyAsync(p => p.TransportationUnitId == tuId && p.Status == "Open");

//                    if (hasOpenPalletInTU)
//                    {
//                        _logger.LogWarning("TU {TU} sudah ada open pallet, tidak boleh buat baru", tuCode);
//                        return Json(new
//                        {
//                            success = false,
//                            message = $"❌ Tidak boleh buat pallet baru!\n\nTU '{tuCode}' masih punya pallet yang OPEN.\nTutup dulu pallet yang open sebelum buat yang baru."
//                        });
//                    }
//                }

//                // ============ CEK DESTINATION ============
//                // Destination harus konsisten dalam 1 pallet
//                var firstRecordInThisPalletAndTU = await _context.LoadingRecords
//                    .Where(r => r.PalletNo == model.PalletNo && r.TransportationUnitId == tuId)
//                    .OrderBy(r => r.CheckOutTime)
//                    .FirstOrDefaultAsync();

//                if (firstRecordInThisPalletAndTU != null)
//                {
//                    // Sudah ada lot sebelumnya, destination harus sama
//                    if (!string.Equals(model.Destination.Trim(), firstRecordInThisPalletAndTU.Destination.Trim(), StringComparison.OrdinalIgnoreCase))
//                    {
//                        _logger.LogWarning("Destination mismatch di pallet {Pallet} TU {TuId}: Lama {Old} → Baru {New}",
//                            model.PalletNo, tuId, firstRecordInThisPalletAndTU.Destination, model.Destination);
//                        return Json(new { success = false, message = $"Destination tidak boleh diganti! Sudah tercatat di pallet ini: {firstRecordInThisPalletAndTU.Destination}" });
//                    }
//                }
//                else
//                {
//                    // Lot pertama di pallet ini, destination bebas
//                    _logger.LogInformation("Lot pertama di pallet {Pallet} TU {TuId} → destination bebas: {Dest}",
//                        model.PalletNo, tuId, model.Destination);
//                }

//                // ✅ CLEAN LOT NUMBER - Hapus prefix "1T" jika ada
//                string cleanedLotNo = model.LotNo.Trim().ToUpper();
//                if (cleanedLotNo.StartsWith("1T") && cleanedLotNo.Length > 2)
//                {
//                    cleanedLotNo = cleanedLotNo.Substring(2);
//                    _logger.LogInformation("Lot prefix '1T' removed: {Original} -> {Cleaned}", model.LotNo, cleanedLotNo);
//                }

//                // ✅ CEK DUPLIKAT - Lot tidak boleh sama dalam 1 pallet (setelah di-clean)
//                var duplicate = await _context.LoadingRecords
//                    .AnyAsync(r => r.PalletNo == model.PalletNo && r.LotNo == cleanedLotNo);

//                if (duplicate)
//                {
//                    _logger.LogWarning("Duplicate lot {Lot} in pallet {Pallet} TU {TuId}", cleanedLotNo, model.PalletNo, tuId);
//                    return Json(new
//                    {
//                        success = false,
//                        message = $"❌ Lot '{cleanedLotNo}' sudah ada di pallet ini!\n\nSilakan cek kembali nomor lot yang di-scan."
//                    });
//                }

//                // ============ BUAT PALLET BARU JIKA BELUM ADA ============
//                if (isNewPallet)
//                {
//                    _logger.LogInformation("Creating new pallet: {Pallet} untuk TU {TuId}", model.PalletNo, tuId);
//                    pallet = new Pallet
//                    {
//                        PalletNo = model.PalletNo,
//                        TransportationUnitId = tuId,
//                        Status = "Open",
//                        CreatedAt = DateTime.Now,
//                        CreatedByEmployeeId = employee.Id
//                    };
//                    _context.Pallets.Add(pallet);
//                    await _context.SaveChangesAsync();
//                    _logger.LogInformation("Pallet {Pallet} created successfully for TU {TuId}", model.PalletNo, tuId);
//                }

//                // ============ SIMPAN LOADING RECORD ============
//                _logger.LogInformation("Creating loading record for lot {Lot} di pallet {Pallet} TU {TuId}", cleanedLotNo, model.PalletNo, tuId);
//                var record = new LoadingRecord
//                {
//                    CheckOutTime = DateTime.Now,
//                    TransportationUnitId = tuId,
//                    BadgeNo = model.BadgeNo.Trim(),
//                    Destination = model.Destination.Trim(),
//                    PalletNo = model.PalletNo,
//                    LotNo = cleanedLotNo, // ✅ Simpan lot yang sudah di-clean
//                    QtyBox = model.QtyBox,
//                    EmployeeId = employee.Id,
//                    CreatedAt = DateTime.Now
//                };
//                _context.LoadingRecords.Add(record);
//                await _context.SaveChangesAsync();
//                _logger.LogInformation("✅ Loading record saved successfully for lot {Lot}", cleanedLotNo);

//                // ✅✅✅ HITUNG ULANG LOT COUNT SETELAH SAVE
//                var updatedLotCount = await _context.LoadingRecords
//                    .CountAsync(lr => lr.PalletNo == model.PalletNo);

//                var totalBoxes = await _context.LoadingRecords
//                    .Where(lr => lr.PalletNo == model.PalletNo)
//                    .SumAsync(lr => lr.QtyBox);

//                // Keep data untuk form berikutnya
//                TempData["KeepBadge"] = model.BadgeNo.Trim();
//                TempData["KeepDestination"] = model.Destination.Trim();
//                TempData["KeepPallet"] = model.PalletNo;
//                TempData["KeepTU"] = tuCode;

//                // ✅✅✅ RETURN dengan lot count updated
//                return Json(new
//                {
//                    success = true,
//                    palletNo = model.PalletNo,
//                    lotCount = updatedLotCount,
//                    totalBoxes = totalBoxes,
//                    message = $"✅ Lot {cleanedLotNo} berhasil ditambahkan! ({updatedLotCount} lot{(updatedLotCount > 1 ? "s" : "")}, {totalBoxes} box{(totalBoxes > 1 ? "es" : "")})"
//                });
//            }
//            catch (DbUpdateException dbEx)
//            {
//                var innerMsg = dbEx.InnerException?.Message ?? dbEx.Message;
//                _logger.LogError(dbEx, "DbUpdateException saat save: {Message}. Inner: {Inner}", dbEx.Message, innerMsg);
//                return Json(new { success = false, message = "Gagal menyimpan data: " + innerMsg });
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, "❌ UNHANDLED ERROR in QuickScan POST");
//                return Json(new { success = false, message = "Terjadi kesalahan sistem: " + ex.Message });
//            }
//        }

//        // ============================================================
//        // GET NEXT PALLET FOR TU - AJAX endpoint untuk update dropdown pallet
//        // ============================================================
//        [HttpGet]
//        public async Task<IActionResult> GetNextPalletForTU(string tuCode)
//        {
//            try
//            {
//                if (string.IsNullOrWhiteSpace(tuCode))
//                {
//                    return Json(new { success = false, message = "TU code kosong" });
//                }

//                tuCode = tuCode.Trim().ToUpper();

//                // Ambil daftar pallet yang masih open untuk TU ini
//                var openPallets = await _palletService.GetOpenPalletsForTU(tuCode);

//                // ✅✅✅ HITUNG LOT COUNT REAL-TIME LANGSUNG DARI DATABASE
//                var palletLotCounts = await _palletService.GetPalletLotCounts(openPallets ?? new List<string>());

//                string? nextPallet = null;

//                // Suggest next pallet number HANYA jika tidak ada pallet open
//                if (openPallets == null || !openPallets.Any())
//                {
//                    nextPallet = await _palletService.GetNextPalletNumber(tuCode);
//                }

//                return Json(new
//                {
//                    success = true,
//                    nextPallet = nextPallet,
//                    openPallets = openPallets,
//                    palletLotCounts = palletLotCounts
//                });
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, "Error getting next pallet for TU {TuCode}", tuCode);
//                return Json(new { success = false, message = ex.Message });
//            }
//        }

//        // ============================================================
//        // GET PALLET LOTS - AJAX endpoint untuk load isi pallet
//        // ============================================================
//        [HttpGet]
//        public async Task<IActionResult> GetPalletLots(string palletNo, string? tuCode = null)
//        {
//            try
//            {
//                if (string.IsNullOrEmpty(palletNo))
//                {
//                    return Json(new
//                    {
//                        lots = new List<object>(),
//                        isClosed = false,
//                        destination = "",
//                        transportationUnit = ""
//                    });
//                }

//                palletNo = palletNo.Trim();
//                tuCode = tuCode?.Trim().ToUpper();

//                if (string.IsNullOrEmpty(tuCode))
//                {
//                    _logger.LogWarning("GetPalletLots dipanggil tanpa tuCode untuk pallet {PalletNo}", palletNo);
//                    return Json(new
//                    {
//                        lots = new List<object>(),
//                        isClosed = false,
//                        destination = "",
//                        transportationUnit = ""
//                    });
//                }

//                // Cari TU
//                var tu = await _context.TransportationUnits
//                    .AsNoTracking()
//                    .FirstOrDefaultAsync(t => t.Code == tuCode);

//                if (tu == null)
//                {
//                    _logger.LogWarning("TU {TuCode} tidak ditemukan saat load pallet {PalletNo}", tuCode, palletNo);
//                    return Json(new
//                    {
//                        lots = new List<object>(),
//                        isClosed = false,
//                        destination = "",
//                        transportationUnit = tuCode
//                    });
//                }

//                // Cari pallet
//                var pallet = await _context.Pallets
//                    .AsNoTracking()
//                    .FirstOrDefaultAsync(p =>
//                        p.PalletNo == palletNo &&
//                        p.TransportationUnitId == tu.Id);

//                if (pallet == null)
//                {
//                    // Pallet belum ada, berarti pallet baru
//                    _logger.LogInformation("Pallet {PalletNo} belum ada di TU {TuCode} → diperlakukan sebagai pallet baru", palletNo, tuCode);
//                    return Json(new
//                    {
//                        lots = new List<object>(),
//                        isClosed = false,
//                        destination = "",
//                        transportationUnit = tuCode,
//                        isNewPallet = true      
//                    });
//                }

//                // Cek status pallet
//                if (pallet.Status == "Closed")
//                {
//                    return Json(new
//                    {
//                        lots = new List<object>(),
//                        isClosed = true,
//                        closedBy = pallet.ClosedBy ?? "Unknown",
//                        closedAt = pallet.ClosedAt?.ToString("dd/MM/yyyy HH:mm"),
//                        destination = "",
//                        transportationUnit = tuCode
//                    });
//                }

//                // Ambil destination dari lot pertama
//                var lastRecord = await _context.LoadingRecords
//                    .Where(lr => lr.PalletNo == palletNo)
//                    .OrderByDescending(lr => lr.CheckOutTime)
//                    .FirstOrDefaultAsync();

//                var destination = lastRecord?.Destination?.Trim() ?? "";

//                // Load semua lot dalam pallet ini
//                var lotsData = await (from lr in _context.LoadingRecords
//                                      join emp in _context.Employees on lr.EmployeeId equals emp.Id into empGroup
//                                      from emp in empGroup.DefaultIfEmpty()
//                                      where lr.PalletNo == palletNo
//                                      orderby lr.CheckOutTime ascending
//                                      select new
//                                      {
//                                          lr.CheckOutTime,
//                                          lr.BadgeNo,
//                                          lr.LotNo,
//                                          lr.QtyBox,
//                                          EmployeeFullName = emp != null ? emp.FullName : null,
//                                          EmployeeWindowsUserName = emp != null ? emp.WindowsUserName : null,
//                                          EmployeeBadgeNo = emp != null ? emp.BadgeNo : null
//                                      })
//                    .Take(200) // Limit untuk performa
//                    .ToListAsync();

//                // Format data untuk JSON response
//                var lots = lotsData.Select(r => new
//                {
//                    checkOutTime = r.CheckOutTime.ToString("yyyy-MM-ddTHH:mm:ss"),
//                    badgeNo = r.BadgeNo ?? "",
//                    lotNo = r.LotNo ?? "",
//                    qtyBox = r.QtyBox,
//                    userName = GetUserDisplayName(r.EmployeeFullName, r.EmployeeWindowsUserName, r.EmployeeBadgeNo)
//                }).ToList();

//                return Json(new
//                {
//                    lots,
//                    isClosed = false,
//                    destination,
//                    transportationUnit = tuCode
//                });
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, "Error saat load lots untuk pallet {PalletNo} - TU {TuCode}", palletNo, tuCode);
//                return Json(new
//                {
//                    lots = new List<object>(),
//                    isClosed = false,
//                    error = true,
//                    message = ex.Message,
//                    destination = "",
//                    transportationUnit = tuCode ?? ""
//                });
//            }
//        }

//        // ============================================================
//        // HELPER - Format display name untuk user
//        // ============================================================
//        private string GetUserDisplayName(string? fullName, string? windowsUserName, string? badgeNo)
//        {
//            if (!string.IsNullOrEmpty(fullName)) return fullName.Trim();
//            if (!string.IsNullOrEmpty(windowsUserName))
//            {
//                var parts = windowsUserName.Split('\\');
//                return parts.Length > 1 ? parts[1].Trim() : windowsUserName.Trim();
//            }
//            if (!string.IsNullOrEmpty(badgeNo)) return badgeNo.Trim();
//            return "N/A";
//        }

//        // ============================================================
//        // CLOSE PALLET - Tutup pallet agar tidak bisa terima lot baru
//        // ============================================================
//        [AuthorizationHandlerAttribute]
//        [HttpPost]
//        [ValidateAntiForgeryToken]
//        public async Task<IActionResult> ClosePallet(string PalletNo)
//        {
//            var employee = HttpContext.Items["CurrentEmployee"] as Employees;
//            if (employee == null)
//            {
//                return Json(new { success = false, message = "Sesi user tidak valid. Silakan login ulang." });
//            }

//            if (string.IsNullOrEmpty(PalletNo))
//                return Json(new { success = false, message = "Pallet kosong" });

//            var pallet = await _context.Pallets.FindAsync(PalletNo);
//            if (pallet == null)
//                return Json(new { success = false, message = "Pallet tidak ditemukan" });

//            if (pallet.Status == "Closed")
//                return Json(new { success = false, message = "Sudah ditutup" });

//            // Cek apakah pallet ada isinya
//            var lotCount = await _context.LoadingRecords.CountAsync(r => r.PalletNo == PalletNo);
//            if (lotCount == 0)
//                return Json(new { success = false, message = "Tidak bisa tutup pallet kosong" });

//            // Format nama user yang menutup
//            string badge = !string.IsNullOrEmpty(employee.BadgeNo) ? employee.BadgeNo.Trim() : "";
//            string windowsName = !string.IsNullOrEmpty(employee.WindowsUserName)
//                ? employee.WindowsUserName.Split('\\').LastOrDefault() ?? "Unknown"
//                : "Unknown";
//            string name = !string.IsNullOrEmpty(employee.FullName) && employee.FullName.Trim() != windowsName
//                ? employee.FullName.Trim()
//                : windowsName;
//            string displayName = !string.IsNullOrEmpty(badge) ? $"{badge} - {name}" : name;

//            // Update status pallet
//            pallet.Status = "Closed";
//            pallet.ClosedBy = displayName;
//            pallet.ClosedByEmployeeId = employee.Id;
//            pallet.ClosedAt = DateTime.Now;

//            await _context.SaveChangesAsync();

//            // Clear TempData karena pallet sudah ditutup
//            TempData.Remove("KeepBadge");
//            TempData.Remove("KeepDestination");
//            TempData.Remove("KeepPallet");
//            TempData.Remove("KeepTU");

//            return Json(new
//            {
//                success = true,
//                message = $"Pallet {PalletNo} berhasil ditutup oleh {displayName}!",
//                redirectToIndex = true
//            });
//        }

//        // ============================================================
//        // UNCLOSE PALLET - Buka kembali pallet yang sudah ditutup
//        // (Hanya untuk Leader/Admin)
//        // ============================================================
//        [AuthorizationHandlerAttribute]
//        [HttpPost]
//        [ValidateAntiForgeryToken]
//        public async Task<IActionResult> UnclosePallet(string palletNo)
//        {
//            var employee = HttpContext.Items["CurrentEmployee"] as Employees;
//            if (employee == null)
//            {
//                _logger.LogError("CurrentEmployee is NULL in UnclosePallet");
//                return Json(new { success = false, message = "Sesi user tidak valid. Silakan login ulang." });
//            }

//            _logger.LogInformation("Unclose attempt by: {EmployeeName} ({BadgeNo}), IsAdmin: {IsAdmin}, IsSuperAdmin: {IsSuperAdmin}",
//                employee.FullName ?? "N/A", employee.BadgeNo, employee.IsAdmin, employee.IsSuperAdmin);

//            // Cek permission - hanya Leader atau Admin yang bisa
//            bool hasPermission = employee.IsSuperAdmin == true || employee.IsAdmin == true;
//            if (!hasPermission)
//            {
//                string currentRole = employee.IsSuperAdmin == true ? "Admin" :
//                                     employee.IsAdmin == true ? "Leader" :
//                                     "Operator";
//                return Json(new
//                {
//                    success = false,
//                    message = $"🚫 Akses Ditolak!\n\nHanya Leader atau Admin yang memiliki hak untuk membuka kembali pallet yang sudah ditutup.\n\nRole Anda: {currentRole}\nBadge: {employee.BadgeNo}"
//                });
//            }

//            try
//            {
//                if (string.IsNullOrWhiteSpace(palletNo))
//                    return Json(new { success = false, message = "Pallet No tidak boleh kosong!" });

//                var pallet = await _context.Pallets.FindAsync(palletNo);
//                if (pallet == null)
//                    return Json(new { success = false, message = "Pallet tidak ditemukan!" });

//                if (pallet.Status == "Open")
//                    return Json(new { success = false, message = "Pallet ini sudah dalam status Open!" });

//                string uncloserName = !string.IsNullOrEmpty(employee.FullName?.Trim())
//                    ? employee.FullName.Trim()
//                    : employee.WindowsUserName?.Split('\\').LastOrDefault()?.Trim() ?? "User";
//                string roleBadge = employee.IsSuperAdmin == true ? "Admin" : "Leader";

//                // Buka kembali pallet
//                pallet.Status = "Open";
//                pallet.ClosedBy = null;
//                pallet.ClosedByEmployeeId = null;
//                pallet.ClosedAt = null;

//                await _context.SaveChangesAsync();

//                _logger.LogWarning("✅ Pallet {PalletNo} UNCLOSED by {EmployeeName} ({BadgeNo}) - Role: {Role}",
//                    palletNo, uncloserName, employee.BadgeNo, roleBadge);

//                return Json(new
//                {
//                    success = true,
//                    message = $"✅ Pallet {palletNo} berhasil dibuka kembali oleh {uncloserName} ({roleBadge})!"
//                });
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, "❌ Error unclosing pallet {PalletNo}", palletNo);
//                return Json(new { success = false, message = "Terjadi kesalahan sistem: " + ex.Message });
//            }
//        }

//        // ============================================================
//        // DELETE LOT - Hapus lot dari pallet
//        // (Hanya untuk Admin)
//        // ============================================================
//        [AuthorizationHandlerAttribute]
//        [HttpPost]
//        [ValidateAntiForgeryToken]
//        public async Task<IActionResult> DeleteLot(int lotId)
//        {
//            var employee = HttpContext.Items["CurrentEmployee"] as Employees;
//            if (employee == null)
//            {
//                return Json(new { success = false, message = "Sesi user tidak valid. Silakan login ulang." });
//            }

//            // Hanya Admin yang bisa delete
//            if (employee.IsSuperAdmin != true)
//            {
//                string currentRole = employee.IsAdmin == true ? "Leader" : "Operator";
//                return Json(new
//                {
//                    success = false,
//                    message = $"🚫 Akses Ditolak!\n\nHanya Admin yang memiliki hak untuk menghapus lot.\n\nRole Anda: {currentRole}\nBadge: {employee.BadgeNo}\n\nSilakan hubungi Admin jika diperlukan."
//                });
//            }

//            try
//            {
//                var lot = await _context.LoadingRecords
//                    .Include(l => l.Employee)
//                    .FirstOrDefaultAsync(l => l.Id == lotId);

//                if (lot == null)
//                    return Json(new { success = false, message = "Lot tidak ditemukan." });

//                // Tidak bisa delete dari pallet yang sudah closed
//                var pallet = await _context.Pallets.FindAsync(lot.PalletNo);
//                if (pallet?.Status == "Closed")
//                    return Json(new { success = false, message = "Tidak dapat menghapus lot dari pallet yang sudah ditutup." });

//                var palletNo = lot.PalletNo;
//                var lotNo = lot.LotNo;

//                string deleterName = !string.IsNullOrEmpty(employee.FullName?.Trim())
//                    ? employee.FullName.Trim()
//                    : employee.WindowsUserName?.Split('\\').LastOrDefault()?.Trim() ?? "User";

//                _context.LoadingRecords.Remove(lot);
//                await _context.SaveChangesAsync();

//                _logger.LogWarning("🗑️ Lot {LotNo} deleted from Pallet {PalletNo} by ADMIN {EmployeeName} ({BadgeNo})",
//                    lotNo, palletNo, deleterName, employee.BadgeNo);

//                return Json(new
//                {
//                    success = true,
//                    message = $"✅ Lot \"{lotNo}\" berhasil dihapus dari pallet {palletNo} oleh Admin {deleterName}."
//                });
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, "Error deleting lot {LotId} by employee {EmployeeId}", lotId, employee?.Id);
//                return Json(new { success = false, message = "Terjadi kesalahan sistem. Silakan coba lagi nanti." });
//            }
//        }

//        // ============================================================
//        // EDIT LOT - Edit lot yang sudah ada
//        // ============================================================
//        [AuthorizationHandlerAttribute]
//        [HttpPost]
//        [ValidateAntiForgeryToken]
//        public async Task<IActionResult> EditLot(int lotId, string newLotNo, string newDestination, int newQtyBox = 1)
//        {
//            var employee = HttpContext.Items["CurrentEmployee"] as Employees;

//            try
//            {
//                // Validasi input
//                if (string.IsNullOrWhiteSpace(newLotNo))
//                    return Json(new { success = false, message = "Lot No tidak boleh kosong!" });

//                if (newQtyBox < 1)
//                    return Json(new { success = false, message = "Qty Box minimal 1!" });

//                var lot = await _context.LoadingRecords
//                    .Include(l => l.Employee)
//                    .FirstOrDefaultAsync(l => l.Id == lotId);

//                if (lot == null)
//                    return Json(new { success = false, message = "Lot tidak ditemukan" });

//                // Tidak bisa edit lot dari pallet yang sudah closed
//                var pallet = await _context.Pallets.FindAsync(lot.PalletNo);
//                if (pallet?.Status == "Closed")
//                    return Json(new { success = false, message = "Tidak bisa edit lot dari pallet yang sudah ditutup!" });

//                // Destination tidak boleh diganti
//                if (!string.IsNullOrEmpty(newDestination) &&
//                    !string.Equals(newDestination.Trim(), lot.Destination.Trim(), StringComparison.OrdinalIgnoreCase))
//                {
//                    return Json(new { success = false, message = $"Destination tidak boleh diganti! Tujuan tetap: {lot.Destination}" });
//                }

//                // Cek duplikat lot number (kecuali lot yang sedang di-edit)
//                var duplicate = await _context.LoadingRecords
//                    .AnyAsync(r => r.PalletNo == lot.PalletNo && r.LotNo == newLotNo.Trim() && r.Id != lotId);

//                if (duplicate)
//                    return Json(new { success = false, message = $"Lot {newLotNo} sudah ada di pallet ini!" });

//                // Update lot
//                lot.LotNo = newLotNo.Trim();
//                lot.QtyBox = newQtyBox;
//                lot.BadgeNo = employee?.BadgeNo?.Trim() ?? "";
//                lot.EmployeeId = employee!.Id;

//                await _context.SaveChangesAsync();

//                return Json(new { success = true, message = "Lot berhasil diupdate!" });
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, "Error editing lot");
//                return Json(new { success = false, message = "Error: " + ex.Message });
//            }
//        }
//    }
//}

//using Microsoft.AspNetCore.Mvc;
//using Microsoft.EntityFrameworkCore;
//using ShippingPalletSystem.Data;
//using ShippingPalletSystem.Models;
//using ShippingPalletSystem.Security;
//using ShippingPalletSystem.Services;
//using ShippingPalletSystem.ViewModels;
//using System;
//using System.Collections.Generic;
//using System.IO;
//using System.Linq;
//using System.Threading.Tasks;

//namespace ShippingPalletSystem.Controllers
//{
//    public class LoadingController : Controller
//    {
//        private readonly ApplicationDbContext _context;
//        private readonly IPalletService _palletService;
//        private readonly ILogger<LoadingController> _logger;

//        public LoadingController(ApplicationDbContext context, IPalletService palletService, ILogger<LoadingController> logger)
//        {
//            _context = context;
//            _palletService = palletService;
//            _logger = logger;
//        }

//        // ============================================================
//        // INDEX - Menampilkan daftar pallet dengan filter dan pagination
//        // ============================================================
//        public async Task<IActionResult> Index(DateTime? fromDate, DateTime? toDate, string? searchTerm, string? status, int page = 1)
//        {
//            // Start dengan query pallet dengan TU
//            var query = _context.Pallets
//                .Include(p => p.TransportationUnit)
//                .AsQueryable();

//            // ============ FILTER TANGGAL ============
//            if (fromDate.HasValue)
//            {
//                var startDate = fromDate.Value.Date;
//                query = query.Where(p => p.CreatedAt >= startDate);
//            }

//            if (toDate.HasValue)
//            {
//                var endDate = toDate.Value.Date.AddDays(1).AddTicks(-1);
//                query = query.Where(p => p.CreatedAt <= endDate);
//            }

//            // ============ FILTER SEARCH ============
//            if (!string.IsNullOrEmpty(searchTerm))
//            {
//                var normalizedSearch = searchTerm.Trim();
//                var matchingPalletNos = await _context.LoadingRecords
//                    .Where(lr =>
//                        lr.Destination.Contains(normalizedSearch) ||
//                        (lr.TransportationUnit != null && lr.TransportationUnit.Code.Contains(normalizedSearch)))
//                    .Select(lr => lr.PalletNo)
//                    .Distinct()
//                    .ToListAsync();

//                query = query.Where(p =>
//                    p.PalletNo.Contains(normalizedSearch) ||
//                    matchingPalletNos.Contains(p.PalletNo) ||
//                    (p.TransportationUnit != null && p.TransportationUnit.Code.Contains(normalizedSearch)));
//            }

//            // ============ FILTER STATUS ============
//            if (!string.IsNullOrEmpty(status))
//            {
//                if (status.Equals("Open", StringComparison.OrdinalIgnoreCase))
//                {
//                    query = query.Where(p => p.Status == "Open");
//                }
//                else if (status.Equals("Closed", StringComparison.OrdinalIgnoreCase))
//                {
//                    query = query.Where(p => p.Status == "Closed");
//                }
//            }

//            // ============ PAGINATION ============
//            const int pageSize = 15;
//            var totalRecords = await query.CountAsync();
//            var pallets = await query
//                .OrderByDescending(p => p.CreatedAt)
//                .Skip((page - 1) * pageSize)
//                .Take(pageSize)
//                .ToListAsync();

//            // ============ LOAD DATA TAMBAHAN (✅ PERBAIKAN) ============
//            var palletNos = pallets.Select(p => p.PalletNo).ToList();
//            Dictionary<string, int> lotCounts;
//            Dictionary<string, string> destinations;
//            Dictionary<string, int> totalBoxes;

//            if (palletNos.Any())
//            {
//                // ✅ Inisialisasi dictionaries
//                lotCounts = new Dictionary<string, int>();
//                destinations = new Dictionary<string, string>();
//                totalBoxes = new Dictionary<string, int>();

//                // ✅ Loop setiap pallet dan ambil data SESUAI TU-nya
//                foreach (var pallet in pallets)
//                {
//                    // Ambil semua loading records untuk pallet ini DAN TU-nya
//                    var records = await _context.LoadingRecords
//                        .Where(lr => lr.PalletNo == pallet.PalletNo && lr.TransportationUnitId == pallet.TransportationUnitId)
//                        .OrderBy(lr => lr.CheckOutTime)
//                        .ToListAsync();

//                    // Hitung lot count
//                    lotCounts[pallet.PalletNo] = records.Count;

//                    // Ambil destination dari lot pertama
//                    destinations[pallet.PalletNo] = records.FirstOrDefault()?.Destination?.Trim() ?? "-";

//                    // Hitung total boxes
//                    totalBoxes[pallet.PalletNo] = records.Sum(r => r.QtyBox);
//                }
//            }
//            else
//            {
//                lotCounts = new Dictionary<string, int>();
//                destinations = new Dictionary<string, string>();
//                totalBoxes = new Dictionary<string, int>();
//            }

//            // ✅ Ambil TU dari relasi Pallet.TransportationUnit
//            var transportationUnits = pallets.ToDictionary(
//                p => p.PalletNo,
//                p => p.TransportationUnit?.Code?.Trim().ToUpper() ?? "-"
//            );

//            // ============ VIEW MODEL ============
//            var vm = new LoadingListViewModel
//            {
//                FromDate = fromDate,
//                ToDate = toDate,
//                SearchTerm = searchTerm,
//                StatusFilter = status,
//                Pallets = pallets,
//                TotalRecords = totalRecords,
//                CurrentPage = page,
//                PageSize = pageSize,
//                PalletLotCounts = lotCounts,
//                PalletDestinations = destinations,
//                PalletTotalBoxes = totalBoxes,
//                PalletTransportationUnits = transportationUnits
//            };

//            return View(vm);
//        }

//        // ============================================================
//        // DETAIL - Menampilkan detail isi pallet
//        // ============================================================
//        [AuthorizationHandlerAttribute]
//        [HttpGet]
//        public async Task<IActionResult> Detail(string palletNo)
//        {
//            if (string.IsNullOrEmpty(palletNo)) return NotFound();

//            var pallet = await _context.Pallets
//                .Include(p => p.LoadingRecords)
//                .ThenInclude(lr => lr.Employee)
//                .FirstOrDefaultAsync(p => p.PalletNo == palletNo);

//            if (pallet == null) return NotFound();

//            var employee = HttpContext.Items["CurrentEmployee"] as Employees;

//            var transportationUnit = await _context.LoadingRecords
//                .Where(lr => lr.PalletNo == palletNo && lr.TransportationUnit != null)
//                .Select(lr => lr.TransportationUnit!.Code.Trim().ToUpper())
//                .FirstOrDefaultAsync() ?? "-";

//            var vm = new PalletDetailViewModel
//            {
//                PalletNo = pallet.PalletNo,
//                Status = pallet.Status ?? "Unknown",
//                CreatedAt = pallet.CreatedAt,
//                ClosedBy = pallet.ClosedBy,
//                ClosedAt = pallet.ClosedAt,
//                Notes = pallet.Notes,
//                LotEntries = pallet.LoadingRecords.OrderByDescending(x => x.CheckOutTime).ToList(),
//                CurrentEmployeeId = employee?.Id ?? 0,
//                TransportationUnit = transportationUnit
//            };

//            return View(vm);
//        }

//        // ============================================================
//        // QUICK SCAN GET - Form untuk scan loading
//        // ============================================================
//        [AuthorizationHandlerAttribute]
//        public async Task<IActionResult> QuickScan(string? palletNo = null)
//        {
//            var employee = HttpContext.Items["CurrentEmployee"] as Employees;
//            var vm = new QuickScanViewModel();

//            ViewBag.OpenTUs = await _context.TransportationUnits
//                .Where(t => t.IsOpen)
//                .OrderByDescending(t => t.CreatedAt)
//                .ToListAsync();

//            // ✅✅✅ PERBAIKAN: Kalau TIDAK ada palletNo (akses dari menu / tombol Quick Scan tanpa "Lanjutkan")
//            if (string.IsNullOrEmpty(palletNo))
//            {
//                // ✅ CLEAR SEMUA TempData untuk fresh start
//                TempData.Remove("KeepBadge");
//                TempData.Remove("KeepDestination");
//                TempData.Remove("KeepPallet");
//                TempData.Remove("KeepTU");

//                // ✅ Set semua field ke default/kosong
//                vm.BadgeNo = string.Empty;
//                vm.Destination = string.Empty;
//                vm.TransportationUnit = string.Empty;
//                vm.PalletNo = string.Empty;
//                vm.QtyBox = 0;
//                vm.OpenPallets = new List<string>();
//                vm.PalletLotCounts = new Dictionary<string, int>();
//                vm.SuggestedNextPallet = null;

//                return View(vm);
//            }

//            // ✅✅✅ DARI SINI: Hanya jalan kalau ada palletNo (dari tombol "Lanjutkan")
//            var pallet = await _context.Pallets
//                .Include(p => p.TransportationUnit)
//                .FirstOrDefaultAsync(p => p.PalletNo == palletNo);

//            if (pallet != null && pallet.Status == "Open")
//            {
//                // ✅ PERBAIKAN: Ambil lot pertama SESUAI dengan TU pallet ini
//                var firstLot = await _context.LoadingRecords
//                    .Where(r => r.PalletNo == palletNo && r.TransportationUnitId == pallet.TransportationUnitId)
//                    .OrderBy(r => r.CheckOutTime)
//                    .FirstOrDefaultAsync();

//                vm.PalletNo = palletNo;
//                vm.TransportationUnit = pallet.TransportationUnit?.Code?.Trim().ToUpper() ?? string.Empty;
//                vm.Destination = firstLot?.Destination?.Trim() ?? string.Empty;
//                vm.BadgeNo = string.Empty;
//                vm.QtyBox = 0;

//                // ✅ Load OpenPallets dan LotCounts untuk TU ini
//                if (!string.IsNullOrWhiteSpace(vm.TransportationUnit))
//                {
//                    var tuId = pallet.TransportationUnitId;

//                    vm.OpenPallets = await _context.Pallets
//                        .Where(p => p.TransportationUnitId == tuId && p.Status == "Open")
//                        .OrderByDescending(p => p.CreatedAt)
//                        .Select(p => p.PalletNo)
//                        .ToListAsync();

//                    // Hitung lot count untuk setiap open pallet
//                    vm.PalletLotCounts = new Dictionary<string, int>();
//                    foreach (var openPallet in vm.OpenPallets)
//                    {
//                        var count = await _context.LoadingRecords
//                            .CountAsync(lr => lr.PalletNo == openPallet && lr.TransportationUnitId == tuId);
//                        vm.PalletLotCounts[openPallet] = count;
//                    }

//                    vm.SuggestedNextPallet = null; // Ada open pallet, jadi tidak perlu suggest next
//                }

//                TempData["KeepPallet"] = palletNo;
//                TempData["KeepTU"] = vm.TransportationUnit;
//                TempData["KeepDestination"] = vm.Destination;
//                TempData.Remove("KeepBadge");
//            }
//            else if (pallet?.Status == "Closed")
//            {
//                TempData["Error"] = $"Pallet {palletNo} sudah ditutup!";
//                return RedirectToAction("Index");
//            }
//            else
//            {
//                TempData["Error"] = $"Pallet {palletNo} tidak ditemukan!";
//                return RedirectToAction("Index");
//            }

//            TempData.Keep();
//            return View(vm);
//        }

//        // ============================================================
//        // QUICK SCAN POST - Submit lot baru ke pallet
//        // ============================================================
//        [AuthorizationHandlerAttribute]
//        [HttpPost]
//        [ValidateAntiForgeryToken]
//        public async Task<IActionResult> QuickScan(QuickScanViewModel model)
//        {
//            var employee = HttpContext.Items["CurrentEmployee"] as Employees;

//            try
//            {
//                _logger.LogInformation("=== QuickScan POST Started ===");
//                _logger.LogInformation("Model Data: TU={TU}, Badge={Badge}, Pallet={Pallet}, Destination={Dest}, Lot={Lot}, QtyBox={Qty}",
//                    model.TransportationUnit, model.BadgeNo, model.PalletNo, model.Destination, model.LotNo, model.QtyBox);

//                // ============ VALIDASI MODEL ============
//                if (!ModelState.IsValid)
//                {
//                    var errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage);
//                    _logger.LogWarning("ModelState Invalid: {Errors}", string.Join("; ", errors));
//                    return Json(new { success = false, message = "Data tidak valid: " + string.Join("; ", errors) });
//                }

//                // ============ VALIDASI EMPLOYEE ============
//                if (employee == null)
//                {
//                    _logger.LogError("Employee is NULL from HttpContext");
//                    return Json(new { success = false, message = "Sesi user tidak valid. Silakan login ulang." });
//                }

//                // ============ VALIDASI BADGE ============
//                if (employee.BadgeNo != model.BadgeNo.Trim())
//                {
//                    _logger.LogWarning("Badge mismatch: Employee={EmpBadge}, Input={InputBadge}", employee.BadgeNo, model.BadgeNo);
//                    return Json(new { success = false, message = "Badge tidak cocok dengan akun Anda!" });
//                }

//                // ============ VALIDASI TU ============
//                if (string.IsNullOrWhiteSpace(model.TransportationUnit))
//                {
//                    _logger.LogWarning("TU is empty");
//                    return Json(new { success = false, message = "Transportation Unit wajib diisi!" });
//                }

//                // ✅ VALIDASI QTY BOX - TIDAK BOLEH 0 ATAU NEGATIF
//                if (model.QtyBox <= 0)
//                {
//                    _logger.LogWarning("QtyBox is zero or negative: {QtyBox}", model.QtyBox);
//                    return Json(new { success = false, message = "❌ Qty Box harus lebih dari 0!" });
//                }

//                // ============ VALIDASI FORMAT PALLET ============
//                if (!_palletService.IsValidPalletNumber(model.PalletNo.Trim()))
//                {
//                    _logger.LogWarning("Invalid pallet format: {Pallet}", model.PalletNo);
//                    return Json(new { success = false, message = "Format Pallet No tidak valid!" });
//                }

//                // ============ CEK/BUAT TRANSPORTATION UNIT ============
//                var tuCode = model.TransportationUnit.Trim().ToUpper();
//                var transportUnit = await _context.TransportationUnits
//                    .FirstOrDefaultAsync(t => t.Code == tuCode);

//                if (transportUnit == null)
//                {
//                    // TU belum ada, buat baru
//                    _logger.LogInformation("Creating new TU: {TU}", tuCode);
//                    transportUnit = new TransportationUnit
//                    {
//                        Code = tuCode,
//                        IsOpen = true,
//                        CreatedAt = DateTime.Now
//                    };
//                    _context.TransportationUnits.Add(transportUnit);
//                    await _context.SaveChangesAsync();
//                    _logger.LogInformation("TU created successfully with ID {Id}", transportUnit.Id);
//                }

//                // Cek apakah TU masih open
//                if (!transportUnit.IsOpen)
//                {
//                    _logger.LogWarning("TU {TU} is closed", tuCode);
//                    return Json(new { success = false, message = $"TU '{tuCode}' sedang Closed / tidak aktif." });
//                }

//                int tuId = transportUnit.Id;

//                // ============ CEK PALLET ============
//                var pallet = await _context.Pallets
//                    .FirstOrDefaultAsync(p => p.PalletNo == model.PalletNo && p.TransportationUnitId == tuId);

//                bool isNewPallet = pallet == null;

//                // Cek apakah pallet sudah ditutup
//                if (!isNewPallet && pallet!.Status == "Closed")
//                {
//                    _logger.LogWarning("Pallet {Pallet} sudah closed di TU {TuId}", model.PalletNo, tuId);
//                    return Json(new { success = false, message = $"Pallet {model.PalletNo} sudah ditutup!" });
//                }

//                // RULE: Satu TU hanya boleh punya 1 pallet open
//                if (isNewPallet)
//                {
//                    var hasOpenPalletInTU = await _context.Pallets
//                        .AnyAsync(p => p.TransportationUnitId == tuId && p.Status == "Open");

//                    if (hasOpenPalletInTU)
//                    {
//                        _logger.LogWarning("TU {TU} sudah ada open pallet, tidak boleh buat baru", tuCode);
//                        return Json(new
//                        {
//                            success = false,
//                            message = $"❌ Tidak boleh buat pallet baru!\n\nTU '{tuCode}' masih punya pallet yang OPEN.\nTutup dulu pallet yang open sebelum buat yang baru."
//                        });
//                    }
//                }

//                // ============ CEK DESTINATION ============
//                // Destination harus konsisten dalam 1 pallet
//                var firstRecordInThisPalletAndTU = await _context.LoadingRecords
//                    .Where(r => r.PalletNo == model.PalletNo && r.TransportationUnitId == tuId)
//                    .OrderBy(r => r.CheckOutTime)
//                    .FirstOrDefaultAsync();

//                if (firstRecordInThisPalletAndTU != null)
//                {
//                    // Sudah ada lot sebelumnya, destination harus sama
//                    if (!string.Equals(model.Destination.Trim(), firstRecordInThisPalletAndTU.Destination.Trim(), StringComparison.OrdinalIgnoreCase))
//                    {
//                        _logger.LogWarning("Destination mismatch di pallet {Pallet} TU {TuId}: Lama {Old} → Baru {New}",
//                            model.PalletNo, tuId, firstRecordInThisPalletAndTU.Destination, model.Destination);
//                        return Json(new { success = false, message = $"Destination tidak boleh diganti! Sudah tercatat di pallet ini: {firstRecordInThisPalletAndTU.Destination}" });
//                    }
//                }
//                else
//                {
//                    // Lot pertama di pallet ini, destination bebas
//                    _logger.LogInformation("Lot pertama di pallet {Pallet} TU {TuId} → destination bebas: {Dest}",
//                        model.PalletNo, tuId, model.Destination);
//                }

//                // ✅ CLEAN LOT NUMBER - Hapus prefix "1T" jika ada
//                string cleanedLotNo = model.LotNo.Trim().ToUpper();
//                if (cleanedLotNo.StartsWith("1T") && cleanedLotNo.Length > 2)
//                {
//                    cleanedLotNo = cleanedLotNo.Substring(2);
//                    _logger.LogInformation("Lot prefix '1T' removed: {Original} -> {Cleaned}", model.LotNo, cleanedLotNo);
//                }

//                // ✅✅✅ CEK DUPLIKAT LAPIS 1 - Dalam 1 pallet yang sama
//                var duplicateInPallet = await _context.LoadingRecords
//                    .AnyAsync(r => r.PalletNo == model.PalletNo
//                                   && r.TransportationUnitId == tuId
//                                   && r.LotNo == cleanedLotNo);

//                if (duplicateInPallet)
//                {
//                    _logger.LogWarning("Duplicate lot {Lot} in same pallet {Pallet} TU {TuId}",
//                        cleanedLotNo, model.PalletNo, tuId);

//                    return Json(new
//                    {
//                        success = false,
//                        message = $"❌ Lot '{cleanedLotNo}' sudah ada di pallet {model.PalletNo} ini!\n\n" +
//                                  $"Tidak boleh scan lot yang sama 2 kali dalam 1 pallet.\n\n" +
//                                  $"Silakan cek kembali nomor lot yang di-scan."
//                    });
//                }

//                // ✅✅✅ CEK DUPLIKAT LAPIS 2 - Dalam 1 TU tapi pallet berbeda
//                var duplicateInOtherPallet = await _context.LoadingRecords
//                    .Where(r => r.TransportationUnitId == tuId
//                                && r.LotNo == cleanedLotNo
//                                && r.PalletNo != model.PalletNo)
//                    .Select(r => new { r.PalletNo, r.CheckOutTime })
//                    .FirstOrDefaultAsync();

//                if (duplicateInOtherPallet != null)
//                {
//                    _logger.LogWarning("Duplicate lot {Lot} in TU {TuId}: Already exists in different pallet {ExistingPallet}",
//                        cleanedLotNo, tuId, duplicateInOtherPallet.PalletNo);

//                    return Json(new
//                    {
//                        success = false,
//                        message = $"❌ Lot '{cleanedLotNo}' sudah ada di pallet {duplicateInOtherPallet.PalletNo}!"
//                    });
//                }

//                // ============ BUAT PALLET BARU JIKA BELUM ADA ============
//                if (isNewPallet)
//                {
//                    _logger.LogInformation("Creating new pallet: {Pallet} untuk TU {TuId}", model.PalletNo, tuId);
//                    pallet = new Pallet
//                    {
//                        PalletNo = model.PalletNo,
//                        TransportationUnitId = tuId,
//                        Status = "Open",
//                        CreatedAt = DateTime.Now,
//                        CreatedByEmployeeId = employee.Id
//                    };
//                    _context.Pallets.Add(pallet);
//                    await _context.SaveChangesAsync();
//                    _logger.LogInformation("Pallet {Pallet} created successfully for TU {TuId}", model.PalletNo, tuId);
//                }

//                // ============ SIMPAN LOADING RECORD ============
//                _logger.LogInformation("Creating loading record for lot {Lot} di pallet {Pallet} TU {TuId}", cleanedLotNo, model.PalletNo, tuId);
//                var record = new LoadingRecord
//                {
//                    CheckOutTime = DateTime.Now,
//                    TransportationUnitId = tuId,
//                    BadgeNo = model.BadgeNo.Trim(),
//                    Destination = model.Destination.Trim(),
//                    PalletNo = model.PalletNo,
//                    LotNo = cleanedLotNo, // ✅ Simpan lot yang sudah di-clean
//                    QtyBox = model.QtyBox,
//                    EmployeeId = employee.Id,
//                    CreatedAt = DateTime.Now
//                };

//                _context.LoadingRecords.Add(record);
//                await _context.SaveChangesAsync();
//                _logger.LogInformation("✅ Loading record saved successfully for lot {Lot}", cleanedLotNo);

//                // ✅✅✅ HITUNG ULANG LOT COUNT SETELAH SAVE
//                var updatedLotCount = await _context.LoadingRecords
//                    .CountAsync(lr =>
//                        lr.PalletNo == model.PalletNo &&
//                        lr.TransportationUnitId == tuId
//                    );

//                var totalBoxes = await _context.LoadingRecords
//                    .Where(lr =>
//                        lr.PalletNo == model.PalletNo &&
//                        lr.TransportationUnitId == tuId
//                    )
//                    .SumAsync(lr => lr.QtyBox);

//                // Keep data untuk form berikutnya
//                TempData["KeepBadge"] = model.BadgeNo.Trim();
//                TempData["KeepDestination"] = model.Destination.Trim();
//                TempData["KeepPallet"] = model.PalletNo;
//                TempData["KeepTU"] = tuCode;

//                // ✅✅✅ RETURN dengan lot count updated
//                return Json(new
//                {
//                    success = true,
//                    palletNo = model.PalletNo,
//                    lotCount = updatedLotCount,
//                    totalBoxes = totalBoxes,
//                    message = $"✅ Lot {cleanedLotNo} berhasil ditambahkan! ({updatedLotCount} lot{(updatedLotCount > 1 ? "s" : "")}, {totalBoxes} box{(totalBoxes > 1 ? "es" : "")})"
//                });
//            }
//            catch (DbUpdateException dbEx)
//            {
//                var innerMsg = dbEx.InnerException?.Message ?? dbEx.Message;
//                _logger.LogError(dbEx, "DbUpdateException saat save: {Message}. Inner: {Inner}", dbEx.Message, innerMsg);
//                return Json(new { success = false, message = "Gagal menyimpan data: " + innerMsg });
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, "❌ UNHANDLED ERROR in QuickScan POST");
//                return Json(new { success = false, message = "Terjadi kesalahan sistem: " + ex.Message });
//            }
//        }

//        // ============================================================
//        // CHECK LOT IN TU - AJAX endpoint untuk validasi real-time
//        // ============================================================
//        [HttpGet]
//        public async Task<IActionResult> CheckLotInTU(string lotNo, string tuCode, string currentPalletNo)
//        {
//            try
//            {
//                if (string.IsNullOrWhiteSpace(lotNo) || string.IsNullOrWhiteSpace(tuCode))
//                {
//                    return Json(new { exists = false });
//                }

//                lotNo = lotNo.Trim().ToUpper();
//                tuCode = tuCode.Trim().ToUpper();
//                currentPalletNo = currentPalletNo?.Trim() ?? "";

//                // Cari TU
//                var tu = await _context.TransportationUnits
//                    .AsNoTracking()
//                    .FirstOrDefaultAsync(t => t.Code == tuCode);

//                if (tu == null)
//                {
//                    return Json(new { exists = false });
//                }

//                // Cek apakah lot sudah ada di TU ini (di pallet manapun kecuali pallet saat ini)
//                var existingLot = await _context.LoadingRecords
//                    .Where(lr => lr.TransportationUnitId == tu.Id
//                                 && lr.LotNo == lotNo
//                                 && lr.PalletNo != currentPalletNo)
//                    .Select(lr => lr.PalletNo)
//                    .FirstOrDefaultAsync();

//                if (existingLot != null)
//                {
//                    return Json(new { exists = true, existingPallet = existingLot });
//                }

//                return Json(new { exists = false });
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, "Error checking lot {LotNo} in TU {TuCode}", lotNo, tuCode);
//                return Json(new { exists = false }); // Fail-safe
//            }
//        }

//        // ============================================================
//        // GET NEXT PALLET FOR TU - AJAX endpoint untuk update dropdown pallet
//        // ============================================================
//        [HttpGet]
//        public async Task<IActionResult> GetNextPalletForTU(string tuCode)
//        {
//            try
//            {
//                if (string.IsNullOrWhiteSpace(tuCode))
//                {
//                    return Json(new { success = false, message = "TU code kosong" });
//                }

//                tuCode = tuCode.Trim().ToUpper();

//                // ✅ Cari TU berdasarkan code
//                var tu = await _context.TransportationUnits
//                    .AsNoTracking()
//                    .FirstOrDefaultAsync(t => t.Code == tuCode);

//                if (tu == null)
//                {
//                    _logger.LogWarning("TU {TuCode} tidak ditemukan di GetNextPalletForTU", tuCode);
//                    return Json(new
//                    {
//                        success = true,
//                        nextPallet = await _palletService.GetNextPalletNumber(tuCode),
//                        openPallets = new List<string>(),
//                        palletLotCounts = new Dictionary<string, int>()
//                    });
//                }

//                // ✅ Ambil open pallets untuk TU ini
//                var openPallets = await _context.Pallets
//                    .Where(p => p.TransportationUnitId == tu.Id && p.Status == "Open")
//                    .OrderByDescending(p => p.CreatedAt)
//                    .Select(p => p.PalletNo)
//                    .ToListAsync();

//                // ✅✅✅ PERBAIKAN KRUSIAL: Hitung lot count PER PALLET sesuai TU
//                var palletLotCounts = new Dictionary<string, int>();
//                if (openPallets.Any())
//                {
//                    foreach (var palletNo in openPallets)
//                    {
//                        var count = await _context.LoadingRecords
//                            .Where(lr => lr.PalletNo == palletNo && lr.TransportationUnitId == tu.Id)
//                            .CountAsync();
//                        palletLotCounts[palletNo] = count;
//                    }
//                }

//                string? nextPallet = null;
//                // Suggest next pallet number HANYA jika tidak ada pallet open
//                if (!openPallets.Any())
//                {
//                    nextPallet = await _palletService.GetNextPalletNumber(tuCode);
//                }

//                return Json(new
//                {
//                    success = true,
//                    nextPallet = nextPallet,
//                    openPallets = openPallets,
//                    palletLotCounts = palletLotCounts
//                });
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, "Error getting next pallet for TU {TuCode}", tuCode);
//                return Json(new { success = false, message = ex.Message });
//            }
//        }

//        // ============================================================
//        // GET PALLET LOTS - AJAX endpoint untuk load isi pallet
//        // ============================================================
//        [HttpGet]
//        public async Task<IActionResult> GetPalletLots(string palletNo, string? tuCode = null)
//        {
//            try
//            {
//                if (string.IsNullOrEmpty(palletNo))
//                {
//                    return Json(new
//                    {
//                        lots = new List<object>(),
//                        isClosed = false,
//                        destination = "",
//                        transportationUnit = ""
//                    });
//                }

//                palletNo = palletNo.Trim();
//                tuCode = tuCode?.Trim().ToUpper();

//                if (string.IsNullOrEmpty(tuCode))
//                {
//                    _logger.LogWarning("GetPalletLots dipanggil tanpa tuCode untuk pallet {PalletNo}", palletNo);
//                    return Json(new
//                    {
//                        lots = new List<object>(),
//                        isClosed = false,
//                        destination = "",
//                        transportationUnit = ""
//                    });
//                }

//                // Cari TU
//                var tu = await _context.TransportationUnits
//                    .AsNoTracking()
//                    .FirstOrDefaultAsync(t => t.Code == tuCode);

//                if (tu == null)
//                {
//                    _logger.LogWarning("TU {TuCode} tidak ditemukan saat load pallet {PalletNo}", tuCode, palletNo);
//                    return Json(new
//                    {
//                        lots = new List<object>(),
//                        isClosed = false,
//                        destination = "",
//                        transportationUnit = tuCode
//                    });
//                }

//                // Cari pallet
//                var pallet = await _context.Pallets
//                    .AsNoTracking()
//                    .FirstOrDefaultAsync(p =>
//                        p.PalletNo == palletNo &&
//                        p.TransportationUnitId == tu.Id);

//                if (pallet == null)
//                {
//                    _logger.LogInformation("Pallet {PalletNo} belum ada di TU {TuCode} → diperlakukan sebagai pallet baru", palletNo, tuCode);
//                    return Json(new
//                    {
//                        lots = new List<object>(),
//                        isClosed = false,
//                        destination = "",
//                        transportationUnit = tuCode,
//                        isNewPallet = true
//                    });
//                }

//                // Cek status pallet
//                if (pallet.Status == "Closed")
//                {
//                    return Json(new
//                    {
//                        lots = new List<object>(),
//                        isClosed = true,
//                        closedBy = pallet.ClosedBy ?? "Unknown",
//                        closedAt = pallet.ClosedAt?.ToString("dd/MM/yyyy HH:mm"),
//                        destination = "",
//                        transportationUnit = tuCode
//                    });
//                }

//                // ✅ PERBAIKAN: Ambil destination dari lot pertama SESUAI TU
//                var firstRecord = await _context.LoadingRecords
//                    .Where(lr => lr.PalletNo == palletNo && lr.TransportationUnitId == tu.Id)
//                    .OrderBy(lr => lr.CheckOutTime)
//                    .FirstOrDefaultAsync();

//                var destination = firstRecord?.Destination?.Trim() ?? "";

//                // ✅ PERBAIKAN: Load semua lot SESUAI TU
//                var lotsData = await (from lr in _context.LoadingRecords
//                                      join emp in _context.Employees on lr.EmployeeId equals emp.Id into empGroup
//                                      from emp in empGroup.DefaultIfEmpty()
//                                      where lr.PalletNo == palletNo && lr.TransportationUnitId == tu.Id
//                                      orderby lr.CheckOutTime ascending
//                                      select new
//                                      {
//                                          lr.CheckOutTime,
//                                          lr.BadgeNo,
//                                          lr.LotNo,
//                                          lr.QtyBox,
//                                          EmployeeFullName = emp != null ? emp.FullName : null,
//                                          EmployeeWindowsUserName = emp != null ? emp.WindowsUserName : null,
//                                          EmployeeBadgeNo = emp != null ? emp.BadgeNo : null
//                                      })
//                    .Take(200)
//                    .ToListAsync();

//                var lots = lotsData.Select(r => new
//                {
//                    checkOutTime = r.CheckOutTime.ToString("yyyy-MM-ddTHH:mm:ss"),
//                    badgeNo = r.BadgeNo ?? "",
//                    lotNo = r.LotNo ?? "",
//                    qtyBox = r.QtyBox,
//                    userName = GetUserDisplayName(r.EmployeeFullName, r.EmployeeWindowsUserName, r.EmployeeBadgeNo)
//                }).ToList();

//                return Json(new
//                {
//                    lots,
//                    isClosed = false,
//                    destination,
//                    transportationUnit = tuCode
//                });
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, "Error saat load lots untuk pallet {PalletNo} - TU {TuCode}", palletNo, tuCode);
//                return Json(new
//                {
//                    lots = new List<object>(),
//                    isClosed = false,
//                    error = true,
//                    message = ex.Message,
//                    destination = "",
//                    transportationUnit = tuCode ?? ""
//                });
//            }
//        }

//        // ============================================================
//        // HELPER - Format display name untuk user
//        // ============================================================
//        private string GetUserDisplayName(string? fullName, string? windowsUserName, string? badgeNo)
//        {
//            if (!string.IsNullOrEmpty(fullName)) return fullName.Trim();
//            if (!string.IsNullOrEmpty(windowsUserName))
//            {
//                var parts = windowsUserName.Split('\\');
//                return parts.Length > 1 ? parts[1].Trim() : windowsUserName.Trim();
//            }
//            if (!string.IsNullOrEmpty(badgeNo)) return badgeNo.Trim();
//            return "N/A";
//        }

//        // ============================================================
//        // CLOSE PALLET - Tutup pallet agar tidak bisa terima lot baru
//        // ============================================================
//        [AuthorizationHandlerAttribute]
//        [HttpPost]
//        [ValidateAntiForgeryToken]
//        public async Task<IActionResult> ClosePallet(string PalletNo)
//        {
//            var employee = HttpContext.Items["CurrentEmployee"] as Employees;
//            if (employee == null)
//            {
//                return Json(new { success = false, message = "Sesi user tidak valid. Silakan login ulang." });
//            }

//            if (string.IsNullOrEmpty(PalletNo))
//                return Json(new { success = false, message = "Pallet kosong" });

//            var pallet = await _context.Pallets.FindAsync(PalletNo);
//            if (pallet == null)
//                return Json(new { success = false, message = "Pallet tidak ditemukan" });

//            if (pallet.Status == "Closed")
//                return Json(new { success = false, message = "Sudah ditutup" });

//            // Cek apakah pallet ada isinya
//            var lotCount = await _context.LoadingRecords.CountAsync(r => r.PalletNo == PalletNo);
//            if (lotCount == 0)
//                return Json(new { success = false, message = "Tidak bisa tutup pallet kosong" });

//            // Format nama user yang menutup
//            string badge = !string.IsNullOrEmpty(employee.BadgeNo) ? employee.BadgeNo.Trim() : "";
//            string windowsName = !string.IsNullOrEmpty(employee.WindowsUserName)
//                ? employee.WindowsUserName.Split('\\').LastOrDefault() ?? "Unknown"
//                : "Unknown";
//            string name = !string.IsNullOrEmpty(employee.FullName) && employee.FullName.Trim() != windowsName
//                ? employee.FullName.Trim()
//                : windowsName;

//            string displayName = !string.IsNullOrEmpty(badge) ? $"{badge} - {name}" : name;

//            // Update status pallet
//            pallet.Status = "Closed";
//            pallet.ClosedBy = displayName;
//            pallet.ClosedByEmployeeId = employee.Id;
//            pallet.ClosedAt = DateTime.Now;

//            await _context.SaveChangesAsync();

//            // Clear TempData karena pallet sudah ditutup
//            TempData.Remove("KeepBadge");
//            TempData.Remove("KeepDestination");
//            TempData.Remove("KeepPallet");
//            TempData.Remove("KeepTU");

//            return Json(new
//            {
//                success = true,
//                message = $"Pallet {PalletNo} berhasil ditutup oleh {displayName}!",
//                redirectToIndex = true
//            });
//        }

//        // ============================================================
//        // UNCLOSE PALLET - Buka kembali pallet yang sudah ditutup
//        // (Hanya untuk Leader/Admin)
//        // ============================================================
//        [AuthorizationHandlerAttribute]
//        [HttpPost]
//        [ValidateAntiForgeryToken]
//        public async Task<IActionResult> UnclosePallet(string palletNo)
//        {
//            var employee = HttpContext.Items["CurrentEmployee"] as Employees;
//            if (employee == null)
//            {
//                _logger.LogError("CurrentEmployee is NULL in UnclosePallet");
//                return Json(new { success = false, message = "Sesi user tidak valid. Silakan login ulang." });
//            }

//            _logger.LogInformation("Unclose attempt by: {EmployeeName} ({BadgeNo}), IsAdmin: {IsAdmin}, IsSuperAdmin: {IsSuperAdmin}",
//                employee.FullName ?? "N/A", employee.BadgeNo, employee.IsAdmin, employee.IsSuperAdmin);

//            // Cek permission - hanya Leader atau Admin yang bisa
//            bool hasPermission = employee.IsSuperAdmin == true || employee.IsAdmin == true;

//            if (!hasPermission)
//            {
//                string currentRole = employee.IsSuperAdmin == true ? "Admin" :
//                                     employee.IsAdmin == true ? "Leader" :
//                                     "Operator";
//                return Json(new
//                {
//                    success = false,
//                    message = $"🚫 Akses Ditolak!\n\nHanya Leader atau Admin yang memiliki hak untuk membuka kembali pallet yang sudah ditutup.\n\nRole Anda: {currentRole}\nBadge: {employee.BadgeNo}"
//                });
//            }

//            try
//            {
//                if (string.IsNullOrWhiteSpace(palletNo))
//                    return Json(new { success = false, message = "Pallet No tidak boleh kosong!" });

//                var pallet = await _context.Pallets.FindAsync(palletNo);
//                if (pallet == null)
//                    return Json(new { success = false, message = "Pallet tidak ditemukan!" });

//                if (pallet.Status == "Open")
//                    return Json(new { success = false, message = "Pallet ini sudah dalam status Open!" });

//                string uncloserName = !string.IsNullOrEmpty(employee.FullName?.Trim())
//                    ? employee.FullName.Trim()
//                    : employee.WindowsUserName?.Split('\\').LastOrDefault()?.Trim() ?? "User";

//                string roleBadge = employee.IsSuperAdmin == true ? "Admin" : "Leader";

//                // Buka kembali pallet
//                pallet.Status = "Open";
//                pallet.ClosedBy = null;
//                pallet.ClosedByEmployeeId = null;
//                pallet.ClosedAt = null;

//                await _context.SaveChangesAsync();

//                _logger.LogWarning("✅ Pallet {PalletNo} UNCLOSED by {EmployeeName} ({BadgeNo}) - Role: {Role}",
//                    palletNo, uncloserName, employee.BadgeNo, roleBadge);

//                return Json(new
//                {
//                    success = true,
//                    message = $"✅ Pallet {palletNo} berhasil dibuka kembali oleh {uncloserName} ({roleBadge})!"
//                });
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, "❌ Error unclosing pallet {PalletNo}", palletNo);
//                return Json(new { success = false, message = "Terjadi kesalahan sistem: " + ex.Message });
//            }
//        }

//        // ============================================================
//        // DELETE LOT - Hapus lot dari pallet
//        // (Hanya untuk Admin)
//        // ============================================================
//        [AuthorizationHandlerAttribute]
//        [HttpPost]
//        [ValidateAntiForgeryToken]
//        public async Task<IActionResult> DeleteLot(int lotId)
//        {
//            var employee = HttpContext.Items["CurrentEmployee"] as Employees;
//            if (employee == null)
//            {
//                return Json(new { success = false, message = "Sesi user tidak valid. Silakan login ulang." });
//            }

//            // Hanya Admin yang bisa delete
//            if (employee.IsSuperAdmin != true)
//            {
//                string currentRole = employee.IsAdmin == true ? "Leader" : "Operator";
//                return Json(new
//                {
//                    success = false,
//                    message = $"🚫 Akses Ditolak!\n\nHanya Admin yang memiliki hak untuk menghapus lot.\n\nRole Anda: {currentRole}\nBadge: {employee.BadgeNo}\n\nSilakan hubungi Admin jika diperlukan."
//                });
//            }

//            try
//            {
//                var lot = await _context.LoadingRecords
//                    .Include(l => l.Employee)
//                    .FirstOrDefaultAsync(l => l.Id == lotId);

//                if (lot == null)
//                    return Json(new { success = false, message = "Lot tidak ditemukan." });

//                // Tidak bisa delete dari pallet yang sudah closed
//                var pallet = await _context.Pallets.FindAsync(lot.PalletNo);
//                if (pallet?.Status == "Closed")
//                    return Json(new { success = false, message = "Tidak dapat menghapus lot dari pallet yang sudah ditutup." });

//                var palletNo = lot.PalletNo;
//                var lotNo = lot.LotNo;

//                string deleterName = !string.IsNullOrEmpty(employee.FullName?.Trim())
//                    ? employee.FullName.Trim()
//                    : employee.WindowsUserName?.Split('\\').LastOrDefault()?.Trim() ?? "User";

//                _context.LoadingRecords.Remove(lot);
//                await _context.SaveChangesAsync();

//                _logger.LogWarning("🗑️ Lot {LotNo} deleted from Pallet {PalletNo} by ADMIN {EmployeeName} ({BadgeNo})",
//                    lotNo, palletNo, deleterName, employee.BadgeNo);

//                return Json(new
//                {
//                    success = true,
//                    message = $"✅ Lot \"{lotNo}\" berhasil dihapus dari pallet {palletNo} oleh Admin {deleterName}."
//                });
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, "Error deleting lot {LotId} by employee {EmployeeId}", lotId, employee?.Id);
//                return Json(new { success = false, message = "Terjadi kesalahan sistem. Silakan coba lagi nanti." });
//            }
//        }

//        // ============================================================
//        // EDIT LOT - Edit lot yang sudah ada
//        // ============================================================
//        [AuthorizationHandlerAttribute]
//        [HttpPost]
//        [ValidateAntiForgeryToken]
//        public async Task<IActionResult> EditLot(int lotId, string newLotNo, string newDestination, int newQtyBox = 1)
//        {
//            var employee = HttpContext.Items["CurrentEmployee"] as Employees;

//            try
//            {
//                // Validasi input
//                if (string.IsNullOrWhiteSpace(newLotNo))
//                    return Json(new { success = false, message = "Lot No tidak boleh kosong!" });

//                if (newQtyBox < 1)
//                    return Json(new { success = false, message = "Qty Box minimal 1!" });

//                var lot = await _context.LoadingRecords
//                    .Include(l => l.Employee)
//                    .FirstOrDefaultAsync(l => l.Id == lotId);

//                if (lot == null)
//                    return Json(new { success = false, message = "Lot tidak ditemukan" });

//                // Tidak bisa edit lot dari pallet yang sudah closed
//                var pallet = await _context.Pallets.FindAsync(lot.PalletNo);
//                if (pallet?.Status == "Closed")
//                    return Json(new { success = false, message = "Tidak bisa edit lot dari pallet yang sudah ditutup!" });

//                // Destination tidak boleh diganti
//                if (!string.IsNullOrEmpty(newDestination) &&
//                    !string.Equals(newDestination.Trim(), lot.Destination.Trim(), StringComparison.OrdinalIgnoreCase))
//                {
//                    return Json(new { success = false, message = $"Destination tidak boleh diganti! Tujuan tetap: {lot.Destination}" });
//                }

//                // ✅✅✅ CEK DUPLIKAT LAPIS 1 - Dalam 1 pallet yang sama (kecuali lot yang sedang di-edit)
//                var duplicateInSamePallet = await _context.LoadingRecords
//                    .AnyAsync(r => r.PalletNo == lot.PalletNo
//                                   && r.TransportationUnitId == lot.TransportationUnitId
//                                   && r.LotNo == newLotNo.Trim()
//                                   && r.Id != lotId);

//                if (duplicateInSamePallet)
//                {
//                    return Json(new
//                    {
//                        success = false,
//                        message = $"❌ Lot '{newLotNo}' sudah ada di pallet {lot.PalletNo} ini!"
//                    });
//                }

//                // ✅✅✅ CEK DUPLIKAT LAPIS 2 - Dalam 1 TU tapi pallet berbeda (kecuali lot yang sedang di-edit)
//                var duplicateInOtherPallet = await _context.LoadingRecords
//                    .Where(r => r.TransportationUnitId == lot.TransportationUnitId
//                                && r.LotNo == newLotNo.Trim()
//                                && r.PalletNo != lot.PalletNo
//                                && r.Id != lotId)
//                    .Select(r => r.PalletNo)
//                    .FirstOrDefaultAsync();

//                if (duplicateInOtherPallet != null)
//                {
//                    return Json(new
//                    {
//                        success = false,
//                        message = $"❌ Lot '{newLotNo}' sudah ada di pallet {duplicateInOtherPallet}!"
//                    });
//                }

//                // Update lot
//                lot.LotNo = newLotNo.Trim();
//                lot.QtyBox = newQtyBox;
//                lot.BadgeNo = employee?.BadgeNo?.Trim() ?? "";
//                lot.EmployeeId = employee!.Id;

//                await _context.SaveChangesAsync();

//                return Json(new { success = true, message = "Lot berhasil diupdate!" });
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, "Error editing lot");
//                return Json(new { success = false, message = "Error: " + ex.Message });
//            }
//        }
//    }
//}

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShippingPalletSystem.Data;
using ShippingPalletSystem.Models;
using ShippingPalletSystem.Security;
using ShippingPalletSystem.Services;
using ShippingPalletSystem.ViewModels;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace ShippingPalletSystem.Controllers
{
    public class LoadingController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IPalletService _palletService;
        private readonly ILogger<LoadingController> _logger;

        public LoadingController(ApplicationDbContext context, IPalletService palletService, ILogger<LoadingController> logger)
        {
            _context = context;
            _palletService = palletService;
            _logger = logger;
        }

        // ============================================================
        // INDEX - Menampilkan daftar pallet dengan filter dan pagination
        // ============================================================
        public async Task<IActionResult> Index(DateTime? fromDate, DateTime? toDate, string? searchTerm, string? status, int page = 1)
        {
            // Start dengan query pallet dengan TU
            var query = _context.Pallets
                .Include(p => p.TransportationUnit)
                .AsQueryable();

            // ============ FILTER TANGGAL ============
            if (fromDate.HasValue)
            {
                var startDate = fromDate.Value.Date;
                query = query.Where(p => p.CreatedAt >= startDate);
            }

            if (toDate.HasValue)
            {
                var endDate = toDate.Value.Date.AddDays(1).AddTicks(-1);
                query = query.Where(p => p.CreatedAt <= endDate);
            }

            // ============ FILTER SEARCH ============
            if (!string.IsNullOrEmpty(searchTerm))
            {
                var normalizedSearch = searchTerm.Trim();
                var matchingPalletNos = await _context.LoadingRecords
                    .Where(lr =>
                        lr.Destination.Contains(normalizedSearch) ||
                        (lr.TransportationUnit != null && lr.TransportationUnit.Code.Contains(normalizedSearch)))
                    .Select(lr => lr.PalletNo)
                    .Distinct()
                    .ToListAsync();

                query = query.Where(p =>
                    p.PalletNo.Contains(normalizedSearch) ||
                    matchingPalletNos.Contains(p.PalletNo) ||
                    (p.TransportationUnit != null && p.TransportationUnit.Code.Contains(normalizedSearch)));
            }

            // ============ FILTER STATUS ============
            if (!string.IsNullOrEmpty(status))
            {
                if (status.Equals("Open", StringComparison.OrdinalIgnoreCase))
                {
                    query = query.Where(p => p.Status == "Open");
                }
                else if (status.Equals("Closed", StringComparison.OrdinalIgnoreCase))
                {
                    query = query.Where(p => p.Status == "Closed");
                }
            }

            // ============ PAGINATION ============
            const int pageSize = 15;
            var totalRecords = await query.CountAsync();
            var pallets = await query
                .OrderByDescending(p => p.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            // ============ LOAD DATA TAMBAHAN ============
            var palletNos = pallets.Select(p => p.PalletNo).ToList();
            Dictionary<string, int> lotCounts;
            Dictionary<string, string> destinations;
            Dictionary<string, int> totalBoxes;

            if (palletNos.Any())
            {
                lotCounts = new Dictionary<string, int>();
                destinations = new Dictionary<string, string>();
                totalBoxes = new Dictionary<string, int>();

                foreach (var pallet in pallets)
                {
                    var records = await _context.LoadingRecords
                        .Where(lr => lr.PalletNo == pallet.PalletNo && lr.TransportationUnitId == pallet.TransportationUnitId)
                        .OrderBy(lr => lr.CheckOutTime)
                        .ToListAsync();

                    lotCounts[pallet.PalletNo] = records.Count;
                    destinations[pallet.PalletNo] = records.FirstOrDefault()?.Destination?.Trim() ?? "-";
                    totalBoxes[pallet.PalletNo] = records.Sum(r => r.QtyBox);
                }
            }
            else
            {
                lotCounts = new Dictionary<string, int>();
                destinations = new Dictionary<string, string>();
                totalBoxes = new Dictionary<string, int>();
            }

            var transportationUnits = pallets.ToDictionary(
                p => p.PalletNo,
                p => p.TransportationUnit?.Code?.Trim().ToUpper() ?? "-"
            );

            // ============ VIEW MODEL ============
            var vm = new LoadingListViewModel
            {
                FromDate = fromDate,
                ToDate = toDate,
                SearchTerm = searchTerm,
                StatusFilter = status,
                Pallets = pallets,
                TotalRecords = totalRecords,
                CurrentPage = page,
                PageSize = pageSize,
                PalletLotCounts = lotCounts,
                PalletDestinations = destinations,
                PalletTotalBoxes = totalBoxes,
                PalletTransportationUnits = transportationUnits
            };

            return View(vm);
        }

        // ============================================================
        // DETAIL - Menampilkan detail isi pallet
        // ============================================================
        [AuthorizationHandlerAttribute]
        [HttpGet]
        public async Task<IActionResult> Detail(string palletNo)
        {
            if (string.IsNullOrEmpty(palletNo)) return NotFound();

            var pallet = await _context.Pallets
                .Include(p => p.LoadingRecords)
                .ThenInclude(lr => lr.Employee)
                .FirstOrDefaultAsync(p => p.PalletNo == palletNo);

            if (pallet == null) return NotFound();

            var employee = HttpContext.Items["CurrentEmployee"] as Employees;

            var transportationUnit = await _context.LoadingRecords
                .Where(lr => lr.PalletNo == palletNo && lr.TransportationUnit != null)
                .Select(lr => lr.TransportationUnit!.Code.Trim().ToUpper())
                .FirstOrDefaultAsync() ?? "-";

            var vm = new PalletDetailViewModel
            {
                PalletNo = pallet.PalletNo,
                Status = pallet.Status ?? "Unknown",
                CreatedAt = pallet.CreatedAt,
                ClosedBy = pallet.ClosedBy,
                ClosedAt = pallet.ClosedAt,
                Notes = pallet.Notes,
                LotEntries = pallet.LoadingRecords.OrderByDescending(x => x.CheckOutTime).ToList(),
                CurrentEmployeeId = employee?.Id ?? 0,
                TransportationUnit = transportationUnit
            };

            return View(vm);
        }

        // ============================================================
        // QUICK SCAN GET - Form untuk scan loading
        // ============================================================
        [AuthorizationHandlerAttribute]
        public async Task<IActionResult> QuickScan(string? palletNo = null)
        {
            var employee = HttpContext.Items["CurrentEmployee"] as Employees;
            var vm = new QuickScanViewModel();

            ViewBag.OpenTUs = await _context.TransportationUnits
                .Where(t => t.IsOpen)
                .OrderByDescending(t => t.CreatedAt)
                .ToListAsync();

            // ✅ PERBAIKAN: Fresh start jika tidak ada palletNo
            if (string.IsNullOrEmpty(palletNo))
            {
                TempData.Remove("KeepBadge");
                TempData.Remove("KeepDestination");
                TempData.Remove("KeepPallet");
                TempData.Remove("KeepTU");

                vm.BadgeNo = string.Empty;
                vm.Destination = string.Empty;
                vm.TransportationUnit = string.Empty;
                vm.PalletNo = string.Empty;
                vm.QtyBox = 0;
                vm.OpenPallets = new List<string>();
                vm.PalletLotCounts = new Dictionary<string, int>();
                vm.SuggestedNextPallet = null;

                return View(vm);
            }

            var pallet = await _context.Pallets
                .Include(p => p.TransportationUnit)
                .FirstOrDefaultAsync(p => p.PalletNo == palletNo);

            if (pallet != null && pallet.Status == "Open")
            {
                var firstLot = await _context.LoadingRecords
                    .Where(r => r.PalletNo == palletNo && r.TransportationUnitId == pallet.TransportationUnitId)
                    .OrderBy(r => r.CheckOutTime)
                    .FirstOrDefaultAsync();

                vm.PalletNo = palletNo;
                vm.TransportationUnit = pallet.TransportationUnit?.Code?.Trim().ToUpper() ?? string.Empty;
                vm.Destination = firstLot?.Destination?.Trim().ToUpper() ?? string.Empty; // ✅ UPPERCASE
                vm.BadgeNo = string.Empty;
                vm.QtyBox = 0;

                if (!string.IsNullOrWhiteSpace(vm.TransportationUnit))
                {
                    var tuId = pallet.TransportationUnitId;
                    vm.OpenPallets = await _context.Pallets
                        .Where(p => p.TransportationUnitId == tuId && p.Status == "Open")
                        .OrderByDescending(p => p.CreatedAt)
                        .Select(p => p.PalletNo)
                        .ToListAsync();

                    vm.PalletLotCounts = new Dictionary<string, int>();
                    foreach (var openPallet in vm.OpenPallets)
                    {
                        var count = await _context.LoadingRecords
                            .CountAsync(lr => lr.PalletNo == openPallet && lr.TransportationUnitId == tuId);
                        vm.PalletLotCounts[openPallet] = count;
                    }

                    vm.SuggestedNextPallet = null;
                }

                TempData["KeepPallet"] = palletNo;
                TempData["KeepTU"] = vm.TransportationUnit;
                TempData["KeepDestination"] = vm.Destination;
                TempData.Remove("KeepBadge");
            }
            else if (pallet?.Status == "Closed")
            {
                TempData["Error"] = $"Pallet {palletNo} sudah ditutup!";
                return RedirectToAction("Index");
            }
            else
            {
                TempData["Error"] = $"Pallet {palletNo} tidak ditemukan!";
                return RedirectToAction("Index");
            }

            TempData.Keep();
            return View(vm);
        }

        // ============================================================
        // QUICK SCAN POST - Submit lot baru ke pallet
        // ============================================================
        [AuthorizationHandlerAttribute]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> QuickScan(QuickScanViewModel model)
        {
            var employee = HttpContext.Items["CurrentEmployee"] as Employees;

            try
            {
                _logger.LogInformation("=== QuickScan POST Started ===");
                _logger.LogInformation("Model Data: TU={TU}, Badge={Badge}, Pallet={Pallet}, Destination={Dest}, Lot={Lot}, QtyBox={Qty}",
                    model.TransportationUnit, model.BadgeNo, model.PalletNo, model.Destination, model.LotNo, model.QtyBox);

                // ============ VALIDASI MODEL ============
                if (!ModelState.IsValid)
                {
                    var errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage);
                    _logger.LogWarning("ModelState Invalid: {Errors}", string.Join("; ", errors));
                    return Json(new { success = false, message = "Data tidak valid: " + string.Join("; ", errors) });
                }

                // ============ VALIDASI EMPLOYEE ============
                if (employee == null)
                {
                    _logger.LogError("Employee is NULL from HttpContext");
                    return Json(new { success = false, message = "Sesi user tidak valid. Silakan login ulang." });
                }

                // ============ VALIDASI BADGE ============
                if (employee.BadgeNo != model.BadgeNo.Trim())
                {
                    _logger.LogWarning("Badge mismatch: Employee={EmpBadge}, Input={InputBadge}", employee.BadgeNo, model.BadgeNo);
                    return Json(new { success = false, message = "Badge tidak cocok dengan akun Anda!" });
                }

                // ============ VALIDASI TU ============
                if (string.IsNullOrWhiteSpace(model.TransportationUnit))
                {
                    _logger.LogWarning("TU is empty");
                    return Json(new { success = false, message = "Transportation Unit wajib diisi!" });
                }

                // ✅ VALIDASI QTY BOX
                if (model.QtyBox <= 0)
                {
                    _logger.LogWarning("QtyBox is zero or negative: {QtyBox}", model.QtyBox);
                    return Json(new { success = false, message = "❌ Qty Box harus lebih dari 0!" });
                }

                // ============ VALIDASI FORMAT PALLET ============
                if (!_palletService.IsValidPalletNumber(model.PalletNo.Trim()))
                {
                    _logger.LogWarning("Invalid pallet format: {Pallet}", model.PalletNo);
                    return Json(new { success = false, message = "Format Pallet No tidak valid!" });
                }

                // ============ CEK/BUAT TRANSPORTATION UNIT ============
                var tuCode = model.TransportationUnit.Trim().ToUpper();
                var transportUnit = await _context.TransportationUnits
                    .FirstOrDefaultAsync(t => t.Code == tuCode);

                if (transportUnit == null)
                {
                    _logger.LogInformation("Creating new TU: {TU}", tuCode);
                    transportUnit = new TransportationUnit
                    {
                        Code = tuCode,
                        IsOpen = true,
                        CreatedAt = DateTime.Now
                    };
                    _context.TransportationUnits.Add(transportUnit);
                    await _context.SaveChangesAsync();
                    _logger.LogInformation("TU created successfully with ID {Id}", transportUnit.Id);
                }

                if (!transportUnit.IsOpen)
                {
                    _logger.LogWarning("TU {TU} is closed", tuCode);
                    return Json(new { success = false, message = $"TU '{tuCode}' sedang Closed / tidak aktif." });
                }

                int tuId = transportUnit.Id;

                // ============ CEK PALLET ============
                var pallet = await _context.Pallets
                    .FirstOrDefaultAsync(p => p.PalletNo == model.PalletNo && p.TransportationUnitId == tuId);

                bool isNewPallet = pallet == null;

                if (!isNewPallet && pallet!.Status == "Closed")
                {
                    _logger.LogWarning("Pallet {Pallet} sudah closed di TU {TuId}", model.PalletNo, tuId);
                    return Json(new { success = false, message = $"Pallet {model.PalletNo} sudah ditutup!" });
                }

                // RULE: Satu TU hanya boleh punya 1 pallet open
                if (isNewPallet)
                {
                    var hasOpenPalletInTU = await _context.Pallets
                        .AnyAsync(p => p.TransportationUnitId == tuId && p.Status == "Open");

                    if (hasOpenPalletInTU)
                    {
                        _logger.LogWarning("TU {TU} sudah ada open pallet, tidak boleh buat baru", tuCode);
                        return Json(new
                        {
                            success = false,
                            message = $"❌ Tidak boleh buat pallet baru!\n\nTU '{tuCode}' masih punya pallet yang OPEN.\nTutup dulu pallet yang open sebelum buat yang baru."
                        });
                    }
                }

                // ============ CEK & NORMALIZE DESTINATION ============
                // ✅ PERBAIKAN: Destination selalu di-uppercase untuk konsistensi
                string normalizedDestination = model.Destination.Trim().ToUpper();

                var firstRecordInThisPalletAndTU = await _context.LoadingRecords
                    .Where(r => r.PalletNo == model.PalletNo && r.TransportationUnitId == tuId)
                    .OrderBy(r => r.CheckOutTime)
                    .FirstOrDefaultAsync();

                if (firstRecordInThisPalletAndTU != null)
                {
                    // Sudah ada lot sebelumnya, destination harus sama
                    string existingDestination = firstRecordInThisPalletAndTU.Destination.Trim().ToUpper();
                    if (normalizedDestination != existingDestination)
                    {
                        _logger.LogWarning("Destination mismatch di pallet {Pallet} TU {TuId}: Lama {Old} → Baru {New}",
                            model.PalletNo, tuId, existingDestination, normalizedDestination);
                        return Json(new { success = false, message = $"❌ Destination tidak boleh diganti!\n\nSudah tercatat di pallet ini: {existingDestination}" });
                    }
                }
                else
                {
                    // Lot pertama di pallet ini, destination bebas (dalam uppercase)
                    _logger.LogInformation("Lot pertama di pallet {Pallet} TU {TuId} → destination: {Dest}",
                        model.PalletNo, tuId, normalizedDestination);
                }

                // ✅ CLEAN LOT NUMBER - Hapus prefix "1T" jika ada
                string cleanedLotNo = model.LotNo.Trim().ToUpper();
                if (cleanedLotNo.StartsWith("1T") && cleanedLotNo.Length > 2)
                {
                    cleanedLotNo = cleanedLotNo.Substring(2);
                    _logger.LogInformation("Lot prefix '1T' removed: {Original} -> {Cleaned}", model.LotNo, cleanedLotNo);
                }

                // ✅ CEK DUPLIKAT LAPIS 1 - Dalam 1 pallet yang sama
                var duplicateInPallet = await _context.LoadingRecords
                    .AnyAsync(r => r.PalletNo == model.PalletNo
                                   && r.TransportationUnitId == tuId
                                   && r.LotNo == cleanedLotNo);

                if (duplicateInPallet)
                {
                    _logger.LogWarning("Duplicate lot {Lot} in same pallet {Pallet} TU {TuId}",
                        cleanedLotNo, model.PalletNo, tuId);
                    return Json(new
                    {
                        success = false,
                        message = $"❌ Lot '{cleanedLotNo}' sudah ada di pallet {model.PalletNo} ini!\n\n" +
                                  $"Tidak boleh scan lot yang sama 2 kali dalam 1 pallet.\n\n" +
                                  $"Silakan cek kembali nomor lot yang di-scan."
                    });
                }

                // ✅ CEK DUPLIKAT LAPIS 2 - Dalam 1 TU tapi pallet berbeda
                var duplicateInOtherPallet = await _context.LoadingRecords
                    .Where(r => r.TransportationUnitId == tuId
                                && r.LotNo == cleanedLotNo
                                && r.PalletNo != model.PalletNo)
                    .Select(r => new { r.PalletNo, r.CheckOutTime })
                    .FirstOrDefaultAsync();

                if (duplicateInOtherPallet != null)
                {
                    _logger.LogWarning("Duplicate lot {Lot} in TU {TuId}: Already exists in different pallet {ExistingPallet}",
                        cleanedLotNo, tuId, duplicateInOtherPallet.PalletNo);
                    return Json(new
                    {
                        success = false,
                        message = $"❌ Lot '{cleanedLotNo}' sudah ada di pallet {duplicateInOtherPallet.PalletNo}!"
                    });
                }

                // ============ BUAT PALLET BARU JIKA BELUM ADA ============
                if (isNewPallet)
                {
                    _logger.LogInformation("Creating new pallet: {Pallet} untuk TU {TuId}", model.PalletNo, tuId);
                    pallet = new Pallet
                    {
                        PalletNo = model.PalletNo,
                        TransportationUnitId = tuId,
                        Status = "Open",
                        CreatedAt = DateTime.Now,
                        CreatedByEmployeeId = employee.Id
                    };
                    _context.Pallets.Add(pallet);
                    await _context.SaveChangesAsync();
                    _logger.LogInformation("Pallet {Pallet} created successfully for TU {TuId}", model.PalletNo, tuId);
                }

                // ============ SIMPAN LOADING RECORD ============
                _logger.LogInformation("Creating loading record for lot {Lot} di pallet {Pallet} TU {TuId}", cleanedLotNo, model.PalletNo, tuId);
                var record = new LoadingRecord
                {
                    CheckOutTime = DateTime.Now,
                    TransportationUnitId = tuId,
                    BadgeNo = model.BadgeNo.Trim(),
                    Destination = normalizedDestination, // ✅ Gunakan yang sudah di-uppercase
                    PalletNo = model.PalletNo,
                    LotNo = cleanedLotNo,
                    QtyBox = model.QtyBox,
                    EmployeeId = employee.Id,
                    CreatedAt = DateTime.Now
                };

                _context.LoadingRecords.Add(record);
                await _context.SaveChangesAsync();
                _logger.LogInformation("✅ Loading record saved successfully for lot {Lot}", cleanedLotNo);

                // ✅ HITUNG ULANG LOT COUNT SETELAH SAVE
                var updatedLotCount = await _context.LoadingRecords
                    .CountAsync(lr =>
                        lr.PalletNo == model.PalletNo &&
                        lr.TransportationUnitId == tuId
                    );

                var totalBoxes = await _context.LoadingRecords
                    .Where(lr =>
                        lr.PalletNo == model.PalletNo &&
                        lr.TransportationUnitId == tuId
                    )
                    .SumAsync(lr => lr.QtyBox);

                // Keep data untuk form berikutnya
                TempData["KeepBadge"] = model.BadgeNo.Trim();
                TempData["KeepDestination"] = normalizedDestination; // ✅ Simpan yang uppercase
                TempData["KeepPallet"] = model.PalletNo;
                TempData["KeepTU"] = tuCode;

                return Json(new
                {
                    success = true,
                    palletNo = model.PalletNo,
                    lotCount = updatedLotCount,
                    totalBoxes = totalBoxes,
                    message = $"✅ Lot {cleanedLotNo} berhasil ditambahkan! ({updatedLotCount} lot{(updatedLotCount > 1 ? "s" : "")}, {totalBoxes} box{(totalBoxes > 1 ? "es" : "")})"
                });
            }
            catch (DbUpdateException dbEx)
            {
                var innerMsg = dbEx.InnerException?.Message ?? dbEx.Message;
                _logger.LogError(dbEx, "DbUpdateException saat save: {Message}. Inner: {Inner}", dbEx.Message, innerMsg);
                return Json(new { success = false, message = "Gagal menyimpan data: " + innerMsg });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ UNHANDLED ERROR in QuickScan POST");
                return Json(new { success = false, message = "Terjadi kesalahan sistem: " + ex.Message });
            }
        }

        // ============================================================
        // CHECK LOT IN TU - AJAX endpoint untuk validasi real-time
        // ============================================================
        [HttpGet]
        public async Task<IActionResult> CheckLotInTU(string lotNo, string tuCode, string currentPalletNo)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(lotNo) || string.IsNullOrWhiteSpace(tuCode))
                {
                    return Json(new { exists = false });
                }

                lotNo = lotNo.Trim().ToUpper();
                tuCode = tuCode.Trim().ToUpper();
                currentPalletNo = currentPalletNo?.Trim() ?? "";

                var tu = await _context.TransportationUnits
                    .AsNoTracking()
                    .FirstOrDefaultAsync(t => t.Code == tuCode);

                if (tu == null)
                {
                    return Json(new { exists = false });
                }

                var existingLot = await _context.LoadingRecords
                    .Where(lr => lr.TransportationUnitId == tu.Id
                                 && lr.LotNo == lotNo
                                 && lr.PalletNo != currentPalletNo)
                    .Select(lr => lr.PalletNo)
                    .FirstOrDefaultAsync();

                if (existingLot != null)
                {
                    return Json(new { exists = true, existingPallet = existingLot });
                }

                return Json(new { exists = false });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking lot {LotNo} in TU {TuCode}", lotNo, tuCode);
                return Json(new { exists = false });
            }
        }

        // ============================================================
        // GET NEXT PALLET FOR TU - AJAX endpoint untuk update dropdown pallet
        // ============================================================
        [HttpGet]
        public async Task<IActionResult> GetNextPalletForTU(string tuCode)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(tuCode))
                {
                    return Json(new { success = false, message = "TU code kosong" });
                }

                tuCode = tuCode.Trim().ToUpper();

                var tu = await _context.TransportationUnits
                    .AsNoTracking()
                    .FirstOrDefaultAsync(t => t.Code == tuCode);

                if (tu == null)
                {
                    _logger.LogWarning("TU {TuCode} tidak ditemukan di GetNextPalletForTU", tuCode);
                    return Json(new
                    {
                        success = true,
                        nextPallet = await _palletService.GetNextPalletNumber(tuCode),
                        openPallets = new List<string>(),
                        palletLotCounts = new Dictionary<string, int>()
                    });
                }

                var openPallets = await _context.Pallets
                    .Where(p => p.TransportationUnitId == tu.Id && p.Status == "Open")
                    .OrderByDescending(p => p.CreatedAt)
                    .Select(p => p.PalletNo)
                    .ToListAsync();

                var palletLotCounts = new Dictionary<string, int>();
                if (openPallets.Any())
                {
                    foreach (var palletNo in openPallets)
                    {
                        var count = await _context.LoadingRecords
                            .Where(lr => lr.PalletNo == palletNo && lr.TransportationUnitId == tu.Id)
                            .CountAsync();
                        palletLotCounts[palletNo] = count;
                    }
                }

                string? nextPallet = null;
                if (!openPallets.Any())
                {
                    nextPallet = await _palletService.GetNextPalletNumber(tuCode);
                }

                return Json(new
                {
                    success = true,
                    nextPallet = nextPallet,
                    openPallets = openPallets,
                    palletLotCounts = palletLotCounts
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting next pallet for TU {TuCode}", tuCode);
                return Json(new { success = false, message = ex.Message });
            }
        }

        // ============================================================
        // GET PALLET LOTS - AJAX endpoint untuk load isi pallet
        // ============================================================
        [HttpGet]
        public async Task<IActionResult> GetPalletLots(string palletNo, string? tuCode = null)
        {
            try
            {
                if (string.IsNullOrEmpty(palletNo))
                {
                    return Json(new
                    {
                        lots = new List<object>(),
                        isClosed = false,
                        destination = "",
                        transportationUnit = ""
                    });
                }

                palletNo = palletNo.Trim();
                tuCode = tuCode?.Trim().ToUpper();

                if (string.IsNullOrEmpty(tuCode))
                {
                    _logger.LogWarning("GetPalletLots dipanggil tanpa tuCode untuk pallet {PalletNo}", palletNo);
                    return Json(new
                    {
                        lots = new List<object>(),
                        isClosed = false,
                        destination = "",
                        transportationUnit = ""
                    });
                }

                var tu = await _context.TransportationUnits
                    .AsNoTracking()
                    .FirstOrDefaultAsync(t => t.Code == tuCode);

                if (tu == null)
                {
                    _logger.LogWarning("TU {TuCode} tidak ditemukan saat load pallet {PalletNo}", tuCode, palletNo);
                    return Json(new
                    {
                        lots = new List<object>(),
                        isClosed = false,
                        destination = "",
                        transportationUnit = tuCode
                    });
                }

                var pallet = await _context.Pallets
                    .AsNoTracking()
                    .FirstOrDefaultAsync(p =>
                        p.PalletNo == palletNo &&
                        p.TransportationUnitId == tu.Id);

                if (pallet == null)
                {
                    _logger.LogInformation("Pallet {PalletNo} belum ada di TU {TuCode} → diperlakukan sebagai pallet baru", palletNo, tuCode);
                    return Json(new
                    {
                        lots = new List<object>(),
                        isClosed = false,
                        destination = "",
                        transportationUnit = tuCode,
                        isNewPallet = true
                    });
                }

                if (pallet.Status == "Closed")
                {
                    return Json(new
                    {
                        lots = new List<object>(),
                        isClosed = true,
                        closedBy = pallet.ClosedBy ?? "Unknown",
                        closedAt = pallet.ClosedAt?.ToString("dd/MM/yyyy HH:mm"),
                        destination = "",
                        transportationUnit = tuCode
                    });
                }

                var firstRecord = await _context.LoadingRecords
                    .Where(lr => lr.PalletNo == palletNo && lr.TransportationUnitId == tu.Id)
                    .OrderBy(lr => lr.CheckOutTime)
                    .FirstOrDefaultAsync();

                var destination = firstRecord?.Destination?.Trim() ?? "";

                var lotsData = await (from lr in _context.LoadingRecords
                                      join emp in _context.Employees on lr.EmployeeId equals emp.Id into empGroup
                                      from emp in empGroup.DefaultIfEmpty()
                                      where lr.PalletNo == palletNo && lr.TransportationUnitId == tu.Id
                                      orderby lr.CheckOutTime ascending
                                      select new
                                      {
                                          lr.CheckOutTime,
                                          lr.BadgeNo,
                                          lr.LotNo,
                                          lr.QtyBox,
                                          EmployeeFullName = emp != null ? emp.FullName : null,
                                          EmployeeWindowsUserName = emp != null ? emp.WindowsUserName : null,
                                          EmployeeBadgeNo = emp != null ? emp.BadgeNo : null
                                      })
                    .Take(200)
                    .ToListAsync();

                var lots = lotsData.Select(r => new
                {
                    checkOutTime = r.CheckOutTime.ToString("yyyy-MM-ddTHH:mm:ss"),
                    badgeNo = r.BadgeNo ?? "",
                    lotNo = r.LotNo ?? "",
                    qtyBox = r.QtyBox,
                    userName = GetUserDisplayName(r.EmployeeFullName, r.EmployeeWindowsUserName, r.EmployeeBadgeNo)
                }).ToList();

                return Json(new
                {
                    lots,
                    isClosed = false,
                    destination,
                    transportationUnit = tuCode
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error saat load lots untuk pallet {PalletNo} - TU {TuCode}", palletNo, tuCode);
                return Json(new
                {
                    lots = new List<object>(),
                    isClosed = false,
                    error = true,
                    message = ex.Message,
                    destination = "",
                    transportationUnit = tuCode ?? ""
                });
            }
        }

        // ============================================================
        // HELPER - Format display name untuk user
        // ============================================================
        private string GetUserDisplayName(string? fullName, string? windowsUserName, string? badgeNo)
        {
            if (!string.IsNullOrEmpty(fullName)) return fullName.Trim();
            if (!string.IsNullOrEmpty(windowsUserName))
            {
                var parts = windowsUserName.Split('\\');
                return parts.Length > 1 ? parts[1].Trim() : windowsUserName.Trim();
            }
            if (!string.IsNullOrEmpty(badgeNo)) return badgeNo.Trim();
            return "N/A";
        }

        // ============================================================
        // CLOSE PALLET - Tutup pallet agar tidak bisa terima lot baru
        // ============================================================
        [AuthorizationHandlerAttribute]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ClosePallet(string PalletNo)
        {
            var employee = HttpContext.Items["CurrentEmployee"] as Employees;
            if (employee == null)
            {
                return Json(new { success = false, message = "Sesi user tidak valid. Silakan login ulang." });
            }

            if (string.IsNullOrEmpty(PalletNo))
                return Json(new { success = false, message = "Pallet kosong" });

            var pallet = await _context.Pallets.FindAsync(PalletNo);
            if (pallet == null)
                return Json(new { success = false, message = "Pallet tidak ditemukan" });

            if (pallet.Status == "Closed")
                return Json(new { success = false, message = "Sudah ditutup" });

            var lotCount = await _context.LoadingRecords.CountAsync(r => r.PalletNo == PalletNo);
            if (lotCount == 0)
                return Json(new { success = false, message = "Tidak bisa tutup pallet kosong" });

            string badge = !string.IsNullOrEmpty(employee.BadgeNo) ? employee.BadgeNo.Trim() : "";
            string windowsName = !string.IsNullOrEmpty(employee.WindowsUserName)
                ? employee.WindowsUserName.Split('\\').LastOrDefault() ?? "Unknown"
                : "Unknown";
            string name = !string.IsNullOrEmpty(employee.FullName) && employee.FullName.Trim() != windowsName
                ? employee.FullName.Trim()
                : windowsName;
            string displayName = !string.IsNullOrEmpty(badge) ? $"{badge} - {name}" : name;

            pallet.Status = "Closed";
            pallet.ClosedBy = displayName;
            pallet.ClosedByEmployeeId = employee.Id;
            pallet.ClosedAt = DateTime.Now;

            await _context.SaveChangesAsync();

            TempData.Remove("KeepBadge");
            TempData.Remove("KeepDestination");
            TempData.Remove("KeepPallet");
            TempData.Remove("KeepTU");

            return Json(new
            {
                success = true,
                message = $"Pallet {PalletNo} berhasil ditutup oleh {displayName}!",
                redirectToIndex = true
            });
        }

        // ============================================================
        // UNCLOSE PALLET - Buka kembali pallet yang sudah ditutup
        // (Hanya untuk Leader/Admin)
        // ============================================================
        [AuthorizationHandlerAttribute]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UnclosePallet(string palletNo)
        {
            var employee = HttpContext.Items["CurrentEmployee"] as Employees;
            if (employee == null)
            {
                _logger.LogError("CurrentEmployee is NULL in UnclosePallet");
                return Json(new { success = false, message = "Sesi user tidak valid. Silakan login ulang." });
            }

            _logger.LogInformation("Unclose attempt by: {EmployeeName} ({BadgeNo}), IsAdmin: {IsAdmin}, IsSuperAdmin: {IsSuperAdmin}",
                employee.FullName ?? "N/A", employee.BadgeNo, employee.IsAdmin, employee.IsSuperAdmin);

            bool hasPermission = employee.IsSuperAdmin == true || employee.IsAdmin == true;
            if (!hasPermission)
            {
                string currentRole = employee.IsSuperAdmin == true ? "Admin" :
                                     employee.IsAdmin == true ? "Leader" :
                                     "Operator";
                return Json(new
                {
                    success = false,
                    message = $"🚫 Akses Ditolak!\n\nHanya Leader atau Admin yang memiliki hak untuk membuka kembali pallet yang sudah ditutup.\n\nRole Anda: {currentRole}\nBadge: {employee.BadgeNo}"
                });
            }

            try
            {
                if (string.IsNullOrWhiteSpace(palletNo))
                    return Json(new { success = false, message = "Pallet No tidak boleh kosong!" });

                var pallet = await _context.Pallets.FindAsync(palletNo);
                if (pallet == null)
                    return Json(new { success = false, message = "Pallet tidak ditemukan!" });

                if (pallet.Status == "Open")
                    return Json(new { success = false, message = "Pallet ini sudah dalam status Open!" });

                string uncloserName = !string.IsNullOrEmpty(employee.FullName?.Trim())
                    ? employee.FullName.Trim()
                    : employee.WindowsUserName?.Split('\\').LastOrDefault()?.Trim() ?? "User";
                string roleBadge = employee.IsSuperAdmin == true ? "Admin" : "Leader";

                pallet.Status = "Open";
                pallet.ClosedBy = null;
                pallet.ClosedByEmployeeId = null;
                pallet.ClosedAt = null;

                await _context.SaveChangesAsync();

                _logger.LogWarning("✅ Pallet {PalletNo} UNCLOSED by {EmployeeName} ({BadgeNo}) - Role: {Role}",
                    palletNo, uncloserName, employee.BadgeNo, roleBadge);

                return Json(new
                {
                    success = true,
                    message = $"✅ Pallet {palletNo} berhasil dibuka kembali oleh {uncloserName} ({roleBadge})!"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error unclosing pallet {PalletNo}", palletNo);
                return Json(new { success = false, message = "Terjadi kesalahan sistem: " + ex.Message });
            }
        }

        // ============================================================
        // DELETE LOT - Hapus lot dari pallet
        // (Hanya untuk Admin)
        // ============================================================
        [AuthorizationHandlerAttribute]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteLot(int lotId)
        {
            var employee = HttpContext.Items["CurrentEmployee"] as Employees;
            if (employee == null)
            {
                return Json(new { success = false, message = "Sesi user tidak valid. Silakan login ulang." });
            }

            if (employee.IsSuperAdmin != true)
            {
                string currentRole = employee.IsAdmin == true ? "Leader" : "Operator";
                return Json(new
                {
                    success = false,
                    message = $"🚫 Akses Ditolak!\n\nHanya Admin yang memiliki hak untuk menghapus lot.\n\nRole Anda: {currentRole}\nBadge: {employee.BadgeNo}\n\nSilakan hubungi Admin jika diperlukan."
                });
            }

            try
            {
                var lot = await _context.LoadingRecords
                    .Include(l => l.Employee)
                    .FirstOrDefaultAsync(l => l.Id == lotId);

                if (lot == null)
                    return Json(new { success = false, message = "Lot tidak ditemukan." });

                var pallet = await _context.Pallets.FindAsync(lot.PalletNo);
                if (pallet?.Status == "Closed")
                    return Json(new { success = false, message = "Tidak dapat menghapus lot dari pallet yang sudah ditutup." });

                var palletNo = lot.PalletNo;
                var lotNo = lot.LotNo;

                string deleterName = !string.IsNullOrEmpty(employee.FullName?.Trim())
                    ? employee.FullName.Trim()
                    : employee.WindowsUserName?.Split('\\').LastOrDefault()?.Trim() ?? "User";

                _context.LoadingRecords.Remove(lot);
                await _context.SaveChangesAsync();

                _logger.LogWarning("🗑️ Lot {LotNo} deleted from Pallet {PalletNo} by ADMIN {EmployeeName} ({BadgeNo})",
                    lotNo, palletNo, deleterName, employee.BadgeNo);

                return Json(new
                {
                    success = true,
                    message = $"✅ Lot \"{lotNo}\" berhasil dihapus dari pallet {palletNo} oleh Admin {deleterName}."
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting lot {LotId} by employee {EmployeeId}", lotId, employee?.Id);
                return Json(new { success = false, message = "Terjadi kesalahan sistem. Silakan coba lagi nanti." });
            }
        }

        // ============================================================
        // EDIT LOT - Edit lot yang sudah ada
        // ============================================================
        [AuthorizationHandlerAttribute]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditLot(int lotId, string newLotNo, string newDestination, int newQtyBox = 1)
        {
            var employee = HttpContext.Items["CurrentEmployee"] as Employees;

            try
            {
                if (string.IsNullOrWhiteSpace(newLotNo))
                    return Json(new { success = false, message = "Lot No tidak boleh kosong!" });

                if (newQtyBox < 1)
                    return Json(new { success = false, message = "Qty Box minimal 1!" });

                var lot = await _context.LoadingRecords
                    .Include(l => l.Employee)
                    .FirstOrDefaultAsync(l => l.Id == lotId);

                if (lot == null)
                    return Json(new { success = false, message = "Lot tidak ditemukan" });

                var pallet = await _context.Pallets.FindAsync(lot.PalletNo);
                if (pallet?.Status == "Closed")
                    return Json(new { success = false, message = "Tidak bisa edit lot dari pallet yang sudah ditutup!" });

                // ✅ Normalize destination ke uppercase
                string normalizedNewDestination = newDestination?.Trim().ToUpper() ?? string.Empty;
                string existingDestination = lot.Destination.Trim().ToUpper();

                // Destination tidak boleh diganti
                if (!string.IsNullOrEmpty(normalizedNewDestination) && normalizedNewDestination != existingDestination)
                {
                    return Json(new { success = false, message = $"❌ Destination tidak boleh diganti! Tujuan tetap: {existingDestination}" });
                }

                // ✅ CEK DUPLIKAT LAPIS 1 - Dalam 1 pallet yang sama (kecuali lot yang sedang di-edit)
                var duplicateInSamePallet = await _context.LoadingRecords
                    .AnyAsync(r => r.PalletNo == lot.PalletNo
                                   && r.TransportationUnitId == lot.TransportationUnitId
                                   && r.LotNo == newLotNo.Trim()
                                   && r.Id != lotId);

                if (duplicateInSamePallet)
                {
                    return Json(new
                    {
                        success = false,
                        message = $"❌ Lot '{newLotNo}' sudah ada di pallet {lot.PalletNo} ini!"
                    });
                }

                // ✅ CEK DUPLIKAT LAPIS 2 - Dalam 1 TU tapi pallet berbeda (kecuali lot yang sedang di-edit)
                var duplicateInOtherPallet = await _context.LoadingRecords
                    .Where(r => r.TransportationUnitId == lot.TransportationUnitId
                                && r.LotNo == newLotNo.Trim()
                                && r.PalletNo != lot.PalletNo
                                && r.Id != lotId)
                    .Select(r => r.PalletNo)
                    .FirstOrDefaultAsync();

                if (duplicateInOtherPallet != null)
                {
                    return Json(new
                    {
                        success = false,
                        message = $"❌ Lot '{newLotNo}' sudah ada di pallet {duplicateInOtherPallet}!"
                    });
                }

                lot.LotNo = newLotNo.Trim();
                lot.QtyBox = newQtyBox;
                lot.BadgeNo = employee?.BadgeNo?.Trim() ?? "";
                lot.EmployeeId = employee!.Id;

                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "Lot berhasil diupdate!" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error editing lot");
                return Json(new { success = false, message = "Error: " + ex.Message });
            }
        }
    }
}