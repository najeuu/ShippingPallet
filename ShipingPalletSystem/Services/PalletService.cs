//using Microsoft.EntityFrameworkCore;
//using ShippingPalletSystem.Data;
//using System;
//using System.Collections.Generic;
//using System.Linq;
//using System.Text.RegularExpressions;
//using System.Threading.Tasks;

//namespace ShippingPalletSystem.Services
//{
//    public class PalletService : IPalletService
//    {
//        private readonly ApplicationDbContext _context;

//        public PalletService(ApplicationDbContext context)
//        {
//            _context = context;
//        }

//        /// <summary>
//        /// Generate next pallet number dengan format: NO-DESTINATION-TANGGAL
//        /// PENTING: Function ini HANYA dipanggil kalau TIDAK ADA pallet OPEN!
//        /// Kalau ada pallet open, pakai pallet yang open itu!
//        /// </summary>
//        public async Task<string> GetNextPalletNumber(string? tuCode = null)
//        {
//            if (string.IsNullOrWhiteSpace(tuCode))
//            {
//                // Fallback ke global jika TU tidak dipilih (format angka saja)
//                var existingPallets = await _context.Pallets
//                    .Select(p => p.PalletNo)
//                    .ToListAsync();

//                if (!existingPallets.Any())
//                    return "1";

//                var maxNumber = existingPallets
//                    .Where(p => long.TryParse(p, out _))
//                    .Select(p => long.Parse(p))
//                    .DefaultIfEmpty(0)
//                    .Max();

//                return (maxNumber + 1).ToString();
//            }

//            tuCode = tuCode.Trim().ToUpper();

//            // ✅ EKSTRAK DESTINATION DAN TANGGAL DARI TU
//            var (destination, datePrefix) = ExtractDestinationAndDateFromTU(tuCode);

//            var tu = await _context.TransportationUnits
//                .FirstOrDefaultAsync(t => t.Code == tuCode);

//            if (tu == null)
//                return $"01-{destination}-{datePrefix}"; // TU belum ada, mulai dari 01

//            // ✅✅✅ PERBAIKAN: Ambil pallet langsung dari tabel Pallets (bukan LoadingRecords)
//            var palletsInThisTU = await _context.Pallets
//                .Where(p => p.TransportationUnitId == tu.Id)
//                .Select(p => p.PalletNo)
//                .ToListAsync();

//            if (!palletsInThisTU.Any())
//                return $"01-{destination}-{datePrefix}"; // TU ini belum punya pallet

//            // Cari nomor terbesar dari pallet di TU ini (format: NO-DESTINATION-DATE)
//            var suffix = $"-{destination}-{datePrefix}";
//            var maxPalletInTU = palletsInThisTU
//                .Where(p => p.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
//                .Select(p =>
//                {
//                    var parts = p.Split('-');
//                    if (parts.Length == 3 && long.TryParse(parts[0], out long num))
//                        return num;
//                    return 0L;
//                })
//                .DefaultIfEmpty(0)
//                .Max();

//            // Format dengan leading zero (2 digit)
//            return $"{(maxPalletInTU + 1):D2}-{destination}-{datePrefix}";
//        }

//        /// <summary>
//        /// Ekstrak Destination dan Tanggal dari TU Code
//        /// Format TU: "BTH_DESTINATION XX DDMMMYY" atau "BTH DESTINATION XX DDMMMYY"
//        /// Contoh:
//        ///   - "BTH_DCE AG 20 JAN 26" → ("DCEAG", "20JAN26")
//        ///   - "BTH DCA AT 19 JAN 26" → ("DCAAT", "19JAN26")
//        ///   - "BTH_SIN 20 JAN 26" → ("SIN", "20JAN26")
//        /// </summary>
//        private (string destination, string datePrefix) ExtractDestinationAndDateFromTU(string tuCode)
//        {
//            try
//            {
//                // Split by space dan filter empty
//                var parts = tuCode
//                    .Trim()
//                    .Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)
//                    .Select(p => p.Trim())
//                    .Where(p => !string.IsNullOrWhiteSpace(p))
//                    .ToArray();

//                if (parts.Length < 4) // Minimal: BTH_DEST, XX, DD, MMM, YY
//                {
//                    return ("UNKNOWN", DateTime.Now.ToString("ddMMMyy").ToUpper());
//                }

