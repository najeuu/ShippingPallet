using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShippingPalletSystem.Data;
using ShippingPalletSystem.Models;
using ShippingPalletSystem.Security;

namespace ShippingPalletSystem.Controllers
{
    [AuthorizationHandlerAttribute]
    public class TUController : Controller
    {
        private readonly ApplicationDbContext _context;

        public TUController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Method untuk cek role dan set ViewBag
        private async Task SetRoleViewBagsAsync()
        {
            if (!User.Identity?.IsAuthenticated ?? true)
            {
                ViewBag.IsSuperAdmin = false;
                ViewBag.IsAdmin = false;
                ViewBag.IsAdminOrSuper = false;
                return;
            }

            string windowsUser = User.Identity!.Name!;
            var employee = await _context.Employees
                .FirstOrDefaultAsync(e => e.WindowsUserName == windowsUser && e.IsActive);

            if (employee != null)
            {
                ViewBag.IsSuperAdmin = employee.IsSuperAdmin;
                ViewBag.IsAdmin = employee.IsAdmin;
                ViewBag.IsAdminOrSuper = employee.IsAdmin || employee.IsSuperAdmin;
            }
            else
            {
                ViewBag.IsSuperAdmin = false;
                ViewBag.IsAdmin = false;
                ViewBag.IsAdminOrSuper = false;
            }
        }

