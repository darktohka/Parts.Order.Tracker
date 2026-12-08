namespace PartsOrderTracker.Worker.Options;

public sealed class ApiOptions
{
  public string BaseUrl { get; set; } = "";

  public string NotifySecret { get; set; } = "";
}