//                // Ambil 3 bagian terakhir untuk tanggal: DD MMM YY
//                var day = parts[^3];
//                var month = parts[^2];
//                var year = parts[^1];
//                var datePrefix = $"{day}{month}{year}";

//                // Ambil semua bagian untuk destination (kecuali 3 terakhir yang tanggal)
//                var destinationParts = new List<string>();

//                // Ambil SEMUA part dari awal sampai sebelum tanggal (3 elemen terakhir)
//                for (int i = 0; i < parts.Length - 3; i++)
//                {
//                    var part = parts[i];

//                    // Hapus prefix "BTH" atau "BTH_" dari part pertama kalau ada
//                    if (i == 0)
//                    {
//                        // Kalau ada "BTH_" atau "BTH-" atau "BTH " di awal, hapus
//                        if (part.StartsWith("BTH_", StringComparison.OrdinalIgnoreCase))
//                        {
//                            part = part.Substring(4); // Skip "BTH_"
//                        }
//                        else if (part.StartsWith("BTH-", StringComparison.OrdinalIgnoreCase))
//                        {
//                            part = part.Substring(4); // Skip "BTH-"
//                        }
//                        else if (part.Equals("BTH", StringComparison.OrdinalIgnoreCase))
//                        {
//                            continue; // Skip kata "BTH" kalau terpisah
//                        }
//                    }

//                    if (!string.IsNullOrWhiteSpace(part))
//                    {
//                        destinationParts.Add(part);
//                    }
//                }

//                // Gabung semua bagian destination tanpa separator
//                var destination = string.Join("", destinationParts);

//                // Hapus underscore dan dash dari hasil gabungan
//                destination = destination.Replace("_", "").Replace("-", "");

//                // Jika destination kosong, gunakan fallback
//                if (string.IsNullOrWhiteSpace(destination))
//                {
//                    destination = "DEST";
//                }

//                return (destination.ToUpper(), datePrefix.ToUpper());
//            }
//            catch (Exception ex)
//            {
//                return ("ERROR", DateTime.Now.ToString("ddMMMyy").ToUpper());
//            }
//        }

//        public async Task<List<string>> GetOpenPallets()
//        {
//            return await _context.Pallets
//                .Where(p => p.Status == "Open")
//                .OrderBy(p => p.PalletNo)
//                .Select(p => p.PalletNo)
//                .ToListAsync();
//        }

//        public async Task<List<string>> GetOpenPalletsForTU(string tuCode)
//        {
//            if (string.IsNullOrWhiteSpace(tuCode))
//                return new List<string>();

//            tuCode = tuCode.Trim().ToUpper();

//            var tu = await _context.TransportationUnits
//                .FirstOrDefaultAsync(t => t.Code == tuCode);

//            if (tu == null)
//                return new List<string>();

//            // ✅ Langsung ambil dari tabel Pallets berdasarkan TransportationUnitId
//            return await _context.Pallets
//                .Where(p => p.Status == "Open" && p.TransportationUnitId == tu.Id)
//                .OrderBy(p => p.PalletNo)
//                .Select(p => p.PalletNo)
//                .ToListAsync();
//        }

//        // ✅✅✅ METHOD PALING PENTING - SUDAH DIPERBAIKI
//        public async Task<Dictionary<string, int>> GetPalletLotCounts(
//    List<string> palletNos,
//    string tuCode
//)
//        {
//            if (string.IsNullOrWhiteSpace(tuCode) || !palletNos.Any())
//                return new Dictionary<string, int>();

//            tuCode = tuCode.Trim().ToUpper();

//            var tu = await _context.TransportationUnits
//                .FirstOrDefaultAsync(t => t.Code == tuCode);

//            if (tu == null)
//                return new Dictionary<string, int>();

//            // 🔥 HITUNG SEKALIGUS (EF CORE OPTIMAL)
//            return await _context.LoadingRecords
//                .Where(lr =>
//                    palletNos.Contains(lr.PalletNo) &&
//                    lr.TransportationUnitId == tu.Id
//                )
//                .GroupBy(lr => lr.PalletNo)
//                .Select(g => new
//                {
//                    PalletNo = g.Key,
//                    Count = g.Count()
//                })
//                .ToDictionaryAsync(x => x.PalletNo, x => x.Count);
//        }


//        public async Task<bool> IsPalletNumberAvailable(string palletNo)
//        {
//            var pallet = await _context.Pallets
//                .FirstOrDefaultAsync(p => p.PalletNo == palletNo.Trim());

//            return pallet == null;
//        }

