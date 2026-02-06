//using Microsoft.AspNetCore.Mvc;
//using Microsoft.EntityFrameworkCore;
//using ShippingPalletSystem.Data;
//using ShippingPalletSystem.Models;
//using ShippingPalletSystem.Security;
//using System.Threading.Tasks;

//namespace ShippingPalletSystem.Controllers
//{
//    [AuthorizationHandlerAttribute] // Wajib terdaftar & aktif
//    public class EmployeesController : Controller
//    {
//        private readonly ApplicationDbContext _context;

//        public EmployeesController(ApplicationDbContext context)
//        {
//            _context = context;
//        }

//        // Helper: Admin biasa atau Super Admin
//        private async Task<bool> IsCurrentUserAdminAsync()
//        {
//            if (!User.Identity?.IsAuthenticated ?? true) return false;

//            string windowsUser = User.Identity!.Name!;
//            var employee = await _context.Employees
//                .FirstOrDefaultAsync(e => e.WindowsUserName == windowsUser && e.IsActive);

//            return employee?.IsAdmin == true;
//        }

//        // Helper: Hanya Super Admin
//        private async Task<bool> IsCurrentUserSuperAdminAsync()
//        {
//            if (!User.Identity?.IsAuthenticated ?? true) return false;

//            string windowsUser = User.Identity!.Name!;
//            var employee = await _context.Employees
//                .FirstOrDefaultAsync(e => e.WindowsUserName == windowsUser && e.IsActive);

//            return employee?.IsSuperAdmin == true;
//        }

//        // INDEX - SEMUA BOLEH LIHAT (termasuk Operator)
//        public async Task<IActionResult> Index()
//        {
//            TempData.Keep();

//            var employees = await _context.Employees
//                .OrderBy(e => e.FullName)
//                .ToListAsync();

//            // Kirim info role ke view untuk kontrol tombol
//            ViewBag.IsAdmin = await IsCurrentUserAdminAsync();
//            ViewBag.IsSuperAdmin = await IsCurrentUserSuperAdminAsync();

//            return View(employees);
//        }

//        // CREATE GET - Hanya Admin & Super Admin
//        [HttpGet]
//        public async Task<IActionResult> Create()
//        {
//            if (!await IsCurrentUserAdminAsync())
//            {
//                TempData["Error"] = "Hanya Admin yang dapat menambah karyawan baru.";
//                return RedirectToAction("Index");
//            }
//            return View();
//        }

//        // CREATE POST
//        [HttpPost]
//        [ValidateAntiForgeryToken]
//        public async Task<IActionResult> Create(Employees model)
//        {
//            if (!await IsCurrentUserAdminAsync())
//            {
//                TempData["Error"] = "Hanya Admin yang dapat menambah karyawan baru.";
//                return RedirectToAction("Index");
//            }

//            if (ModelState.IsValid)
//            {
//                var existing = await _context.Employees
//                    .FirstOrDefaultAsync(e => e.WindowsUserName == model.WindowsUserName);

//                if (existing != null)
//                {
//                    ModelState.AddModelError("WindowsUserName", "Username Windows ini sudah terdaftar.");
//                    return View(model);
//                }

//                model.CreatedAt = DateTime.Now;
//                model.IsActive = true;
//                model.IsAdmin = false;        // default Operator
//                model.IsSuperAdmin = false;   // default bukan Super Admin
//                _context.Employees.Add(model);
//                await _context.SaveChangesAsync();

//                TempData["Success"] = "Karyawan berhasil ditambahkan!";
//                return RedirectToAction("Index");
//            }

//            return View(model);
//        }

//        // EDIT GET - Hanya Admin & Super Admin
//        [HttpGet]
//        public async Task<IActionResult> Edit(int id)
//        {
//            if (!await IsCurrentUserAdminAsync())
//            {
//                TempData["Error"] = "Hanya Admin yang dapat mengedit data karyawan.";
//                return RedirectToAction("Index");
//            }

//            var employee = await _context.Employees.FindAsync(id);
//            if (employee == null) return NotFound();

//            return View(employee);
//        }

//        // EDIT POST
//        [HttpPost]
//        [ValidateAntiForgeryToken]
//        public async Task<IActionResult> Edit(Employees model)
//        {
//            if (!await IsCurrentUserAdminAsync())
//            {
//                TempData["Error"] = "Hanya Admin yang dapat mengedit data karyawan.";
//                return RedirectToAction("Index");
//            }

