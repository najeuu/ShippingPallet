using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;

namespace ShippingPalletSystem.ViewModels
{
    public class QuickScanViewModel
    {
        // === BARU: Transportation Unit ===
        [Required(ErrorMessage = "Transportation Unit wajib diisi")]
        [Display(Name = "Transportation Unit")]
        [MaxLength(30)]
        public string TransportationUnit { get; set; } = string.Empty;

        [Required(ErrorMessage = "Badge No is required")]
        public string BadgeNo { get; set; } = string.Empty;

        [Required(ErrorMessage = "Destination is required")]
        public string Destination { get; set; } = string.Empty;

        [Required(ErrorMessage = "Pallet No is required")]
        public string PalletNo { get; set; } = string.Empty;

        [Required(ErrorMessage = "Lot No is required")]
        public string LotNo { get; set; } = string.Empty;

        [Range(1, 999, ErrorMessage = "Qty Box harus antara 1 - 999")]
        [Required(ErrorMessage = "Qty Box wajib diisi!")]
        public int QtyBox { get; set; } = 1;  // Default 1

        // BARU: untuk dropdown TU (opsional, abaikan di form jika tidak pakai ID)
        public int TransportationUnitId { get; set; } = 0;

        public List<string> OpenPallets { get; set; } = new();

        public Dictionary<string, int> PalletLotCounts { get; set; } = new();

        public string? SuggestedNextPallet { get; set; }

        public List<string> Destinations { get; set; } = new()
        {
            "DCA AG", "DCA AT", "DCE AG", "DCE AT"
        };
    }
}