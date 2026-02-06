using ShippingPalletSystem.Models; // Pastikan namespace model Employees sesuai

namespace ShippingPalletSystem.Helpers
{
    public static class EmployeeExtensions
    {
        public static string FullNameOrWindowsName(this Employees employee)
        {
            if (employee == null)
                return "Unknown";

            if (!string.IsNullOrWhiteSpace(employee.FullName))
                return employee.FullName.Trim();

            if (!string.IsNullOrWhiteSpace(employee.WindowsUserName))
            {
                var parts = employee.WindowsUserName.Split('\\');
                return parts.Length > 1 ? parts[1].Trim() : employee.WindowsUserName.Trim();
            }

            return "User";
        }
    }
}