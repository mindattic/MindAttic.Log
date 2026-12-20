/** Options for `mindattic-electron` (build, dev, release); everything left out is the kit's default. */
export default {
  appName: "MindAttic.Log.Reader",
  main: { bundle: [/^@mindattic\//] },
  builder: {
    appId: "com.mindattic.log.reader",
    icon: "../../assets/icon.ico",
    version: "2",
    config: { productName: "MindAttic.Log.Reader.Electron", executableName: "MindAttic.Log.Reader.Electron" },
  },
};
