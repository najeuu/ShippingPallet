using ShippingPalletSystem.Models;
using System;
using System.Collections.Generic;

namespace ShippingPalletSystem.ViewModels
{
    public class LoadingListViewModel
    {
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public string? SearchTerm { get; set; }
        public string? StatusFilter { get; set; }

        public List<Pallet> Pallets { get; set; } = new List<Pallet>();

        public int TotalRecords { get; set; }
        public int CurrentPage { get; set; } = 1;
        public int PageSize { get; set; } = 15;
        public int TotalPages => (int)Math.Ceiling((double)TotalRecords / PageSize);

        public Dictionary<string, int> PalletLotCounts { get; set; } = new Dictionary<string, int>();
        public Dictionary<string, string> PalletDestinations { get; set; } = new Dictionary<string, string>();
        public Dictionary<string, int> PalletTotalBoxes { get; set; } = new Dictionary<string, int>();

        // TAMBAHAN: Transportation Unit per pallet
        public Dictionary<string, string> PalletTransportationUnits { get; set; } = new Dictionary<string, string>();

        public int OpenCount => Pallets.Count(p => p.Status == "Open");
    }
}