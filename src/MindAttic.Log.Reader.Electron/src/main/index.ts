import { createApp } from "@mindattic/electron-main";

void createApp({
  name: "logreader",
  title: "MindAttic.Log Reader",
  bridgeRole: "electron",
  window: { width: 1200, height: 800 },
  backend: {
    appName: "MindAttic.Log.Reader",
    devPath: "../MindAttic.Log.Reader.UiHost/bin/Debug/net10.0/MindAttic.Log.Reader.UiHost.exe",
    // A first start after a deploy on a busy machine can pass 90 s, and a timeout kills the UiHost and starts it cold
    // again (M.LOGS-T134). A UiHost that exits is still reported at once.
    discoveryTimeoutMs: 240_000,
  },
});
