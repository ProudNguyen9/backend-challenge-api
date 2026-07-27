namespace BackendChallenge.Api.BackgroundJobs;

public class DailySummaryJobOptions
{
    public bool Enabled { get; set; } = true;
    public string RunTime { get; set; } = "16:40";
    public string TimeZoneId { get; set; } = "Asia/Ho_Chi_Minh";
}
