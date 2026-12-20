import { useEffect } from "react";
import { EmptyState } from "@mindattic/electron-react";
import { host } from "../host";

/** The UiHost as one: the settings state path, the app list and a query of every app's logs. */
export function LogsPage() {
  const settings = host.useHostState("logreader.settings");
  const apps = host.useHostCall("logreader.apps.list");
  const logs = host.useHostCall("logreader.logs.query");
  const connected = settings !== undefined;

  useEffect(() => {
    if (!connected) return;
    void apps.call({}).then((result) => {
      if (result && result.sources.length > 0) void logs.call({ sourceKey: "*", filter: { maxResults: 5 } });
    });
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [connected]);

  if (!settings) return <EmptyState title="MindAttic.Log Reader" description="Connecting to the backend..." />;

  const sources = apps.data?.sources.filter((s) => s.key !== "*");
  const newest = logs.data?.entries[0];
  const error = apps.error ?? logs.error;
  return (
    <EmptyState
      title="MindAttic.Log Reader"
      description={[
        `Last app: ${settings.lastAppId ?? "(none)"}.`,
        error
          ? `Query failed: ${error.message}`
          : `${sources ? String(sources.length) : "..."} app logs (${sources?.map((s) => s.appId).join(", ") ?? "..."}); ` +
            `${logs.data ? String(logs.data.entries.length) : "..."} newest entries, ${logs.data ? String(logs.data.issues.length) : "..."} issues` +
            (newest ? `; newest ${newest.application}: ${newest.message} at ${newest.timestampUtc}.` : "."),
      ].join(" ")}
    />
  );
}
