

using HtmlAgilityPack;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Extensions.Sql;
using Microsoft.Extensions.Logging;

namespace WebsiteWatcher;


public class Snapshot(ILogger<Snapshot> logger)
{
    [Function(nameof(Snapshot))]
    [SqlOutput("dbo.Snapshots", "WebsiteWatcherDb")]
    public SnapshotRecord Run([SqlTrigger("dbo.Website","WebsiteWatcherDb")] IReadOnlyList<SqlChange<Website>> changes)
    {
        
        SnapshotRecord? result = null;
        foreach (var change in changes)
        {
            logger.LogInformation("Website change detected: {change}", change.Operation);

            if (change.Operation != SqlChangeOperation.Insert)
            {
                continue;
            }

            HtmlWeb web = new ();

            HtmlDocument doc = web.Load(change.Item.Url);

            var divWithContent  = doc.DocumentNode.SelectSingleNode(change.Item.XPathExpression);
            var content = divWithContent != null ? divWithContent.InnerHtml : "No Content";

            logger.LogInformation("Content extracted: {content}", content);

            result = new SnapshotRecord(change.Item.Id, content);

        }
        return result;
    }
}



public record SnapshotRecord(Guid Id, string Content);