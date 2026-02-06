using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace ShippingPalletSystem.Models
{
    public class Employees
    {
        public int Id { get; set; }

        [Required, MaxLength(100)]
        public string WindowsUserName { get; set; } = null!;

        [MaxLength(200)]
        public string? FullName { get; set; }

        [MaxLength(50)]
        public string? BadgeNo { get; set; }

        public bool IsActive { get; set; } = true;
        public bool IsAdmin { get; set; } = false;
        public bool IsSuperAdmin { get; set; } = false; // HANYA Super Admin

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // Navigation
        public ICollection<LoadingRecord> LoadingRecords { get; set; } = new List<LoadingRecord>();
        public ICollection<Pallet> CreatedPallets { get; set; } = new List<Pallet>();
        public ICollection<Pallet> ClosedPallets { get; set; } = new List<Pallet>();
    }
}