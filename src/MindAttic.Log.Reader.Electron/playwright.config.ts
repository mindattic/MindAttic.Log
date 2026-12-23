import { defineConfig } from "@playwright/test";

/** npm run test:e2e: the built Reader against made-up log stores. Run only when the owner asks for tests. */
export default defineConfig({
  testDir: "e2e",
  // The UiHost runs once per user.
  workers: 1,
  timeout: 60_000,
  expect: { timeout: 15_000 },
  reporter: "list",
  outputDir: "artifacts/e2e",
});
