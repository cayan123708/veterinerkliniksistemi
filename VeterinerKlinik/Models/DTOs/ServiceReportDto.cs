namespace VeterinerKlinik.Models.DTOs
{
    public class ServiceReportItemDto
    {
        public int ServiceId { get; set; }
        public string ServiceName { get; set; } = string.Empty;
        public int TotalAppointments { get; set; }
        public int ActiveAppointments { get; set; }
        public int CompletedAppointments { get; set; }
        public int CancelledOrRejectedAppointments { get; set; }
        public decimal CompletedRevenue { get; set; }
        public decimal ActiveRevenue { get; set; }
    }

    public class ServiceReportSummaryDto
    {
        public string? StartDate { get; set; }
        public string? EndDate { get; set; }
        public int GrandTotalAppointments { get; set; }
        public int GrandTotalActiveAppointments { get; set; }
        public int GrandTotalCompletedAppointments { get; set; }
        public decimal GrandTotalCompletedRevenue { get; set; }
        public decimal GrandTotalActiveRevenue { get; set; }
        public List<ServiceReportItemDto> Services { get; set; } = new();
    }
}