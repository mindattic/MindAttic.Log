import { EmptyState } from "@mindattic/electron-react";
import { host } from "../host";

export function LogsPage() {
  const settings = host.useHostState("logreader.settings");
  return (
    <EmptyState
      title="MindAttic.Log Reader"
      description={settings ? `Last app: ${settings.lastAppId ?? "(none)"}` : "Connecting to the backend..."}
    />
  );
}
