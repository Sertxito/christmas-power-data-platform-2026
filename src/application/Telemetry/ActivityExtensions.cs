using System.Diagnostics;

namespace ScienceActivityAgent.Application.Telemetry;

public static class ActivityExtensions
{
    public static void RecordException(this Activity activity, Exception exception)
    {
        activity.AddEvent(new ActivityEvent("exception", tags: new ActivityTagsCollection
        {
            ["exception.type"] = exception.GetType().FullName,
            ["exception.message"] = exception.Message,
        }));
        activity.SetStatus(ActivityStatusCode.Error, exception.GetType().Name);
    }
}