//            if (!ModelState.IsValid) return View(model);

//            var employee = await _context.Employees.FindAsync(model.Id);
//            if (employee == null) return NotFound();

//            employee.FullName = model.FullName;
//            employee.BadgeNo = string.IsNullOrWhiteSpace(model.BadgeNo) ? null : model.BadgeNo.Trim();
//            employee.IsActive = model.IsActive;
//            employee.IsAdmin = model.IsAdmin;
//            employee.IsSuperAdmin = model.IsSuperAdmin; // Admin bisa naikkan jadi Super Admin

//            try
//            {
//                await _context.SaveChangesAsync();
//                TempData["Success"] = "Data karyawan berhasil diupdate!";
//                return RedirectToAction("Index");
//            }
//            catch (Exception ex)
//            {
//                TempData["Error"] = "Gagal menyimpan perubahan: " + ex.Message;
//                return View(model);
//            }
//        }

//        // DELETE GET - Hanya Super Admin
//        [HttpGet]
//        public async Task<IActionResult> Delete(int id)
//        {
//            if (!await IsCurrentUserSuperAdminAsync())
//            {
//                TempData["Error"] = "Hanya Super Admin yang dapat menghapus karyawan secara permanen.";
//                return RedirectToAction("Index");
//            }

//            var employee = await _context.Employees.FindAsync(id);
//            if (employee == null) return NotFound();

//            return View(employee);
//        }

//        // DELETE POST
//        [HttpPost, ActionName("Delete")]
//        [ValidateAntiForgeryToken]
//        public async Task<IActionResult> DeleteConfirmed(int id)
//        {
//            if (!await IsCurrentUserSuperAdminAsync())
//            {
//                TempData["Error"] = "Hanya Super Admin yang dapat menghapus karyawan secara permanen.";
//                return RedirectToAction("Index");
//            }

//            var employee = await _context.Employees.FindAsync(id);
//            if (employee == null)
//            {
//                TempData["Error"] = "Karyawan tidak ditemukan.";
//                return RedirectToAction("Index");
//            }

//            bool hasTransaction = await _context.Pallets
//                .AnyAsync(p => p.CreatedByEmployeeId == id);

//            if (hasTransaction)
//            {
//                TempData["Error"] = $"Tidak dapat menghapus karyawan \"{employee.FullName}\" karena pernah melakukan transaksi. Silakan nonaktifkan saja melalui menu Edit.";
//                return RedirectToAction("Index");
//            }

//            _context.Employees.Remove(employee);
//            await _context.SaveChangesAsync();

//            TempData["Success"] = $"Karyawan {employee.FullName} berhasil dihapus permanen!";
//            return RedirectToAction("Index");
//        }
//    }
//}

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShippingPalletSystem.Data;
using ShippingPalletSystem.Models;
using ShippingPalletSystem.Security;
using System.Threading.Tasks;

namespace ShippingPalletSystem.Controllers
{
    [AuthorizationHandlerAttribute] // Wajib terdaftar & aktif
    public class EmployeesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public EmployeesController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Helper: Admin biasa atau Super Admin
        private async Task<bool> IsCurrentUserAdminAsync()
        {
            if (!User.Identity?.IsAuthenticated ?? true) return false;
            string windowsUser = User.Identity!.Name!;
            var employee = await _context.Employees
                .FirstOrDefaultAsync(e => e.WindowsUserName == windowsUser && e.IsActive);
            return employee?.IsAdmin == true;
        }

        // Helper: Hanya Super Admin
        private async Task<bool> IsCurrentUserSuperAdminAsync()
        {
            if (!User.Identity?.IsAuthenticated ?? true) return false;
            string windowsUser = User.Identity!.Name!;
            var employee = await _context.Employees
                .FirstOrDefaultAsync(e => e.WindowsUserName == windowsUser && e.IsActive);
            return employee?.IsSuperAdmin == true;
        }

        // INDEX - SEMUA BOLEH LIHAT (termasuk Operator)
        // Urutan: SuperAdmin > Admin (Leader) > Operator, lalu alfabetis nama
        public async Task<IActionResult> Index()
        {
            TempData.Keep();

            var employees = await _context.Employees
                .OrderByDescending(e => e.IsSuperAdmin)          // 1. SuperAdmin paling atas
                .ThenByDescending(e => e.IsAdmin)                // 2. Leader (IsAdmin=true) setelahnya
                .ThenBy(e => e.FullName)                         // 3. Dalam role sama → urut nama A-Z
                .ToListAsync();

            // Kirim info role ke view untuk kontrol tombol
            ViewBag.IsAdmin = await IsCurrentUserAdminAsync();
            ViewBag.IsSuperAdmin = await IsCurrentUserSuperAdminAsync();

            return View(employees);
        }

