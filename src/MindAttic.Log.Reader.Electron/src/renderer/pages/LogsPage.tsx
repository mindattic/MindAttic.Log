import { useEffect, useState } from "react";
import { FormRow, Select, useConnectionState } from "@mindattic/electron-react";
import { host } from "../host";
import "./logs.css";

const NO_APPS = "(no apps found under %APPDATA%\\MindAttic\\Logging or the configured SQL Server databases)";

/** The Reader window (MindAttic.Log.Reader wwwroot/index.html): the app picker over the apps the UiHost finds. */
export function LogsPage() {
  const settings = host.useHostState("logreader.settings");
  const connected = useConnectionState().state === "open";
  const apps = host.useHostCall("logreader.apps.list");
  const [key, setKey] = useState<string>();

  useEffect(() => {
    if (!connected) return;
    void apps.call({});
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [connected]);

  const sources = apps.data?.sources;
  const lastAppId = settings?.lastAppId;
  useEffect(() => {
    if (!sources || key !== undefined) return;
    setKey(sources.find((s) => s.key === lastAppId)?.key ?? sources[0]?.key);
  }, [sources, lastAppId, key]);

  const source = sources?.find((s) => s.key === key);
  const status = apps.error
    ? `Error: ${apps.error.message}`
    : !connected
      ? "Connecting to the backend..."
      : sources === undefined
        ? "Loading apps..."
        : "";

  return (
    <div className="logs-page">
      <header id="toolbar" className="logs-toolbar">
        <FormRow label="App" controlId="appSelect">
          <Select
            options={(sources ?? []).map((s) => ({ value: s.key, label: s.key === "*" ? s.appId : s.key }))}
            value={key ?? null}
            onValueChange={setKey}
            placeholder={sources?.length === 0 ? NO_APPS : undefined}
            emptyText={NO_APPS}
          />
        </FormRow>
        <span id="sourceLabel" className="logs-muted">
          {source?.label ?? (status || "No app selected")}
        </span>
      </header>
    </div>
  );
}
