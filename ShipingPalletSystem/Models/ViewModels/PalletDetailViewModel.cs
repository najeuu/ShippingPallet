using ShippingPalletSystem.Models;
using System;
using System.Collections.Generic;
using System.Linq;

namespace ShippingPalletSystem.ViewModels
{
    public class PalletDetailViewModel
    {
        public string? PalletNo { get; set; }
        public string? Status { get; set; }
        public DateTime CreatedAt { get; set; }
        public string? ClosedBy { get; set; }
        public DateTime? ClosedAt { get; set; }
        public string? Notes { get; set; }
        public List<LoadingRecord> LotEntries { get; set; } = new();
        public int CurrentEmployeeId { get; set; }

        public int TotalLots => LotEntries.Count;
        public int TotalBoxes => LotEntries.Sum(x => x.QtyBox);

        public List<string> Contributors => LotEntries
            .Select(x => x.BadgeNo)
            .Where(b => !string.IsNullOrEmpty(b))
            .Distinct()
            .ToList();

        public string TransportationUnit { get; set; } = "-";
        public bool IsCurrentUserAdmin { get; set; }
    }
}