//        /// <summary>
//        /// Validasi format Pallet Number
//        /// Format yang valid:
//        ///   - NO-DESTINATION-DATE (contoh: 01-DCA-19JAN26)
//        ///   - Angka saja (fallback, contoh: 1, 2, 3)
//        /// </summary>
//        public bool IsValidPalletNumber(string palletNo)
//        {
//            if (string.IsNullOrWhiteSpace(palletNo))
//                return false;

//            var trimmed = palletNo.Trim();

//            // Validasi format NO-DESTINATION-DATE (contoh: 01-DCA-19JAN26)
//            if (trimmed.Contains("-"))
//            {
//                var parts = trimmed.Split('-');

//                // Harus ada 3 bagian: NO, DESTINATION, DATE
//                if (parts.Length != 3)
//                    return false;

//                var numPart = parts[0].Trim();
//                var destPart = parts[1].Trim();
//                var datePart = parts[2].Trim();

//                // Number harus angka positif
//                if (!long.TryParse(numPart, out long number) || number <= 0)
//                    return false;

//                // Destination tidak boleh kosong dan harus alfanumerik
//                if (string.IsNullOrWhiteSpace(destPart) || !destPart.All(char.IsLetterOrDigit))
//                    return false;

//                // Date part tidak boleh kosong dan harus alfanumerik
//                if (string.IsNullOrWhiteSpace(datePart) || !datePart.All(char.IsLetterOrDigit))
//                    return false;

//                return true;
//            }

//            // Fallback: angka saja (untuk backward compatibility)
//            return long.TryParse(trimmed, out long num) && num > 0;
//        }
//    }
//}

