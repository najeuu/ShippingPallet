//using ShippingPalletSystem.Models;
//namespace ShippingPalletSystem.ViewModels
//{
//    public class ReportViewModel
//    {
//        public DateTime? FromDate { get; set; }
//        public DateTime? ToDate { get; set; }
//        public string? BadgeNo { get; set; }
//        public string? PalletNo { get; set; }
//        public string? Destination { get; set; }
//        public List<LoadingRecord> Records { get; set; } = new List<LoadingRecord>();

//        // Pagination properties
//        public int CurrentPage { get; set; } = 1;
//        public int PageSize { get; set; } = 10; // ← Ubah jadi 10
//        public int TotalRecords { get; set; }
//        //public int TotalPages => (int)Math.Ceiling((double)TotalRecords / PageSize);
//        public int TotalPages { get; set; }
//    }
//}

using ShippingPalletSystem.Models;

namespace ShippingPalletSystem.ViewModels
{
    public class ReportViewModel
    {
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public string? SearchTU { get; set; }
        public string? BadgeNo { get; set; }
        public string? PalletNo { get; set; }
        public string? Destination { get; set; }

        public List<LoadingRecord> Records { get; set; } = new List<LoadingRecord>();

        // Summary data untuk table default
        public List<TUSummaryViewModel> SummaryData { get; set; } = new List<TUSummaryViewModel>();

        // Pagination properties
        public int CurrentPage { get; set; } = 1;
        public int PageSize { get; set; } = 10;
        public int TotalRecords { get; set; }
        public int TotalPages { get; set; }
    }

    // ========== SUMMARY VIEW (Table Default) ==========
    public class TUSummaryViewModel
    {
        public string TUCode { get; set; } = string.Empty;
        public DateTime CreatedDate { get; set; }
        public string Status { get; set; } = "OPEN";
        public string Destination { get; set; } = string.Empty; // ← BARU
        public int TotalPallets { get; set; }
        public int TotalLots { get; set; }
        public int TotalBoxes { get; set; }

        public List<PalletSummaryViewModel> Pallets { get; set; } = new List<PalletSummaryViewModel>();
    }

    public class PalletSummaryViewModel
    {
        public string PalletNo { get; set; } = string.Empty;
        public int TotalLots { get; set; }
        public int TotalBoxes { get; set; }
    }
}