        // CREATE GET - Hanya Admin & Super Admin
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            if (!await IsCurrentUserAdminAsync())
            {
                TempData["Error"] = "Hanya Admin yang dapat menambah karyawan baru.";
                return RedirectToAction("Index");
            }
            return View();
        }

        // CREATE POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Employees model)
        {
            if (!await IsCurrentUserAdminAsync())
            {
                TempData["Error"] = "Hanya Admin yang dapat menambah karyawan baru.";
                return RedirectToAction("Index");
            }

            if (ModelState.IsValid)
            {
                var existing = await _context.Employees
                    .FirstOrDefaultAsync(e => e.WindowsUserName == model.WindowsUserName);
                if (existing != null)
                {
                    ModelState.AddModelError("WindowsUserName", "Username Windows ini sudah terdaftar.");
                    return View(model);
                }

                model.CreatedAt = DateTime.Now;
                model.IsActive = true;
                model.IsAdmin = false; // default Operator
                model.IsSuperAdmin = false; // default bukan Super Admin

                _context.Employees.Add(model);
                await _context.SaveChangesAsync();

                TempData["Success"] = "Karyawan berhasil ditambahkan!";
                return RedirectToAction("Index");
            }

            return View(model);
        }

        // EDIT GET - Hanya Admin & Super Admin
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            if (!await IsCurrentUserAdminAsync())
            {
                TempData["Error"] = "Hanya Admin yang dapat mengedit data karyawan.";
                return RedirectToAction("Index");
            }
            var employee = await _context.Employees.FindAsync(id);
            if (employee == null) return NotFound();
            return View(employee);
        }

        // EDIT POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Employees model)
        {
            if (!await IsCurrentUserAdminAsync())
            {
                TempData["Error"] = "Hanya Admin yang dapat mengedit data karyawan.";
                return RedirectToAction("Index");
            }

            if (!ModelState.IsValid) return View(model);

            var employee = await _context.Employees.FindAsync(model.Id);
            if (employee == null) return NotFound();

            employee.FullName = model.FullName;
            employee.BadgeNo = string.IsNullOrWhiteSpace(model.BadgeNo) ? null : model.BadgeNo.Trim();
            employee.IsActive = model.IsActive;
            employee.IsAdmin = model.IsAdmin;
            employee.IsSuperAdmin = model.IsSuperAdmin; // Admin bisa naikkan jadi Super Admin

            try
            {
                await _context.SaveChangesAsync();
                TempData["Success"] = "Data karyawan berhasil diupdate!";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Gagal menyimpan perubahan: " + ex.Message;
                return View(model);
            }
        }

        // DELETE GET - Hanya Super Admin
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            if (!await IsCurrentUserSuperAdminAsync())
            {
                TempData["Error"] = "Hanya Super Admin yang dapat menghapus karyawan secara permanen.";
                return RedirectToAction("Index");
            }
            var employee = await _context.Employees.FindAsync(id);
            if (employee == null) return NotFound();
            return View(employee);
        }

        // DELETE POST
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            if (!await IsCurrentUserSuperAdminAsync())
            {
                TempData["Error"] = "Hanya Super Admin yang dapat menghapus karyawan secara permanen.";
                return RedirectToAction("Index");
            }

            var employee = await _context.Employees.FindAsync(id);
            if (employee == null)
            {
                TempData["Error"] = "Karyawan tidak ditemukan.";
                return RedirectToAction("Index");
            }

            bool hasTransaction = await _context.Pallets
                .AnyAsync(p => p.CreatedByEmployeeId == id);
            if (hasTransaction)
            {
                TempData["Error"] = $"Tidak dapat menghapus karyawan \"{employee.FullName}\" karena pernah melakukan transaksi. Silakan nonaktifkan saja melalui menu Edit.";
                return RedirectToAction("Index");
            }

            _context.Employees.Remove(employee);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Karyawan {employee.FullName} berhasil dihapus permanen!";
            return RedirectToAction("Index");
        }
    }
}