        public async Task<IActionResult> Index()
        {
            var tuList = await _context.TransportationUnits
                .OrderByDescending(t => t.CreatedAt)
                .ThenBy(t => t.Code)
                .ToListAsync();

            await SetRoleViewBagsAsync();

            // Rekap pallet per TU — versi aman
            var allRecords = await _context.LoadingRecords
                .Include(lr => lr.Pallet)
                .ToListAsync();

            var rekapTU = new Dictionary<int, object>();
            var grouped = allRecords.GroupBy(lr => lr.TransportationUnitId);

            foreach (var g in grouped)
            {
                int tuId = g.Key;
                var pallets = g.GroupBy(lr => lr.PalletNo)
                               .Select(pg => new
                               {
                                   PalletNo = pg.Key,
                                   LotInPallet = pg.Count(),
                                   BoxInPallet = pg.Sum(lr => lr.QtyBox),
                                   Status = pg.First().Pallet?.Status ?? "Unknown",
                                   LastUsed = pg.Max(lr => lr.CheckOutTime)
                               })
                               .OrderByDescending(p => p.LastUsed)
                               .ToList();

                rekapTU[tuId] = new
                {
                    PalletCount = pallets.Count,
                    LotCount = g.Count(),
                    TotalBox = g.Sum(lr => lr.QtyBox),
                    Pallets = pallets
                };
            }

            ViewBag.RekapTU = rekapTU;
            return View(tuList);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(TransportationUnit model)
        {
            await SetRoleViewBagsAsync();

            if (!ViewBag.IsAdminOrSuper)
            {
                TempData["Error"] = "Hanya Leader atau Admin yang dapat menambah TU baru.";
                return RedirectToAction(nameof(Index));
            }

            if (ModelState.IsValid)
            {
                var exists = await _context.TransportationUnits
                    .AnyAsync(t => t.Code.Trim().ToUpper() == model.Code.Trim().ToUpper());

                if (exists)
                {
                    TempData["Error"] = $"Kode TU '{model.Code}' sudah terdaftar.";
                }
                else
                {
                    model.Code = model.Code.Trim().ToUpper();
                    model.IsOpen = true;
                    model.CreatedAt = DateTime.Now;
                    _context.TransportationUnits.Add(model);
                    await _context.SaveChangesAsync();
                    TempData["Success"] = $"TU '{model.Code}' berhasil ditambahkan!";
                }
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int Id, string Code, bool IsOpen = false)
        {
            await SetRoleViewBagsAsync();

            if (!ViewBag.IsAdminOrSuper)
            {
                TempData["Error"] = "Hanya Leader atau Admin yang dapat mengedit TU.";
                return RedirectToAction(nameof(Index));
            }

            var tu = await _context.TransportationUnits.FindAsync(Id);
            if (tu == null)
            {
                TempData["Error"] = "TU tidak ditemukan.";
                return RedirectToAction(nameof(Index));
            }

            var duplicate = await _context.TransportationUnits
                .AnyAsync(t => t.Code.Trim().ToUpper() == Code.Trim().ToUpper() && t.Id != Id);

            if (duplicate)
            {
                TempData["Error"] = $"Kode TU '{Code}' sudah digunakan oleh TU lain.";
                return RedirectToAction(nameof(Index));
            }

            tu.Code = Code.Trim().ToUpper();
            tu.IsOpen = IsOpen;
            await _context.SaveChangesAsync();

            TempData["Success"] = $"TU '{tu.Code}' berhasil diupdate!";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            await SetRoleViewBagsAsync();

            if (!ViewBag.IsAdminOrSuper)
            {
                TempData["Error"] = "Hanya Leader atau Admin yang dapat menghapus TU.";
                return RedirectToAction(nameof(Index));
            }

            var tu = await _context.TransportationUnits.FindAsync(id);
            if (tu == null)
            {
                TempData["Error"] = "TU tidak ditemukan.";
                return RedirectToAction(nameof(Index));
            }

            var used = await _context.LoadingRecords.AnyAsync(l => l.TransportationUnitId == id);
            if (used)
            {
                TempData["Error"] = $"Tidak dapat menghapus TU '{tu.Code}' karena sudah pernah digunakan di loading record.";
            }
            else
            {
                _context.TransportationUnits.Remove(tu);
                await _context.SaveChangesAsync();
                TempData["Success"] = $"TU '{tu.Code}' berhasil dihapus permanen.";
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Close(int id)
        {
            await SetRoleViewBagsAsync();

            if (!ViewBag.IsAdminOrSuper)
            {
                TempData["Error"] = "Hanya Leader atau Admin yang dapat menutup TU.";
                return RedirectToAction(nameof(Index));
            }

            var tu = await _context.TransportationUnits.FindAsync(id);
            if (tu == null)
            {
                TempData["Error"] = "TU tidak ditemukan.";
                return RedirectToAction(nameof(Index));
            }

            if (!tu.IsOpen)
            {
                TempData["Error"] = $"TU '{tu.Code}' sudah dalam status Closed.";
                return RedirectToAction(nameof(Index));
            }

            // ← PERBAIKAN DI SINI: hilangkan warning CS8602
            var usedInOpenPallet = await _context.LoadingRecords
                .AnyAsync(lr => lr.TransportationUnitId == id
                             && lr.Pallet!.Status == "Open");   // ← ! aman karena FK

            // Alternatif lebih eksplisit (jika ingin lebih defensif):
            // && lr.Pallet != null && lr.Pallet.Status == "Open"

            if (usedInOpenPallet)
            {
                TempData["Error"] = $"Tidak dapat menutup TU '{tu.Code}' karena masih digunakan di pallet yang belum ditutup.";
                return RedirectToAction(nameof(Index));
            }

            tu.IsOpen = false;
            await _context.SaveChangesAsync();

            TempData["Success"] = $"TU '{tu.Code}' berhasil ditutup (Closed).";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Unclose(int id)
        {
            await SetRoleViewBagsAsync();

            if (!ViewBag.IsAdminOrSuper)
            {
                TempData["Error"] = "Hanya Leader atau Admin yang dapat membuka kembali TU.";
                return RedirectToAction(nameof(Index));
            }

            var tu = await _context.TransportationUnits.FindAsync(id);
            if (tu == null)
            {
                TempData["Error"] = "TU tidak ditemukan.";
                return RedirectToAction(nameof(Index));
            }

            if (tu.IsOpen)
            {
                TempData["Error"] = $"TU '{tu.Code}' sudah dalam status Open.";
                return RedirectToAction(nameof(Index));
            }

            tu.IsOpen = true;
            await _context.SaveChangesAsync();

            TempData["Success"] = $"TU '{tu.Code}' berhasil dibuka kembali (Open).";
            return RedirectToAction(nameof(Index));
        }
    }
}