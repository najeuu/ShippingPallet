using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ShippingPalletSystem.Models
{
    public class LoadingRecord
    {
        public int Id { get; set; }

        [Required]
        public DateTime CheckOutTime { get; set; } = DateTime.Now;

        // === BARU: Transportation Unit ===
        [Required]
        public int TransportationUnitId { get; set; }  // FK ke TransportationUnit (ini yang disimpan di DB)

        [ForeignKey("TransportationUnitId")]
        public TransportationUnit TransportationUnit { get; set; } = null!;

        [Required, MaxLength(50)]
        public string BadgeNo { get; set; } = null!; // wajib ada

        [Required]
        [Column("DestinationCode")] // <--- ini yang penting
        [MaxLength(20)]
        public string Destination { get; set; } = null!;

        [ForeignKey("Destination")]
        public Destination? DestinationNavigation { get; set; } // nama bebas

        [Required, MaxLength(10)]
        public string PalletNo { get; set; } = null!; // wajib ada

        [Required, MaxLength(50)]
        public string LotNo { get; set; } = null!; // wajib ada

        // === TAMBAHAN BARU ===
        [Required]
        public int QtyBox { get; set; } = 1;

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // Foreign Key (boleh null)
        public int? EmployeeId { get; set; }

        // Navigation Properties (boleh null)
        [ForeignKey("EmployeeId")]
        public Employees? Employee { get; set; }

        [ForeignKey("PalletNo")]
        public Pallet? Pallet { get; set; }
    }
}