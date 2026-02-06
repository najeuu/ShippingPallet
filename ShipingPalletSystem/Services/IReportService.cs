//using ShippingPalletSystem.Models;

//namespace ShippingPalletSystem.Services
//{
//    public interface IReportService
//    {
//        byte[] ExportToExcel(List<LoadingRecord> records);
//    }
//}

using ShippingPalletSystem.Models;

namespace ShippingPalletSystem.Services
{
    public interface IReportService
    {
        byte[] ExportToExcel(List<LoadingRecord> records);
    }
}