using Microsoft.EntityFrameworkCore;
using ShippingPalletSystem.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace ShippingPalletSystem.Services
{
    public class PalletService : IPalletService
    {
        private readonly ApplicationDbContext _context;

        public PalletService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<string> GetNextPalletNumber(string? tuCode = null)
        {
            if (string.IsNullOrWhiteSpace(tuCode))
            {
                var existingPallets = await _context.Pallets
                    .Select(p => p.PalletNo)
                    .ToListAsync();

                if (!existingPallets.Any())
                    return "1";

                var maxNumber = existingPallets
                    .Where(p => long.TryParse(p, out _))
                    .Select(p => long.Parse(p))
                    .DefaultIfEmpty(0)
                    .Max();

                return (maxNumber + 1).ToString();
            }

            tuCode = tuCode.Trim().ToUpper();

            var (destination, datePrefix) = ExtractDestinationAndDateFromTU(tuCode);

            var tu = await _context.TransportationUnits
                .FirstOrDefaultAsync(t => t.Code == tuCode);

            if (tu == null)
                return $"01-{destination}-{datePrefix}";

            var palletsInThisTU = await _context.Pallets
                .Where(p => p.TransportationUnitId == tu.Id)
                .Select(p => p.PalletNo)
                .ToListAsync();

            if (!palletsInThisTU.Any())
                return $"01-{destination}-{datePrefix}";

            var suffix = $"-{destination}-{datePrefix}";
            var maxPalletInTU = palletsInThisTU
                .Where(p => p.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
                .Select(p =>
                {
                    var parts = p.Split('-');
                    if (parts.Length == 3 && long.TryParse(parts[0], out long num))
                        return num;
                    return 0L;
                })
                .DefaultIfEmpty(0)
                .Max();

            return $"{(maxPalletInTU + 1):D2}-{destination}-{datePrefix}";
        }

        private (string destination, string datePrefix) ExtractDestinationAndDateFromTU(string tuCode)
        {
            if (string.IsNullOrWhiteSpace(tuCode))
                return ("UNKNOWN", DateTime.Now.ToString("ddMMMyy").ToUpper());

            tuCode = tuCode.Trim().ToUpper();

            // Hilangkan prefix BTH variasi
            if (tuCode.StartsWith("BTH_")) tuCode = tuCode.Substring(4);
            else if (tuCode.StartsWith("BTH-")) tuCode = tuCode.Substring(4);
            else if (tuCode.StartsWith("BTH")) tuCode = tuCode.Substring(3).Trim();

            string datePart = "";
            string destPart = tuCode;

            // Pola-pola regex yang VALID dan aman di C#
            var patterns = new[]
            {
                // 1. ddMMMYY (tanpa spasi)
                @"(\d{2})(JAN|FEB|MAR|APR|MAY|JUN|JUL|AUG|SEP|OCT|NOV|DEC)(\d{2})$",

                // 2. dd MMM YY (dengan spasi)
                @"(\d{2})\s+(JAN|FEB|MAR|APR|MAY|JUN|JUL|AUG|SEP|OCT|NOV|DEC)\s+(\d{2})$",

                // 3. dd[sep]MMM[sep]YY (sep = spasi, _, -)
                @"(\d{2})[ _-]*(JAN|FEB|MAR|APR|MAY|JUN|JUL|AUG|SEP|OCT|NOV|DEC)[ _-]*(\d{2})$"
            };

            foreach (var pattern in patterns)
            {
                var match = Regex.Match(tuCode, pattern, RegexOptions.IgnoreCase);
                if (match.Success)
                {
                    var day = match.Groups[1].Value;
                    var month = match.Groups[2].Value.ToUpper();
                    var year = match.Groups[3].Value;
                    datePart = $"{day}{month}{year}";
                    destPart = tuCode.Substring(0, match.Index).TrimEnd();
                    break;
                }
            }

            if (string.IsNullOrWhiteSpace(datePart))
            {
                datePart = DateTime.Now.ToString("ddMMMyy").ToUpper();
            }

            // Bersihkan destination: hapus semua spasi, underscore, dash
            string destination = Regex.Replace(destPart, @"[ _-]+", "");
            destination = destination.ToUpper();

            if (string.IsNullOrWhiteSpace(destination))
            {
                destination = "UNKNOWN";
            }

            return (destination, datePart);
        }

        public async Task<List<string>> GetOpenPallets()
        {
            return await _context.Pallets
                .Where(p => p.Status == "Open")
                .OrderBy(p => p.PalletNo)
                .Select(p => p.PalletNo)
                .ToListAsync();
        }

        public async Task<List<string>> GetOpenPalletsForTU(string tuCode)
        {
            if (string.IsNullOrWhiteSpace(tuCode))
                return new List<string>();

            tuCode = tuCode.Trim().ToUpper();

            var tu = await _context.TransportationUnits
                .FirstOrDefaultAsync(t => t.Code == tuCode);

            if (tu == null)
                return new List<string>();

            return await _context.Pallets
                .Where(p => p.Status == "Open" && p.TransportationUnitId == tu.Id)
                .OrderBy(p => p.PalletNo)
                .Select(p => p.PalletNo)
                .ToListAsync();
        }

        public async Task<Dictionary<string, int>> GetPalletLotCounts(
            List<string> palletNos,
            string tuCode)
        {
            if (string.IsNullOrWhiteSpace(tuCode) || !palletNos.Any())
                return new Dictionary<string, int>();

            tuCode = tuCode.Trim().ToUpper();

            var tu = await _context.TransportationUnits
                .FirstOrDefaultAsync(t => t.Code == tuCode);

            if (tu == null)
                return new Dictionary<string, int>();

            return await _context.LoadingRecords
                .Where(lr =>
                    palletNos.Contains(lr.PalletNo) &&
                    lr.TransportationUnitId == tu.Id
                )
                .GroupBy(lr => lr.PalletNo)
                .Select(g => new
                {
                    PalletNo = g.Key,
                    Count = g.Count()
                })
                .ToDictionaryAsync(x => x.PalletNo, x => x.Count);
        }

        public async Task<bool> IsPalletNumberAvailable(string palletNo)
        {
            var pallet = await _context.Pallets
                .FirstOrDefaultAsync(p => p.PalletNo == palletNo.Trim());

            return pallet == null;
        }

        public bool IsValidPalletNumber(string palletNo)
        {
            if (string.IsNullOrWhiteSpace(palletNo))
                return false;

            var trimmed = palletNo.Trim();

            if (trimmed.Contains("-"))
            {
                var parts = trimmed.Split('-');

                if (parts.Length != 3)
                    return false;

                var numPart = parts[0].Trim();
                var destPart = parts[1].Trim();
                var datePart = parts[2].Trim();

                if (!long.TryParse(numPart, out long number) || number <= 0)
                    return false;

                if (string.IsNullOrWhiteSpace(destPart) || !destPart.All(char.IsLetterOrDigit))
                    return false;

                if (string.IsNullOrWhiteSpace(datePart) || !datePart.All(char.IsLetterOrDigit))
                    return false;

                return true;
            }

            return long.TryParse(trimmed, out long num) && num > 0;
        }
    }
}