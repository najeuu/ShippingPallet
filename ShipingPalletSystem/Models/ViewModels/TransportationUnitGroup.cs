using ShippingPalletSystem.Models;
using System;
using System.Collections.Generic;

namespace ShippingPalletSystem.ViewModels
{
    public class TransportationUnitGroup
    {
        public string TUCode { get; set; } = string.Empty;
        public string Destination { get; set; } = string.Empty;
        public DateTime CheckOutDate { get; set; }
        public List<LoadingRecord> Records { get; set; } = new();
        public int TotalBoxes { get; set; }
        public int TotalPallets { get; set; }
    }
}