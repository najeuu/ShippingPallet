//using ClosedXML.Excel;
//using ShippingPalletSystem.Models;
//using System.Collections.Generic;
//using System.IO;

//namespace ShippingPalletSystem.Services
//{
//    public class ReportService : IReportService
//    {
//        public byte[] ExportToExcel(List<LoadingRecord> records)
//        {
//            using var workbook = new XLWorkbook();
//            var worksheet = workbook.Worksheets.Add("Loading Report");

//            // HEADER
//            worksheet.Cell(1, 1).Value = "No";
//            worksheet.Cell(1, 2).Value = "Date & Time";
//            worksheet.Cell(1, 3).Value = "Badge No";
//            worksheet.Cell(1, 4).Value = "Transportation Unit";
//            worksheet.Cell(1, 5).Value = "Destination";
//            worksheet.Cell(1, 6).Value = "Pallet No";
//            worksheet.Cell(1, 7).Value = "Lot No";
//            worksheet.Cell(1, 8).Value = "Qty Box";

//            // Style header
//            var headerRange = worksheet.Range("A1:H1");
//            headerRange.Style.Font.Bold = true;
//            headerRange.Style.Fill.BackgroundColor = XLColor.FromArgb(10, 130, 118);
//            headerRange.Style.Font.FontColor = XLColor.White;
//            headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

//            // Isi data
//            int row = 2;
//            int no = 1;
//            foreach (var item in records)
//            {
//                worksheet.Cell(row, 1).Value = no++;
//                worksheet.Cell(row, 2).Value = item.CheckOutTime;
//                worksheet.Cell(row, 2).Style.DateFormat.Format = "dd-MM-yyyy HH:mm";
//                worksheet.Cell(row, 3).Value = item.BadgeNo;
//                worksheet.Cell(row, 4).Value = item.TransportationUnit?.Code?.Trim().ToUpper() ?? "-";
//                worksheet.Cell(row, 5).Value = item.Destination;
//                worksheet.Cell(row, 6).Value = item.PalletNo;
//                worksheet.Cell(row, 7).Value = item.LotNo;
//                worksheet.Cell(row, 8).Value = item.QtyBox;
//                row++;
//            }

//            // Auto fit
//            worksheet.Columns("A:H").AdjustToContents();

//            // Total
//            worksheet.Cell(row + 1, 1).Value = "Total Records";
//            worksheet.Cell(row + 1, 2).Value = records.Count;
//            worksheet.Cell(row + 1, 1).Style.Font.Bold = true;
//            worksheet.Cell(row + 1, 2).Style.Font.Bold = true;

//            int totalBoxes = records.Sum(r => r.QtyBox);
//            worksheet.Cell(row + 2, 1).Value = "Total Boxes";
//            worksheet.Cell(row + 2, 2).Value = totalBoxes + " box" + (totalBoxes > 1 ? "es" : "");
//            worksheet.Cell(row + 2, 1).Style.Font.Bold = true;
//            worksheet.Cell(row + 2, 2).Style.Font.Bold = true;

//            using var stream = new MemoryStream();
//            workbook.SaveAs(stream);
//            return stream.ToArray();
//        }
//    }
//}

using ClosedXML.Excel;
using ShippingPalletSystem.Models;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace ShippingPalletSystem.Services
{
    public class ReportService : IReportService
    {
        public byte[] ExportToExcel(List<LoadingRecord> records)
        {
            using var workbook = new XLWorkbook();

            // Group by TU
            var tuGroups = records
                .GroupBy(r => r.TransportationUnit?.Code ?? "NO_TU")
                .ToList();

            foreach (var tuGroup in tuGroups)
            {
                var sheetName = tuGroup.Key.Replace("/", "-").Replace("\\", "-");
                if (sheetName.Length > 31) sheetName = sheetName.Substring(0, 31);

                var worksheet = workbook.Worksheets.Add(sheetName);

                int currentRow = 1;

                // Group by Pallet within each TU
                var palletGroups = tuGroup
                    .GroupBy(r => r.PalletNo)
                    .OrderBy(p => p.Key)
                    .ToList();

                foreach (var palletGroup in palletGroups)
                {
                    // HEADER PALLET
                    worksheet.Cell(currentRow, 1).Value = "Pallet No";
                    worksheet.Cell(currentRow, 2).Value = "Lot No";
                    worksheet.Cell(currentRow, 3).Value = "Qty Box";
                    worksheet.Cell(currentRow, 4).Value = "Destination";
                    worksheet.Cell(currentRow, 5).Value = "Closed by";

                    var headerRange = worksheet.Range(currentRow, 1, currentRow, 5);
                    headerRange.Style.Font.Bold = true;
                    headerRange.Style.Fill.BackgroundColor = XLColor.FromArgb(10, 130, 118);
                    headerRange.Style.Font.FontColor = XLColor.White;
                    headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    headerRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thick;

                    currentRow++;

                    // DATA LOTS
                    var lots = palletGroup.OrderBy(l => l.CheckOutTime).ToList();
                    int palletStartRow = currentRow;
                    int subtotalQty = 0;

                    foreach (var lot in lots)
                    {
                        worksheet.Cell(currentRow, 1).Value = lot.PalletNo;
                        worksheet.Cell(currentRow, 2).Value = lot.LotNo;
                        worksheet.Cell(currentRow, 3).Value = lot.QtyBox;
                        worksheet.Cell(currentRow, 4).Value = lot.Destination;
                        worksheet.Cell(currentRow, 5).Value = lot.BadgeNo; // assuming BadgeNo as "Closed by"

                        subtotalQty += lot.QtyBox;

                        // Apply border untuk setiap row
                        var rowRange = worksheet.Range(currentRow, 1, currentRow, 5);
                        rowRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                        rowRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin;

                        currentRow++;
                    }

                    // SUBTOTAL
                    worksheet.Cell(currentRow, 2).Value = "Subtotal Qty:";
                    worksheet.Cell(currentRow, 3).Value = subtotalQty;

                    var subtotalRange = worksheet.Range(currentRow, 1, currentRow, 5);
                    subtotalRange.Style.Font.Bold = true;
                    subtotalRange.Style.Fill.BackgroundColor = XLColor.LightGray;
                    subtotalRange.Style.Border.OutsideBorder = XLBorderStyleValues.Medium;

                    // Apply border untuk seluruh pallet box
                    var palletBoxRange = worksheet.Range(palletStartRow - 1, 1, currentRow, 5);
                    palletBoxRange.Style.Border.OutsideBorder = XLBorderStyleValues.Medium;

                    currentRow += 2; // Spacing antar pallet
                }

                // Auto fit columns
                worksheet.Columns().AdjustToContents();
            }

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return stream.ToArray();
        }
    }
}