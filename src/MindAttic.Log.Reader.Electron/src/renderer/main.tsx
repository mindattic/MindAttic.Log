import "@mindattic/electron-react/styles.css";
import "@mindattic/electron-shell/styles.css";
import { defineApp, mountApp } from "@mindattic/electron-shell";
import contract from "../../contract";
import { LogsPage } from "./pages/Logs/LogsPage";

const app = defineApp({
  name: "MindAttic.Log Reader",
  pages: [{ id: "logs", title: "Logs", path: "/", component: LogsPage }],
});

mountApp(app, "#root", { contract, role: "electron", deepLinks: false });
