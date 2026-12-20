import { createApp } from "@mindattic/electron-main";

void createApp({
  name: "logreader",
  title: "MindAttic.Log Reader",
  bridgeRole: "electron",
  window: { width: 1200, height: 800 },
  backend: {
    appName: "MindAttic.Log.Reader",
    devPath: "../MindAttic.Log.Reader.UiHost/bin/Debug/net10.0/MindAttic.Log.Reader.UiHost.exe",
    discoveryTimeoutMs: 90_000,
  },
});
